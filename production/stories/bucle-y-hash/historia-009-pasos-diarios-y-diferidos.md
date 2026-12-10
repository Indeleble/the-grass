# Historia 009: Pasos diarios y diferidos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 4 y 12 (paso diario diferido)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-07, CA-23d (a, e1, f, g), CA-46b, CA-61
**Requisitos**: TR-tiempo-004, TR-tiempo-005
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D5
**Resumen del ADR**: el cierre del día corre en la fase 3 del paso que termina a las 24:00 con la fecha y los días naturales sumados; el diferido corre en p + R con la lámina de p, y el diferido pendiente es estado.
**Versión del ADR**: 2026-12-01 (nota del 2026-12-01: R = 8, en `data/`)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo los diarios usan la diferencia de días naturales; cada proceso diario declara su método de integración; el diferido pendiente es estado.
- Prohibido: repartir un paso diario en varios (salvo el diferido).
- Límite: cierre del día ≤ 50 ms de simulación.

## Criterios de aceptación
- [ ] CA-23d (a, f, g) y CA-07: los pasos diarios corren en su orden en el paso que cierra el día y leen los días naturales hasta las 24:00; una tasa de 7 mm por día natural suma 639,1875 mm por estación con 15, 10 y 90 días.
- [ ] CA-46b: el primer anuncio trae 4,565625 días naturales y los demás 6,0875; el año 1 suma 363,728125.
- [ ] CA-61: un diario diferido del día d corre en la fase 3 del paso R del día d + 1 con la foto del último paso de d (doble de agua) y la fecha de d; uno no diferido corre en el paso que cierra.
- [ ] CA-B009-1: el diferido pendiente aparece en `WriteState`; R ≤ 0 o ≥ pasos del día → `ArgumentOutOfRangeException`.

## Notas de implementación
- De la 026 (2026-12-05): TD-083 a TD-087 se resuelven allí, así que las notas de TD-086, TD-087, TD-047 y TD-049 de abajo quedan atendidas (las dos últimas, en la 027). Las cadencias por fase y la regla de aristas están en la nota de ADR-0002 del 2026-12-05. La lista dorada de `ProcessScheduleTests` declara `avisos.inundaciones` y `avisos.reinicio_estacion` como `DayClose`, y ADR-0002 los hace diferidos: al corregirlo, `avisos.inundaciones` necesita un proceso diferido de hidrología con otro identificador; `caminos.reinicio_estacion` también tendrá que ser diferido.
- R llega de `data/`; su carga la hace la épica del agua si el parámetro es suyo. El método de integración lo declara cada proceso: el bucle no integra.
- De la revisión de la historia 005 (sugerencia 4, TD-086): no se comprueba la coherencia entre fase y cadencia de un `ProcessDescriptor`.
- De la revisión de la historia 005 (sugerencia 5, TD-087): se admiten aristas de fase 3 entre `DayClose` y `DeferredDayClose`, que corren en pasos distintos: la arista no garantiza ningún orden entre ellos.
- Deuda asignada (triaje 2026-12-04): TD-049 (`Calendar.Factor` y `NaturalDays.At` reconstruyen los `Ratio` en cada llamada: medir y, si hace falta, calcular en el constructor) y TD-047 (`YearByYear_AndAtOnce_DifferByZero` es tautológico: comprobar que cada año difiere exactamente 1461/4). Si con ello pasa de 6 archivos, la deuda sale a otra historia.

## Fuera de alcance
- Historia 010: paralelismo. La exportación del diferido pendiente se completa con guardado-y-carga.

## Archivos
- src/Simulation/Loop/DailyScheduler.cs
- src/Simulation/Loop/DeferredDayState.cs
- src/Simulation/Loop/SimulationStep.cs
- tests/Simulation.Tests/Loop/DailyStepTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~DailyStepTests|FullyQualifiedName~SimulationStepTests"` → 13 con error, 26 superados.
- `DailyStepTests.Run_DeferredDailyStep_*`, `Run_DeferredStep*`, `WriteState_*`, `DeferredDayState_DelayOutsideTheDay_Throws` (12 casos): `System.NotImplementedException` en `DeferredDayState..ctor`.
- `SimulationStepTests.Constructor_DeferredDayCloseProcessWithoutItsState_ThrowsNamingIt`: `Expected: typeof(System.ArgumentException) / Actual: typeof(System.NotSupportedException)`.
- Los tests de CA-23d (a, f, g), CA-07 y CA-46b pasan ya en rojo: ese comportamiento lo entregaron las historias 006 y 007; quedan como tests de aceptación.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; historia-007-anuncios-y-fase-del-reloj.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
