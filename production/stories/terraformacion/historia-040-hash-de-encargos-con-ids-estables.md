# Historia 040: El hash de encargos, tramos y muros usa IDs estables

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r238-terraformacion-040
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 16
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-002
**ADR**: ADR-0012 (aprobado), D1, D11 y D12; ADR-0006 (aprobado); ADR-0029 — raíz de composición (aprobado)
**Resumen del ADR**: lo guardado nombra el contenido por su ID de texto, así que un mod puede desplazar los enteros de carga sin invalidar la partida; cargar y seguir da el mismo hash.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Defecto** (entra con la épica congelada como defecto con test): hallazgo 1 de la revisión de la [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md).
**Comprobado en el código (2026-12-17, `main` en 0db8a3ea)**:
- El guardado ya va por ID de texto: `WorkOrderContentWriter` y `WorkOrderContentReader` en `WorkOrders.Saving.cs` (022a). El hash no: `WorkOrders.WriteState` llama a `Segments.WriteState` y `Walls.WriteState`, que escriben enteros de carga.
- Enteros de carga que entran hoy en el hash: el sustrato (byte) de cada capa de una reserva; `ResourceId`, los índices de valor discreto y los índices de atributo continuo de cada `LotVariant` en reservas y tierra comprometida (`Segments.cs`); y el índice de material de cada muro (`Walls.cs`).
- `WorldLoader` compara el hash del mundo cargado con el de la partida y, si difieren, la rechaza como dañada.
- `OpenSteps.Save` solo escribe celdas y enumerados del código: no hay que cambiarlo. `Stockpiles.WriteState` no escribe ningún entero de contenido.
- El test `Content_is_saved_by_text_id_so_other_load_integers_mean_the_same` cubre la importación con otros enteros, pero no compara el hash: por eso el defecto pasa en verde.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: IDs de texto estables en lo que se guarda y se hashea; orden canónico ordinal.
- Prohibido: hashear enteros asignados al cargar el contenido.

## Criterios de aceptación
- [x] CA-T040-1 (reproduce el defecto, se escribe primero): GIVEN un mundo con un encargo cuyo tramo tiene una reserva de `earth`, guardado con un catálogo WHEN se carga por `WorldLoader` con el mismo catálogo más un recurso que ordena antes (`clay_brick`) THEN la carga se acepta. Antes del arreglo se rechaza porque el hash no coincide. — `A_save_loads_with_a_resource_that_sorts_before_the_saved_ones`
- [x] CA-T040-2: GIVEN la misma partida WHEN se carga con los sustratos en otro orden de byte THEN la carga se acepta y el hash de `WorkOrders` es igual al guardado. — `A_save_loads_with_the_substrates_in_another_byte_order`
- [x] CA-T040-3: GIVEN un muro de `stone` WHEN se carga con la lista de materiales de muro en otro orden THEN la carga se acepta y el muro sigue siendo de `stone`. — `A_save_loads_with_the_wall_materials_in_another_order`
- [x] CA-T040-4: GIVEN tierra comprometida de una variante con un atributo discreto y otro continuo WHEN se carga con un catálogo que añade un atributo delante en la lista y un valor delante en los del discreto, sin quitar nada de lo guardado, THEN el hash es igual. Si el mod cambia el número de atributos discretos del recurso, sigue valiendo lo que ya hace 022a (se rechaza) y esta historia no lo cambia. — `Committed_earth_hashes_the_same_with_an_attribute_and_a_value_added_in_front`
- [x] CA-T040-5: el orden en que se hashean fuentes, capas y muros no depende de ningún entero de carga (caso con dos recursos cuyo orden numérico se invierte entre los dos catálogos). — `Sources_layers_and_walls_hash_the_same_when_every_numeric_order_is_reversed`
- [x] CA-T040-6: el hash sigue distinguiendo el contenido: dos estados iguales salvo el recurso de una fuente, el sustrato de una capa o el material de un muro dan hashes distintos. — `The_{resource_of_a_source,substrate_of_a_layer,material_of_a_wall}_is_part_of_the_hash`
- [x] CA-T040-7: la versión 1 de la sección guardada no cambia: los bytes de `ExportState` para un estado fijo son los mismos que en `main` (valor tomado antes del cambio). Solo cambia `WriteState`. — `The_saved_bytes_are_those_of_main`

## Hash montado
**Lo cambia a propósito**: `The_hash_of_a_state_already_covered_has_not_changed` (CA-T022a-7) se sustituye por el valor nuevo, igual en dos ejecuciones. Terraformación todavía no está en la raíz, así que va **antes** de [montaje 020b](../montaje/historia-020b-terraformacion-montada.md): la sección se monta ya con el hash nuevo y la línea base se renueva **una sola vez**, allí, con OK del usuario (017, D18). Si al implementarla 020b ya estuviera integrada, la renovación con OK del usuario es de esta historia.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — WriteState escribe la misma codificación que ExportState (listas ordenadas de IDs de texto delante y posiciones en ellas), reutilizando WorkOrderContentWriter; la alternativa es escribir el ID de texto en cada referencia, que duplica la codificación]`.
- `[PREGUNTA: aplicada la recomendada — unos WorkOrders construidos sin WorkOrderSaveContent pueden hashearse mientras ninguna fila nombre contenido (lo usan tests con new WorkOrders()) y lanzan InvalidOperationException si alguna lo nombra; la alternativa es exigir el contenido en el constructor, que toca muchos tests]`.
- No se migran partidas: ninguna partida del juego contiene todavía esta sección.
- Si `LiveOutcrops` (022b) acaba hasheando algún entero de carga, se anota y se consulta: no está en esta historia.

## Fuera de alcance
- Registrar la sección en la raíz (montaje 020b). Acopios y afloramientos (022b). Migraciones. Cambiar el formato guardado. Muros editables.

## Archivos (4 de producción)
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Saving.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/Walls.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrdersStableHashTests.cs (nuevo)
- tests/Simulation.Tests/World/Terraforming/WorkOrdersSavingTests.cs (valor del hash de CA-T022a-7)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit que reproduce el rechazo erróneo, escrito antes que el arreglo y en verde después.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WorkOrdersStableHashTests"`, con el código de producción de `main` (65f3ead9): 6 fallan, 5 pasan (guardas de CA-T040-6, CA-T040-7 y el hash sin contenido).
- CA-T040-1 `A_save_loads_with_a_resource_that_sorts_before_the_saved_ones`, línea 39: `Assert.Equal() Failure · Expected: Loaded · Actual: Damaged`
- CA-T040-2 `A_save_loads_with_the_substrates_in_another_byte_order`, línea 51: `Expected: Loaded · Actual: Damaged`
- CA-T040-3 `A_save_loads_with_the_wall_materials_in_another_order`, línea 63: `Expected: Loaded · Actual: Damaged`
- CA-T040-4 `Committed_earth_hashes_the_same_with_an_attribute_and_a_value_added_in_front`, línea 80: `Expected: Loaded · Actual: Damaged`
- CA-T040-5 `Sources_layers_and_walls_hash_the_same_when_every_numeric_order_is_reversed`, línea 94: `Expected: Loaded · Actual: Damaged`
- `Orders_without_content_refuse_to_hash_a_row_that_names_some`, línea 138: `Assert.Throws() Failure: No exception was thrown · Expected: typeof(System.InvalidOperationException)`
**Verde final** (lo rellena /dev-story), en be1ff438:
- `dotnet build TheGrass.sln`: 0 avisos, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8248 en Simulation.Tests y 1477 en Presentation.Tests, 0 fallan.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Terraforming"`: 12 pasan, 0 fallan.
- Hash fijado de CA-T022a-7: 9734111454848766720 → 2317444176730949288, igual en dos ejecuciones.
- Hash montado sin cambios: `dotnet run --project tools/SimCli -- --seed 1 --days 1`, `day=1 time=12:00 step=360 total=f0111ffd7b28c296` (ejecución parada tras ese punto; sin soak).
- `tools/comprobar-premisas.ps1`: sin hallazgos.

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WorkOrders.cs, WorkOrders.Saving.cs, Segments.cs, Walls.cs
1. `WorkOrders.WriteState` ahora copia las filas y ordena los IDs de texto en cada cálculo del hash (antes escribía las columnas en bloque) — Consecuencia: al montar la sección, el hash por paso puede encarecerse con muchos encargos — Propuesta: medir con SimCli en montaje 020b.

## Dependencias
- Depende de: [022a](historia-022a-guardado-de-encargos-tramos-y-muros.md) (integrada). No comparte archivos de producción con la [022b](historia-022b-guardado-de-acopios-y-afloramientos.md).
- Desbloquea: [montaje 020b](../montaje/historia-020b-terraformacion-montada.md) (va antes, para no renovar la línea base dos veces).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: ver «Hash montado».)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decision propia confirmada: la seccion de afloramientos del guardado es todo o nada.
