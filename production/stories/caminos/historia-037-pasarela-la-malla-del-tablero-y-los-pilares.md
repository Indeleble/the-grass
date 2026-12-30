# Historia 037: Pasarela: la malla del tablero y de los pilares

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: la «historia de la malla» que faltaba (`plan-mvp-2026-12-24.md`, punto 10).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 y «Requisitos visuales» · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [x] De la red publicada salen, para cada tramo de pasarela construido, los vértices y triángulos del tablero: su eje y ancho, con la cota en rampa recta entre las de sus nodos, y un grosor. `Of_ABuiltFootbridge_...`, `Of_AFootbridgeBetweenNodesOfTwoHeights_RampsAlongItsAxis`.
- [x] Un prisma por pilar publicado, desde el terreno de su punto hasta la cara inferior del tablero; si no hay altura (tablero a ras), no hay prisma. `Of_AFootbridgeWithPillars_...`, `Of_APillarWithNoHeight_RaisesNoPrism`.
- [x] Un tramo que no es pasarela, o que no está construido, no da malla. La misma publicación da la misma malla. `Of_ARoadOnTheGroundOrAFootbridgeNotBuilt_HasNoMesh`, `Of_TheSamePublication_GivesTheSameMesh`.
- [x] Grosor del tablero, lado del pilar y color salen de `data/game/terrain_view/`, con esquema. `TerrainViewFootbridgeTests`.
- [ ] **Pendiente:** captura de la malla puesta en el valle (historia 038; aquí no hay escena que la dibuje).

## [PREGUNTA: aplicada la recomendada]
Sin barandilla ni textura; tablero de 0,15 m, pilar de 0,2 m, color madera. Solo tramos construidos (con obra al instante no se ve diferencia).

## Archivos (4)
`src/Presentation/View/FootbridgeMesh.cs` (nuevo), `data/game/terrain_view/terrain_view.jsonc`, `terrain_view.schema.json`, `src/Content/TerrainViewBinding.cs` (`TerrainViewRules.cs` no hizo falta). Tests: `FootbridgeMeshTests`, `TerrainViewFootbridgeTests`, `ArchitectureTests` (la vista puede nombrar `FootbridgePier`, un valor publicado).

**Esquema:** `terrain_view` pasa a la versión 4, con migración desde la 3 (valores del juego base).

## Para la 038
`FootbridgeMesh.Of(red publicada, id del tipo pasarela, FootbridgeShape, altura del terreno)`; los triángulos van en sentido horario vistos desde fuera, como toma Godot la cara delantera. El color está en `TerrainView.Footbridge.Colour`.

## Decisiones propias
- Se dibujan los estados Construido y Cortado.
- Color `#8b6b45`, provisional hasta la captura de la 038.
- En los quiebros el ancho se mantiene a inglete; el pilar es un cuadrado orientado con el eje.
- La cabeza del pilar sigue la rampa (cada lado, con la cota de su distancia); el pie es plano, en la esquina de terreno más baja. No hay pilar si su lado más bajo del tablero no queda sobre ese pie (revisión previa, H2).
- Los pilares de los extremos sobresalen medio lado (0,1 m) del final del tablero: a mirar en la captura de la 038.
- `Presentation` no referencia `Content`: la malla recibe su propio `FootbridgeShape`.

## Dependencias
029c-2 (pilares publicados), 029d-1 (saber qué tipo es pasarela). No usa `HeightOnStrip` ni `VertexHeights`: no dispara geometría 026.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (con solo las firmas):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~FootbridgeMeshTests" -m:1`: fallan todos, `NotImplementedException` en `FootbridgeMesh.Of`.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerrainViewFootbridgeTests" -m:1`: 8 de 8; `Assert.Equal() ... Actual: FootbridgeView { DeckThicknessMm = 0, PierSideMm = 0, ... }` y `Assert.Throws() Failure: No exception was thrown`.

**Verde final** (2026-12-28): `FootbridgeMeshTests` 8/8, `TerrainView*` 84/84; batería, lentas y hash como en la [010d-1](historia-010d-1-pasarela-construir-sin-tocar-el-terreno.md).

**Arreglos de la revisión previa** (H1, H2; vía corta): fallo inicial 7 de 10 (`Assert.Equal() Failure` con el volumen de signo contrario, y `Assert.Contains() Failure` en los dos tests de pilar en rampa y en talud); verde `FootbridgeMeshTests` 10/10.

## Revisión de código
Autorrevisión de la sesión (2026-12-28): sin defectos conocidos; falta la revisión previa a la integración. La forma de la malla solo está comprobada por volumen y vértices, no a la vista (038).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 038)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
