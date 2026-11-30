using System.Collections;
using UnityEngine;

namespace GateVR.Presentation
{
    /// <summary>
    /// Coloca el rig una sola vez para que la pose identidad del visor quede frente a la mesa.
    /// No vuelve a escribir la cámara ni los anclajes que actualiza Meta XR.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class LabSpawn : MonoBehaviour
    {
        private static bool _placed;

        public static void Ensure()
        {
            LabSpawn existing = FindAnyObjectByType<LabSpawn>();
            if (existing != null)
            {
                existing.Begin();
                return;
            }

            var host = new GameObject("PlayerSpawnPoint");
            host.AddComponent<LabSpawn>().Begin();
        }

        public void Begin()
        {
            if (_placed || !isActiveAndEnabled)
                return;

            StartCoroutine(PlaceAfterFirstPose());
        }

        private IEnumerator PlaceAfterFirstPose()
        {
            const int maxFrames = 12;
            for (int frame = 0; frame < maxFrames; frame++)
            {
                yield return null;
                if (_placed)
                    yield break;

                if (HasTrackingPose())
                    break;
            }

            if (!_placed)
                Place();
        }

        private static bool HasTrackingPose()
        {
            GameObject rig = GameObject.Find("[BuildingBlock] Camera Rig");
            if (rig == null)
                return false;

            Transform eye = FindEye(rig.transform);
            if (eye == null)
                return false;

            return eye.localPosition.sqrMagnitude > 0.0025f;
        }

        private void Place()
        {
            LabFrame.Table table;
            if (!LabFrame.TryMeasure(out table))
                return;

            GameObject rig = GameObject.Find("[BuildingBlock] Camera Rig");
            if (rig == null)
            {
                Debug.LogWarning("GateVR: no hay Camera Rig. No se duplica ninguno.");
                return;
            }

            Transform eye = FindEye(rig.transform);
            if (eye == null)
                eye = rig.transform;

            transform.position = table.Eye;
            Vector3 look = table.Focus - table.Eye;
            look.y = 0f;
            if (look.sqrMagnitude < 0.0001f)
                look = Vector3.forward;
            transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            transform.SetParent(null, true);

            rig.transform.rotation = Quaternion.identity;
            Vector3 shift = table.Eye - eye.position;
            rig.transform.position += shift;

            Vector3 current = eye.forward;
            current.y = 0f;
            if (current.sqrMagnitude > 0.0001f)
            {
                float yaw = Vector3.SignedAngle(current, look, Vector3.up);
                rig.transform.RotateAround(eye.position, Vector3.up, yaw);
            }

            _placed = true;
            Debug.Log(
                "GateVR: pose inicial única. Ojo en " + eye.position.ToString("0.00")
                + ", mira hacia " + table.Focus.ToString("0.00") + ".",
                rig);
        }

        private static Transform FindEye(Transform rig)
        {
            Transform[] nodes = rig.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < nodes.Length; i++)
            {
                if (nodes[i] != null && nodes[i].name == "CenterEyeAnchor")
                    return nodes[i];
            }

            return null;
        }
    }
}
