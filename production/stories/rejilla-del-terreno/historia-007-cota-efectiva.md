# Historia 007: Subidas de cota y cota efectiva

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D6 y D7
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-terra-002, TR-terra-006 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0008 — Rejilla del terreno (estado: aprobado)
**Resumen del ADR**: la cota efectiva es la superficie más la subida del obstáculo, guardada en una tabla dispersa que solo escriben los manejadores a través de `ITerrainEditor`.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tablas de clave natural ordenadas; la rejilla cambia solo en la fase 1.
- Prohibido: obstáculos como muro infinito.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN una celda sin subida WHEN se lee `Effective` THEN es igual a `Surface`. (`Effective_ACellWithoutARise_IsItsSurface`)
- [x] GIVEN una subida de 30 000 u aplicada por el editor WHEN se lee THEN `Effective` es superficie + 30 000 u, la superficie no cambia y la celda entra en el conjunto de cambios. (`Apply_ARise_LiftsTheEffectiveElevationAndNotTheSurface`)
- [x] GIVEN esa subida quitada WHEN se lee THEN la celda vuelve a su cota y la fila desaparece. (`Apply_ARiseOfZero_RemovesTheRowAndPublishesTheCell`)
- [x] Rendimiento: sin impacto esperado — búsqueda binaria.

## Notas de implementación
- Los edificios y muros que piden las subidas son de sus épicas.
- La etapa de estos comandos es `General`, después de los de `Terrain`.

## Fuera de alcance
- Historia 008: canales y ocupación.

## Archivos
- src/Simulation/World/Terrain/ObstacleRiseRow.cs
- src/Simulation/World/Terrain/TerrainEdit.cs
- src/Simulation/World/Terrain/TerrainEditor.cs
- src/Simulation/World/Terrain/TerrainGrid.cs
- src/Simulation/World/Terrain/ITerrainReader.cs
- tests/Simulation.Tests/World/Terrain/ObstacleRiseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/World/Terrain/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ObstacleRiseTests`, con solo las firmas:
```
Con error! - Con error: 14, Superado: 0, Total: 14
System.NotImplementedException : at TerrainEdit.ObstacleRise(ReadOnlyMemory`1 cells)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 5346 + 627 superados; 1 fallo ajeno de tiempo (`KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget`, con otras sesiones cargando la máquina), que repetido solo pasa. Build sin warnings; `dotnet format --verify-no-changes` limpio.
**Commits**: test `4e7922ee` → feat (siguiente en la rama). Sin refactor.
**Desviaciones**: soak aplazado (no existe SimCli). Implementada por la propia sesión, sin agente. Además de los archivos listados cambia `TerrainChangeRecorder.cs` (para anotar la subida): 6 de producción.
**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] La edición fija la subida con la que queda la celda (no suma); 0 quita la fila (`TerrainEdit.ObstacleRise`). Dos entidades sobre la misma celda se pisan: decidir quién gana es de sus épicas.
- [PREGUNTA: aplicada la recomendada] La celda de una acequia admite subida; quién puede construir ahí lo valida el dueño del obstáculo.
- [PREGUNTA: aplicada la recomendada] Subida negativa se rechaza (`RiseNegative`); una subida que no cambia nada no se publica.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión de la misma sesión (sin contexto limpio ni especialista) · Archivos: `ObstacleRiseRow`, `TerrainEdit`, `TerrainEditor`, `TerrainGrid`, `ITerrainReader`, `TerrainChangeRecorder`
1. La tabla inserta y borra fila a fila (n·m en una edición larga de muros). — Consecuencia: un tramo de muchas subidas con muchas ya puestas podría notarse. — Propuesta: deuda (disparador: la primera orden que suba cientos de celdas a la vez).
2. La etapa `General` de los comandos de subida no la comprueba nadie todavía: no hay comandos. — Consecuencia: ninguna hoy. — Propuesta: descartar (lo fijan las historias de edificios y muros).

## Dependencias
- Depende de: historia 006
- Desbloquea: historias 010 y 011; épica del agua

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado mientras no exista SimCli, anotado como desviación).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 4 de 4 · **Desviaciones**: soak aplazado (no existe SimCli); `TerrainChangeRecorder.cs` además de la lista (6 de producción) · **Evidencias**: `ObstacleRiseTests`; test `4e7922ee` antes que feat `2d448895`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-346

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
