# Historia 023a: Puerto y tope por fotograma de las teselas de camino

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r282-render-023a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
Parte 1 de 3 de la [023](historia-023-pintar-los-caminos-en-el-valle.md): la interfaz por la que una tesela de distancias llega al terreno dibujado, quién reparte las subidas por fotograma y los datos de dibujo. Sin Godot.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D7; ADR-0007 (estado: aprobado), punto 11; ADR-0011 (estado: aprobado)
**Resumen del ADR**: el campo de distancias se sube por teselas, solo las marcadas y con tope por fotograma; colores, patrones y topes salen de datos de presentación.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Presentation y Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tope por fotograma; ninguna tesela marcada se descarta.
- Prohibido: parámetros de presentación en el código.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H023a-: `IRoadFieldTarget` ofrece escribir la tesela de un trozo de vista, quitarla y confirmar lo escrito en el fotograma; se prueba con un doble.
- [x] CA-H023a- (antes CA-H023-4): con más teselas marcadas que el tope, cada fotograma se suben como mucho las del tope y las demás en los siguientes, hasta subirlas todas; solo se suben las que `RoadFieldTracker` marcó.
- [x] CA-H023a-: una tesela que se queda sin camino llega al destino como quitada; una tesela que vuelve a cambiar mientras espera sube una vez, con su versión más nueva.
- [x] CA-H023a-: un fotograma sin teselas marcadas no llama al destino ni asigna memoria.
- [x] CA-H023a- (antes CA-H023-5, los datos): color de camino construido, color de camino en obra, paso de la trama, ancho del borde y tope de teselas por fotograma se cargan de `data/game/terrain_view/`; un valor ausente, no positivo o un color mal escrito hace fallar la carga nombrándolo, y el hash de `data/` no cambia. `[PREGUNTA: aplicada la recomendada: tope inicial de 2 teselas por fotograma, el provisional de ADR-0017 D7]`

## Notas de implementación
- Misma forma que `TerrainUploadPump` e `ITerrainUploadTarget` (017): la lógica del reparto en `Presentation`, probada sin Godot.
- Los campos nuevos del esquema se anotan con su migración en el informe (regla de `data/`).

## Fuera de alcance
- Adaptador y sombreador (023b), conectar la red de la partida (023c), generar las teselas (022).

## Archivos
- src/Presentation/View/IRoadFieldTarget.cs (nuevo)
- src/Presentation/View/RoadFieldUploadPump.cs (nuevo)
- src/Content/TerrainViewBinding.cs
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json

5 archivos de producción, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadFieldUploadPumpTests|FullyQualifiedName~TerrainViewDataTests"`): los 6 de `RoadFieldUploadPumpTests` fallan con `System.NotImplementedException` (firmas vacías de `RoadFieldUploadPump`); los de `TerrainViewDataTests` de datos de camino fallan por aserción: `Assert.Single() Failure: The collection contained 4 items` (el esquema actual rechaza los campos `road_*` nuevos) y `BaseData_TerrainView_HasTheRoadDrawing` espera `RoadTilesPerFrameMax == 2` y recibe 0.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` — Presentation 1621 pasan, Simulation 8573 pasan, 0 fallan; lentas `Category=Slow&FullyQualifiedName~Content` 371 pasan; build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. Sin batería completa, soak ni captura (hash de estado `b8dd4e089ab7259d` intacto; solo cambia `data_hash`).

## Decisiones propias y datos
- Campos nuevos obligatorios en `terrain_view` (`road_built_colour` `#8a847a`, `road_in_works_colour` `#b89a5c`, `road_pattern_step_mm` 1000, `road_edge_width_mm` 150, `road_tiles_per_frame_max` 2) **sin subir `schema_version` ni migración**, como 022 y 019c. Los valores de color, paso y borde son provisionales de presentación (la 023b los ajusta a la vista). `[PREGUNTA: aplicada la recomendada: tope 2, el provisional de ADR-0017 D7]`.
- Orden de subida: FIFO por orden de marcado (el tracker marca en orden ascendente), sin foco de cámara; la tesela se genera al subir con las secciones de ese fotograma, así que una que espera sube con su versión más nueva. `[PREGUNTA: aplicada la recomendada: FIFO; foco de cámara, si hace falta, en otra historia]`.
- Quitar = `Generate` devuelve null → `RemoveTile`.

## Revisión de código
Una pasada, tras `comprobar-premisas.ps1` y la batería rápida. Veredicto: aprobada.
- Arquitectura: `Presentation` sin Godot; datos de dibujo y tope en `data/`, sin literales de diseño en el código.
- 0 B por fotograma sin marcas: cola y banderas preasignadas; el test lo mide.
- Sin defectos. Sugerencia menor (no bloquea): `Mark` no valida el rango del índice porque solo lo llama el tracker, que ya lo acota; si otro origen marcara, validar en la frontera.

## Dependencias
- Depende de: [022](historia-022-campo-de-distancias-de-los-caminos.md). No depende de la escena ni del sombreador.
- Comparte `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs` con 019c, 022 y 028a: en serie.
- Desbloquea: [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 023b)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min); 028b-2 y 031 quedan Implementada (p99 de subida por encima de 2 ms; arreglo decidido: repartir entre fotogramas). Limites de 019c (60 Hz, 25 ms) y medida en el editor confirmados por el usuario el 2026-12-18.
