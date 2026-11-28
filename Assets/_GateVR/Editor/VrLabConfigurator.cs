using System.Text;
using GateVR.Presentation;
using UnityEditor;
using UnityEngine;

namespace GateVR.EditorTools
{
    public static class VrLabConfigurator
    {
        [MenuItem("GateVR/Configurar laboratorio VR completo")]
        public static void ConfigureLaboratory()
        {
            Debug.Log(BuildReport());
        }

        [MenuItem("GateVR/Configurar inventario VR")]
        public static void ConfigureInventory()
        {
            Debug.Log(BuildReport());
        }

        [MenuItem("GateVR/Configurar agarre")]
        public static void ConfigureGrab()
        {
            Debug.Log(BuildReport());
        }

        [MenuItem("GateVR/Validar configuración XR")]
        public static void Validate()
        {
            Debug.Log(BuildReport());
        }

        private static string BuildReport()
        {
            var report = new StringBuilder();
            report.AppendLine("GateVR — laboratorio VR");
            report.AppendLine("Rigs Camera Rig: " + CountNamed("[BuildingBlock] Camera Rig"));
            report.AppendLine("RayInteractor en escena: " + CountComponent("Oculus.Interaction.RayInteractor"));
            report.AppendLine("GrabInteractor en escena: " + CountComponent("Oculus.Interaction.GrabInteractor"));
            report.AppendLine("TeleportInteractor en escena: " + CountComponent("Oculus.Interaction.Locomotion.TeleportInteractor") + " (HU002 excluida; GateVR no crea destinos)");
            report.AppendLine("PracticeBoard: " + CountComponent("GateVR.Presentation.PracticeBoardController"));
            report.AppendLine("LabImmersion: " + CountComponent("GateVR.Presentation.LabImmersion"));
            report.AppendLine("GateVR_Teleport en escena: " + CountNamed("GateVR_Teleport"));

            PracticeBoardController board = UnityEngine.Object.FindAnyObjectByType<PracticeBoardController>();
            if (board == null)
            {
                report.AppendLine("Referencias: no hay PracticeBoard en la escena abierta.");
            }
            else
            {
                SerializedObject serialized = new SerializedObject(board);
                ReportReference(report, serialized, "switchA");
                ReportReference(report, serialized, "switchB");
                ReportReference(report, serialized, "activeGate");
                ReportReference(report, serialized, "led");
                ReportReference(report, serialized, "connector");
                ReportReference(report, serialized, "titleText");
                ReportReference(report, serialized, "feedbackText");
                ReportReference(report, serialized, "checkButton");
                ReportReference(report, serialized, "nextButton");
                ReportReference(report, serialized, "resetButton");
            }

            report.AppendLine("Inventario: se crea en Play con siete piezas propias. No usa Gate_Main ni se guarda en la escena.");
            report.AppendLine("Agarre: si hay un GrabInteractor, cada pieza recibe Rigidbody cinemático, Grabbable, GrabInteractable y GrabFreeTransformer al iniciar Play.");
            if (CountComponent("Oculus.Interaction.GrabInteractor") == 0)
                report.AppendLine("Pendiente manual: añade el Building Block Grab Interaction al rig existente. No crees un segundo rig.");
            else
                report.AppendLine("Grab Interaction ya está en el rig. No hace falta arrastrar una plantilla.");

            report.AppendLine("Este menú no crea, no duplica y no borra GameObjects.");
            return report.ToString();
        }

        private static void ReportReference(StringBuilder report, SerializedObject serialized, string propertyName)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            bool assigned = property != null && property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue != null;
            report.AppendLine(propertyName + "=" + assigned);
        }

        private static int CountNamed(string name)
        {
            int count = 0;
            Transform[] transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null && transforms[i].name == name)
                    count++;
            }

            return count;
        }

        private static int CountComponent(string fullName)
        {
            int count = 0;
            MonoBehaviour[] behaviours = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour != null && behaviour.GetType().FullName == fullName)
                    count++;
            }

            return count;
        }
    }
}
