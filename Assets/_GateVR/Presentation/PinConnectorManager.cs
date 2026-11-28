using System.Collections.Generic;
using GateVR.Domain.Entities;
using GateVR.Domain.Interfaces;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
#endif

namespace GateVR.Presentation
{
    /// <summary>
    /// Une dos toques: primero una salida, después una entrada.
    /// Si el puerto está ocupado, reemplaza el cable. Si el motor rechaza el lazo, conserva el anterior.
    /// </summary>
    public class PinConnectorManager : MonoBehaviour
    {
        [SerializeField] private WireView wirePrefab;
        [SerializeField] private Transform wireRoot;
        [SerializeField] private TextMeshProUGUI feedbackText;

        private readonly List<WireView> _wires = new List<WireView>();
        private OutputPinView _pendingOutput;
        private bool _warnedMissingPrefab;

        public event System.Action WiringChanged;
        public event System.Action<string> ConnectionAccepted;
        public event System.Action<string> ConnectionRejected;
        public event System.Action SelectionCancelled;
        public event System.Action<string> WireRemoved;

        public bool DisconnectMode { get; private set; }

        public bool TryWire(OutputPinView output, InputPinView input)
        {
            if (output == null || input == null)
                return false;

            Connect(output, input);
            return FindWire(input) != null;
        }

        public void SelectOutput(OutputPinView pin)
        {
            if (pin == null)
                return;

            if (DisconnectMode)
                DisconnectMode = false;

            if (_pendingOutput == pin)
            {
                ClearSelection();
                ShowMessage("Selección de salida cancelada.");
                NotifySelectionCancelled();
                return;
            }

            ClearSelection();
            _pendingOutput = pin;
            pin.SetSelected(true);
            HighlightCompatibleInputs(true);
            Debug.Log("Salida seleccionada: " + pin.name + ". Toca un pin de entrada.", pin);
            ShowMessage("Salida seleccionada: " + pin.name + ". Toca un pin de entrada.");
        }

        public void SelectInput(InputPinView pin)
        {
            if (pin == null)
                return;

            if (DisconnectMode)
            {
                DisconnectInput(pin);
                return;
            }

            if (_pendingOutput == null)
            {
                ShowMessage("Selecciona primero un pin de salida.");
                return;
            }

            OutputPinView output = _pendingOutput;
            ClearSelection();
            Connect(output, pin);
        }

        /// <summary>
        /// Quita el cable de una entrada de la estación y libera ese puerto en el nodo vigente.
        /// </summary>
        public void ReleaseGatePort(GateView gate, bool portB)
        {
            if (gate == null)
                return;

            InputPinView[] pins = gate.GetComponentsInChildren<InputPinView>(true);
            for (int i = 0; i < pins.Length; i++)
            {
                InputPinView pin = pins[i];
                if (pin == null || pin.IsLedInput || pin.GateOwner != gate || pin.IsPortB != portB)
                    continue;

                if (gate.Node != null)
                {
                    if (portB)
                        gate.Node.DisconnectInputB();
                    else
                        gate.Node.DisconnectInputA();
                }

                RemoveWiresAt(pin);
            }

            NotifyWiringChanged();
        }

        /// <summary>
        /// El cable de salida sigue unido a los mismos pines, pero escucha el nodo nuevo.
        /// </summary>
        /// <summary>
        /// Suelta un módulo que sale de la placa: corta sus cables y a quien escuchaba su salida.
        /// </summary>
        public void ReleaseModule(GateView gate)
        {
            if (gate == null || gate.Node == null)
                return;

            GateNode node = gate.Node;
            InputPinView[] inputs = FindObjectsByType<InputPinView>(FindObjectsInactive.Include);
            for (int i = 0; i < inputs.Length; i++)
            {
                InputPinView pin = inputs[i];
                if (pin == null)
                    continue;

                if (pin.IsLedInput)
                {
                    if (pin.LedOwner != null && pin.LedOwner.Node != null && ReferenceEquals(pin.LedOwner.Node.Input, node))
                        pin.LedOwner.Node.Disconnect();
                    continue;
                }

                if (pin.GateOwner == null || pin.GateOwner.Node == null || pin.GateOwner == gate)
                    continue;

                if (!pin.IsPortB && ReferenceEquals(pin.GateOwner.Node.InputA, node))
                    pin.GateOwner.Node.DisconnectInputA();
                else if (pin.IsPortB && ReferenceEquals(pin.GateOwner.Node.InputB, node))
                    pin.GateOwner.Node.DisconnectInputB();
            }

            node.DisconnectAll();

            for (int i = _wires.Count - 1; i >= 0; i--)
            {
                WireView wire = _wires[i];
                if (wire == null)
                {
                    _wires.RemoveAt(i);
                    continue;
                }

                bool touchesGate = wire.Output != null && wire.Output.BelongsTo(gate);
                if (!touchesGate && wire.Input != null && wire.Input.GateOwner == gate)
                    touchesGate = true;

                if (!touchesGate)
                    continue;

                ReleaseWire(wire);
                _wires.RemoveAt(i);
            }

            NotifyWiringChanged();
        }

        public void RebindOutputWires(GateView gate)
        {
            if (gate == null)
                return;

            for (int i = 0; i < _wires.Count; i++)
            {
                WireView wire = _wires[i];
                if (wire == null || wire.Output == null || !wire.Output.BelongsTo(gate))
                    continue;

                wire.Bind(wire.Output, wire.Input);
            }
        }

        public void CancelPending()
        {
            if (_pendingOutput == null && !DisconnectMode)
            {
                ShowMessage("No hay una conexión pendiente.");
                return;
            }

            DisconnectMode = false;
            ClearSelection();
            ShowMessage("Conexión cancelada.");
            NotifySelectionCancelled();
        }

        public void ToggleDisconnectMode()
        {
            DisconnectMode = !DisconnectMode;
            ClearSelection();
            ShowMessage(DisconnectMode
                ? "Modo desconectar: toca la entrada del cable que quieres quitar."
                : "Modo desconectar desactivado.");
        }

        public bool DisconnectInput(InputPinView pin)
        {
            if (pin == null)
                return false;

            if (CurrentSource(pin) == null && FindWire(pin) == null)
            {
                ShowMessage("Ese terminal no tiene cable.");
                return false;
            }

            DisconnectNode(pin);
            RemoveWiresAt(pin);
            ShowMessage("Cable eliminado. Las demás conexiones se conservan.");
            NotifyWiringChanged();
            System.Action<string> removed = WireRemoved;
            if (removed != null)
                removed(pin.name);
            return true;
        }

        public void ClearAllWires()
        {
            for (int i = _wires.Count - 1; i >= 0; i--)
                ReleaseWire(_wires[i]);

            _wires.Clear();
            ClearSelection();
            NotifyWiringChanged();
        }

        public void ShowMessage(string message)
        {
            if (string.IsNullOrEmpty(message))
                return;

            Debug.Log(message, this);
            if (feedbackText != null)
                feedbackText.text = message;
        }

        private void LateUpdate()
        {
            PollGameViewClick();
        }

        private void Connect(OutputPinView output, InputPinView input)
        {
            ISignalSource source = output.Source;
            if (source == null)
            {
                ShowMessage("Ese pin de salida no tiene una señal asignada.");
                return;
            }

            bool occupiedByOther = IsOccupiedByOther(input, source);
            if (!occupiedByOther && FindWire(input) != null)
            {
                ShowMessage("Ese cable ya está conectado.");
                return;
            }

            var result = ConnectNode(input, source, occupiedByOther);
            if (!result.IsValid)
            {
                Debug.LogWarning(result.ErrorMessage, input);
                ShowMessage(result.ErrorMessage);
                System.Action<string> rejected = ConnectionRejected;
                if (rejected != null)
                    rejected(result.ErrorMessage);
                PlayTone(false);
                return;
            }

            RemoveWiresAt(input);
            WireView wire = CreateWire();
            wire.Bind(output, input);
            _wires.Add(wire);
            string accepted = DescribeConnection(output, input, occupiedByOther);
            ShowMessage(accepted);
            PlayTone(true);
            NotifyWiringChanged();
            System.Action<string> handler = ConnectionAccepted;
            if (handler != null)
                handler(output.name + " -> " + input.name);
        }

        private void NotifyWiringChanged()
        {
            System.Action handler = WiringChanged;
            if (handler != null)
                handler();
        }

        private void NotifySelectionCancelled()
        {
            System.Action handler = SelectionCancelled;
            if (handler != null)
                handler();
        }

        private static ISignalSource CurrentSource(InputPinView input)
        {
            if (input.IsLedInput)
            {
                if (input.LedOwner != null && input.LedOwner.Node != null)
                    return input.LedOwner.Node.Input;
                return null;
            }

            if (input.GateOwner == null || input.GateOwner.Node == null)
                return null;

            return input.IsPortB ? input.GateOwner.Node.InputB : input.GateOwner.Node.InputA;
        }

        private static void DisconnectNode(InputPinView input)
        {
            if (input.IsLedInput)
            {
                if (input.LedOwner != null && input.LedOwner.Node != null)
                    input.LedOwner.Node.Disconnect();
                return;
            }

            if (input.GateOwner == null || input.GateOwner.Node == null)
                return;

            if (input.IsPortB)
                input.GateOwner.Node.DisconnectInputB();
            else
                input.GateOwner.Node.DisconnectInputA();
        }

        private static (bool IsValid, string ErrorMessage) ConnectNode(
            InputPinView input,
            ISignalSource source,
            bool replaceExisting)
        {
            if (input.IsLedInput)
            {
                if (input.LedOwner == null || input.LedOwner.Node == null)
                    return (false, "El pin del LED no tiene un LedView.");

                if (replaceExisting)
                    return input.LedOwner.Node.ReplaceInput(source);

                return input.LedOwner.Node.TryConnect(source);
            }

            if (input.GateOwner == null || input.GateOwner.Node == null)
                return (false, "El pin de entrada no tiene una compuerta asignada.");

            GateNode gate = input.GateOwner.Node;
            if (input.IsPortB)
            {
                if (replaceExisting)
                    return gate.ReplaceInputB(source);

                return gate.TryConnectInputB(source);
            }

            if (replaceExisting)
                return gate.ReplaceInputA(source);

            return gate.TryConnectInputA(source);
        }

        private static bool IsOccupiedByOther(InputPinView input, ISignalSource source)
        {
            ISignalSource current = null;
            if (input.IsLedInput)
            {
                if (input.LedOwner != null && input.LedOwner.Node != null)
                    current = input.LedOwner.Node.Input;
            }
            else if (input.GateOwner != null && input.GateOwner.Node != null)
            {
                current = input.IsPortB ? input.GateOwner.Node.InputB : input.GateOwner.Node.InputA;
            }

            return current != null && !ReferenceEquals(current, source);
        }

        private WireView FindWire(InputPinView input)
        {
            for (int i = 0; i < _wires.Count; i++)
            {
                WireView wire = _wires[i];
                if (wire != null && wire.Input == input)
                    return wire;
            }

            return null;
        }

        private void RemoveWiresAt(InputPinView input)
        {
            for (int i = _wires.Count - 1; i >= 0; i--)
            {
                WireView wire = _wires[i];
                if (wire == null || wire.Input != input)
                    continue;

                ReleaseWire(wire);
                _wires.RemoveAt(i);
            }
        }

        private static void ReleaseWire(WireView wire)
        {
            if (wire == null)
                return;

            wire.Unbind();
            wire.gameObject.SetActive(false);
            Destroy(wire.gameObject);
        }

        private WireView CreateWire()
        {
            if (wirePrefab != null)
                return Instantiate(wirePrefab, wireRoot);

            if (!_warnedMissingPrefab)
            {
                _warnedMissingPrefab = true;
                Debug.LogWarning("PinConnectorManager no tiene un prefab de WireView. Se dibuja un cable temporal.", this);
            }

            GameObject wireObject = new GameObject("Wire");
            if (wireRoot != null)
                wireObject.transform.SetParent(wireRoot, false);

            LineRenderer line = wireObject.AddComponent<LineRenderer>();
            line.positionCount = 3;
            line.useWorldSpace = true;
            line.startWidth = 0.012f;
            line.endWidth = 0.012f;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                line.sharedMaterial = new Material(shader);

            return wireObject.AddComponent<WireView>();
        }

        private void ClearSelection()
        {
            HighlightCompatibleInputs(false);
            if (_pendingOutput != null)
                _pendingOutput.SetSelected(false);

            _pendingOutput = null;
        }

        private void HighlightCompatibleInputs(bool compatible)
        {
            InputPinView[] pins = FindObjectsByType<InputPinView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pins.Length; i++)
            {
                InputPinView pin = pins[i];
                if (pin == null)
                    continue;

                pin.SetCompatible(compatible && pin.AcceptsConnection && pin.gameObject.activeInHierarchy);
            }
        }

        private static string DescribeConnection(OutputPinView output, InputPinView input, bool replaced)
        {
            string origin = DescribeOutput(output);
            string destination = DescribeInput(input);
            string verb = replaced ? "reemplazó el cable hacia" : "conectado a";
            return origin + " " + verb + " " + destination + ".";
        }

        private static string DescribeOutput(OutputPinView output)
        {
            if (output == null)
                return "Salida";

            if (output.SwitchOwner != null)
                return output.SwitchOwner.gameObject.name.Replace('_', ' ');

            if (output.GateOwner != null)
                return output.GateOwner.StationCaption + " — salida";

            return output.name;
        }

        private static string DescribeInput(InputPinView input)
        {
            if (input == null)
                return "entrada";

            if (input.IsLedInput)
                return "LED";

            if (input.GateOwner != null)
                return input.GateOwner.StationCaption + " — entrada " + input.PortName;

            return "entrada " + input.PortName;
        }

        private void PollGameViewClick()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
                return;

            if (IsPointerOverUi())
                return;

            Camera camera = Camera.main;
            if (camera == null)
                return;

            Ray ray = camera.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                return;

            InputPinView inputPin = hit.collider.GetComponentInParent<InputPinView>();
            if (inputPin != null)
            {
                inputPin.SelectPin();
                return;
            }

            OutputPinView outputPin = hit.collider.GetComponentInParent<OutputPinView>();
            if (outputPin != null)
            {
                outputPin.SelectPin();
                return;
            }

            SwitchView switchView = hit.collider.GetComponentInParent<SwitchView>();
            if (switchView != null)
                switchView.Interact();
#endif
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        private static bool IsPointerOverUi()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;

            if (eventSystem.IsPointerOverGameObject(-1))
                return true;

            return eventSystem.IsPointerOverGameObject();
        }
#endif

        private static AudioClip _successTone;
        private static AudioClip _errorTone;

        private static void PlayTone(bool success)
        {
            AudioClip clip = success ? SuccessTone() : ErrorTone();
            if (clip == null)
                return;

            AudioSource.PlayClipAtPoint(clip, Vector3.zero, 0.25f);
        }

        private static AudioClip SuccessTone()
        {
            if (_successTone == null)
                _successTone = Tone(880f, 0.08f);
            return _successTone;
        }

        private static AudioClip ErrorTone()
        {
            if (_errorTone == null)
                _errorTone = Tone(220f, 0.12f);
            return _errorTone;
        }

        private static AudioClip Tone(float frequency, float seconds)
        {
            const int sampleRate = 22050;
            int samples = (int)(sampleRate * seconds);
            if (samples < 1)
                return null;

            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = 1f - (i / (float)samples);
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * time) * envelope * 0.2f;
            }

            AudioClip clip = AudioClip.Create("gatevr-tone", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
