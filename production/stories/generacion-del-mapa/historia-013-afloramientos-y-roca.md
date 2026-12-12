# Historia 013: Afloramientos y roca por pendiente

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 4 y 5
**Pruebas**: `pruebas.md` de generación, CA-08a a CA-08d, CA-12f y CA-13c
**Requisitos**: TR-mapa-008, TR-mapa-007, TR-mapa-009
**ADR**: ADR-0009 D5 (aprobado)
**Resumen del ADR**: afloramientos sobre el terreno drenado, segundo drenaje, registro y roca marcada con la tangente precalculada, sin cambiar alturas.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tangentes precalculadas.
- Prohibido: trascendentes en comparaciones.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [x] CA-08a y CA-08b: número, sitio y volumen de los afloramientos, y el de inicio al alcance. (`OutcropTests.StartOutcrop_…`, `Outcrops_AreAsMany…`; 100 de 100 en `HundredSeeds_MeetTheOutcropAndSlopeRules`)
- [x] CA-08c y CA-08d: volumen sobre la base, con la base expuesta por celda. (`Outcrop_ExposesItsBaseAndItsVolumeIsWhatStandsOverIt`; las celdas y bases son valores inmutables, así que rebajar el terreno no las cambia)
- [x] CA-13c y CA-12f: la tierra demasiado inclinada pasa a roca y ninguna tierra supera la máxima. (`SteepEarth_BecomesRockWithoutMoving`, `Earth_IsRockOnlyOverTheNaturalSlope`, `PiecesAndRock_AreNotMarked`, `WholeMap_HasNoEarthOverTheNaturalSlope`; 100 de 100)

## Notas de implementación
- El prototipo dejó CA-12f en 96–97 de 100: se exige el 100 %.

## Fuera de alcance
- Columna de estratos (014).

## Archivos
- src/Simulation/MapGeneration/Outcrops.cs
- src/Simulation/MapGeneration/RockMarking.cs
- src/Simulation/MapGeneration/MapFinishing.cs
- src/Simulation/MapGeneration/CorrectionLog.cs
- tests/Simulation.Tests/MapGeneration/OutcropTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~OutcropTests|FullyQualifiedName~FinishingTests"` — 10 de 33 fallan: `NotImplementedException` en `RockMarking` (marcado y CA-12f) y ningún afloramiento (CA-08a y CA-08b).
**Verde final** (lo rellena /dev-story): `OutcropTests|FinishingTests` en Release 33 en verde; las dos baterías explícitas de 100 semillas en verde. `dotnet format --verify-no-changes` limpio. Soak aplazado.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` Forma del domo sin claves nuevas en `data/` (así cabe en 6 archivos): paraboloide con altura = radio × tan(`pendiente_natural_max_grados`), así que el radio sale del volumen; hueco mínimo entre domos de un trozo (32 m), que es también el lado de la tesela de candidatos. Si se quiere ajustar, claves `tec_*` en una historia aparte.
2. `[PREGUNTA: aplicada la recomendada]` El volumen se sortea uniforme entre su mínimo y su máximo − 1 m³ (el de inicio, entre `min_start_outcrop_volume` y el máximo), y cada celda redondea hacia arriba.
3. `[PREGUNTA: aplicada la recomendada]` El segundo drenaje puede subir la base bajo cualquier domo, también el de inicio (el borde del domo declarado pieza quedaba hundido en 8 de 100 semillas): el afloramiento (celdas, alturas sobre la base y volumen) no cambia.
4. `[PREGUNTA: aplicada la recomendada]` CA-12f se mide entre pares de celdas de tierra (F1, «la pendiente de una zona»); se marca toda celda de tierra no pieza con algún vecino, de 8, más allá del límite.
5. Las marcas de roca van en el registro (`RockMark`, delta 0) y las subidas de los domos como filas `Outcrop`; los afloramientos, en `MapSkeleton.Outcrops` (el de inicio primero). Propósito de azar nuevo `mapgen.outcrops`.
6. Raíz cúbica por Newton (el `Pow` de `DetMath` no llega a esos tamaños).

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Outcrops, RockMarking, MapFinishing, CorrectionLog, MapSkeleton, MapGenerator
1. `FinishingStep.Run` pasa de 30 líneas — Consecuencia: ninguna — Propuesta: descartar.
2. El drenaje corre dos veces sobre 4 M de celdas — Consecuencia: ≈ 1 s más de remate a 4 km — Propuesta: medir en la 022.
3. Las teselas y el hueco de los domos son constantes técnicas (decisión 1) — Consecuencia: no se ajustan por datos — Propuesta: deuda (disparador: primer ajuste del aspecto de los afloramientos).

## Dependencias
- Depende de: historia 012
- Desbloquea: historia 014

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-12 · **Criterios**: 3 de 3 · **Desviaciones**: sin soak (no hay línea base; decisión del usuario del 2026-12-04) · **Evidencias**: `OutcropTests`; build y format limpios; tests sobre `6371e8c7`, 7632 de 7634 (1 omitido; el único fallo, el presupuesto de tiempo del azar, pasa solo)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (arriba); TD-418 y TD-425 · **Captura**: N/A
## Decisiones fuera del diseño
- Las de «Decisiones propias» · se quedan como `[PREGUNTA: aplicada la recomendada]`, 2026-12-12.
