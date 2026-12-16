# Historia 025: Estados diarios por celda

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r105-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/Water/` ya existe).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-08c, CA-08d, CA-20d, CA-20e, CA-34
**Requisitos**: TR-agua-021
**ADR**: ADR-0002 — Bucle y determinismo (aprobado), D5; ADR-0001 D5
**Resumen del ADR**: los estados del día d se evalúan como paso diario diferido en el paso R del día d + 1, con la foto del último paso de d.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso diario diferido declarado.
- Prohibido: evaluar con el agua que deja el paso diario.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-08c: 0,049, 0,05 y 0,051 m dan Seco o Húmedo, Con agua y Con agua.
- [x] CA-08d (parte de esta historia): el estado del día d se evalúa con la foto del último paso de d, no con el agua que queda después; la lámina tras la evaporación (17,4 mm) la comprueba la historia de la evaporación.
- [x] CA-34 (parte de esta historia): estados y días sin lámina del día d se evalúan en el paso R del día d + 1, con la foto del último paso de d y la fecha del anuncio de d; los tramos cortados son de la 027.
- [x] CA-20d y CA-20e: contador de días sin lámina y franja de 10 días de juego con factor 1 y 6,0875.

## Notas de implementación
- Un estado por celda: primero que se cumple de Inundado (historia 026), Con agua, Húmedo, Seco. La humedad llega como argumento mientras no haya foto de H.
- Estados y contador de días sin lámina son estado del agua: entran en el hash y en la sección del guardado (`WaterStateHashing`, `WaterSaving`; nota de la 015). La versión de la sección sigue en 1: aún no hay guardados publicados. [PREGUNTA: aplicada la recomendada, comprobado el 2026-12-13 contra main]
- La foto del día se pide en la subfase 2c del paso que cierra el día con `WaterPublication.RequestSheet` y se publica en p + R, a tiempo para el paso diario diferido. [PREGUNTA: aplicada la recomendada: la lámina pedida tiene un solo hueco; si otro lector la pide en los R pasos antes del cierre, la foto del día no llega a tiempo y el paso diferido falla con su diagnóstico; lo resuelve la cola de la 029 o la 038]
- Una celda que no ha tenido lámina visible desde que empezó la partida no cuenta días (`CellWaterStates.NeverWet`) y no está en la franja de barro: la franja es de lo que se secó, no de lo que nunca se mojó. [PREGUNTA: aplicada la recomendada]
- CA-08d y CA-34 se cubren en la parte que no depende de la evaporación (sin historia hecha) ni de los tramos cortados (027). [PREGUNTA: aplicada la recomendada]

## Fuera de alcance
- 026: Inundado. 027: tramos cortados.

## Archivos
- src/Simulation/Water/CellWaterStates.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Water/WaterSettlingStart.cs (refactor: reutiliza la profundidad visible)
- tests/Simulation.Tests/Water/CellWaterStatesTests.cs (nuevo)
- tests/Simulation.Tests/Water/WaterProcessesTests.cs

5 archivos de 6, sin contar los de test (`WaterSavingTests.cs` también cambia).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: commit 3b097748, con las firmas de `CellWaterStates` vacías: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Water.CellWaterStatesTests|FullyQualifiedName~Water.WaterProcessesTests|FullyQualifiedName~Water.WaterSavingTests"` falla con `System.NotImplementedException` (los de `CellWaterStatesTests` y todos los que montan un `TestWorld`). El commit 79f9a2b3 corrige el test de la foto: sus órdenes sustituían el relleno del día en vez de seguirlo.
**Verde final**: 41 de esos tests en verde; rápidas (`Category!=Slow`): 7167 + 1231 en verde; lentas de Water: 16 en verde (7 min 45 s). Build sin warnings y `dotnet format --verify-no-changes` limpio. CA-20e: la evaluación no recibe el reloj (un recuento por día de juego evaluado), así que los dos calendarios de CA-20e son el mismo caso y lo cubre un solo test. Sin soak (no hay línea base del agua en SimCli).

## Dependencias
- Depende de: historia-016-guardado-del-agua.md (implementada, en esta rama); production/stories/hidrologia/historia-011-datos-de-hidrologia.md; historia-015-procesos-del-paso-y-hash.md; production/stories/bucle-y-hash/historia-009-pasos-diarios-y-diferidos.md
- Desbloquea: historias 026 y 027 de esta épica; production/stories/recursos-y-materiales/historia-014-montones-bajo-agua.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CellWaterStates.cs, WaterProcesses.cs, WaterStateHashing.cs, WaterSaving.cs, WaterSettlingStart.cs
1. La lámina pedida tiene un solo hueco: si otro lector pide una en los R pasos antes de un cierre, la foto del día no llega y `water.cell_states` falla con su diagnóstico (test `PhotoOfTheDayNotPublished_FailsTheDeferredStep`). — Consecuencia: hoy nadie más pide láminas; el primero que lo haga para la partida. — Propuesta: deuda (disparador: hidrología 029 o 038, la primera que añada un lector de láminas).
2. El paso diferido supone que el retardo de `DeferredDayState` es la R del agua; si no, falla con el mismo diagnóstico. — Consecuencia: un montaje con dos R distintas no arranca el primer día. — Propuesta: deuda (disparador: montaje 018, que dé a los dos la misma R de `data/`).
3. Antes del primer paso diferido todas las celdas están Seco y nunca mojadas, también el cauce. — Consecuencia: un lector del primer día (caminos, clima) ve el río seco hasta el paso R del día 2. — Propuesta: deuda (disparador: la primera historia que lea los estados), con [PREGUNTA] si conviene evaluar la lámina asentada al empezar.
4. `WaterStateHashing` tiene cinco parámetros, uno por dueño de una parte del estado, escritos en ese orden: excepción justificada al umbral de cuatro.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
