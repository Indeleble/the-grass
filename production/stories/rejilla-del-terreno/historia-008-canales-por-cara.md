# Historia 008: Canales por cara, ocupación y bloqueo de columna

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D4 y sus notas del 2026-12-03
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-ohid-001, TR-ohid-002, TR-agua-015 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado); ADR-0020 D1 y D2 (aprobado)
**Resumen del ADR**: los canales son filas dispersas por índice de cara; la cara con acequia ocupa la celda de menor cota y la columna bloqueada se deriva, no se guarda.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la fila de cara lleva ancho nominal (cm), solera (0,1 mm), largo (mm), apertura (milésimas) y marca de conducto; hay canal mientras existe la fila.
- Prohibido: guardar la columna bloqueada como capa.
- Límite: sin impacto.

## Criterios de aceptación
- [ ] GIVEN una cara con canal puesta por el editor WHEN se lee THEN devuelve sus cinco campos, la cara entra en las caras cambiadas y quitar la fila publica un borrado.
- [ ] GIVEN una cara con canal entre dos celdas de distinta cota WHEN se aplica THEN la ocupada es la de menor cota y, con cota igual, la de menor índice.
- [ ] GIVEN alguna de las cuatro caras de una celda con canal WHEN se pregunta `IsColumnLocked` THEN es sí, también con apertura 0, y excavar esa celda se rechaza.
- [ ] «Reconstruido = incremental» para la ocupación y el bloqueo de columna tras altas y bajas en cualquier orden.
- [ ] Rendimiento: sin impacto esperado.

## Notas de implementación
- `ChannelEdits` va por índice de cara: (cara, ancho, solera, largo, apertura, conducto).
- El significado de la acequia (compuertas, estado de la obra) es de obras hidráulicas.

## Fuera de alcance
- Núcleo del agua y formato del búfer de la GPU.

## Archivos
- src/Simulation/World/Terrain/FaceChannelRow.cs
- src/Simulation/World/Terrain/FaceChannels.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/FaceChannelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~FaceChannelTests`, con solo las firmas:
```
Con error! - Con error: 26, Superado: 0, Total: 26
System.NotImplementedException : at TerrainEdit.ChannelPlacement(ReadOnlyMemory`1 channels)
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 006
- Desbloquea: historias 010 y 011; obras hidráulicas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
