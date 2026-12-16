# Historia 012-1: El muro entra en el encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-28: el muro va antes que los tramos que tocan su línea. (`WallTests.Confirm_AWallWithCutsAndFills_ServesTheWallFirst`)
- [ ] CA-72: un muro cuya altura pasa de 1 m a 2 m a lo largo de 10 celdas tiene, por segmento de una celda, su cota de base y de coronación, y su huella son esas celdas. (`WallTests.Confirm_AWallOfVaryingHeight_HasBaseAndCrownPerCell`, `Confirm_AWall_TakesUpTheCellsOfItsLineOnly`, `Confirm_AFillBesideTheWall_IsBuildableIfItSharesNoCell`; la parte de CA-72 sobre quitar el apoyo es de la 012-2)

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
**Verde final** (lo rellena /dev-story): `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 7293 + 1303 pasan, 0 fallan; `World.Terraforming` y `Architecture` completas (con las lentas): 781 pasan. Sin soak (indicado por la sesión principal). Commits: test `53820224`, feat `6de529f0`.

## Decisiones propias
- El comando lleva una lista de muros (`WallLine`: celdas, `HighSide` y `Material`). El lado alto es una de las 8 direcciones, la misma para toda la línea; el material es la posición en `WallMaterials`, no el ID de texto (un comando no admite cadenas).
- La base es el nivel que el encargo deja en la celda del muro; la altura sale del nivel de la celda vecina del lado alto. No se miran los taludes (son de la 012-2).
- La cara de cada celda mide 2 m, o 2,828 m si el lado alto es diagonal. En un trazo oblicuo en escalera con lado alto recto es una aproximación.
- Un encargo puede llevar solo muros. Una celda no puede estar en dos muros del mismo comando.
- Los tramos de muro se numeran antes que todos los cortes y rellenos del encargo, toquen o no la línea.
- Un muro sin ningún desnivel no crea entidad; sus celdas siguen en la huella del encargo.
- Motivo de rechazo nuevo `UnknownWallMaterial` (7); un muro que se sale del mapa da `NotOnMap`.

## Dependencias
- Depende de: production/stories/terraformacion/historia-011b-tierra-comprometida.md y production/stories/rejilla-del-terreno/historia-007-cota-efectiva.md
- Desbloquea: historia 012-2 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/World/Terraforming/` (6) y `WallTests.cs`
1. La longitud de cara sale solo del lado alto, no del trazo — Consecuencia: en muros oblicuos con lado alto recto, el trabajo (y en la 012-3 el material) no coincide con la línea dibujada — Propuesta: deuda (disparador: historia 012-3).
2. La comprobación de pendiente y los taludes no conocen los muros: un escalón vertical entre dos celdas del área con muro se rechaza por `SlopeTooSteep`, y un corte junto a un muro sigue calculando talud detrás — Consecuencia: el jugador no puede encargar aún esos muros — Propuesta: deuda (disparador: historia 012-2).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
