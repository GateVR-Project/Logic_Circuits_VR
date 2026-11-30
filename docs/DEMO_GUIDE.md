# GateVR — guía de demostración

Unity estaba abierto durante la implementación. Esta guía no sustituye una pasada en el simulador: hay que hacerla antes de grabar.

## Abrir el proyecto

1. Abrir `Logic_Circuits_VR` con Unity 6000.6.6f1.
2. Dejar que compile. La revisión externa de `GateVR.dll` y `GateVR.Editor.dll` salió con código 0, pero el Editor solo la toma al recompilar.
3. Abrir `Assets/Scenes/SampleScene.unity`.
4. En el menú, ejecutar **GateVR / Configurar laboratorio VR completo**.
5. Leer el informe de consola. Debe indicar el rig, `RayInteractor`, `GrabInteractor` y las referencias del `PracticeBoard`.
6. Si `GrabInteractor en escena: 0`, añadir el Building Block **Grab Interaction** al rig `[BuildingBlock] Camera Rig` que ya existe. No crear un segundo rig.
7. No hace falta arrastrar `Gate_Main` ni una plantilla de inventario.

El menú **Configurar teletransportación** ya no existe. HU002 está fuera del alcance.

## Meta XR Simulator

1. Instalar y abrir Meta XR Simulator compatible con el headset de escritorio.
2. En Unity, usar la entrada de XR de escritorio que ya usa el proyecto. No cambiar el rig.
3. Pulsar Play.
4. En la consola debe aparecer una línea `GateVR: bandeja visible en ... con siete compuertas`.
5. Mirar a la izquierda del tablero, a la altura de la mesa. Deben verse siete cubos etiquetados AND, OR, NOT, NAND, NOR, XOR y XNOR, sobre una mesa auxiliar.
6. No deben aparecer las plataformas Frente, Izquierda y Derecha. Si un objeto `GateVR_Teleport` quedó guardado en la escena, el inicio lo destruye.

## Recorrido

1. Leer la bienvenida. Pulsa **Comenzar**.
2. Apuntar con el rayo y pulsar el gatillo sobre una pieza. La estación enfocada toma ese tipo y la pieza sigue en la bandeja.
3. Si el agarre está activo, usar Grip, mover la pieza y soltarla. Sobre una estación, dentro de 0.4 m, aplica el tipo y la pieza vuelve a la bandeja. Lejos de una estación, solo vuelve.
4. Conectar una salida y después una entrada. **Cancelar** suelta la salida elegida. **Desconectar** quita el cable de la entrada que se toque.
5. Accionar A y B. Pulsar **Comprobar**. **Siguiente** solo avanza si las tareas quedaron completas.
6. **Elegir** y **Anterior** cambian de práctica sin aprobarla. Recorren las trece en orden; no hay una lista de botones aparte.
7. **Reiniciar** vuelve al montaje inicial. En Diagnóstico también vuelve el fallo.

## Fundamentos

AND, OR, NOT, NAND, NOR, XOR y XNOR. Cada una pide su compuerta, el cableado y la comprobación. NOT solo usa A.

## Aplicación Real

1. NAND con AND seguido de NOT. `Y = !(A AND B)`.
2. NOR con OR seguido de NOT. `Y = !(A OR B)`.
3. Señal compartida. A y B entran a AND, A también entra a NOT, AND y NOT entran a OR, OR entra al LED. Resultados: 00→1, 01→1, 10→0, 11→1. Intercambiar los puertos de AND o de OR es válido. NOT debe recibir A.

## Diagnóstico

1. Compuerta incorrecta: abre en OR y exige AND.
2. Conexión faltante: OR sin el cable de B.
3. NAND averiada: el segundo módulo abre en OR y debe ser NOT.

Reiniciar debe devolver ese fallo.

## Dónde está el JSON

En el Editor y en Meta XR Simulator la ruta es la de `Application.persistentDataPath`:

`C:\Users\Juan\AppData\LocalLow\DefaultCompany\My project (1)\GateVR\Sessions\`

Hay un archivo `<sessionId>.json` por sesión. El código de participante de desarrollo es `DEMO`. En un Quest la carpeta es la `persistentDataPath` de la aplicación, más `GateVR\Sessions`. Estos JSON no deben entrar en Git.

## Guion breve para grabar

1. Mostrar la consola del menú GateVR, con rayo y agarre, y sin destinos de teletransporte.
2. Entrar en Play, mostrar la bienvenida y pulsar Comenzar.
3. Mostrar las siete piezas a la izquierda.
4. Seleccionar AND con el rayo, cablear A y B, probar los interruptores y comprobar.
5. Agarrar OR, soltarla sobre la estación y mostrar que la pieza regresa a la bandeja.
6. Cancelar una selección y quitar un solo cable.
7. Completar Señal compartida y mostrar 10 con el LED apagado.
8. Abrir un diagnóstico, mostrar el fallo, corregirlo y reiniciar para ver el fallo otra vez.
9. Abrir el JSON y mostrar `participantCode`, los intentos y `passed`.

No grabar como hecho el agarre, el sonido ni la bandeja hasta verlos en esta pasada.
