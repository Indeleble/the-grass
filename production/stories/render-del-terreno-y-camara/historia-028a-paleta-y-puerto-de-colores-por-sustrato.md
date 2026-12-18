# Historia 028a: Colores por sustrato: paleta y puerto

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r220-render-028a-paleta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
La 020 exige ver «colores por sustrato distinguibles», y ninguna historia los pinta: el material de la 016 es un color liso. Los datos ya existen (015b: un color por sustrato en `data/game/terrain_view/`) y la simulación ya publica el sustrato a la vista de cada celda (001: capa `TerrainViewLayers.Substrate`, un `byte` por celda, por trozos). Esta historia es el puerto: de ese `byte` a un bloque de colores listo para subir, sin Godot. Lo pinta la [028b](historia-028b-pintar-los-colores-por-sustrato.md).

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: los criterios de abajo, sacados de ADR-0017 D2 y D3
**Requisitos**: TR-render-001, TR-render-002, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D2 (capas que consume) y D3 (pintura del terreno, P6); ADR-0010 (estado: aprobado), D4
**Resumen del ADR**: el sustrato visible de la columna superficial se sube con el mismo trozo; en greybox, un color por sustrato, de los datos de presentación.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0010 2026-12-01
**Ensamblado**: Presentation, Simulation (una lectura) y Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se lee de la réplica (`ViewMirror`); los dos topes de subida por fotograma se mantienen.
- Prohibido: colores en el código; leer la rejilla de trabajo; calcular qué sustrato está a la vista (lo decide `TerrainPublisher`).
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99); sin asignaciones por fotograma.

## Criterios de aceptación
- [x] CA-H028a-1: `GameSession` expone, de solo lectura, los IDs de texto de sustrato en el orden al que apuntan los `byte` publicados. Test con una partida nueva y con una cargada. `[PREGUNTA: aplicada la recomendada: propiedad pública de solo lectura en GameSession; la alternativa, deducir el orden del contenido, puede no valer en una partida cargada]`
- [x] CA-H028a-2: `SubstratePalette` se construye con esos IDs y los colores de `TerrainView.SubstrateColours`, y da el color de cada `byte`; un ID sin color hace fallar la construcción nombrándolo; con los mismos IDs en otro orden, cada sustrato conserva su color.
- [x] CA-H028a-3: un trozo de la capa de sustrato marca sucio ese trozo en `TerrainUploadPump` aunque su relieve no haya cambiado; si cambian las dos capas en el mismo paso, el trozo cuenta una sola vez contra los topes.
- [x] CA-H028a-4: al subir un trozo, `TerrainUploadPump` entrega a `ITerrainColourTarget` sus 16 × 16 colores, fila por fila, leídos de la réplica en el momento de subir (un trozo que esperó sube con su versión más nueva). Sin destino de colores, la bomba se comporta como hoy y sus tests actuales siguen en verde.
- [x] CA-H028a-5: un sustrato con dos colores en `terrain_view.jsonc` hace fallar la carga nombrándolo (punto 1 de la revisión de la 015b, cuyo disparador es esta historia).
- [x] CA-H028a-6: Determinismo: la lectura nueva no cambia el hash del estado.

## Notas de implementación
- Puerto primero: `ITerrainColourTarget` es una interfaz aparte de `ITerrainUploadTarget`, para que esta historia compile sin tocar `Terrain3DView` y se pruebe con un doble.
- Comprobar cómo trata `TerrainUploadPump` los trozos que cubren más de una región (D125) antes de añadir la segunda capa.

## Fuera de alcance
- Escribir el mapa de color de Terrain3D y el sombreador (028b). Texturas, mezclas y canales de pintura (arte). Color del margen y del faldón (020).

## Archivos
- src/Simulation/Session/GameSession.cs
- src/Presentation/View/SubstratePalette.cs (nuevo)
- src/Presentation/View/ITerrainColourTarget.cs (nuevo)
- src/Presentation/View/TerrainUploadPump.cs
- src/Content/TerrainViewRules.cs

5 archivos de producción, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~SubstratePaletteTests|FullyQualifiedName~TerrainUploadPumpColourTests|FullyQualifiedName~SessionSubstrateIdsTests|FullyQualifiedName~TerrainViewDataTests" -m:1`, con firmas que compilan: Presentation 11 fallan de 13 y Simulation 3 fallan de 11. Aserciones, una por criterio:
- CA-1 `SessionSubstrateIdsTests.SubstrateIds_OfANewGame_AreThoseOfItsTerrainInOrder` (y la cargada): `Assert.Equal() Failure: Collections differ` · `Expected: ["substrate.sand", "substrate.earth", "substrate.clay"]` · `Actual: []`
- CA-2 `SubstratePaletteTests.ColourOf_EachByte_IsTheColourOfTheIdAtThatPlace`: `Expected: [{1,2,3}, {4,5,6}, {7,8,9}]` · `Actual: [{0,0,0}, {0,0,0}, {0,0,0}]`; `Constructor_AnIdWithoutColour_FailsNamingIt`: `Assert.Throws() Failure: No exception was thrown`
- CA-3 `TerrainUploadPumpColourTests.UploadFrame_ASubstrateChunkWithoutAReliefChange_UploadsThatChunk`: `Expected: [5]` · `Actual: []`
- CA-4 `TerrainUploadPumpColourTests.UploadFrame_AChunk_DeliversItsColoursRowByRow`: `Assert.Single() Failure: The collection was empty`
- CA-5 `TerrainViewDataTests.Load_SubstrateWithTwoColours_IsRejectedNamingIt`: `Assert.Throws() Failure: No exception was thrown` · `Expected: typeof(TheGrass.Content.ContentLoadException)`
- CA-6 es de no regresión: pasa antes y después.
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 1470/1470, Simulation 8140/8140.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Session"`: 14/14; con `~Content`: 371/371.
- `dotnet format TheGrass.sln --verify-no-changes` limpio; `tools/comprobar-premisas.ps1` sin hallazgos.
- Tests por criterio: CA-1 y CA-6 `SessionSubstrateIdsTests`; CA-2 `SubstratePaletteTests`; CA-3 y CA-4 `TerrainUploadPumpColourTests` (y `TerrainUploadPumpTests` sin cambios); CA-5 `TerrainViewDataTests.Load_SubstrateWithTwoColours_IsRejectedNamingIt`.
- SimCli `--seed 1 --days 1`: arranca, hash en el paso 360 `f0111ffd7b28c296`; parada ahí por memoria, sin comparar con la linea base. **Soak pendiente de la principal al integrar** (D18: esta sesión no renueva la línea base). No se ha tocado estado, publicación ni `data/`: no se espera cambio de hash.

**Decisiones propias**
- `Presentation` no referencia `Content`: la paleta usa su propio `PaintColour` (en `ITerrainColourTarget.cs`) y el host convierte desde `TerrainColour`.
- La bomba recibe réplica, paleta y destino juntos en `TerrainColourFeed`, por un segundo constructor.
- `ITerrainColourTarget` no tiene commit propio: los colores se hacen visibles con `ITerrainUploadTarget.CommitUploads` del mismo fotograma.
- Todo trozo que sube entrega alturas y colores, lo haya ensuciado una capa u otra.
- D125: la bomba no sabe de regiones ni de margen (lo resuelven `UploadScheduler` y el destino); la segunda capa usa el mismo índice de trozo.

## Dependencias
- Depende de: ninguna abierta (001, 015b y 017 están hechas o implementadas).
- Comparte `TerrainViewRules.cs` y sus datos con 019c, 022 y 023a: en serie.
- Desbloquea: [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 028b)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GameSession.cs, SubstratePalette.cs, ITerrainColourTarget.cs, TerrainUploadPump.cs, TerrainViewRules.cs
1. `TerrainUploader.UploadSnapshot` dibuja la réplica entera con `Build` y vacía la bomba: esos trozos no pasan por `ITerrainColourTarget` — Consecuencia: si la 028b solo conecta el `TerrainColourFeed`, una partida nueva o cargada se ve sin colores hasta que cada trozo cambie — Propuesta: deuda (disparador: 028b, pintar también en `Build`).
2. Un trozo sucio solo por sustrato vuelve a subir también sus alturas — Consecuencia: posible coste de CPU por fotograma sin medir — Propuesta: medir en CA-H028b-6 (p99 de `UploadFrame` con 32 trozos).

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
