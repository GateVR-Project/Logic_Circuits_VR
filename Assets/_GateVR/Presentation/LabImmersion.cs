using System;
using Oculus.Interaction;
using Oculus.Interaction.Locomotion;
using Oculus.Interaction.Surfaces;
using UnityEngine;

namespace GateVR.Presentation
{
    /// <summary>
    /// Bandeja de compuertas y destinos de teletransporte.
    /// El agarre y el arco solo se activan si el rig ya trae el interactor oficial.
    /// </summary>
    public class LabImmersion : MonoBehaviour
    {
        [SerializeField] private PracticeBoardController board;
        [SerializeField] private GateView template;

        private static readonly GateType[] Types =
        {
            GateType.AND,
            GateType.OR,
            GateType.NOT,
            GateType.NAND,
            GateType.NOR,
            GateType.XOR,
            GateType.XNOR
        };

        private bool _built;

        private void Start()
        {
            Begin();
        }

        public void Begin()
        {
            if (_built)
                return;

            _built = true;
            if (board == null)
                board = FindAnyObjectByType<PracticeBoardController>();
            if (template == null && board != null)
                template = board.GetComponentInChildren<GateView>(true);

            BuildTray();
            BuildTeleportPads();
        }

        private void BuildTray()
        {
            if (template == null || GameObject.Find("GateVR_Tray") != null)
                return;

            var tray = new GameObject("GateVR_Tray");
            tray.transform.position = new Vector3(-1.35f, 0.92f, 0.15f);
            bool grabReady = FindAnyObjectByType<GrabInteractor>() != null;

            for (int i = 0; i < Types.Length; i++)
            {
                GateType type = Types[i];
                GateView copy = Instantiate(template, tray.transform);
                copy.name = "Tray_" + type;
                copy.TryChangeType(type);
                copy.SetStationCaption(type.ToString());
                copy.transform.localPosition = new Vector3(0f, 0.08f, -0.42f + i * 0.14f);
                copy.transform.localScale = Vector3.one * 0.12f;
                DisablePins(copy);

                Collider body = copy.GetComponent<Collider>();
                if (body == null)
                    body = copy.gameObject.AddComponent<BoxCollider>();

                Vector3 home = copy.transform.position;
                Quaternion homeRotation = copy.transform.rotation;
                VrPointerBinding.BindSelect(copy.gameObject, delegate { Place(copy, type); });

                if (!grabReady)
                    continue;

                Rigidbody bodyPhysics = copy.GetComponent<Rigidbody>();
                if (bodyPhysics == null)
                    bodyPhysics = copy.gameObject.AddComponent<Rigidbody>();
                bodyPhysics.isKinematic = true;
                bodyPhysics.useGravity = false;

                GrabInteractable interactable = copy.GetComponent<GrabInteractable>();
                if (interactable == null)
                    interactable = copy.gameObject.AddComponent<GrabInteractable>();
                interactable.InjectRigidbody(bodyPhysics);

                Grabbable grabbable = copy.GetComponent<Grabbable>();
                if (grabbable == null)
                    grabbable = copy.gameObject.AddComponent<Grabbable>();
                GrabFreeTransformer transformer = copy.GetComponent<GrabFreeTransformer>();
                if (transformer == null)
                    transformer = copy.gameObject.AddComponent<GrabFreeTransformer>();
                grabbable.InjectOptionalOneGrabTransformer(transformer);
                grabbable.InjectOptionalRigidbody(bodyPhysics);
                grabbable.InjectOptionalThrowWhenUnselected(false);
                grabbable.WhenPointerEventRaised += delegate (PointerEvent pointerEvent)
                {
                    if (pointerEvent.Type == PointerEventType.Select && board != null)
                        board.RecordImmersion(GateVR.Application.SessionEventType.GateGrabbed, type.ToString());

                    if (pointerEvent.Type != PointerEventType.Unselect)
                        return;

                    if (NearFocusedStation(copy.transform.position))
                    {
                        Place(copy, type);
                        if (board != null)
                            board.RecordImmersion(GateVR.Application.SessionEventType.GateSnapped, type.ToString());
                    }

                    copy.transform.SetPositionAndRotation(home, homeRotation);
                };
            }

            if (!grabReady)
                Debug.Log("GateVR: la bandeja se elige con el rayo. El rig no tiene GrabInteractor, así que el agarre físico queda pendiente.", this);
        }

        private void Place(GateView copy, GateType type)
        {
            if (board == null)
                return;

            board.ApplyTrayGate(type);
        }

        private bool NearFocusedStation(Vector3 position)
        {
            GateView[] stations = FindObjectsByType<GateView>(FindObjectsInactive.Exclude);
            for (int i = 0; i < stations.Length; i++)
            {
                GateView station = stations[i];
                if (station == null || station.transform.IsChildOf(transform) || station.name.StartsWith("Tray_", StringComparison.Ordinal))
                    continue;

                if (Vector3.Distance(station.transform.position, position) < 0.28f)
                    return true;
            }

            return false;
        }

        private static void DisablePins(GateView gate)
        {
            InputPinView[] inputs = gate.GetComponentsInChildren<InputPinView>(true);
            for (int i = 0; i < inputs.Length; i++)
                inputs[i].gameObject.SetActive(false);

            OutputPinView[] outputs = gate.GetComponentsInChildren<OutputPinView>(true);
            for (int i = 0; i < outputs.Length; i++)
                outputs[i].gameObject.SetActive(false);
        }

        private void BuildTeleportPads()
        {
            if (FindAnyObjectByType<TeleportInteractor>() == null || GameObject.Find("GateVR_Teleport") != null)
            {
                if (FindAnyObjectByType<TeleportInteractor>() == null)
                    Debug.Log("GateVR: el rig no tiene TeleportInteractor. Los tres destinos quedan pendientes hasta añadir el Building Block Teleport al rig existente.", this);
                return;
            }

            var root = new GameObject("GateVR_Teleport");
            CreatePad(root.transform, "Frente", new Vector3(0f, 0.02f, -1.35f));
            CreatePad(root.transform, "Izquierda", new Vector3(-1.55f, 0.02f, -0.35f));
            CreatePad(root.transform, "Derecha", new Vector3(1.55f, 0.02f, -0.35f));
        }

        private void CreatePad(Transform parent, string label, Vector3 position)
        {
            var pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pad.name = "Teleport_" + label;
            pad.transform.SetParent(parent, false);
            pad.transform.position = position;
            pad.transform.localScale = new Vector3(0.42f, 0.02f, 0.42f);
            Collider collider = pad.GetComponent<Collider>();
            ColliderSurface surface = pad.AddComponent<ColliderSurface>();
            surface.InjectCollider(collider);
            TeleportInteractable interactable = pad.AddComponent<TeleportInteractable>();
            interactable.InjectAllTeleportInteractable(surface);
            interactable.AllowTeleport = true;

            var mark = new GameObject("Label");
            mark.transform.SetParent(pad.transform, false);
            mark.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            TextMesh text = mark.AddComponent<TextMesh>();
            text.text = label;
            text.characterSize = 0.08f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color(0.7f, 0.9f, 1f);
        }
    }
}
