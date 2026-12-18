# Historia 016: Terrain3D y adaptador `ITerrainView`

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/render-del-terreno-y-camara-016-adaptador-de-terrain3d
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para añadir la dependencia Terrain3D 1.1.0 (`src/Game/addons/terrain_3d/`) y la carpeta `src/Game/Terrain/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales («Lejos», «Sin saltos de escala»)
**Pruebas**: criterios de validación 1 y 6 de ADR-0017
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D1, D2, D3 y D4
**Resumen del ADR**: Terrain3D detrás de `ITerrainView`; escritura directa en la imagen de la región; sin colisión.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game
**APIs de Godot**: Terrain3D 1.1.0 (`region_size`, `UpdateMaps`), `Image.BlitRect`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; `region.Edited = true`; un `Terrain3DTextureAsset` liso y `ShowCheckered = false`.
- Prohibido: `SetHeight`/`SetColor` píxel a píxel; actualizar todas las regiones en un fotograma de juego; colisión del terreno.
- Límite: construir el mapa de 4 km en ≤ 5 s.

## Criterios de aceptación
- [ ] `ITerrainView` con `Build`, `UploadChunk` y `CommitUploads`, y `Terrain3DView` que la implementa.
- [ ] GIVEN un relieve de prueba THEN se ve, y la altura mostrada en el centro de una celda coincide con la de la réplica (captura).
- [ ] GIVEN una edición de un trozo THEN se ve en el fotograma en que se sube (captura antes y después).
- [ ] Ningún archivo `.cs` de `src/Game` fuera de `Terrain3DView.cs` (y de `addons/`) contiene la cadena `Terrain3D` como nombre de tipo (test que busca en el texto de los archivos).

## Notas de implementación
- Un punto de altura por celda en su centro; el terreno se desplaza media celda (D2).
- `region_size` se fija después de añadir el nodo al árbol.
- `SetRoadFieldTile` (D7) llega con la épica de dibujo de caminos.
- D37 (2026-12-13): la rejilla nunca se ve; los bordes de lo terraformado siguen la forma dibujada (terraformación, CA-98). Esta historia dibuja un punto de altura por celda: el suavizado de bordes está «Pendiente de arquitectura» y no se decide aquí; en las capturas, anotar dónde se ve la rejilla.
- D43 (2026-12-13): con una obra a medias, el terreno a la vista avanza siguiendo la forma dibujada, sin cuadros de tramo. Tampoco se decide aquí cómo.
- El complemento se versiona solo con los binarios de las plataformas que se publican.
- `Presentation.Tests` no puede referenciar `Game` (arrastraría Godot): la comprobación de tipos es una búsqueda de texto sobre los archivos fuente, como `NoLiteralsInScenesTests`. El nombre `Terrain3DView` queda permitido fuera del adaptador, porque quien lo instancia tiene que nombrarlo.
- La altura del criterio de captura se compara contra la réplica leída con `TerrainHeightSampler` (historia 002), alimentada por la publicación del terreno (historia 001).

## Fuera de alcance
- Tope y orden de subidas (historia 017); caminos, acequias, agua.

## Archivos
- src/Game/addons/terrain_3d/ (tercero, sin modificar; no cuenta)
- src/Game/Terrain/ITerrainView.cs
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/TerrainBuildSource.cs
- src/Game/project.godot
- tests/Presentation.Tests/Architecture/Terrain3DIsolationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: capturas con godot-mcp-runtime en `production/informes/capturas/` y revisión del usuario.
**Fallo inicial**: commit `93b77a71`: `Terrain3DIsolationTests` en rojo porque no existían el adaptador ni su interfaz.
**Verde final**: batería completa del 2026-12-16 sobre `b12ea44a`, PASS (Presentation 1439/1439, Simulation 8893/8893; `production/informes/baterias/2026-12-16-bateria.md`). La sesión de la 016 (integrada en `4b167d36`) no dejó cifras propias ni archivos de captura; `3db0ff57` dice «verificado con captura». El adaptador se volvió a ejercitar en la 017, con capturas y medida sobre un mapa de 2048 × 2048 celdas (`production/informes/capturas/2026-12-16-render-017-medida.md`), pendientes de la revisión del usuario.

## Revisión de código
Fecha: 2026-12-16 (r206; sustituye a la de r203) · Veredicto: CHANGES REQUIRED (por 2 y 3; lo cambiado en r206 no tiene hallazgos) · Archivos: `Terrain3DView.cs`, `src/Presentation/View/TerrainRenderGrid.cs`, `TerrainRenderGridTests.cs`
Una pasada sobre lo cambiado, tras premisas (sin hallazgos), batería rápida (Presentation 1453, Simulation 8119, en verde) y `dotnet format --verify-no-changes`. TDD: test 62595b17 antes que 65790b53 (fallo inicial: CS0246; en Godot, `ArgumentException` con el valle real).
Medido en Godot 4.7.2 con ventana, escena temporal (borrada) y el valle generado de 2000 celdas: `Build` acepta el mapa en 278-751 ms, 4 regiones de 1024; los texeles del margen leídos dan la altura del borde; tres ejecuciones completas cerraron con código 0 y `session: released`. Captura: `production/informes/capturas/2026-12-16-render-016-valle-2000.png`, pendiente de la revisión del usuario.
1. `Build` rechazaba el mapa real de 2000 celdas. — Consecuencia: no se podía dibujar el valle. — Propuesta: arreglado en 65790b53 (D125).
2. **Obligatorio, abierto.** La media celda no se aplica: Terrain3D 1.1.0 ignora la `position` del nodo (`Terrain3DView.cs`, `CreateTerrain`). Con un único pico en la celda (1000, 1000) y cámara ortográfica cenital, el pico se dibuja en (2000,00, 2000,00) m, y en (1999,99, 1999,99) con la cámara movida 3,5 m; el nodo informa `position` (1, 0, 1). El centro de la celda es (2001, 2001). — Consecuencia: el terreno se ve 1 m corrido en X y en Z respecto a `TerrainHeightSampler`, la cámara, los caminos y el agua. — Propuesta: historia aparte; ADR-0017 D2 supone que se puede desplazar el nodo, así que hay que elegir la vía (p. ej. desplazamiento en el sombreador del terreno) antes de tocar código. No se ha intentado aquí.
3. `UploadScheduler` exigía que las regiones en trozos dividieran al mapa (125 trozos, regiones de 64). — Consecuencia: `TerrainUploader` lanzaba `ArgumentException` en su constructor con el valle real. — Propuesta: arreglado en 60222b2e (r207; tests antes, 800c94e8 y a70f2274). Revisado el 2026-12-16, sin hallazgos en el reparto de regiones; lo abierto de la subida está en la ficha 017. El veredicto sigue en CHANGES REQUIRED solo por 2.
4. Al escribir las alturas directamente en la imagen, el rango de alturas con el que Terrain3D recorta no parece actualizarse: el pico de 200 m no se dibujó hasta poner `cull_margin` en la escena de medida. Causa UNVERIFIED. — Consecuencia: relieve que desaparece con ciertos encuadres. — Propuesta: deuda (disparador: render 019, capturas del valle con la cámara real).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md, production/stories/render-del-terreno-y-camara/historia-002-muestreo-de-altura.md y production/stories/render-del-terreno-y-camara/historia-015b-datos-del-terreno-dibujado.md
- Desbloquea: historias 017 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
