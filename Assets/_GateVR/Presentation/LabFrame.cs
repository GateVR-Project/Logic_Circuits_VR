using UnityEngine;

namespace GateVR.Presentation
{
    /// <summary>
    /// Referencia fija tomada de la mesa. Los textos y el panel miran hacia su frente
    /// y no siguen la cámara.
    /// </summary>
    public static class LabFrame
    {
        public struct Table
        {
            public Vector3 Center;
            public Vector3 Scale;
            public float Top;
            public float Front;
            public float Right;
            public Vector3 Eye;
            public Vector3 Focus;
        }

        public static bool TryMeasure(out Table table)
        {
            GameObject mesa = GameObject.Find("Mesa");
            Vector3 center = mesa != null ? mesa.transform.position : new Vector3(0f, 0.4f, 0f);
            Vector3 scale = mesa != null ? mesa.transform.lossyScale : new Vector3(2f, 0.8f, 1f);
            if (scale.x < 0.2f || scale.y < 0.05f || scale.z < 0.2f)
                scale = new Vector3(2f, 0.8f, 1f);

            table = new Table();
            table.Center = center;
            table.Scale = scale;
            table.Top = center.y + scale.y * 0.5f;
            table.Front = center.z - scale.z * 0.5f;
            table.Right = center.x + scale.x * 0.5f;
            table.Eye = new Vector3(center.x, table.Top + 0.70f, table.Front - 0.85f);
            table.Focus = new Vector3(center.x, table.Top + 0.18f, center.z);
            return true;
        }

        public static Vector3 FrontAnchor()
        {
            Table table;
            TryMeasure(out table);
            return table.Eye;
        }

        /// <summary>
        /// TextMesh y TextMeshPro generan los glifos en el plano XY.
        /// El lado legible es −Z: desde ahí el orden de los vértices es el frontal.
        /// El eje +Z queda hacia la mesa, no hacia el lector. Mirarlos desde +Z
        /// muestra la cara posterior y el texto se invierte en horizontal.
        /// </summary>
        public static void FaceTextMesh(Transform target)
        {
            FaceText(target);
        }

        /// <summary>
        /// Orienta un texto para que su cara −Z mire al frente fijo de la mesa.
        /// </summary>
        public static void FaceText(Transform target)
        {
            if (target == null)
                return;

            Vector3 towardReader = FrontAnchor() - target.position;
            towardReader.y = 0f;
            if (towardReader.sqrMagnitude < 0.0001f)
                towardReader = Vector3.back;
            target.rotation = Quaternion.LookRotation(-towardReader.normalized, Vector3.up);
        }
    }
}
