# Historia 022a: Guardado de encargos, tramos y muros

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r225-terraformacion-022a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), estados y regla 16
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-002
**ADR**: ADR-0012 (aprobado); ADR-0006 (aprobado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: cada dueño guarda sus secciones; cargar y seguir da el mismo hash.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: `WorkOrders` es `partial` e `IHashableState`, y su `WriteState` ya escribe `Segments` y `Walls`; no es `ISavableState`. `Segments` y `Walls` no son `partial`. El estado anterior de un Bloqueado ya existe (`WorkOrders._blockedFrom`) y ya entra en el hash: esta historia no espera a la 025.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: nombres de sección en inglés.
- Prohibido: guardar lo derivable.

## Criterios de aceptación
- [x] CA-T022a-1: `WorkOrders` implementa `ISavableState`. GIVEN encargos en cada valor de `WorkOrderState`, uno de ellos Bloqueado desde `Started` y otro desde `ConfirmedNotStarted`, WHEN se exporta y se importa en una instancia nueva THEN el hash es el mismo y cada Bloqueado puede volver exactamente a su estado anterior y no al otro. — `Orders_in_every_state_come_back_in_it`, `A_blocked_order_goes_back_to_what_it_was_and_not_to_the_other`
- [x] CA-T022a-2: GIVEN un encargo de camino (con grupo y celdas de nodos) y un lote de dos encargos THEN tras cargar conservan grupo, nodos, lote y huella, y `AppendInServiceOrder` da la misma secuencia. — `A_road_order_keeps_its_group_its_nodes_and_its_footprint`, `A_batch_is_served_in_the_same_sequence`
- [x] CA-T022a-3: GIVEN tramos en cada `SegmentState`, uno con reserva de relleno y otro con tierra comprometida THEN tras cargar, reserva, comprometida, trabajo y celdas objetivo son iguales. — `Segments_keep_their_state_reservation_committed_earth_work_and_cells`
- [x] CA-T022a-4: GIVEN un muro a medias, uno terminado y un escalón abierto THEN tras cargar, orientación, material, secciones, coronación y causa del escalón son iguales. — `Walls_and_open_steps_come_back_as_they_were`
- [x] CA-T022a-5: GIVEN un encargo con tramos pendientes WHEN se guarda, se carga y se crea un encargo nuevo THEN los identificadores nuevos (encargo, tramo y muro) son los mismos que sin guardar. — `New_orders_segments_and_walls_get_the_ids_they_would_have_got`
- [x] CA-T022a-6: una sección truncada o de una versión posterior se rechaza con `InvalidDataException`. — `A_truncated_section_is_rejected_wherever_it_is_cut_and_changes_nothing`, `A_section_of_a_version_it_does_not_know_is_rejected`
- [x] CA-T022a-7: el hash de un estado ya cubierto no cambia respecto a `main` (test con el valor tomado antes del cambio). — `The_hash_of_a_state_already_covered_has_not_changed`

## Hash montado
No lo cambia: terraformación no está en la raíz hasta [montaje 020b](../montaje/historia-020b-terraformacion-montada.md). El soak solo se compara con la línea base.

## Notas de implementación
- El registro en la raíz es de montaje 020b.
- `[PREGUNTA: aplicada la recomendada — una sola sección, la de world.terraforming.work_orders, con Segments y Walls dentro, como ya la escribe WriteState; la alternativa es una sección por tabla, que cambiaría el hash]`.

## Fuera de alcance
- Acopios y afloramientos (022b). Migraciones. Lo que añada la épica muros-editables (apilados, esquinas, ediciones): lo amplía cada historia suya.

## Archivos (5 de producción)
- src/Simulation/World/Terraforming/WorkOrders.Saving.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/OpenSteps.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrdersSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit de ida y vuelta, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WorkOrdersSavingTests"`, con firmas que compilan y no hacen nada: 13 fallan por aserción, 1 pasa (CA-T022a-7, que es la guarda de regresión: su valor se tomó de `WriteState` antes del cambio). Entre ellas:
- `A_batch_is_served_in_the_same_sequence`: `Assert.Equal() Failure: Values differ / Expected: BatchId { Value = 1 } / Actual: BatchId { Value = 0 }`
- `Segments_keep_their_state_reservation_committed_earth_work_and_cells`: `Assert.Equal() Failure: Collections differ / Expected: [SegmentId { Value = 1 }, ···] / Actual: []`
- `Walls_and_open_steps_come_back_as_they_were`: `Assert.Single() Failure: The collection was empty`
- `New_orders_segments_and_walls_get_the_ids_they_would_have_got`: `Assert.NotEqual() Failure: Expected: Not WorkOrderId { Value = 1 } / Actual: WorkOrderId { Value = 1 }`
- `A_truncated_section_is_rejected_wherever_it_is_cut_and_changes_nothing` y `A_section_of_a_version_it_does_not_know_is_rejected`: `Assert.Throws() Failure: No exception was thrown / Expected: typeof(System.IO.InvalidDataException)`

**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9631 pasan, 0 fallan (8154 de simulación, 1477 de presentación), con el refactor incluido.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Terraforming"`: 12 pasan, 0 fallan.
- `WorkOrdersSavingTests`: 14 de 14. Build sin warnings, `dotnet format --verify-no-changes` limpio en los archivos tocados, `tools/comprobar-premisas.ps1` sin hallazgos.
- El hash no cambia (CA-T022a-7) y terraformación sigue sin montar; la línea base no se ha tocado.

## Decisiones propias
- El guardado no son los bytes de `WriteState`: recursos, variantes, sustratos y material de muro van como IDs de texto (ADR-0012 D1). `WriteState` no cambia.
- `WorkOrders` recibe lo que hace falta para traducirlos por un constructor nuevo, `WorkOrders(WorkOrderSaveContent)`; sin él, exportar o importar lanza `InvalidOperationException`.
- El material de un muro se guarda por el ID de texto de su recurso.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WorkOrders.Saving.cs, WorkOrders.cs, Segments.cs, Walls.cs, OpenSteps.cs
1. `WriteState` hashea enteros de carga (recurso y variante en reservas y comprometidas, sustrato en capas, índice de material en muros) y `WorldLoader` compara ese hash al cargar — Consecuencia: si entre guardar y cargar cambia el catálogo de forma que se desplacen esos enteros (un mod con un recurso que ordena antes, que ADR-0012 D11/D12 admite), la sección se importa bien pero la carga se rechazaría como dañada — Propuesta: deuda (disparador: montaje 020b o 023, antes de registrar la sección); arreglarlo cambia el hash, que aquí prohíbe CA-T022a-7.
2. `new WorkOrders()` sigue compilando y es `ISavableState` sin `WorkOrderSaveContent` — Consecuencia: si montaje 020b lo registra así, el primer guardado lanza `InvalidOperationException` — Propuesta: deuda (disparador: montaje 020b; construir con recursos, sustratos en orden de byte del terreno y materiales en orden de los parámetros).
3. `Segments.cs` queda en unas 400 líneas con la codificación dentro — Consecuencia: la siguiente historia que añada una columna edita dos codificaciones (hash y guardado) en un archivo ya largo — Propuesta: deuda (disparador: la próxima columna nueva de `Segments`; extraer a `Segments.Saving.cs`).

## Dependencias
- Depende de: ninguna sin hacer. Hechas: 016, 019-2 y `guardado-y-carga` 007. **No** depende de la 025 ni de la 035.
- Desbloquea: [montaje 020b](../montaje/historia-020b-terraformacion-montada.md), 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: la seccion de afloramientos del guardado es todo o nada.
