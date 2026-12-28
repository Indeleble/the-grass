# Historia 037: Pasarela: la malla del tablero y de los pilares

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1080-pasarela-obra
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: la «historia de la malla» que faltaba (`plan-mvp-2026-12-24.md`, punto 10).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 y «Requisitos visuales» · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] De la red publicada salen, para cada tramo de pasarela construido, los vértices y triángulos del tablero: su eje y ancho, con la cota en rampa recta entre las de sus nodos, y un grosor.
- [ ] Un prisma por pilar publicado, desde el terreno de su punto hasta la cara inferior del tablero; si no hay altura (tablero a ras), no hay prisma.
- [ ] Un tramo que no es pasarela, o que no está construido, no da malla. La misma publicación da la misma malla.
- [ ] Grosor del tablero, lado del pilar y color salen de `data/game/terrain_view/`, con esquema.

## [PREGUNTA: aplicada la recomendada]
Sin barandilla ni textura; tablero de 0,15 m, pilar de 0,2 m, color madera. Solo tramos construidos (con obra al instante no se ve diferencia).

## Archivos (5)
`src/Presentation/View/FootbridgeMesh.cs` (nuevo), `data/game/terrain_view/terrain_view.jsonc`, `terrain_view.schema.json`, `src/Content/TerrainViewRules.cs`, `TerrainViewBinding.cs`.

## Dependencias
029c-2 (pilares publicados), 029d-1 (saber qué tipo es pasarela). No usa `HeightOnStrip` ni `VertexHeights`: no dispara geometría 026.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (con solo las firmas):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~FootbridgeMeshTests" -m:1`: fallan todos, `NotImplementedException` en `FootbridgeMesh.Of`.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewFootbridgeTests" -m:1`: 8 de 8; `Assert.Equal() ... Actual: FootbridgeView { DeckThicknessMm = 0, PierSideMm = 0, ... }` y `Assert.Throws() Failure: No exception was thrown`.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 038)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
