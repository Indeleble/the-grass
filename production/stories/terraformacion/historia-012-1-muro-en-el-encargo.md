# Historia 012-1: El muro entra en el encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r118-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3 y 9; F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-72, CA-28
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), D4
**Resumen del ADR**: el muro es una entidad con segmentos por celda, pedida por el comando del encargo.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con versión y códec; estado en la tabla de entidades y en el hash.
- Prohibido: constantes de balance en el código.
- Límite: `max_wall_height_m`.

## Criterios de aceptación
- [ ] CA-28: el muro va antes que los tramos que tocan su línea.
- [ ] CA-72: un muro cuya altura pasa de 1 m a 2 m a lo largo de 10 celdas tiene, por segmento de una celda, su cota de base y de coronación, y su huella son esas celdas.

## Notas de implementación
- Parte 1 de 3 de la antigua 012 (D61, 2026-12-13).
- `terraforming.confirm` pasa a la versión 2 y lleva la línea del muro (celdas, lado alto y material); sin muros, el encargo queda como hasta ahora.
- Las celdas del muro forman parte de la huella. La altura y el material de cada segmento salen de `WallMaterial` (F5); donde el desnivel es 0 no hay muro.
- El muro es un tramo de tarea `Wall` por segmento, con su trabajo (F3).
- CA-28 se comprueba sobre el orden de servicio: los tramos de muro tienen identificador menor que los cortes y rellenos que tocan su línea.
- D37 (2026-12-13): los segmentos por celda son de la simulación; lo que se dibuje del muro sigue la forma que dibujó el jugador (terraformación, CA-98).
- Hasta la 012-2 nada termina un tramo de muro: un encargo con muro queda sin terminar.

## Fuera de alcance
- Apoyo, talud sobre el muro y muro terminado (012-2); material (012-3).
- Retirada de muros al cancelar (015); paredes de roca (013); demolición (012b).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs (nuevo)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallTests|FullyQualifiedName~ConfirmWorkOrderTests"`: 21 fallan, 29 pasan.
- `WallTests` (16 de ellos): `Command 'terraforming.confirm' is malformed: it has no cells.` (no se admite un encargo solo de muros).
- `Confirm_AWallAlongACut_StandsOnTheCutLevel`: `System.NotImplementedException` (`Walls.Of`).
- `Confirm_AWallWithCutsAndFills_ServesTheWallFirst`, `Codec_WritesAndReadsBackTheWalls`: `Assert.Equal() Failure: Collections differ`.
- `CheckShape_AMalformedWall_IsRejected`: `Assert.Null() Failure`.
- `ConfirmWorkOrderTests.Register_DeclaresTerraformingConfirm`: versión 1 en lugar de 2.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-011b-tierra-comprometida.md y production/stories/rejilla-del-terreno/historia-007-cota-efectiva.md
- Desbloquea: historia 012-2 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
