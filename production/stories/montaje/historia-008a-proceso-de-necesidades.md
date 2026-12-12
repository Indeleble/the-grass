# Historia 008a: `needs.step` como proceso de la fase 2

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r33-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (aprobada), orden del paso: desgaste, decisión de servicio, servicio, descanso por agotamiento, muerte por privación y avisos
**Requisitos**: TR-ciclo-005, TR-nec-004
**ADR**: ADR-0029 (aprobado), D4 y D10 historia 8 (partida en 008a y 008b, riesgo previsto en el ADR); ADR-0028 (aprobado), orden `work.assign` → `needs.step` → `settler_transport.step`; ADR-0002 (aprobado), D2 y D4
**Resumen del ADR**: todo lo que corre en un paso es un `IStepProcess`; `needs.step` (fase 2) encadena las piezas de necesidades en el orden de la especificación. Las reglas que dependen de sistemas sin código (frío en casa, declive) no se montan (D7).
**Versión del ADR**: ADR-0029 2026-12-12 · ADR-0028 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: C5 (parte por paso); TD-285, TD-232 (ampliada, parte de necesidades)
**Comprobado en el código (2026-12-12)**: piezas sueltas con `Run`/`Observe` por colono: `NeedsWear`, `ServiceDecision.Run(SettlerId, int, in SettlerDay, ReadOnlySpan<Ratio>)`, `NeedService`, `ExhaustedRest`, `DeprivationDeath.Run(SettlerId, ReadOnlySpan<Ratio>, ICommandSink)`, `NeedAlerts.Observe(SettlerId, ReadOnlySpan<Ratio>)`; `NeedsParts` agrupa las que tienen estado (`NeedsSavableState.cs:17`). Ninguna es `IStepProcess`. `WarmthWear` y `NightFire` piden `IHomeColdSource`.

## Criterios de aceptación
- [ ] CA-MON008a-1: `needs.step` es un `IStepProcess` de la fase 2 que, por cada colono vivo en orden de id, ejecuta desgaste → decisión de servicio → servicio → descanso por agotamiento → muerte por privación → avisos, una vez por paso.
- [ ] CA-MON008a-2: GIVEN un colono sin fuentes (puertos neutros de 009 o dobles «sin nada») THEN sus niveles bajan por paso como en la especificación y muere por privación el día que dicta su umbral (emite `lifecycle.die` con la causa de privación).
- [ ] CA-MON008a-3: GIVEN un colono que muere en el paso k THEN desde k+1 ninguna pieza lo procesa ni guarda contadores suyos en el hash (TD-285).
- [ ] CA-MON008a-4: sin `IHomeColdSource`, el proceso se monta sin la regla del frío en casa ni el fuego nocturno, y el resto se comporta igual (D7).
- [ ] CA-MON008a-5: el descriptor declara `after: ["work.assign"]` [PREGUNTA: aplicada la recomendada: se declara la arista de ADR-0028 y 009 registra `work.assign` neutro, misma regla que D5]; la arista hacia `settler_transport.step` no se declara hasta que exista.
- [ ] Determinismo: 100 pasos con 10 colonos dan el mismo hash con dos órdenes de alta distintos.

## Notas de implementación
- Un solo archivo nuevo de proceso que recibe `NeedsParts` y las piezas sin estado; no cambia la lógica de las piezas.
- Si una pieza necesita la fecha o la hora del día, sale de `StepContext`.

## Fuera de alcance
- `needs.shelter` y el cambio de jornada (008b). Puente con recursos (012). Fundadores (ADR-0024).

## Archivos
- src/Simulation/Settlers/Needs/NeedsStepProcess.cs (nuevo)
- tests/Simulation.Tests/Settlers/Needs/NeedsStepProcessTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NeedsStepProcessTests"` con solo las firmas: todos los tests fallan con `System.NotImplementedException` en `NeedsStepProcess.get_Descriptor` o `NeedsStepProcess.Run`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 006.
- Desbloquea: 010a, 012.
- En paralelo con: 004, 007, 015.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
