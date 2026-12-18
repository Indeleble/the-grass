# Historia 028b-2: Colores por sustrato, en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso (019b-3 Hecha; 028b-1 Implementada e integrada el 2026-12-18). Debe verificar con el motor el camino de color que la 028b-1 dejó sin ejercer: propiedad `color_map`, tipo de mapa 2, opacidad 128 de una región en blanco. Ampliada el 2026-12-18 con la revisión independiente de render (r295, hallazgos 1 y 2): textura base blanca y captura a zoom máximo con `generate_mipmaps`. Archivos recontados el 2026-12-18 contra `main` en `ba1dad43`: 4 de producción (≤ 5), sin partición; si el arreglo de mipmaps obliga a tocar un quinto archivo se mantiene y, con un sexto, se parte en 028b-2a/b y la ficha pasa a `Bloqueada`. `ValleyView.cs` lo reclama a la vez la sesión de herramientas 017a: en serie
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: sesion/r299-render-028b-2
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
Parte 2 de 2 de la [028b](historia-028b-pintar-los-colores-por-sustrato.md): la paleta de la partida llega al adaptador de la [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) y el sombreador de la [027](historia-027-media-celda-del-terreno.md) muestra el mapa de color. Va antes de la [020](historia-020-faldon-niebla-y-capturas.md), que la necesita.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-render-001, TR-render-002, TR-terra-001
**ADR**: ADR-0017 (estado: aprobado), D2 con su nota del 2026-12-16 y D3
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: sombreador `spatial` de Terrain3D 1.1.0
**Reglas del manifiesto (esta capa)**:
- Obligatorio: colores de `data/game/terrain_view/`.
- Prohibido: colores en el código o en el sombreador.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99); terreno ≤ 2 ms de GPU.

## Criterios de aceptación
- [ ] CA-H028b-1: en el valle generado cada sustrato presente se ve con su color de `data/game/terrain_view/`: captura cenital, captura a `distancia_inicial_m` y captura a la **distancia máxima de zoom** de la cámara (`CA-H028b-8`), con la semilla anotada y, en tres celdas de sustratos distintos, el ID que da la réplica.
- [ ] CA-H028b-2: al cambiar un color en `terrain_view.jsonc` y volver a arrancar, cambia ese sustrato y ningún otro, sin tocar código (dos capturas).
- [ ] CA-H028b-3: un cambio de sustrato sin cambio de relieve, subido por trozos, se ve en el fotograma en que se sube (captura antes y después).
- [ ] CA-H028b-4: el color sigue la misma media celda que la altura: la frontera entre dos sustratos cae en el borde de celda de la simulación, con error menor de 0,1 m (captura ortográfica con la medida anotada).
- [ ] CA-H028b-5: en el margen de 48 celdas fuera del mapa (D125) el color es el de la celda del borde, sin franja lisa ni negra (captura).
- [ ] CA-H028b-6: se anota el p99 de `UploadFrame` con 32 trozos de altura y color frente a los 2 ms. Si los supera, se abre historia de arreglo.
- [ ] CA-H028b-7: `Terrain3DIsolationTests` sigue en verde y capturas en `production/informes/capturas/` revisadas por el usuario.
- [ ] CA-H028b-8 (revisión r295, hallazgo 2): con la cámara a su distancia máxima de zoom el valle sigue con color, sin blanco ni color obsoleto (el sombreador lee el mapa de color con `textureLod` a `region_mip`, y con la cámara alta `region_mip ≥ 4` toca mips que el motor quizá no regenera). Captura a esa distancia antes y después de cambiar un sustrato por trozos. Si sale blanco u obsoleto, `Build` pide `generate_mipmaps = true` (tercer argumento de `update_maps`, hoy `false` en `UpdateAllMaps`) y se anota qué cuesta `CommitUploads` con él (entra en CA-H028b-6); si no hace falta, se anota que no.
- [ ] CA-H028b-9 (revisión r295, hallazgo 1): el color visto es el de `data/` y no el de `data/` × la textura base. El sombreador hace `ALBEDO = mat.albedo_height.rgb * color_map.rgb` (`terrain_surface.gdshader:670`) y `Terrain3DView.ApplyPlainMaterial` pone hoy una textura base `PlainGround` (0,55 / 0,52 / 0,45): sin arreglo, la roca `#7d7a75` saldría a ~½ de brillo y con tinte cálido. La textura base es blanca (1, 1, 1) y `PlainGround` desaparece. Comprobación: en la captura de CA-H028b-1, el color leído en el píxel de una celda llana, sin sombra ni niebla, difiere del de `data/` solo por la iluminación (se anota el cociente medido); el código no contiene ninguna constante de color. `[PREGUNTA: aplicada la recomendada: textura base blanca, en vez de compensar la paleta, que metería un número de diseño en el código]`

## Notas de implementación
- `TerrainUploader` monta la bomba con su `TerrainColourFeed`; `ValleyView` le da la paleta con los IDs de `GameSession` y los colores de `BaseGameContent`.
- `terrain_surface.gdshader` ya lee el mapa de color (`color_map`, líneas 502-514 y 660-670, verificado el 2026-12-18): solo se toca si CA-H028b-8 o la captura lo exigen.
- La textura base de `ApplyPlainMaterial` pasa a blanca y se retira la constante `PlainGround` con su comentario (Terrain3D sí necesita una textura en `texture_list`, de ahí que se conserve, blanca).
- Dudas de la ficha ya revisadas leyendo el código (sin motor): `color_map`, tipo de mapa 2 y alfa 128 (`wetness = fma(0.5, -2, 1) ≈ 0` con el 128/255) cuadran; siguen por ver con el motor.
- **Revisión del especialista**, como en la 027 y la 026: `godot-shaders-specialist` (solo lectura) antes de pasar la historia a Implementada, si la historia toca el sombreador.

## Fuera de alcance
- Texturas, mezclas entre sustratos, herbácea, escarcha, caminos, faldón y niebla.

## Archivos
- src/Game/Terrain/Terrain3DView.cs (textura base blanca; `generate_mipmaps` en `Build` si CA-H028b-8 lo pide)
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Valley/ValleyView.cs (de 019a)
- (condicional) src/Game/Terrain/terrain_surface.gdshader (de 027), solo si hace falta tocarlo

4 archivos de producción (5 con el sombreador), contados contra `main` en `ba1dad43` el 2026-12-18. Antes eran 3: `Terrain3DView.cs` vuelve a la lista por los hallazgos 1 y 2.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime, medida de CA-H028b-6 y revisión del usuario (excepción TDD de CLAUDE.md; la lógica con test es de la 028a y la 028b-1).
**Fallo inicial** (la parte sin motor sí lleva test: paleta desde `data/`, réplica del sustrato y bomba con color):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainUploaderTests|FullyQualifiedName~SubstratePaletteConversionTests|FullyQualifiedName~NewMirror_GivesOutTheSubstrateReplicaItFills"` → 4 fallan, 1 pasa (`UploadFrame_WithoutColoursInTheSource_SendsNoColour`, el comportamiento de antes):
```
TerrainUploaderTests.UploadFrame_ASubstrateChangeWithoutRelief_SendsTheColoursOfItsChunkAndCommits
   Assert.Equal() Failure: Collections differ
   Expected: [Tuple (2, 5, PaintColour { Red = 160, Green = 96, Blue = 63 })]
   Actual:   []
SubstratePaletteConversionTests.PaletteOf_BaseData_GivesEachSubstrateItsColourByTheOrderOfTheGame  System.NotImplementedException
SubstratePaletteConversionTests.PaletteOf_OneColourChangedInData_ChangesThatSubstrateOnly            System.NotImplementedException
ValleyTerrainFeedTests.NewMirror_GivesOutTheSubstrateReplicaItFills                                  System.NotImplementedException
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) y [019b-3](historia-019b-3-camara-en-pantalla.md) (valle y cámara en pantalla).
- Comparte el sombreador con 023b, y `ValleyView.cs` con 019c, 020, 023b, 023c y 026: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md) y [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
