# Historia 012-2: Muro terminado, apoyo y talud sobre el muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Implementada
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r119-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9; F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-48, CA-51
**Requisitos**: TR-terra-002
**ADR**: ADR-0008 (estado: aprobado), D4 y D9; ADR-0006 (estado: aprobado)
**Resumen del ADR**: el muro terminado sube la cota efectiva de sus celdas, que es la que ve el agua; la subida se escribe a través de `ITerrainEditor`.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la rejilla solo cambia por `ITerrainEditor`; motivos con ID estable.
- Prohibido: deterioro (fuera del MVP).
- Límite: `max_wall_height_m`.

## Criterios de aceptación
- [x] CA-48: apoyo de muro: casos (a)–(e), con `wall_without_support` y sus excepciones. (`WallSupportTests`; la excepción probada es la del propio encargo)
- [x] CA-51: el exceso sobre la altura máxima lleva talud dentro del área en un relleno. (`Evaluate_AFillHigherThanTheWallHolds_BanksTheRestInsideTheArea`, `Evaluate_ABankThatDoesNotFitInTheArea_IsRejected`)

## Notas de implementación
- Parte 2 de 3 de la antigua 012 (D61, 2026-12-13).
- D62 (2026-12-13): un muro terminado cuenta como terreno en sus casillas **hasta su coronación**, por segmento, y **nunca baja la cota**: subida = máximo(0, coronación − superficie), con `TerrainEdit.ObstacleRise`. Si cambia la superficie de una celda con muro, la subida se vuelve a calcular.
- CA-48, excepción «de su lote o de un encargo del mismo camino»: no hay lotes (019) ni encargos de camino (014a). Aquí se prueba la del propio encargo; las otras, cuando existan.
- D63 (2026-12-13): la historia puede tocar **7 archivos**; el séptimo es `ValidationModeExecutor.cs`, que ahora termina también los tramos de muro.

## Fuera de alcance
- Material del muro (012-3); demolición (012b); cancelación (015).

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs (nuevo)
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/Batters.cs
- src/Simulation/World/Terraforming/ValidationModeExecutor.cs (D63)
- tests/Simulation.Tests/World/Terraforming/WallSupportTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallSupportTests"`, con el test compilando y sin implementación:
- `Apply_AWallSegment_LiftsItsCellToTheCrown`, `Apply_AFillOnAWallCell_…`: `Assert.Equal() Failure` (el muro no sube la cota).
- `Evaluate_ACutThatTakesTheSupport_IsRejected` (3 casos): `Assert.Equal() Failure` (no existe el motivo 8).
- `Evaluate_AFillHigherThanTheWallHolds_…` (CA-51): las 64 casillas sin rampa; `Evaluate_ABankThatDoesNotFitInTheArea_…`: se aceptaba.
**Verde final** (lo rellena /dev-story): `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 7314 + 1303 pasan, 0 fallan; `World.Terraforming` y `Architecture` completas (con las lentas): 802 pasan. Sin soak (indicado por la sesión principal). Commits: test `5247fc66` y `5d5b9b28`, feat `4a4b5d4c`.

## Decisiones propias
- La cara del muro está en el borde de su celda: el talud se mide desde ahí, a media casilla del centro (CA-51: 103,466 m en la primera fila y 104 m en la segunda).
- Un relleno no lleva talud contra la cara por debajo de la coronación: no entra en la celda del muro desde el lado alto ni sale de ella hacia el lado bajo.
- La rampa sobre la coronación se aplica rebajando los niveles pedidos, desde el muro y solo por celdas contiguas del área que la superan. No se aplica si el lado bajo del muro queda también por encima de la coronación (muro enterrado).
- Talud que no cabe en el área o pide más de `ancho_talud_max_m`: motivo `BatterDoesNotLand`.
- «Vecina del lado alto» son las vecinas, también en diagonal, hacia el lado alto que no sean celdas de muro. Ahí vale cualquier corte, como dice CA-48 (e), aunque no baje de la coronación.
- El talud de un corte también cuenta: si baja por debajo de la base junto a un muro, el encargo se rechaza.
- Solo protegen su apoyo los muros terminados.

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md
- Desbloquea: historia 012-3 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/World/Terraforming/` (7) y `WallSupportTests.cs`
1. La comprobación de pendiente (`SlopeCheck.cs`) sigue sin conocer los muros (pendiente de la 012-1): un encargo que corta la celda del muro y rellena el lado alto se rechaza con `SlopeTooSteep` — Consecuencia: el jugador no puede encargar un muro suelto con relleno detrás — Propuesta: deuda; arreglarlo pide un octavo archivo (se consulta antes).
2. `WallPlan` (`Walls.cs`) mide un muro nuevo sobre uno terminado desde la superficie y no desde la coronación (D62) — Consecuencia: se cobra dos veces la cara que ya existe — Propuesta: deuda (disparador: historia 012-3, que toca el material del muro); queda fuera de los 7 archivos.
3. Un muro sin terminar no protege su apoyo: otro encargo sin celdas comunes puede cortar a su lado — Consecuencia: el muro se termina sin la tierra que sostenía — Propuesta: deuda (disparador: historia 025, revalidación).
4. Cada tramo aplicado recorre todos los tramos para hallar los muros terminados — Consecuencia: posible coste cuadrático en encargos grandes — Propuesta: medir con SimCli.
5. La cota efectiva solo se recalcula al aplicar un tramo — Consecuencia: otra vía que cambie la superficie (extracción, historias 019 y 020) dejaría la subida antigua — Propuesta: deuda (disparador: historia 020).
