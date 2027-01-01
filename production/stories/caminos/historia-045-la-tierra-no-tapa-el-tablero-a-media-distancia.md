# Historia 045: La tierra no tapa el tablero de la pasarela

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: capturas 2027-01-01
> **Estado**: En curso
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4 y D5; ADR-0017 (aprobado)
> **Cambia la simulación**: no
> **Versión del manifiesto**: 2026-12-12b
> **Rama**: `sesion/r1369-pasarelas-045`
> **Última actualización**: 2027-01-01

## Contexto
La tierra tapa una esquina del tablero, en llano y en ladera, de cerca y a media distancia (capturas 07, 11-d, 11-e y 11-f de `production/informes/evidencias/caminos-043/`).

**Causa** (`production/informes/diagnostico/esquina-pasarela-2027-01-01.md`, comprobada con cuentas y no en el juego): junto al extremo, la tierra y la cara superior del tablero están en el mismo plano (0 mm) y la tarjeta gráfica elige según la cámara. Con el tablero 2 mm más alto no se tapa en ninguna de las cámaras simuladas.

## Criterios de aceptación
- [ ] CA-H045-1: test antes: en todo el ancho del tablero y su primera celda, la cara superior dibujada queda al menos 9 mm sobre el suelo tal como se dibuja (hoy falla con 0 mm).
- [ ] CA-H045-2: la subida es un parámetro de `data/` (10 mm), suma a tablero y pilares, y no cambia la simulación ni el hash.
- [ ] CA-H045-3: captura de las esquinas de 11-d y 11-f girando la cámara a unos 15 y 40 m, y la de 07 a su distancia, revisada por el usuario. Si en ladera y a más de 104 m sigue tapada, es el detalle por distancia: se anota y se para.

## Fuera de alcance
El escalón en ladera (lo lleva otra sesión). No cambia la cota del tablero ni de la rampa.

## Archivos (5 de producción)
- `src/Presentation/View/FootbridgeMesh.cs` y `src/Game/Valley/ValleyStructures.cs`
- `src/Content/TerrainViewBinding.cs`
- `data/game/terrain_view/terrain_view.jsonc` y `terrain_view.schema.json`

`FootbridgeAsDrawnTests` mide con tolerancias de 0,05 y 0,08 m: el escalón se mide descontando la subida.

## Dependencias
- 042b (Implementada). En serie con lo que toque `Terrain3DView.cs` o `data/game/terrain_view/`.

## Evidencias
**Fallo inicial** (`dotnet test` filtrado, con las firmas y la subida a 0):
- `FootbridgeAsDrawnTests.OverTheFirstCellOfEachEnd_TheTopOfTheDeckShowsOverTheGroundAsDrawn`: «16 faults … the deck is only 0,0000 m over the drawn ground» (entre -0,0002 y 0,0089 m al 26 %).
- `FootbridgeMeshTests.Of_AShapeWithALift_RaisesTheDeckAndTheHeadsOfItsPillarsByIt`: la caja llega a `<19. 2. 21,5>` y no a 2,01.
- `TerrainViewFootbridgeTests` (falta la clave y la versión 9 en `data/`).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
