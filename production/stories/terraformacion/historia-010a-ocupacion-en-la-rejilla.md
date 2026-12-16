# Historia 010a: Ocupación de celdas por entidad en la rejilla

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r97-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010 (D51, `production/informes/decisiones-2026-12-12.md`).
**Condición previa**: reclamar solo sus cuatro archivos y el de test, no la carpeta `World/Terrain/` entera (montaje 030 trabaja en `InitialTerrain.cs`).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5 (un acopio corta el paso mientras guarde algo)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): ninguna directa; es la base de la 010b
**Requisitos**: TR-terra-002
**ADR**: ADR-0008 (estado: aprobado), D8 y D9; ADR-0003 (estado: aprobado), D6
**Resumen del ADR**: la rejilla es la única que escribe la ocupación, a través de `ITerrainEditor`; la ocupación derivada de entidades no se guarda ni entra en el hash.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la edición se rechaza o se aplica entera, con las celdas recorridas por índice (ADR-0008 D7).
- Prohibido: exponer el arreglo de ocupación con escritura; meter en el guardado la ocupación derivada de entidades.
- Límite: sin recorridos del mapa.
**Comprobado en el código (2026-12-13)**: `CellOccupancy` es un `byte` con `NoSowing`, `NoBuilding` y `ChannelCell`; `TerrainEdit` no tiene ediciones de ocupación; `TerrainGrid.SetChannelBit` ya respeta los demás bits y `TerrainChangeRecorder.OccupancyChanged` ya existe.

## Criterios de aceptación
- [x] GIVEN unas celdas libres WHEN se aplica la edición que las cierra al paso THEN cada una tiene el bit nuevo (`NoWalking`, propuesto al glosario) y conserva los demás; WHEN se aplica la que las abre THEN lo pierden y conservan los demás. — `Apply_AClosure_AddsNoWalkingAndKeepsTheOtherBits`, `Apply_AnOpening_RemovesOnlyNoWalking`
- [x] Una celda fuera del mapa o repetida rechaza la edición entera (`OffMap`, `RepeatedCell`), sin cambiar nada. — `CanApply_ACellOffTheMap_RefusesTheWholeEdit`, `CanApply_ARepeatedCell_RefusesTheWholeEdit`
- [x] El bit de acequia (`ChannelCell`) no se puede poner ni quitar con esta edición: solo lo deriva la rejilla de sus canales. — `Apply_ClosingAndOpening_LeavesTheChannelBitAsTheChannelsPutIt`
- [x] Las celdas que cambian quedan anotadas en el grupo de ocupación del paso; aplicar dos veces la misma edición no anota la segunda. — `Apply_AClosure_NotesOnlyTheOccupancyOfItsChunk`, `Apply_TheSameEditTwice_NotesNothingTheSecondTime`

## Notas de implementación
- El bit es «no se puede recorrer», sin mención a acopios: lo usan también otras entidades (ADR-0008 D6).
- Quién comparte una celda con quién lo decide el dueño de las entidades; la rejilla no lleva contador.
- La reconstrucción al cargar es de la historia del guardado (022): la de terraformación 010b expone qué celdas deben estar cerradas.

## Fuera de alcance
- Acopios (010b). Lectura del bit por las rutas y por los caminos.

## Archivos
- src/Simulation/World/Terrain/CellOccupancy.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- tests/Simulation.Tests/World/Terrain/OccupancyEditTests.cs (nuevo)

4 archivos de 6, sin contar el de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~OccupancyEditTests"` → `Con error: 8, Superado: 0, Total: 8`.
`System.NotImplementedException ... at TerrainEdit.CloseToWalking` (los 8 tests: cierre, apertura, fuera del mapa ×2, celda repetida, bit de acequia, marcas y repetición).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "Category!=Slow"` → Simulation 7023 y Presentation 1186 superados, 0 fallan. `World/Terrain` no tiene pruebas lentas. Build sin warnings; `dotnet format --verify-no-changes` correcto. Sin soak; la ocupación derivada no se guarda ni entra en el hash.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Dos ediciones con nombre, `TerrainEdit.CloseToWalking` y `OpenToWalking` (celdas en `OccupancyCells`), sin edición genérica de bits: así `ChannelCell` no se puede tocar (`TerrainEdit`).
- [PREGUNTA: aplicada la recomendada] `NoWalking` = 8 (`CellOccupancy`); pendiente de añadir al glosario de identificadores (sesión principal).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: `CellOccupancy.cs`, `TerrainEdit.cs`, `TerrainEditor.cs`, `TerrainGrid.cs`. Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: production/stories/rejilla-del-terreno/historia-009-entidades-sobre-la-rejilla.md (hecha)
- Desbloquea: historia 010b de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
