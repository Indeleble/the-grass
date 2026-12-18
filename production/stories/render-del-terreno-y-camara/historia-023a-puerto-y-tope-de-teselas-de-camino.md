# Historia 023a: Puerto y tope por fotograma de las teselas de camino

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (022 Hecha el 2026-12-18; 019c integrada). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios comprobables, ADR y especificación aprobados, 5 archivos de producción recontados (`TerrainUploadPump` existe como modelo en `src/Presentation/View/`). Solo P-V (ya en uso, sin concesión nueva en D127–D130 `[PREGUNTA: aplicada la recomendada: vigente]`). Sin hash montado ni soak ni captura. Pasa a Lista al integrarse la 022
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-023a-puerto-y-tope-de-teselas-de-camino
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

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
- [ ] CA-H023a-1: `IRoadFieldTarget` ofrece escribir la tesela de un trozo de vista, quitarla y confirmar lo escrito en el fotograma; se prueba con un doble.
- [ ] CA-H023a-2 (antes CA-H023-4): con más teselas marcadas que el tope, cada fotograma se suben como mucho las del tope y las demás en los siguientes, hasta subirlas todas; solo se suben las que `RoadFieldTracker` marcó.
- [ ] CA-H023a-3: una tesela que se queda sin camino llega al destino como quitada; una tesela que vuelve a cambiar mientras espera sube una vez, con su versión más nueva.
- [ ] CA-H023a-4: un fotograma sin teselas marcadas no llama al destino ni asigna memoria.
- [ ] CA-H023a-5 (antes CA-H023-5, los datos): color de camino construido, color de camino en obra, paso de la trama, ancho del borde y tope de teselas por fotograma se cargan de `data/game/terrain_view/`; un valor ausente, no positivo o un color mal escrito hace fallar la carga nombrándolo, y el hash de `data/` no cambia. `[PREGUNTA: aplicada la recomendada: tope inicial de 2 teselas por fotograma, el provisional de ADR-0017 D7]`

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [022](historia-022-campo-de-distancias-de-los-caminos.md). No depende de la escena ni del sombreador.
- Comparte `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs` con 019c, 022 y 028a: en serie.
- Desbloquea: [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 023b)
- [ ] /revisar-codigo aprobado.
