# Historia 023b-2: Caminos en el sombreador del terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r770-caminos-visibles
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte 2 de 3 de la [023b](historia-023b-sombreador-de-caminos.md). El sombreador del terreno (027, con el color de la 028b-2) lee el almacén de la 023b-1 y pinta la franja del camino sobre el color del sustrato. Se verifica con una **muestra de teselas** compilada solo en el editor y en Debug, sin red de caminos (la red llega en la 023c). Contrato del campo: puntos 1 a 3 de la 023b; el 4 (trama) cae con CA-H023b-3.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16, D3 y D7
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` de Terrain3D 1.1.0 (`sampler2DArray`, `texelFetch`), `set_shader_param` del material
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el adaptador nombra tipos de Terrain3D; el aspecto sale de `data/game/terrain_view/`.
- Prohibido: números de diseño en el sombreador (ni valores por defecto de los parámetros de aspecto); modificar `src/Game/addons/terrain_3d/`.
- Límite: terreno ≤ 2 ms de GPU por fotograma.

## Criterios de aceptación
- [ ] CA-H023b2-1 (CA-H023b-2): con la muestra, una tesela de camino construido se ve como franja de su ancho con borde, pegada al terreno y sin parpadeo de cerca (`min_distance_m`) ni de lejos (`initial_distance_m` y la distancia máxima) (tres capturas y una grabación corta).
- [ ] CA-H023b2-2 (CA-H023b-3): el tramo en obras de la muestra se ve como fantasma del terminado: mismo dibujo y color, interior a `road_in_works_fill_opacity_fraction`, borde a `road_in_works_edge_opacity_fraction`, borde oscurecido por `road_edge_shade_fraction` en los dos estados; sin rayas ni tinte propio. Capturas sobre los cinco sustratos, en escala de grises y de noche (si el ciclo de luz aún no existe, se anota y la de noche queda pendiente en la ficha).
- [ ] CA-H023b2-3 (CA-H023b-11, aspecto C de K8): el construido tiene el borde irregular (`road_edge_noise_mm`, `road_noise_wavelength_mm`) y la textura de tierra (`road_surface_variation_fraction`) del enfoque C; captura comparada lado a lado con `prototypes/geometria-uniones/capturas/*-C-*.png` y revisada por el usuario. (La segunda mitad de CA-H023b-11, la plataforma de unión con esquinas redondeadas sin escalones, pasa a la [023d](historia-023d-campo-con-el-contorno-de-las-piezas.md): `RoadFieldSection` solo da distancia al eje con su ancho y no puede formar esa plataforma.)
- [x] CA-H023b2-4 (CA-H023b-4): cambiar en `terrain_view.jsonc` el color del construido, el ancho del borde o una fracción cambia lo dibujado sin tocar código (dos capturas, antes y después de cambiar el color). — capturas 02 y 13
- [x] CA-H023b2-5 (CA-H023b-5 y -7, contrato punto 3): el sombreador calcula la muestra desde la posición del mundo de la simulación (texel + `draw_offset_m`), con las muestras en las esquinas (`origen + i·CellMm`). La muestra trae un borde en una coordenada conocida y un tramo diagonal que cruza el borde de dos trozos: el borde cae donde debe con error < 0,1 m (captura ortográfica o cenital con la medida anotada), sin escalones de ~16 mm y sin costura entre las dos teselas (captura ampliada). — capturas 14, 07 y 08; medida en Evidencias
- [x] CA-H023b2-6: fuera de la franja (distancia ≥ ancho del borde) el terreno conserva el color por sustrato de la 028b-2 (captura junto a una frontera de sustratos). — captura 09
- [x] CA-H023b2-7 (CA-H023b-10, investigación, no bloquea): nota en la ficha sobre cómo adaptar el color y el borde del camino al sustrato de debajo, con capturas sobre arena, tierra y limo; si pide trabajo propio, se propone otra historia. — nota en Evidencias
- [x] CA-H023b2-8: GPU del terreno con caminos: con la muestra a la vista, a `initial_distance_m`, el coste del terreno no supera los 2 ms; se anota la medida (método de la 019c o, si ya existe, la sonda de GPU de la 020b) y si la máquina estaba cargada. — medida en Evidencias
- [ ] CA-H023b2-9: el `godot-shaders-specialist` (solo lectura, contexto limpio) revisa sombreador, material y coste; sus hallazgos se arreglan o se anotan antes de Implementada. Capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- **Se amplía `terrain_surface.gdshader`** (027 y 028b-2), sin sombreador nuevo: el material tiene uno solo y otro desharía la media celda.
- **Lectura**: índice de capa con `texelFetch` en la indirección (por trozo); distancia con cuatro `texelFetch` de la capa e interpolación a mano; tipo de la muestra más cercana; con distancia ≥ margen, tipo `None`. El filtro del motor no se usa (mezclaría tipos).
- **Parámetros**: la 023b-1 dejó las texturas en `RoadTileTextures` (`Layers`, `Indirection`), no en un `Terrain3DRoadField`. `Terrain3DRoadField` (nuevo, estático) convierte `TerrainView` en `TerrainRoadSource` y enlaza en el material, con `set_shader_param`, las dos texturas, los tamaños del campo y el aspecto; `Terrain3DView.Build` lo llama tras crear el terreno y guarda lo mínimo para ello. Ningún `uniform` de aspecto con valor por defecto. Sin `Roads` en la fuente, el terreno se ve como hoy.
- **Muestra** (`RoadFieldSampleTiles.cs`, solo `#if TOOLS`, como `RoadScenarioRunner`): con `--road-field-sample` en la línea de órdenes, `ValleyView` le pasa el adaptador cuando el terreno está construido y la muestra genera con `RoadFieldTile.Generate` (022) y escribe en el puerto unas secciones fijas junto al centro del mapa: un tramo recto construido con el borde en una coordenada conocida, uno diagonal que cruza dos trozos, una unión de tres ramas, un tramo en obras y uno sobre cada sustrato visible. Las capturas se hacen con el camino del puente de la 028b-2 (Godot lanzado a mano y `run_project attach:true`; `run_script` pide confirmación). `[PREGUNTA: aplicada la recomendada: muestra por línea de órdenes, sin `run_script`, para que una sesión sin ventana pueda capturar]`

## Fuera de alcance
- Alimentar las teselas desde la partida (023c). Contorno de las piezas (023d). Pasarelas, muros, acequias, barro y desgaste.

## Archivos
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/TerrainRoadBinding.cs (nuevo; en la ficha se llamaba Terrain3DRoadField, que rompe Terrain3DIsolationTests)
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Valley/ValleyView.cs
- src/Game/Valley/RoadFieldSampleTiles.cs (nuevo, solo TOOLS; incluye el medidor de GPU)
- src/Presentation/View/RoadFieldTile.cs (RoadFieldSection.Straight: Game no nombra la geometría de la simulación)
- tests/Presentation.Tests/View/RoadFieldSectionStraightTests.cs

6 archivos de producción.

**Lo que falla hoy** (`9b27c417`): `terrain_surface.gdshader:18` es el único `uniform` propio, sin nada de caminos, y `ALBEDO` (línea 687) sale solo del color del sustrato; `Terrain3DView.cs:78` y `:100-101` crean las texturas pero `ApplySurfaceShader` (`:237-253`) solo pone `draw_offset_m` y `_background_mode`; `ValleyView.cs:138` construye la fuente sin `Roads`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime revisadas por el usuario y revisión del `godot-shaders-specialist` (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Fallo inicial de la única pieza con lógica** (RoadFieldSection.Straight, commit 56b9f0e3): `dotnet test tests/Presentation.Tests --filter FullyQualifiedName~RoadFieldSectionStraight` — Straight_GivesASectionOfTwoPointsWithItsValues falla con NotImplementedException.
**Verde final**: 2026-12-25, `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln --filter Category!=Slow`: Presentation 2409 y Simulation 9473 en verde, 1 omitida, 0 fallos. Soak N/A.

**Color** (decisión del usuario, 2026-12-25, «Si, marrones»): `road_built_colour` pasa del gris `#8a847a` al marrón del prototipo C, `#785e42`. **Fallo inicial** del test del dato (`BaseData_TerrainView_HasTheRoadDrawing`): esperado (120, 94, 66), obtenido (138, 132, 122).

**Capturas** (production/informes/capturas/023b2-r770/, semilla development, 1280x720; pendientes de revisión del usuario).

Con el color marrón y el sombreador actual (2026-12-25, tras la revisión previa):
- 01 oblicua a 150 m; 03 cenital a 60 m con obras; 06 distancia máxima.
- 07 (60 m) y 08 (25 m): diagonal que cruza teselas, sin costura ni escalones.
- 10: unión de limo y grava con obras, 60 m; 12: roca; 17: arcilla (dos tramos que cruzan su anillo seco; el resto queda bajo el agua). Las tres, también en gris (`-marron-gris`).
- 14: medida del borde con `road_edge_noise_mm` = 1, devuelto a 120.

Sin sufijo (2026-12-25, camino gris): 02, 04, 05, 09 y 11 son **anteriores a los arreglos del especialista** (8027086e); 05b y las `-gris` son posteriores. 13 (color y borde cambiados solo en `data/`), 15 y 16 (lado a lado con `prototypes/geometria-uniones`, t90-C) comparan la forma y la textura, no el color actual.

**CA-5, medida** (14 marrón, cenital, 31,46 m, 24,54 px/m, pivote en 2000, 2000; columna 200): borde norte en la fila 218,4 → z = 1994,23 m (esperado 1994,25); borde sur 292,0 → 1997,23 (esperado 1997,25). Error ≤ 0,02 m.

**CA-8, GPU**: RTX 4070 Laptop, 1920x1080, cámara inicial (150 m), sin compilaciones en marcha: fotograma entero, mediana 1,365 ms y p99 1,375 ms con la muestra; 1,365 y 1,371 ms tras quitar las teselas. El total es cota superior del terreno (< 2 ms). La tanda "without roads" sigue leyendo la indirección: no es un terreno sin el código de caminos. No mide la GPU mínima.

**CA-7, camino y sustrato**: el construido marrón (`#785e42`) se distingue sobre roca, grava y arcilla y **poco sobre limo** (01, 03, 07), su color más parecido; el tramo en obras se ve poco sobre limo, grava y roca. Arena no se ha recapturado con marrón. La adaptación al sustrato pide un parámetro nuevo: [023b-3](historia-023b-3-color-del-camino-segun-el-sustrato.md) (`Borrador`, con la pregunta al usuario).

**Pendiente, no verificado**:
- Grabación corta (CA-1): no se hizo. Se mira en vivo: godot --path src/Game -- --road-field-sample. La pintura va en el propio sombreador del terreno (sin geometría encima, no hay z-fighting); el centelleo en movimiento solo lo puede juzgar el usuario.
- Captura de noche (CA-2): no hay ciclo de luz (`production/epics/luz-y-entorno.md`, LE4).
- Contraste del construido sobre limo y del fantasma sobre limo, roca y grava: [023b-3](historia-023b-3-color-del-camino-segun-el-sustrato.md).

**Desviaciones**:
- Entre construido y en obras el tipo no es el de la muestra más cercana: es la proporción en las esquinas con camino, cortada al 50 %, para que no haya escalones de 0,5 m (hallazgo 2 del especialista).
- Más allá de un píxel de 2 m (el margen del campo) el camino se atenúa en vez de parpadear.
- [PREGUNTA: aplicada la recomendada: capturas con el puente en modo attach y teclas de cámara; run_script pide una confirmación que no se puede mostrar]

## Revisión de código
**Autorrevisión** (sesión r770, 2026-12-25), tras el filtro sin modelo (comprobar-premisas.ps1: sin hallazgos; batería rápida: encontró dos reglas de arquitectura rotas por la rama, arregladas en 992e7319) y sobre el diff de los seis archivos. Sin Terrain3D fuera del adaptador; Game no nombra estado ni geometría de la simulación; sin valores por defecto ni números de diseño en el sombreador (las proporciones del ruido son del algoritmo, comentadas). Arreglado: lado del trozo y lectura de argumentos duplicados en la muestra.
**godot-shaders-specialist** (CA-H023b2-9, solo lectura, sobre db7eeb8f): 1 medio (centelleo lejano) y 3 menores (escalones entre obra y construido, ruido calculado sin pintar, alcance de la medida). Los tres del sombreador arreglados en 8027086e; el de la medida queda anotado en CA-8. El especialista no ha repasado los arreglos: lo hace la revisión previa.
**Deuda** (comprobar-deuda.ps1): TD-534 toca ValleyView.cs y ya tiene destino (historia 041, Lista); esta historia no cambia el faldón.
Veredicto de la autorrevisión: sin defectos abiertos; necesita la revisión independiente antes de integrar.
**Revisión previa** (r773, `previa-r770-caminos-visibles.md`): 4 menores, corregidos en la rama el 2026-12-25 (comentario del sombreador, capturas repetidas y fechadas, arcilla, destino del contraste). Falta el repaso del revisor.

## Dependencias
- Depende de: [023b-1](historia-023b-1-almacen-de-teselas-de-camino.md) (y por ella 023b-0 y 036), [020a](historia-020a-faldon-y-borde-del-mapa.md) (mismo `ValleyView.cs`; mismo sombreador si lo toca), 027 y 028b-2 (en `main`).
- Desbloquea: [023c](historia-023c-caminos-de-la-partida-en-el-valle.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
