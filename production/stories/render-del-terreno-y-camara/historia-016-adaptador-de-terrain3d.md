# Historia 016: Terrain3D y adaptador `ITerrainView`

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (revisada; captura verificada con Terrain3D 1.1.0)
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
Fecha: 2026-12-16 · Veredicto: CHANGES REQUIRED · Archivos: `ITerrainView.cs`, `Terrain3DView.cs` (con la corrección `9717fa3a` de la 017), `TerrainBuildSource.cs`, `project.godot`, `Terrain3DIsolationTests.cs`
Revisión del módulo en una pasada (r203), tras el filtro sin modelo; Fase 7 (Godot 4.7 y Terrain3D 1.1.0) por lectura, sin ejecutar Godot. TDD: test 93b77a71 antes que 45132fd5. Aislamiento de tipos (ADR-0017 D2), colisión desactivada (D4) y escritura por `BlitRect` con un `update_maps` por commit (D3): conformes. Sin asignaciones de nodos ni señales por fotograma.
1. **Obligatorio.** El adaptador rechaza el mapa real. `src/Game/Terrain/Terrain3DView.cs:112` exige que `RegionSizeCells` divida exactamente al mapa, y `CreateRegions` (líneas 158-159) cuenta las regiones con división entera. El mapa de 4 km tiene 2000 × 2000 celdas y 2000 no es divisible por ningún `region_size` de Terrain3D (potencias de 2 de 64 a 2048); ADR-0017 D2 pide 4 regiones de 1024 para ese mapa. La medida de la 017 usó 2048 × 2048, por eso no apareció. — Consecuencia: `Build` lanza `ArgumentException` con el valle real (render 019). — Propuesta: redondear hacia arriba el número de regiones, rellenar el sobrante (D6) y probarlo con 2000 celdas, test primero.
2. El desplazamiento de media celda depende de que el nodo Terrain3D respete `position` (`Terrain3DView.cs:137`); no hay test, captura guardada ni confirmación en su documentación que lo compruebe. — Consecuencia: si el motor lo ignorara, el terreno quedaría 1 m corrido respecto a `TerrainHeightSampler`, los caminos y el agua. — Propuesta: verificar con captura en render 019 o 026 (CA-H026-1 ya mira la media celda). UNVERIFIED.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md, production/stories/render-del-terreno-y-camara/historia-002-muestreo-de-altura.md y production/stories/render-del-terreno-y-camara/historia-015b-datos-del-terreno-dibujado.md
- Desbloquea: historias 017 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
