# Historia 004: División en tramos y orden mínimo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r69-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): la parte de orden de CA-27 (CA-28, el muro antes, se prueba al ejecutar en la 012)
**Requisitos**: TR-terra-004, TR-terra-011
**ADR**: ADR-0008 (estado: aprobado), D1 (orden canónico)
**Resumen del ADR**: las celdas se recorren por índice de celda; los empates se resuelven por identificador.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden fijo de tramos y celdas.
- Prohibido: iterar `Dictionary` o `HashSet` si el orden afecta.
- Límite: lineal en las celdas del encargo.

## Criterios de aceptación
- [x] El área se divide en tramos de `segment_size_m`; un tramo sin cambios no se crea. — `An_area_is_divided_into_segments_of_the_segment_size`, `A_segment_without_changes_is_not_created`
- [x] Un tramo con corte y relleno se parte en dos, el corte antes. — `A_segment_with_cut_and_fill_is_split_in_two_with_the_cut_first`
- [x] Un muro va antes que los tramos cuyas celdas tocan su línea; los cortes antes que los rellenos que esperan su tierra. — `A_wall_goes_before_the_segments_that_touch_its_line` (los muros van antes que todos los tramos), `Every_cut_goes_before_every_fill`
- [x] Mismo encargo, mismos identificadores y mismo orden. — `The_same_order_gives_the_same_identifiers_and_cells_whatever_the_order_of_its_cells`

## Fuera de alcance
- Conexión con el agua (018).

## Archivos
- src/Simulation/World/Terraforming/SegmentPlan.cs
- src/Simulation/World/Terraforming/SegmentOrder.cs
- tests/Simulation.Tests/World/Terraforming/SegmentPlanTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SegmentPlanTests"`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.World.Terraforming.SegmentPlan.Of(...)
Con error! - Con error:    14, Superado:     0, Omitido:     0, Total:    14
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 7465 pasan, 0 fallan; Presentation 1119 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios.

## Decisiones y desviaciones
Sesión sin usuario: cada una es la recomendada aplicada.
- `[PREGUNTA: aplicada la recomendada]` La historia 001 estaba `Implementada`, no `Hecha`; se siguió adelante.
- `[PREGUNTA: aplicada la recomendada]` Los tramos se alinean a una retícula que empieza en el origen del mapa, no en la esquina del área.
- `[PREGUNTA: aplicada la recomendada]` Identificadores de tramo: enteros desde 0, locales al plan, fila a fila de la retícula y el corte antes que el relleno.
- `[PREGUNTA: aplicada la recomendada]` El orden mínimo se entrega como una sola secuencia canónica (muros, cortes, rellenos; cada grupo por identificador), la del modo de validación. No se calcula qué tramos tocan la línea de cada muro.
- La excepción de la regla 3 (corte de roca antes del muro de piedra que espera piedra) no está en los criterios y no se implementa aquí.
- Sin soak (indicación del encargo).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `SegmentPlan.cs`, `SegmentOrder.cs`, `SegmentPlanTests.cs`
1. `SegmentOrder` es más estricto que el orden mínimo de la regla 3. — Consecuencia: si obras lo ejecuta tal cual, un muro sin material para todos los cortes, también el corte de roca que le daría la piedra. — Propuesta: deuda (disparador: historia 012 o la primera de obras que consuma el orden).
2. `SegmentPlan.Of` da por hecho que cada celda llega una vez. — Consecuencia: una celda repetida cuenta dos veces en el balance de tierra. — Propuesta: deuda (disparador: historia 007, validez del encargo).
3. Los identificadores de tramo son locales al plan y la regla 4 sirve a los tramos en espera «por orden de identificador», entre encargos. — Consecuencia: sin componer el identificador de encargo con el de tramo, el orden sería ambiguo. — Propuesta: deuda (disparador: historia 006).
4. El reparto en tramos reserva la caja que envuelve el encargo, no solo sus celdas. — Consecuencia: un encargo estrecho en diagonal asigna memoria según la caja (acotada por el mapa). — Propuesta: medir con SimCli.

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/rejilla-del-terreno/historia-001-forma-e-indices.md
- Desbloquea: historias 005 y 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin soak, por indicación del encargo.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
