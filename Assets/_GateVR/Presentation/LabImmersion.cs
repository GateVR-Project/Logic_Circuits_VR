using Oculus.Interaction;
using UnityEngine;

namespace GateVR.Presentation
{
    /// <summary>
    /// Bandeja lateral con una pieza visual por cada compuerta.
    /// Las piezas no tienen nodo lógico. El tipo se aplica a la estación al elegirlas o al soltarlas cerca.
    /// </summary>
    public class LabImmersion : MonoBehaviour
    {
        [SerializeField] private PracticeBoardController board;
        [SerializeField] private float snapDistance = 0.4f;
        [SerializeField] private bool grabDiagnostics = true;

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

        private void Start()
        {
            Begin();
        }

        public void Attach(PracticeBoardController owner)
        {
            if (owner != null)
                board = owner;
        }

        public void SetInventoryCue(bool active)
        {
            Transform tray = FindNamed("GateVR_Tray");
            if (tray == null)
                return;

            InventoryToken[] tokens = tray.GetComponentsInChildren<InventoryToken>(true);
            for (int i = 0; i < tokens.Length; i++)
                tokens[i].SetCue(active);
        }

        public void Begin()
        {
            RemoveTeleport();
            DeactivateDemoCube();
            if (board == null)
                board = FindAnyObjectByType<PracticeBoardController>();

            Transform existing = FindNamed("GateVR_Tray");
            if (existing != null && existing.Find("TituloInventario") != null && existing.childCount >= Types.Length)
            {
                RefreshBoards(existing);
                return;
            }

            if (existing != null)
                DestroyImmediate(existing.gameObject);

            BuildTray();
        }

        private void RefreshBoards(Transform tray)
        {
            FaceTrayTexts(tray);
            InventoryToken[] tokens = tray.GetComponentsInChildren<InventoryToken>(true);
            for (int i = 0; i < tokens.Length; i++)
            {
                tokens[i].Configure(board, tokens[i].Type, snapDistance);
                tokens[i].SetGrabDiagnostics(grabDiagnostics);
            }
        }

        private static void DeactivateDemoCube()
        {
            GameObject demo = GameObject.Find("[BuildingBlock] Cube");
            if (demo != null)
                demo.SetActive(false);
        }

        private void RemoveTeleport()
        {
            Transform pads = FindNamed("GateVR_Teleport");
            if (pads != null)
                DestroyImmediate(pads.gameObject);
        }

        private void BuildTray()
        {
            Vector3 tableCenter;
            Vector3 tableScale;
            MeasureTable(out tableCenter, out tableScale);
            float tableTop = tableCenter.y + tableScale.y * 0.5f;
            float tableLeft = tableCenter.x - tableScale.x * 0.5f;

            const float sideWidth = 0.98f;
            const float sideDepth = 0.62f;
            const float sideThickness = 0.06f;
            float tableFront = tableCenter.z - tableScale.z * 0.5f;
            Vector3 sideCenter = new Vector3(
                tableLeft - sideWidth * 0.5f + 0.06f,
                tableTop - sideThickness * 0.5f,
                tableFront + sideDepth * 0.5f);

            var tray = new GameObject("GateVR_Tray");
            tray.transform.position = sideCenter;

            GameObject side = GameObject.CreatePrimitive(PrimitiveType.Cube);
            side.name = "MesaInventario";
            side.transform.SetParent(tray.transform, false);
            side.transform.localPosition = Vector3.zero;
            side.transform.localScale = new Vector3(sideWidth, sideThickness, sideDepth);
            Tint(side.GetComponent<Renderer>(), new Color(0.34f, 0.24f, 0.14f));
            Collider sideCollider = side.GetComponent<Collider>();
            if (sideCollider != null)
                sideCollider.enabled = false;

            CreateTrayTitle(tray.transform, sideThickness, sideDepth);
            FaceInventoryText(tray.transform.Find("TituloInventario"));
            float pieceY = sideThickness * 0.5f + 0.035f;
            bool grabReady = FindAnyObjectByType<GrabInteractor>() != null;
            for (int i = 0; i < Types.Length; i++)
            {
                int row = i < 4 ? 0 : 1;
                int column = row == 0 ? i : i - 4;
                int columns = row == 0 ? 4 : 3;
                float x = (column - (columns - 1) * 0.5f) * 0.22f;
                float z = row == 0 ? 0.12f : -0.12f;
                CreatePiece(tray.transform, Types[i], new Vector3(x, pieceY, z), grabReady);
            }

            Debug.Log(
                "GateVR: bandeja visible en " + tray.transform.position.ToString("0.00")
                + " con siete compuertas. Agarre=" + grabReady + ".",
                tray);
        }

        private static void CreateTrayTitle(Transform parent, float sideThickness, float sideDepth)
        {
            var titleObject = new GameObject("TituloInventario");
            titleObject.transform.SetParent(parent, false);
            titleObject.transform.localPosition = new Vector3(0f, sideThickness * 0.5f + 0.02f, -sideDepth * 0.5f + 0.015f);
            titleObject.transform.localRotation = Quaternion.identity;
            titleObject.transform.localScale = Vector3.one;
            TextMesh title = titleObject.AddComponent<TextMesh>();
            AssignFont(title);
            title.text = "Inventario de compuertas";
            title.characterSize = 0.008f;
            title.anchor = TextAnchor.MiddleCenter;
            title.alignment = TextAlignment.Center;
            title.color = new Color(0.95f, 0.93f, 0.86f);
            title.fontSize = 48;
        }

        private static void FaceTrayTexts(Transform tray)
        {
            if (tray == null)
                return;

            FaceInventoryText(tray.Find("TituloInventario"));
            Transform[] children = tray.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                if (children[i] != null && children[i].name == "Etiqueta")
                    FaceInventoryText(children[i]);
            }
        }

        private static void FaceInventoryText(Transform label)
        {
            if (label == null)
                return;

            Transform cursor = label;
            while (cursor != null)
            {
                Vector3 scale = cursor.localScale;
                if (scale.x < 0f || scale.y < 0f || scale.z < 0f)
                {
                    Debug.LogWarning(
                        "GateVR: " + cursor.name + " tiene escala negativa. El texto no se gira 180° para compensarla.",
                        cursor);
                    break;
                }

                cursor = cursor.parent;
            }

            label.localScale = Vector3.one;
            LabFrame.FaceTextMesh(label);
        }

        private void CreatePiece(Transform parent, GateType type, Vector3 localPosition, bool grabReady)
        {
            var piece = new GameObject("Inventario_" + type);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPosition;
            piece.transform.localRotation = Quaternion.identity;
            piece.transform.localScale = Vector3.one;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "Visual";
            visual.transform.SetParent(piece.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = new Vector3(0.14f, 0.07f, 0.14f);
            Collider visualCollider = visual.GetComponent<Collider>();
            if (visualCollider != null)
                DestroyImmediate(visualCollider);
            Tint(visual.GetComponent<Renderer>(), ColorFor(type));

            BoxCollider box = piece.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.14f, 0.07f, 0.14f);
            box.center = Vector3.zero;

            var labelObject = new GameObject("Etiqueta");
            labelObject.transform.SetParent(piece.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            labelObject.transform.localScale = Vector3.one;
            TextMesh label = labelObject.AddComponent<TextMesh>();
            AssignFont(label);
            label.text = type.ToString();
            label.characterSize = 0.012f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            label.fontSize = 48;
            FaceInventoryText(labelObject.transform);

            var token = piece.AddComponent<InventoryToken>();
            token.Configure(board, type, snapDistance);
            token.SetGrabDiagnostics(grabDiagnostics);
            VrPointerBinding.BindSelect(piece, token.SelectWithRay);
            if (grabReady)
                token.EnableGrab();
        }

        private static void AssignFont(TextMesh label)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (font != null)
                label.font = font;
        }

        private static void MeasureTable(out Vector3 center, out Vector3 scale)
        {
            GameObject table = GameObject.Find("Mesa");
            if (table == null)
            {
                center = new Vector3(0f, 0.4f, 0f);
                scale = new Vector3(2f, 0.8f, 1f);
                return;
            }

            center = table.transform.position;
            scale = table.transform.lossyScale;
            if (scale.x < 0.2f || scale.y < 0.05f)
                scale = new Vector3(2f, 0.8f, 1f);
        }

        private static void Tint(Renderer renderer, Color color)
        {
            if (renderer == null)
                return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var material = new Material(shader);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", color);
                if (material.HasProperty("_Color"))
                    material.SetColor("_Color", color);
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderer.SetPropertyBlock(block);
        }

        private static Color ColorFor(GateType type)
        {
            switch (type)
            {
                case GateType.OR:
                    return new Color(0.78f, 0.46f, 0.16f);
                case GateType.NOT:
                    return new Color(0.52f, 0.28f, 0.72f);
                case GateType.NAND:
                    return new Color(0.12f, 0.48f, 0.5f);
                case GateType.NOR:
                    return new Color(0.62f, 0.24f, 0.24f);
                case GateType.XOR:
                    return new Color(0.2f, 0.5f, 0.32f);
                case GateType.XNOR:
                    return new Color(0.2f, 0.42f, 0.62f);
                default:
                    return new Color(0.22f, 0.42f, 0.74f);
            }
        }

        private static Transform FindNamed(string name)
        {
            GameObject found = GameObject.Find(name);
            return found != null ? found.transform : null;
        }
    }

    /// <summary>
    /// Pieza visual de la bandeja. El rayo aplica el tipo a la estación enfocada.
    /// El agarre, si el rig lo tiene, la mueve y la acopla a la estación más cercana.
    /// </summary>
    public class InventoryToken : MonoBehaviour
    {
        private PracticeBoardController _board;
        private GateType _type;

        public GateType Type
        {
            get { return _type; }
        }
        private float _snapDistance;
        private bool _grabDiagnostics;
        private Vector3 _homeLocal;
        private Quaternion _homeLocalRotation;
        private GateView _highlighted;
        private bool _grabbing;

        public void Configure(PracticeBoardController board, GateType type, float snapDistance)
        {
            _board = board;
            _type = type;
            _snapDistance = snapDistance < 0.15f ? 0.15f : snapDistance;
            _homeLocal = transform.localPosition;
            _homeLocalRotation = transform.localRotation;
        }

        public void SetGrabDiagnostics(bool enabled)
        {
            _grabDiagnostics = enabled;
        }

        public void SetCue(bool active)
        {
            Transform visual = transform.Find("Visual");
            Renderer renderer = visual != null ? visual.GetComponent<Renderer>() : GetComponentInChildren<Renderer>();
            if (renderer == null)
                return;

            if (!active)
            {
                renderer.SetPropertyBlock(null);
                return;
            }

            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Color cue = new Color(1f, 0.86f, 0.25f);
            block.SetColor("_BaseColor", cue);
            block.SetColor("_Color", cue);
            block.SetColor("_EmissionColor", cue * 0.35f);
            renderer.SetPropertyBlock(block);
        }

        public void SelectWithRay()
        {
            if (_grabbing || _board == null)
                return;

            _board.ApplyTrayGate(_type);
        }

        public void EnableGrab()
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
                body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GrabFreeTransformer transformer = GetComponent<GrabFreeTransformer>();
            if (transformer == null)
                transformer = gameObject.AddComponent<GrabFreeTransformer>();

            Grabbable grabbable = GetComponent<Grabbable>();
            if (grabbable == null)
                grabbable = gameObject.AddComponent<Grabbable>();
            Collider collider = GetComponent<Collider>();
            if (collider != null)
                collider.isTrigger = true;

            grabbable.InjectOptionalTargetTransform(transform);
            grabbable.InjectOptionalOneGrabTransformer(transformer);
            grabbable.InjectOptionalRigidbody(body);
            grabbable.InjectOptionalThrowWhenUnselected(false);
            grabbable.InjectOptionalKinematicWhileSelected(true);
            grabbable.WhenPointerEventRaised += OnPointer;

            GrabInteractable interactable = GetComponent<GrabInteractable>();
            if (interactable == null)
                interactable = gameObject.AddComponent<GrabInteractable>();
            interactable.InjectRigidbody(body);
            interactable.InjectOptionalPointableElement(grabbable);
        }

        private void OnPointer(PointerEvent pointerEvent)
        {
            if (pointerEvent.Type == PointerEventType.Select)
            {
                _grabbing = true;
                LogGrab("agarre iniciado de " + _type + ".");
                if (_board != null)
                    _board.RecordImmersion(GateVR.Application.SessionEventType.GateGrabbed, _type.ToString());
                return;
            }

            if (pointerEvent.Type == PointerEventType.Move)
            {
                HighlightNearest();
                return;
            }

            if (pointerEvent.Type != PointerEventType.Unselect && pointerEvent.Type != PointerEventType.Cancel)
                return;

            _grabbing = false;
            Vector3 releasePosition = transform.position;
            GateView station = NearestStation(releasePosition);
            GateView closest;
            float closestDistance = ClosestDistance(releasePosition, out closest);
            ClearHighlight();
            LogGrab(
                "liberación de " + _type
                + ". Estación dentro del umbral="
                + (station != null ? station.StationCaption + " (" + station.Type + ")" : "ninguna")
                + ". Más cercana="
                + (closest != null ? closest.StationCaption + " a " + closestDistance.ToString("0.00") + " m" : "ninguna")
                + ". Umbral=" + _snapDistance.ToString("0.00") + " m.");
            if (_board != null)
                _board.RecordImmersion(GateVR.Application.SessionEventType.GateReleased, _type.ToString());

            if (station != null && _board != null)
            {
                GateType previous = station.Type;
                _board.FocusStation(station);
                _board.ApplyTrayGate(_type);
                _board.RecordImmersion(GateVR.Application.SessionEventType.GateSnapped, _type + " -> " + station.StationCaption);
                LogGrab("cambio efectivo en " + station.StationCaption + ": " + previous + " -> " + station.Type + ".");
            }
            else
            {
                LogGrab("sin cambio de circuito.");
            }

            ReturnHome();
            LogGrab("retorno al inventario de " + _type + ".");
        }

        private void LogGrab(string message)
        {
            if (_grabDiagnostics)
                Debug.Log("GateVR agarre: " + message, this);
        }

        private void ReturnHome()
        {
            transform.localPosition = _homeLocal;
            transform.localRotation = _homeLocalRotation;
            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
                return;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
            body.useGravity = false;
        }

        private void HighlightNearest()
        {
            GateView nearest = NearestStation(transform.position);
            if (_highlighted == nearest)
                return;

            if (_highlighted != null)
                _highlighted.SetStationFocus(false);

            _highlighted = nearest;
            if (_highlighted != null)
                _highlighted.SetStationFocus(true);
        }

        private void ClearHighlight()
        {
            if (_highlighted != null)
                _highlighted.SetStationFocus(false);

            _highlighted = null;
        }

        private GateView NearestStation(Vector3 position)
        {
            GateView[] stations = FindObjectsByType<GateView>(FindObjectsInactive.Exclude);
            GateView nearest = null;
            float best = _snapDistance * _snapDistance;
            for (int i = 0; i < stations.Length; i++)
            {
                GateView station = stations[i];
                if (station == null || !station.gameObject.activeInHierarchy)
                    continue;

                if (station.transform.IsChildOf(transform.root) && transform.root.name == "GateVR_Tray")
                    continue;

                float distance = (station.transform.position - position).sqrMagnitude;
                if (distance > best)
                    continue;

                best = distance;
                nearest = station;
            }

            return nearest;
        }

        private float ClosestDistance(Vector3 position, out GateView closest)
        {
            closest = null;
            GateView[] stations = FindObjectsByType<GateView>(FindObjectsInactive.Exclude);
            float best = float.MaxValue;
            for (int i = 0; i < stations.Length; i++)
            {
                GateView station = stations[i];
                if (station == null || !station.gameObject.activeInHierarchy)
                    continue;

                if (station.transform.IsChildOf(transform.root) && transform.root.name == "GateVR_Tray")
                    continue;

                float distance = Vector3.Distance(station.transform.position, position);
                if (distance >= best)
                    continue;

                best = distance;
                closest = station;
            }

            return closest == null ? -1f : best;
        }
    }
}
