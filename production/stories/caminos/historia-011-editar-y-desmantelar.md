# Historia 011: Editar y desmantelar la red

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: En curso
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
- [ ] CA-45: mover un nodo cambia solo sus tramos; el resto conserva su hash.
- [ ] CA-46: dividir un tramo o borrar un segmento no cambia los demás.
- [ ] Un tramo reemplazado sigue transitable hasta que la obra nueva lo sustituye (CA-23b).
- [ ] Desmantelar quita la superficie (el sendero, en la 014).
- [ ] CA-76 y CA-76b: cancelar la obra nueva de un tramo En reemplazo lo devuelve a Construido, o a Cortado si es una pasarela cortada; lo que hizo la obra nueva se queda (doble de obras).
- [ ] CA-78: eliminar un camino En reemplazo lo deja Desmantelado con el desgaste y cancela su obra nueva. La pasarela En reemplazo (pasa a Desmantelando) queda fuera, con el desmantelamiento con obra.
- [ ] Editar o cancelar un tramo empezado pasa su encargo de terraformación a Cerrando por el puerto de terraformación (doble en el test).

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

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas y en `main` (comprobado el 2026-12-16): production/stories/caminos/historia-010b-3-construir-el-plano.md e historia-010c-obra-en-validacion-y-cancelar.md
- Desbloquea: production/stories/terraformacion/historia-014b-respetar-caminos-y-borrar-lo-pisado.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
