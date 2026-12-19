# Historia 033: Reloj y cámara sin asignaciones por fotograma

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-033-reloj-y-camara-sin-asignaciones-por-fotograma
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
Dos defectos menores de la revisión r295, ambos dentro de `_Process` y contra la regla de `game.md` de no reservar memoria por fotograma:
- **Reloj (hallazgo 8)**. `SessionHost._Process` llama a `game.Clock.Frame()` cada fotograma (`SessionHost.cs:92`). Con el juego en marcha, `StepClock.Execute` llama a `IsHeldByAlert()` (`StepClock.cs:185`: `_stretches.Any(Pauses)`; `Pauses` es un método de instancia, y cada conversión a delegado reserva ~64 B), `IsLagging` y `LoseTheBacklogBeyondTheCap` crean cierres con `now` (`StepClock.cs:325` y siguientes), y `Frame` termina con `return [.. _published]` (`StepClock.cs:104`). Los 183 B de la [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) se midieron con el juego pausado: lo que corre en marcha no está medido.
- **Cámara (hallazgo 10)**. `CameraController.Projection` calcula `Rig.Effective` y `Clip` (que vuelve a calcular `Effective`); `CameraNode.CopyToEngine` pide `Clip` otra vez y `ShowMarker` repite `Projection` (`CameraController.cs:51,54`, `CameraNode.cs:71-99`): 3 a 5 cálculos por fotograma. Solo CPU, sin reservas; es el doble cálculo de r273.

**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11; `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado)
**Requisitos**: TR-tiempo-006, TR-render-002
**ADR**: ADR-0002 (estado: aprobado), D8; ADR-0017 (estado: aprobado), D6
**Resumen del ADR**: el reloj de pasos publica en el hilo principal sin bloquear; la cámara lee del terreno y copia al motor.
**Versión del ADR**: ADR-0002 2026-12-01 · ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Presentation (`StepClock`) y Game (`CameraController`, `CameraNode`)
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; el resultado publicado del reloj es el mismo (mismos pasos, mismo orden).
- Prohibido: cambiar el comportamiento del reloj o de la cámara; rebajar el límite de 2 ms.
- Límite: sin coste nuevo por fotograma.

## Criterios de aceptación
- [ ] CA-H033-1: con el reloj **en marcha** (`TimeRunState.Running`, un paso por fotograma, un tramo en curso, sin alertas y con tramos atrasados en otra pasada), `StepClock.Frame()` reserva **0 B** en régimen estable (`GC.GetAllocatedBytesForCurrentThread()` antes y después, 600 fotogramas tras calentar). Test en `Presentation.Tests/Time/StepClockTests.cs`.
- [ ] CA-H033-2: lo publicado no cambia: los tests existentes de `StepClockTests` siguen en verde y un test nuevo compara los `StepResult` de un recorrido de 200 fotogramas con tramos atrasados y tope (mismos pasos, mismo orden) con el resultado de antes del cambio (valores fijados en el test).
- [ ] CA-H033-3: `CameraController` calcula `Effective` y `Clip` **una vez por `Tick`** y los guarda en una instantánea (`CameraProjection` más `ClipPlanes`); `CopyToEngine` y `ShowMarker` leen la instantánea sin recalcular. Test en `Presentation.Tests/Valley/CameraControllerTests.cs`: tras `Tick`, `Projection`, `Clip` y `Effective` devuelven los mismos valores sin volver a evaluar el rig (contador de evaluaciones del doble del mundo o de `CameraRig` = 1 por `Tick`, y lo que ve el motor es el mismo que antes: igualdad con el cálculo directo).
- [ ] CA-H033-4: tras un `Tick` el cambio de `Rig` por una acción externa (`FlyTo`, `Resize`) se refleja en la instantánea siguiente, no en la actual (documentado en un comentario; test con `Resize` entre dos `Tick`).
- [ ] CA-H033-5: `tools/comprobar-premisas.ps1` sobre `src/Presentation/Time` y `src/Game/Valley` sin hallazgos; sin cambios de hash (`b8dd4e089ab7259d`).

## Notas de implementación
- Reservas del reloj a quitar, de menor a mayor invasión: guardar `Pauses` como delegado en un campo (`readonly Func<ClockStretch, bool>`) o escribir los bucles a mano; los cierres de `IsLagging` con un bucle sobre `_stretches`; `Frame` devuelve el propio `_published` como `IReadOnlyList` (válido hasta el siguiente `Frame`, ya documentado en su comentario) en vez de copiarlo. Si algún test depende de que el resultado sobreviva al siguiente `Frame`, se ajusta el test y se anota. `SessionHost` ignora el valor devuelto. `[PREGUNTA: aplicada la recomendada: devolver `_published` sin copia, con la validez hasta el siguiente Frame documentada]`
- El resto de `Frame` (`params TimeInput[]` vacío, `foreach` sobre lista) no reserva: se mide, no se supone.
- La instantánea de la cámara es un `readonly struct` (sin reserva); `CameraProjection` ya lo es.

## Fuera de alcance
- Cambios de comportamiento del reloj o de la cámara, el origen de los 183–240 B de la sonda (en la [035](historia-035-sonda-sin-asignaciones-propias.md)) y el idioma del reloj (nota en la 027b de herramientas).

## Archivos
- src/Presentation/Time/StepClock.cs
- src/Game/Valley/CameraController.cs
- src/Game/Valley/CameraNode.cs

3 archivos de producción, contados contra `main` en `ba1dad43` el 2026-12-18. Tests, que no cuentan: `tests/Presentation.Tests/Time/StepClockTests.cs`, `tests/Presentation.Tests/Valley/CameraControllerTests.cs`.
**Hash**: `b8dd4e089ab7259d`, sin cambio (no toca la simulación; sin soak).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (commit `7761e0b0`, firmas ya compilando): `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames` falla con `Assert.Equal() Failure: Expected: 0, Actual: 1065600` (5 pasos por fotograma) y `Actual: 604800` (2,5 por fotograma, con tramos atrasados y tope); `CameraControllerTests.RigChangedBetweenTicks_ShowsInTheNextSnapshotNotInTheCurrentOne` falla con `Expected: CameraState { PivotX = 2000, … }, Actual: CameraState { PivotX = 500, … }` (la «instantánea» cambiaba entre dos `Tick`).
**Verde final**: rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"` (1713 de Presentation y 8593 de Simulation, 0 con error; tras ajustar un test, `Wheel_OverTheGround_ComesCloser`, que ahora hace `Tick` antes de leer `Effective`); `comprobar-premisas.ps1` sin hallazgos. Feat `26bedc43` (reloj) y `c5f5ada0` (cámara).
**Desviaciones anotadas**:
- CA-H033-2: los valores fijados salen de ejecutar `Frame_WithLateStretchesAndTheCap_PublishesTheSameStepsInTheSameOrder` sobre el código previo (498 pasos publicados, último 498, suma 124251, patrón por fotograma `0323…`); el test no cambia con el feat.
- CA-H033-3: sin contador de evaluaciones del rig (exigiría un gancho de prueba en `CameraRig`); lo cubre `Tick_GivesTheSnapshotOfTheRigAsItStandsThen` (igualdad con el cálculo directo) más el test de CA-H033-4, que prueba que lo que ve el motor es el valor guardado en el `Tick`.
- No se midió con la sonda `--valley-probe` (la ficha no lo exige; el test de 0 B del reloj sí lo exige y pasa).
- `CameraNode.cs` no cambió: ya leía `Projection`/`Clip` del controlador, que ahora son la instantánea (tres archivos de producción: `StepClock.cs`, `ClockStretch.cs`, que gana `Reuse`, y `CameraController.cs`).

## Revisión de código
Autorrevisión según `/revisar-codigo` (una pasada, misma sesión): `StepClock` mantiene el comportamiento (mismos pasos y orden, fijado en test) y no reserva en marcha (bucles a mano, `_due` y pila `_spare` reutilizados, `Frame` devuelve `_published` válido hasta el siguiente `Frame`; `SessionHost` ignora el valor y los tests lo leen en el acto). Los tramos solo vuelven a la pila tras salir de `_stretches` y tras `PublishAlerts`, así que ningún tramo vivo se reutiliza. La cámara calcula una sola vez por `Tick`, sin lógica nueva en el nodo. Sin números de diseño; test `7761e0b0` antes que feat. **Sin cambios obligatorios.**
Sugerencia: el reloj sigue reservando un `ClockStretch` por paso hasta que la pila se llena (calentamiento); es una reserva acotada, no por fotograma en régimen estable.

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (Hecha) y bucle-y-hash 017 (reloj de pasos).
- Comparte `CameraNode.cs` con la [034](historia-034-teclas-de-la-camara-con-un-campo-de-texto-enfocado.md): en serie.
- Desbloquea: la medida limpia de la [035](historia-035-sonda-sin-asignaciones-propias.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min); 028b-2 y 031 quedan Implementada (p99 de subida por encima de 2 ms; arreglo decidido: repartir entre fotogramas). Limites de 019c (60 Hz, 25 ms) y medida en el editor confirmados por el usuario el 2026-12-18.
