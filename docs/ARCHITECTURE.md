# GateVR — arquitectura

## Capas

```text
Presentation (Unity, Meta XR Interaction SDK)
    -> Application
        -> Domain
    -> Infrastructure
        -> Application
```

Domain y Application no referencian `UnityEngine`. Infrastructure tampoco. Presentation referencia las tres y los ensamblados de interfaz, TextMeshPro, Input System y `Oculus.Interaction`. El editor referencia Presentation y TextMeshPro. No referencia Oculus: por eso el menú no instancia clases del SDK y solo cuenta componentes por su nombre completo.

## Domain

El circuito es un grafo dirigido. Una arista `u -> v` significa que `v` lee la salida de `u`. `GetSignal` consulta hacia atrás. Las compuertas son AND, OR, NOT, NAND, NOR, XOR y XNOR. Sin entradas, la salida es falso.

`TryConnect` rechaza un puerto ocupado. `Replace` cambia el cable. Antes de soltar el cable anterior, `DependsOn` recorre el grafo en profundidad. Si hubiera un ciclo, el cable viejo permanece. El mensaje es: "No se puede crear un ciclo: esa salida ya depende de esta compuerta."

Una salida puede alimentar varias entradas. El interruptor avisa con `OnSignalChanged`. En Señal compartida, A queda con dos suscriptores.

## Application

`PracticeCatalog` define trece prácticas, en este orden:

1. `and-01` … `xnor-01` — Fundamentos.
2. `app-nand-01`, `app-nor-01`, `app-branch-01` — Aplicación Real.
3. `diag-gate-01`, `diag-wire-01`, `diag-net-01` — Diagnóstico.

`PracticeSessionService` valida primero la estructura y después la tabla. Luego restaura los interruptores. Las combinaciones binarias se prueban en orden 00, 01, 10, 11. AND, OR, NAND, NOR, XOR y XNOR aceptan los puertos intercambiados. NOT exige la entrada A y la fuente pedida.

El LED encendido no aprueba la práctica. La estructura tiene que coincidir y las tareas obligatorias tienen que estar completas. La tabla interna no llama al registro de interruptores manuales.

Las tareas se completan con la acción real: cablear, probar, comprobar o corregir. No hay un mínimo de cinco ni un botón Entendido. Quitar un cable invalida lo que dependía de él. Reiniciar deja las tareas pendientes y, en Diagnóstico, el fallo inicial.

`StationLayout` reparte interruptores, módulos y LED dentro de la placa medida. Las pruebas de consola cubren una, dos y tres compuertas.

## Sesiones

`SessionTrackingService` guarda la sesión en memoria y pide a `JsonSessionRepository` que la escriba. Un fallo de disco conserva la memoria y no detiene el laboratorio.

Cada archivo lleva esquema 1, identificador, código anónimo, horas UTC, eventos, intentos, duración, comprobaciones, fallos, conexiones rechazadas, reinicios, tareas y `passed`. `passed` solo pasa a verdadero cuando la comprobación tiene éxito y todas las tareas obligatorias están hechas.

Los eventos de inventario son `GateGrabbed`, `GateReleased`, `GateSnapped` y `GateChanged`. Se registran en la acción, no en cada frame. `Teleported` sigue en el enumerado para que un JSON antiguo pueda leerse. Las sesiones nuevas no lo emiten.

La ruta de Presentation es `Application.persistentDataPath/GateVR/Sessions`. En este proyecto de Editor:

`C:\Users\Juan\AppData\LocalLow\DefaultCompany\My project (1)\GateVR\Sessions`

## Presentation

`PracticeBoardController` abre la práctica, aplica el tipo a la estación enfocada y no cambia la práctica cuando el estudiante elige otra compuerta. El panel queda anclado una vez a la derecha de la mesa. Un refresco cambia el tamaño, no la posición ni la rotación.

`PinConnectorManager` une dos selecciones, cancela la salida pendiente y quita un cable por su entrada. Al aceptar o rechazar genera un tono corto en memoria, sin un archivo de audio.

`LabImmersion` crea `GateVR_Tray` una sola vez. Si ya tiene las siete piezas, no la duplica. Las piezas no tienen nodo lógico. El rayo llama a `ApplyTrayGate`. Si existe `GrabInteractor`, la pieza recibe `Rigidbody` cinemático, `GrabFreeTransformer`, `Grabbable` y `GrabInteractable`, con el elemento apuntable inyectado. Al soltar, la estación `GateView` más cercana dentro de `snapDistance` (0.4 m) recibe el tipo y la pieza vuelve a su posición local. Soltar fuera también la devuelve. Los interruptores, el LED, la mesa principal y el panel no se agarran.

## Integración Meta XR

El rig es el Building Block ya presente en `SampleScene`. GateVR no crea otro. El rayo usa `WhenSelect`. El agarre usa `WhenPointerEventRaised` de `Grabbable` para Select, Move, Unselect y Cancel. `GrabFreeTransformer` es el transformador vigente del SDK 207. `OneGrabFreeTransformer` no se usa.

El menú de editor cuenta instancias en la escena. No llama a `AppDomain.GetAssemblies`. No modifica paquetes de Meta ni la escena al ejecutarse.
