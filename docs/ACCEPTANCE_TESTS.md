# GateVR — pruebas de aceptación

El Product Backlog oficial no aparece en el repositorio. No se inventan criterios originales. Esta matriz usa la relación HU001–HU020 del encargo de cierre. HU002 queda excluida y los demás identificadores no se renumeran.

Leyenda:

- **Consola**: `tests/GateVR.Phase1.Console`, ejecución del 28 de noviembre de 2026, todas en verde.
- **Manual**: hace falta Meta XR Simulator o Quest. No se ejecutó en esta revisión.
- **Estado**: lo que puede afirmarse hoy.

| ID | Alcance | Prueba automática | Prueba manual pendiente | Estado |
| --- | --- | --- | --- | --- |
| HU001 | Ingreso y orientación inicial | No hay prueba de escena. La consola no cubre el panel | HU001-1 y HU001-2, más abajo | Implementada. Pendiente de simulador |
| HU002 | Teletransporte | La sesión nueva no emite `Teleported` | Confirmar que no aparecen tres plataformas | Excluida. GateVR ya no las crea |
| HU003 | Selección e instrucciones | Catálogo de 13, Siguiente, módulos | Recorrer Fundamentos, Aplicación Real y Diagnóstico | Lógica verificada. Panel pendiente |
| HU004 | Inventario de siete compuertas | No hay prueba de escena | Contar siete piezas visibles a la izquierda | Implementada. Pendiente de simulador |
| HU005 | Agarre, movimiento y acoplamiento | Eventos `GateGrabbed`, `GateReleased`, `GateSnapped`, `GateChanged` una sola vez | Agarrar, soltar lejos y soltar sobre una estación | Código compilado. Agarre no probado |
| HU006 | Cableado virtual | Conexión, reemplazo y fan-out | Unir salida y entrada con el rayo | Lógica verificada. Gesto pendiente |
| HU007 | Cancelar una conexión | El rechazo de ciclo conserva el cable previo | Pulsar Cancelar tras elegir una salida | Lógica verificada. Botón pendiente |
| HU008 | Quitar un cable | Invalidación al desconectar | Pulsar Desconectar y tocar una entrada | Lógica verificada. Gesto pendiente |
| HU009 | Topología lógica | Redes de una, dos y tres compuertas | Comparar cables con el texto de estado | Lógica verificada |
| HU010 | Interruptores | Propagación y restauración | Pulsar A y B con el rayo | Lógica verificada. Gesto pendiente |
| HU011 | LED | El LED sigue la salida y se apaga al soltar el cable | Ver el LED encender y apagar | Lógica verificada. Visual pendiente |
| HU012 | Estado de las señales | `DescribeStation` en Señal compartida | Leer Comp. 1–3, A, B, Y y LED | Texto verificado. Colocación pendiente |
| HU013 | Comprobar | Tablas y mensajes de fallo | Pulsar Comprobar | Lógica verificada. Botón pendiente |
| HU014 | Errores comprensibles | Mensajes de cable, ciclo, módulo y tabla | Leer el panel tras un fallo | Texto verificado. Panel pendiente |
| HU015 | Corregir y volver a comprobar | Diagnóstico 01, 02 y 03 | Corregir el fallo y comprobar otra vez | Lógica verificada. Escena pendiente |
| HU016 | Tareas y repetición | Completar, invalidar, reiniciar | Ver el avance y Reiniciar | Lógica verificada. Panel pendiente |
| HU017 | Sesión y eventos locales | JSON válido, archivo ilegible y disco lleno | Abrir el JSON tras una sesión | Consola verificada. Ruta de Editor pendiente de un Play real |
| HU018 | Indicadores | Intentos, duración, errores, rechazos, reinicios, tareas | Comparar el resumen con el JSON | Consola verificada |
| HU019 | Resultado por participante y práctica | `passed` solo al cerrar las tareas; código DEMO | Completar una práctica y leer el resumen | Consola verificada. Resumen visual pendiente |
| HU020 | Dificultad progresiva | Orden Fundamentos, Aplicación Real, Diagnóstico y vuelta a AND | Avanzar solo con Siguiente tras aprobar | Lógica verificada |

## HU001 — criterios oficiales

Estos dos criterios los aportó el encargo. No estaban en un archivo del repositorio.

HU001-1. Dado que el estudiante utiliza el visor Meta Quest y ejecuta la aplicación, cuando ingrese al entorno virtual, entonces el sistema cargará el laboratorio virtual y mostrará la orientación inicial.

HU001-2. Dado que el estudiante se encuentra en la orientación inicial, cuando interactúe con los elementos indicados, entonces el sistema mostrará instrucciones básicas sobre interacción, selección, manipulación y conexión.

La orientación usa el mismo laboratorio, el mismo panel World Space, la misma placa y la misma bandeja. Tiene cuatro pasos y cada uno avanza al detectar su acción:

1. Accionar el interruptor A, resaltado. También vale el B.
2. Seleccionar una compuerta con el rayo o agarrarla con Grip. La bandeja queda resaltada.
3. Conectar una salida con una entrada. Se resaltan la salida de A y la entrada A de la estación.
4. Observar el LED, resaltado si está apagado, y pulsar Comenzar.

Al pulsar Comenzar se borran los cables y los interruptores del ensayo, se cargan de nuevo las tareas de `and-01` y solo entonces se abre el intento de Fundamentos. Hasta ese momento no se registran interruptores, cables, agarres ni comprobaciones. Repetir la orientación cierra el intento abierto sin marcarlo como aprobado y sin contar las acciones del ensayo. El botón queda como Orientación.

Comprobación manual en Meta XR Simulator:

1. Pulsar Play. Deben verse la mesa, la placa, el panel y la bandeja. El panel dice Orientación, paso 1 de 4, y el interruptor A está resaltado.
2. Accionar A con el rayo. El texto pasa al paso 2 sin pulsar otro botón.
3. Seleccionar o agarrar una pieza de la bandeja. El texto pasa al paso 3.
4. Elegir la salida resaltada y después la entrada resaltada. El texto pasa al paso 4 y describe si el LED está encendido o apagado.
5. Pulsar Comenzar. El circuito queda sin los cables del ensayo y el panel muestra Compuerta AND. El botón pasa a llamarse Orientación.
6. Pulsar Orientación. Vuelve el paso 1. Esas acciones no deben aparecer como tareas ni como eventos de la práctica en el JSON.

## Criterios que las pruebas de consola ya cubren

- Tablas completas de AND, OR, NOT, NAND, NOR, XOR y XNOR.
- Circuitos de una, dos y tres compuertas, fan-out y ciclos por DFS.
- Puertos intercambiados en compuertas conmutativas. NOT sigue exigiendo la entrada A.
- Señal compartida: 00→1, 01→1, 10→0, 11→1. NOT alimentada por B se rechaza. NAND integrada no aprueba AND+NOT.
- El cableado correcto completa la tarea de cable. La tabla interna no cuenta como interruptor manual.
- Diagnóstico restaura el fallo al reiniciar.
- `passed` no queda en verdadero solo por agarrar una pieza ni por una comprobación con tareas pendientes.
- Un mismo evento de inventario no se duplica cuando se registra una vez.

## Evidencia que no existe

- Ningún fotograma de Play Mode o de Meta XR Simulator.
- Ninguna grabación de háptica. No está implementada.
- El tono de conexión y de error no se escuchó.
- La consola de Unity no se revisó después de esta compilación externa.
