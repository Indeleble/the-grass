# Historia 043: Reservas por fotograma del valle en reposo

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r862-render-039b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
La sonda `--valley-probe` mide **432 B de mediana** reservados por fotograma en reposo, con la cámara por teclas y en la ruta con rueda (2026-12-26). El 2026-12-19 eran 48 B ([035](historia-035-sonda-sin-asignaciones-propias.md), CA-H035-2, que además pedía historia aparte por esos 48 B y los picos de 17-323 KB). Los encontró la [023c-2](historia-023c-2-medida-de-las-teselas-de-camino.md); no los trae la comprobación del faldón (041). Origen sin localizar.

Pistas sin confirmar: 432 = 9 × 48, lo que apunta a una reserva repetida por nodo o por llamada al motor. Leídos sin ver reservas en reposo: `StepClock`, `GameClock`, los `Frame` de las dos herramientas, el imán, `PlanMarkModel`, `TrenchSight`, `ClockTextGate`, `RefreshSurface` y `UploadScheduler`. Queda por mirar la frontera con Godot.

**Requisitos**: TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D6
**Ensamblado**: Game (y el que resulte ser el origen)
**Reglas**: en `_Process` no se reserva memoria por fotograma (`.claude/rules/game.md`); la sonda solo existe con la línea de órdenes.

## Criterios de aceptación
- [x] CA-H043-1: localizado el origen apagando `_Process` nodo a nodo, con una tabla de bytes por nodo en Evidencias.
- [x] CA-H043-2: la mediana en reposo queda en 48 B o menos, o se escribe por qué lo que quede es del motor.
- [x] CA-H043-3: la sonda avisa si la mediana supera ese valor.

Los bytes no dependen de la carga: no hace falta la máquina en reposo.

## Archivos
- src/Game/Valley/ValleyFrameProbe.cs (el aviso, y no contar las reservas de su propio informe)
- src/Presentation/Camera/CameraRig.cs (origen: 384 B)
- src/WaterGpu/GpuRenderThread.cs (origen: 48 B)
- Test: tests/Presentation.Tests/Camera/CameraRestAllocationTests.cs

## Fuera de alcance
- Las reservas al reconstruir el faldón (041) y las de la simulación.

## Evidencias
**Tipo**: Integración · **Exigido**: salida de la sonda antes y después.
**Fallo inicial** (medido el 2026-12-26, sesión r860): `probe: allocated per frame (rest), main thread: median 432 B, max 528 B, mean 432.2 B` frente a los 48 B o menos de CA-H043-2. Reproducido en esta sesión antes de tocar nada (mismos 432 B en las tres fases), y en test: `Tick_AtRest_AllocatesNothing`, `Expected: 0 · Actual: 384`.

**Origen (CA-H043-1)**: mediana en reposo apagando el `_Process` de un nodo cada vez (código temporal en la sonda, no commiteado).

| Nodo apagado | Mediana | Reserva de ese nodo |
|---|---|---|
| ninguno | 432 B | — |
| `SessionHost` | 384 B | 48 B |
| `Camera` (`CameraNode`) | 48 B | 384 B |
| `ClockLabel`, `RoadToolNode`, `TerrainToolNode`, `ToolSelectorBar`, `ToolPanel`, los 3 `PlanDrawing` (uno a uno) | 432 B | 0 B |
| todos menos `ValleyView` | 0 B | `ValleyView`: 0 B |

- **384 B**: `CameraRig.Axis` llamaba 8 veces por fotograma a `Enum.HasFlag`, que sin optimizar (compilación Debug) encaja los dos operandos.
- **48 B**: `GpuRenderThread.Run<T>` creaba al entrar la clausura de la lambda del camino en cola, aunque fuese por el directo. Medido dentro de `SessionHost`: reloj 0 B, `RefreshSurface` 48 B.

**Verde final** (sonda, compilación Debug):
```
probe: allocated per frame (rest), main thread: median 0 B, max 96 B, mean 0.2 B
probe: allocated per frame (camera by keys, no events), main thread: median 0 B, max 2496 B, mean 4.2 B
probe: allocated per frame (route with wheel events), main thread: median 0 B, max 3192 B, mean 45.4 B
```
- El aviso de CA-H043-3 (umbral 48 B, solo en reposo) se comprobó forzando el umbral a -1: `WARNING: probe: a frame at rest reserves 0 B, over the -1 B allowed`.
- El máximo del tramo por teclas bajó de 19 936 a 2 496 B al dejar de contar el informe de la fase anterior. El máximo de la ruta era de 18 640 B (H3 de la revisión r866) y queda en 3 192 B.
- **Fotograma de 18 640 B, localizado** midiendo alrededor de `ParseInputEvent` y de `_Input`/`_UnhandledInput` de `GodotInputAdapter` (código temporal): era el primero con rueda del proceso. 15 448 B son la primera llamada a `Godot.Input.ParseInputEvent`, que solo hace la sonda (ahora no los cuenta). Unos 2 800 B son la primera vez de la rueda en el adaptador (una por proceso, no se repite). 408 B se repiten en cada muesca y se reservan antes de entrar en nuestro código: es el envoltorio C# que el motor crea para cada `InputEvent` nuevo. Ninguno ocurre en reposo.
- El arreglo de `GpuRenderThread` no tiene test unitario (llama a `RenderingServer`): su evidencia es la sonda. El camino en cola se ha movido sin cambiar.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED · Archivos: CameraRig, GpuRenderThread, ValleyFrameProbe
Sin cambios obligatorios ni sugerencias. TDD: `1c5a25fe` (test) antes de `5c44e4e7`. Sin `--valley-probe` la sonda no existe; las otras dos correcciones no cambian comportamiento.

## Dependencias
- Depende de: 023c-2 integrada.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
