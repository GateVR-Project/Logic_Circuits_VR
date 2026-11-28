using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace GateVR.EditorTools
{
    public static class VrLabConfigurator
    {
        [MenuItem("GateVR/Configurar inventario VR")]
        public static void ConfigureInventory()
        {
            Debug.Log("GateVR: el inventario de las siete compuertas se crea al entrar en Play, a la izquierda de la mesa. Volver a ejecutar este menú no duplica la bandeja.");
        }

        [MenuItem("GateVR/Configurar agarre")]
        public static void ConfigureGrab()
        {
            if (FindType("Oculus.Interaction.GrabInteractor") == null)
            {
                Debug.Log("GateVR: el rig abierto no tiene GrabInteractor. Añade el Building Block Grab Interaction al OVRComprehensiveInteractionRig existente y vuelve a entrar en Play. No se crea un segundo rig.");
                return;
            }

            Debug.Log("GateVR: GrabInteractor está en la escena. La bandeja activa Grabbable y GrabInteractable al iniciar Play.");
        }

        [MenuItem("GateVR/Configurar teletransportación")]
        public static void ConfigureTeleport()
        {
            if (FindType("Oculus.Interaction.Locomotion.TeleportInteractor") == null)
            {
                Debug.Log("GateVR: falta TeleportInteractor. Añade el Building Block Teleport al rig existente. Los destinos Frente, Izquierda y Derecha se crean solos cuando ese interactor existe.");
                return;
            }

            Debug.Log("GateVR: TeleportInteractor está en la escena. Los tres destinos del suelo se crean al entrar en Play y no se duplican.");
        }

        [MenuItem("GateVR/Validar configuración XR")]
        public static void Validate()
        {
            bool grab = FindType("Oculus.Interaction.GrabInteractor") != null;
            bool teleport = FindType("Oculus.Interaction.Locomotion.TeleportInteractor") != null;
            bool ray = FindType("Oculus.Interaction.RayInteractor") != null;
            Debug.Log(
                "GateVR XR: RayInteractor=" + ray
                + ", GrabInteractor=" + grab
                + ", TeleportInteractor=" + teleport
                + ". El panel, los interruptores y el LED no se convierten en objetos agarrables.");
        }

        private static Type FindType(string fullName)
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type type = assemblies[i].GetType(fullName);
                if (type != null)
                    return type;
            }

            return null;
        }
    }
}
