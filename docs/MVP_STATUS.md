# GateVR — estado del MVP

Fecha de esta revisión: 28 de noviembre de 2026.

No hay capturas de Play Mode ni de Meta XR Simulator en esta revisión. Unity estaba abierto, así que no se lanzó otra instancia ni se entró en Play. Lo que sigue separa el código compilado, las pruebas de consola y lo que todavía exige el simulador.

## Versiones

| Pieza | Versión observada |
| --- | --- |
| Unity | 6000.6.6f1 (`ProjectSettings/ProjectVersion.txt`) |
| URP | 17.6.0 (`Packages/manifest.json`) |
| Meta XR SDK | `com.meta.xr.sdk.all` 207.0.1 |
| `bundleVersion` | 0.1.0 |
| Candidata de producto | 0.2.0, no publicada |
| Rama | `feature/logic-gates-and-exercises` |

## Arquitectura

- **Domain** (`GateVR.Domain`): compuertas, nodos, señales. Sin `UnityEngine`.
- **Application** (`GateVR.Application`): prácticas, validación, tareas, distribución y sesiones. Sin `UnityEngine`.
- **Infrastructure** (`GateVR.Infrastructure`): un JSON por sesión. Sin `UnityEngine`.
- **Presentation** (`GateVR`): escena, cableado visual, panel, inventario y Meta XR Interaction SDK.
- **Editor** (`GateVR.Editor`): menús de informe. No referencia el ensamblado de Oculus; inspecciona la escena por nombre de tipo.

## Funcionalidades

| Área | Estado en código | Verificación de esta revisión |
| --- | --- | --- |
| Siete compuertas y sus tablas | Conservadas | Prueba de consola, todas en verde |
| Trece prácticas | Conservadas | Prueba de consola, catálogo de 13 |
| Señal compartida `Y = (A AND B) OR (NOT A)` | Conservada, con puertos conmutativos en AND/OR | Prueba de consola: 00→1, 01→1, 10→0, 11→1 |
| Cableado, cancelación y borrado de un cable | Conservados | Reglas de consola; la escena no se abrió |
| Panel fijo en World Space | Conservado (`AnchorOnce`) | Sin comprobación visual |
| Sesión JSON, métricas y resumen | Conservados | Prueba de consola, incluida duración 2.5 s |
| Inventario de siete piezas | Nuevo: primitivas propias, no clona `Gate_Main` | Compila. No visto en Play |
| Agarre y acoplamiento | Preparado si la escena tiene `GrabInteractor` | Compila contra SDK 207. No probado con mando |
| Teletransporte | Retirado de GateVR. HU002 queda fuera | El menú ya no lo configura. Las plataformas de `GateVR_Teleport` se destruyen al iniciar |
| Sonido de conexión y error | Tono generado en memoria | No escuchado |
| Poke en interruptores y háptica | No añadidos | No afirmar una prueba háptica |

## Causa del inventario invisible

`PracticeBoard` no contiene `Gate_Main`. La bandeja anterior buscaba un `GateView` hijo, no lo encontraba y marcaba la construcción como terminada. Por eso asignar la plantilla durante Play no volvía a crear nada. Las tres plataformas sí aparecían: esa parte no dependía de la plantilla.

La bandeja actual crea siete cubos, una mesa auxiliar y etiquetas `TextMesh`. La mesa auxiliar se coloca con la posición y la escala reales del objeto `Mesa`: a la izquierda del tablero y alineada con el borde frontal. Si `Mesa` no está, usa el centro `(0, 0.4, 0)` y la escala `(2, 0.8, 1)`.

## Componentes XR usados

Del SDK instalado, no de un paquete nuevo:

- `RayInteractor`, `RayInteractable`, `ColliderSurface`, `InteractableUnityEventWrapper` para apuntar y seleccionar.
- `GrabInteractor` del Building Block que ya está en la escena.
- `Grabbable`, `GrabInteractable`, `GrabFreeTransformer` en cada pieza, con `Rigidbody` cinemático y sin gravedad.
- `TeleportInteractor` puede seguir en el rig. GateVR ya no crea destinos ni lo trata como requisito. No se quitan componentes compartidos del rig.

## Limitaciones

- El agarre, la visibilidad de la bandeja y el panel no se comprobaron en Meta XR Simulator.
- `Elegir` y `Anterior` recorren las trece prácticas. No hay una lista de trece botones: el panel fijo no la admite sin tapar la placa.
- Un fallo de `GrabInteractable` deja la pieza seleccionable con el rayo y escribe una advertencia. No aborta el resto de la bandeja.
- La háptica no está implementada. No hay un mando físico en esta revisión.
- El Product Backlog oficial no está en el repositorio. La matriz usa la relación HU001–HU020 del encargo y lo declara.

## Compilación y pruebas de esta revisión

Consola, desde la raíz del repositorio:

`dotnet run --project tests/GateVR.Phase1.Console/GateVR.Phase1.Console.csproj`

Resultado: `RESULTADO: todas las pruebas pasaron.` Código de salida 0.

Ensamblados, con el compilador de Unity 6000.6.6f1 y salida en `Temp/compile-check` (Unity estaba bloqueado; no se escribió en `Library/Bee`):

- `GateVR.Domain`, `GateVR.Application` y `GateVR.Infrastructure`: 0 errores.
- `GateVR.dll`: `PRESENTATION_EXIT=0`.
- `GateVR.Editor.dll`: `EDITOR_EXIT=0`.

La consola del Editor no se refresca sola mientras Unity sigue abierto. Hay que volver a entrar en Play para ver la bandeja.
