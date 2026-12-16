# Historia 011: Editar y desmantelar la red

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r200-editar-red
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 11
**Pruebas**: `pruebas.md` (en borrador), CA-23b, CA-45, CA-46, CA-76, CA-76b, CA-78 (la parte del camino)
**Requisitos**: TR-cam-008
**ADR**: ADR-0003 (aprobado); ADR-0029 (aprobado; la raíz la monta montaje 019)
**Resumen del ADR**: las ediciones son comandos atómicos.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: rechazo atómico.
- Prohibido: tocar tramos no afectados.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-45: mover un nodo cambia solo sus tramos; el resto conserva su hash. — `MoveNode_ReplacesOnlyTheSectionsOfTheNode` (extremo, nodo intermedio y unión de 3)
- [x] CA-46: dividir un tramo o borrar un segmento no cambia los demás. — `SplitSection_AddsANodeAndTwoBuiltParts_AndChangesNoOtherSection`, `DeleteSegment_OfABuiltOrCutSection_DismantlesItAndChangesNoOtherSection`
- [x] Un tramo reemplazado sigue transitable hasta que la obra nueva lo sustituye (CA-23b). — `AReplacedSection_StaysUntilItsReplacementIsBuilt` (estado y presencia en la red; la velocidad de un colono no se mide aquí)
- [x] Desmantelar quita la superficie (el sendero, en la 014). — `DeleteSegment_OfABuiltOrCutSection_…`, `Dismantle_EndsEverySectionOfTheRoad_AndNoneOfAnother`
- [x] CA-76 y CA-76b: cancelar la obra nueva de un tramo En reemplazo lo devuelve a Construido, o a Cortado si es una pasarela cortada; lo que hizo la obra nueva se queda (doble de obras). — `CancellingTheNewWorks_ReturnsTheSectionToBuilt`, `CancellingTheNewWorks_ReturnsTheSectionAsTheWaterHasIt`
- [x] CA-78: eliminar un camino En reemplazo lo deja Desmantelado con el desgaste y cancela su obra nueva. La pasarela En reemplazo (pasa a Desmantelando) queda fuera, con el desmantelamiento con obra. — `DeleteSegment_BeingReplaced_DismantlesItAndCancelsItsNewWorks`, `Dismantle_ARoadBeingReplaced_DismantlesTheOldAndCancelsTheNew`
- [x] Editar o cancelar un tramo empezado pasa su encargo de terraformación a Cerrando por el puerto de terraformación (doble en el test). — `MoveNode_OfASectionUnderConstruction_CancelsItAndGivesUpItsOrder`, `DeleteSegment_UnderConstruction_CancelsItAndGivesUpItsOrder`

## Notas de implementación
- La confirmación de editar un tramo en obra (CA-48) necesita obras: fuera.
- `[PREGUNTA]` La 010b-3 rechaza, «hasta la 011», un plano que corta en T o en X un tramo con la obra sin terminar (D78). Levantar ese rechazo pide partir un encargo de terraformación, operación que no existe, y los archivos de la evaluación y de `roads.build`, que no están en la lista de abajo. Recomendada: historia aparte tras la 011; aquí no se levanta.
- `EditRoadCommands.cs` declara los comandos de editar (`roads.move_node`, `roads.split_section`, `roads.delete_segment`, `roads.dismantle`; IDs propuestos, van al glosario) y su `Register`; el registro en la raíz de composición es de ADR-0029.

## Fuera de alcance
- CA-48 a CA-51; desmantelar la pasarela con obra (CA-62m a 62t, CA-93).

## Archivos
- src/Simulation/Roads/EditRoadCommands.cs
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/EditRoadCodecs.cs
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/EditRoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads.EditRoadTests"`, con solo firmas:
- `SplittingASectionBeingReplaced_KeepsItsReplacementInBothParts` — `NotImplementedException` en `MoveNodeHandler.Preview`
- `MoveNode_OfASectionWhoseOrderCannotBeGivenUp_IsRejectedAndNothingChanges` — `NotImplementedException` en `MoveNodeHandler.Validate`
- `SplitSection_AtTheLimits_IsApplied` — `NotImplementedException` en `SplitSectionHandler.Validate`
- `AReplacedSection_StaysUntilItsReplacementIsBuilt` — `NotImplementedException` en `MoveNodeHandler.Preview`

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8110 (Simulation) y 1434 (Presentation), 0 fallan; build sin warnings; `dotnet format --verify-no-changes` en los archivos tocados sin cambios. Caminos no tiene pruebas lentas y `data/` no cambia. Sin /soak-test: la red de caminos aún no está montada en la partida (montaje 019); SimCli semilla 1 arranca, día 1 a las 12:00 `total=f0111ffd7b28c296`.

## Desviaciones y decisiones aplicadas
- `[PREGUNTA: aplicada la recomendada]` `roads.move_node` crea un nodo nuevo y, por cada tramo del nodo viejo, un tramo del mismo camino entre el nodo nuevo y su otro nodo. Lo terminado pasa a En reemplazo; lo que no, se cancela. Un movimiento que uniría, reutilizaría o cortaría otro camino no es construible. Lleva huella de confirmación; la vista previa es `MoveNodeHandler.Preview`.
- `[PREGUNTA: aplicada la recomendada]` El vínculo «lo sustituye este tramo» vive en `RoadNetwork` (columna exportada): al pasar el tramo nuevo a Construido, el viejo pasa a Sustituido; al cancelarse, vuelve a Construido o Cortado. Así `roads.cancel` y `RoadWorkProgress` no cambian.
- `[PREGUNTA: aplicada la recomendada]` `roads.delete_segment` elimina un tramo (lo que hay entre dos nodos) y `roads.dismantle` todos los de un camino, o ninguno. Lo terminado queda Desmantelado; lo que no, Cancelado.
- `[PREGUNTA: aplicada la recomendada]` `roads.split_section` solo parte tramos Construidos o Cortados que no sean pasarela, sobre su superficie y a `min_node_spacing_m` o más de sus dos nodos. Las partes guardan las cuerdas del eje, como en la 010b-3.
- Fuera de la historia, sin hacer: cambiar el ancho o el tipo y eliminar un nodo (regla 11; ningún criterio de esta ficha los pide) y levantar el rechazo de D78.

## Dependencias
- Depende de: ninguna sin hacer. Implementadas y en `main` (comprobado el 2026-12-16): production/stories/caminos/historia-010b-3-construir-el-plano.md e historia-010c-obra-en-validacion-y-cancelar.md
- Desbloquea: production/stories/terraformacion/historia-014b-respetar-caminos-y-borrar-lo-pisado.md

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `EditRoad{Commands,Handlers,Codecs}`, `RoadNetwork` (revisión de la propia sesión)
1. `roads.split_section` partía una pasarela terminada y dejaba un nodo en su tablero (regla 9) — Consecuencia: una unión sobre el tablero — Propuesta: arreglado, con test antes.
2. `roads.move_node` a la posición que el nodo ya tiene creaba obra nueva idéntica — Consecuencia: el jugador paga una obra que no cambia nada — Propuesta: arreglado, con test antes.
3. Si se parte el tramo nuevo antes de terminarse, el viejo se queda En reemplazo sin nadie que lo sustituya (el vínculo apunta a un id Partido) — Consecuencia: hoy ninguna, nadie parte un tramo sin terminar — Propuesta: deuda (disparador: terraformación 014b, borrar lo pisado).
4. En un nodo con varios tramos, cancelar o borrar solo una de las obras nuevas devuelve su tramo viejo al nodo viejo mientras los demás pueden acabar en el nuevo — Consecuencia: el cruce queda desunido hasta que el jugador lo reúna — Propuesta: deuda (disparador: la historia de la herramienta de edición, que decide si se cancelan juntas).
5. `roads.move_node` evalúa el terreno con los encargos que va a cancelar todavía vivos, y crea los nuevos después de cancelarlos; los tests usan el doble de terraformación — Consecuencia: con el puerto real, una validación y su aplicación podrían no coincidir — Propuesta: deuda (disparador: montaje 019, un test con `RoadWorkOrders` real).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
