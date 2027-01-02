# Historia 045: La tierra no tapa el tablero de la pasarela

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: capturas 2027-01-01
> **Estado**: Hecha (2027-01-02)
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
- [x] CA-H045-1: test antes: en todo el ancho del tablero y su primera celda, la cara superior dibujada queda al menos 9 mm sobre el suelo tal como se dibuja (hoy falla con 0 mm). Test: `FootbridgeAsDrawnTests.OverTheFirstCellOfEachEnd_TheTopOfTheDeckShowsOverTheGroundAsDrawn`.
- [x] CA-H045-2: la subida es un parámetro de `data/` (10 mm), suma a tablero y pilares, y no cambia la simulación ni el hash. Tests: `FootbridgeMeshTests.Of_AShapeWithALift_…` y `TerrainViewFootbridgeTests` (dato de presentación, fuera del hash).
- [ ] CA-H045-3: captura de las esquinas de 11-d y 11-f girando la cámara a unos 15 y 40 m, y la de 07 a su distancia, revisada por el usuario. Si en ladera y a más de 104 m sigue tapada, es el detalle por distancia: se anota y se para. **Pendiente: la captura la hace la sesión principal y la revisa el usuario.**

## Fuera de alcance
El escalón en ladera (lo lleva otra sesión). No cambia la cota del tablero ni de la rampa.

## Archivos (5 de producción)
- `src/Presentation/View/FootbridgeMesh.cs` y `src/Game/Valley/ValleyStructures.cs`
- `src/Content/TerrainViewBinding.cs`
- `data/game/terrain_view/terrain_view.jsonc` y `terrain_view.schema.json`

Tests: además de los citados, se ajustan `FootbridgeSightTests`, `SessionFootbridgeRemovalTests`, `TerrainViewDugTests` y `size-baseline.txt` (dos métodos de `TerrainViewBinding` quedan más cortos). `data/game/terrain_view/` pasa al esquema 9, con migración desde el 8.

`FootbridgeAsDrawnTests` mide con tolerancias de 0,05 y 0,08 m: el escalón se mide descontando la subida.

## Dependencias
- 042b (Implementada). En serie con lo que toque `Terrain3DView.cs` o `data/game/terrain_view/`.

## Evidencias
**Fallo inicial** (`dotnet test` filtrado, con las firmas y la subida a 0):
- `FootbridgeAsDrawnTests.OverTheFirstCellOfEachEnd_TheTopOfTheDeckShowsOverTheGroundAsDrawn`: «16 faults … the deck is only 0,0000 m over the drawn ground» (entre -0,0002 y 0,0089 m al 26 %).
- `FootbridgeMeshTests.Of_AShapeWithALift_RaisesTheDeckAndTheHeadsOfItsPillarsByIt`: la caja llega a `<19. 2. 21,5>` y no a 2,01.
- `TerrainViewFootbridgeTests` (falta la clave y la versión 9 en `data/`).
**Verde final** (commit de la rama tras el de la línea base):
- `dotnet build TheGrass.sln`: 0 avisos. `dotnet format --verify-no-changes`: limpio (incluye el aviso previo de `FootbridgeAccessTests.Hillside.cs:146`, en commit aparte).
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 4227/4227; Simulation 12754 con 1 fallo (línea base de tamaños), corregido y repetido `CodeSizeTests` 46/46.
- Lentas de `Content` en Release: 382/382. Sin lentas de simulación ni hash: el dato es solo de presentación (`sesiones.md`).

## Revisión de código
Autorrevisión de la sesión (2027-01-01); falta la revisión independiente antes de integrar.
- Sin defectos hallados. La subida entra solo por `DeckTopM` (`src/Presentation/View/FootbridgeMesh.cs`), así que suben tablero y cabeza de pilares; el grosor no cambia.
- `RoadEditSight` sigue usando la cota de los nodos para marcas y puntería: 10 mm de diferencia, sin efecto visible.
- Decisión propia: el esquema exige una subida de 1 mm como mínimo, como las demás medidas de la pasarela.
- Deuda: ninguna EXACTA; ningún disparador de CARPETA cumplido.

**Capturas (2027-01-01):** ninguna esquina tapada a 16, 40, 75 ni 120 m (`evidencias/caminos-045/`). Pendiente de que las vea el usuario. Aparte: rendija fina en el extremo (la lleva la 046) y sombra a rayas bajo el tablero a unos 75 m (sin historia; se anota en hallazgos al hacer la revisión visual).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Captura de caminos 046 aceptada por el usuario (2027-01-02) como estado actual de las pasarelas; el canto queda en 042d
