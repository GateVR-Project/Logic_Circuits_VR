# GateVR — reproducir el entorno

Esta guía es para abrir el mismo laboratorio en otra computadora. No hace falta reconstruir la escena ni arrastrar referencias.

## Qué debe estar instalado

- Unity 6000.6.6f1, con el módulo Android si se va a generar para Quest 3S.
- Meta Quest Developer Hub, o al menos Meta XR Simulator, para la prueba de escritorio.
- Git. El repositorio ya incluye `Packages/manifest.json`, `Packages/packages-lock.json` y `Assets/XR`.

Versiones que el proyecto declara:

- Universal Render Pipeline 17.6.0.
- Meta XR SDK `com.meta.xr.sdk.all` 207.0.1.
- OpenXR `com.unity.xr.openxr` 1.18.0.

## Clonar y abrir

1. Clonar la rama `feature/logic-gates-and-exercises`.
2. No hace falta Git LFS para el código del laboratorio. `.gitattributes` marca LFS para archivos grandes típicos de Unity; los scripts, la escena y los paquetes van como texto.
3. Abrir la carpeta del proyecto con Unity 6000.6.6f1 y esperar a que resuelva los paquetes desde `packages-lock.json`.
4. Abrir `Assets/Scenes/SampleScene.unity`.
5. En XR Plug-in Management, Windows y Android deben usar OpenXR. Esos ajustes están en `ProjectSettings` y en `Assets/XR`. Si Unity pide activar el loader de OpenXR, aceptar el que ya está en el proyecto. No crear un segundo Camera Rig.
6. Instalar y abrir Meta XR Simulator. En Unity, dejar el Building Block `[BuildingBlock] Camera Rig` que ya está en la escena.

## Qué hace solo al pulsar Play

- `LabSpawn` crea `PlayerSpawnPoint` y mueve el rig una sola vez, según la mesa: el estudiante queda frente a la placa, el inventario a la izquierda y el panel a la derecha. Después no vuelve a escribir la cámara ni los anclajes del visor.
- `LabImmersion` crea las siete piezas del inventario. No hay que asignar una plantilla.
- La orientación empieza en el paso 1. Omitir o Comenzar la cierra una sola vez. Orientación, ya en Fundamentos, la repite solo si se pulsa a propósito.
- El cubo de demostración de Meta se desactiva. El Grab Interaction del rig se conserva. No aparecen plataformas de teletransporte.

Si el panel o una etiqueta se ven mal, activa `diagnosticLogging` en el Practice Board. Las transiciones de la orientación se escriben como `GateVR orientación:`.

## Agarre

Cada pieza lleva `Rigidbody` cinemático, collider en trigger, `Grabbable`, `GrabInteractable` y `GrabFreeTransformer`, igual que el cubo oficial del SDK. Grip la mueve. Soltarla cerca de una estación cambia el tipo y la devuelve a la bandeja. Soltarla fuera no cambia el circuito. El gatillo sigue siendo la selección alternativa.

Esta configuración no sustituye una prueba con el simulador o con el Quest.

## Sesiones

En el Editor el JSON queda en:

`%USERPROFILE%\AppData\LocalLow\DefaultCompany\My project (1)\GateVR\Sessions`

Esa carpeta es local de cada máquina. No se versiona. El código de participante de desarrollo es `DEMO`.

## Qué no debe copiarse entre computadoras

`Library`, `Temp`, `Logs`, `UserSettings`, `obj` y las sesiones JSON están ignorados. La pose que Meta XR Simulator recuerda fuera del proyecto también es local: por eso el arranque se recalcula desde la mesa y no desde `Camera.main`.

## Prueba de consola, sin Unity

```powershell
dotnet run --project tests/GateVR.Phase1.Console/GateVR.Phase1.Console.csproj
```

El resultado esperado termina en `RESULTADO: todas las pruebas pasaron.`
