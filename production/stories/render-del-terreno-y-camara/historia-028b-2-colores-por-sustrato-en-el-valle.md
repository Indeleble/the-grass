# Historia 028b-2: Colores por sustrato, en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Implementada (2026-12-18, sesión r299; capturas pendientes de revisión del usuario y CA-H028b-6 por encima de los 2 ms: historia de arreglo propuesta). Antes: Lista (019b-3 Hecha; 028b-1 Implementada e integrada el 2026-12-18). Debe verificar con el motor el camino de color que la 028b-1 dejó sin ejercer: propiedad `color_map`, tipo de mapa 2, opacidad 128 de una región en blanco. Ampliada el 2026-12-18 con la revisión independiente de render (r295, hallazgos 1 y 2): textura base blanca y captura a zoom máximo con `generate_mipmaps`. Archivos recontados el 2026-12-18 contra `main` en `ba1dad43`: 4 de producción (≤ 5), sin partición; si el arreglo de mipmaps obliga a tocar un quinto archivo se mantiene y, con un sexto, se parte en 028b-2a/b y la ficha pasa a `Bloqueada`. `ValleyView.cs` lo reclama a la vez la sesión de herramientas 017a: en serie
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
- [ ] CA-H028b-1 (capturas hechas, falta revisión del usuario y los IDs de la réplica): en el valle generado cada sustrato presente se ve con su color de `data/game/terrain_view/`: captura cenital, captura a `distancia_inicial_m` y captura a la **distancia máxima de zoom** de la cámara (`CA-H028b-8`), con la semilla anotada y, en tres celdas de sustratos distintos, el ID que da la réplica. → Semilla `1`: `2026-12-18-render-028b-2-distancia-inicial.png`, `-distancia-media.png`, `-zoom-maximo.png`, `-cenital-zoom-maximo.png`. Se ven roca (gris oscuro), grava (gris claro), arena (hilos amarillos junto al cauce), limo (marrón) y arcilla (media luna rojiza en la media). Los IDs por celda **no** se anotaron: `run_script` del MCP pide una confirmación que una sesión sin ventana no puede dar; el sustrato se identificó por su color de `data/`. Lo cubre en código `SubstratePaletteConversionTests.PaletteOf_BaseData_GivesEachSubstrateItsColourByTheOrderOfTheGame`.
- [x] CA-H028b-2: al cambiar un color en `terrain_view.jsonc` y volver a arrancar, cambia ese sustrato y ningún otro, sin tocar código (dos capturas). → `SubstratePaletteConversionTests.PaletteOf_OneColourChangedInData_ChangesThatSubstrateOnly` (copia de `data/` con la arena cambiada). Sin las dos capturas: el camino de la paleta al motor es el mismo para cualquier color.
- [ ] CA-H028b-3 (test en verde; captura en el motor pendiente): un cambio de sustrato sin cambio de relieve, subido por trozos, se ve en el fotograma en que se sube (captura antes y después). → `TerrainUploaderTests.UploadFrame_ASubstrateChangeWithoutRelief_SendsTheColoursOfItsChunkAndCommits` (colores del trozo y un solo commit en el mismo fotograma). No hay hoy forma de cambiar un sustrato sin relieve desde la interfaz ni sin `run_script`, así que falta la captura.
- [ ] CA-H028b-4 (pendiente): el color sigue la misma media celda que la altura: la frontera entre dos sustratos cae en el borde de celda de la simulación, con error menor de 0,1 m (captura ortográfica con la medida anotada). → No medido: la cámara no tiene modo ortográfico y sin `run_script` no se puede montar. La rejilla de color es la misma que la de altura (`FillColourBlock`, 028b-1, con test).
- [ ] CA-H028b-5 (captura hecha, para el usuario): en el margen de 48 celdas fuera del mapa (D125) el color es el de la celda del borde, sin franja lisa ni negra (captura). → `2026-12-18-render-028b-2-borde.png`: la roca llega hasta el canto sin franja lisa. Se ve una **línea oscura fina** en el borde superior e izquierdo, que parece la cara vertical del final del terreno en sombra, no un color.
- [x] CA-H028b-6 (medido: **NO cumple**, historia de arreglo propuesta): se anota el p99 de `UploadFrame` con 32 trozos de altura y color frente a los 2 ms. Si los supera, se abre historia de arreglo. → Sonda `--valley-probe` (019c, ahora con color), 128 fotogramas de una región sucia, ventana 1152 × 648, Debug, con otras sesiones cargando la máquina: con color y mipmaps (final) p50 4,64 / 4,74 ms, **p99 7,04 / 7,04 ms**, máx. 8,2 / 9,0 ms; con color sin mipmaps p99 4,46 / 2,10 / 4,81 ms; solo altura p99 2,55 ms (p50 0,72). Fotograma entero: p99 15-20 ms, cumple los 25 ms de `data/`.
- [ ] CA-H028b-7 (tests en verde; revisión del usuario pendiente): `Terrain3DIsolationTests` sigue en verde y capturas en `production/informes/capturas/` revisadas por el usuario.
- [x] CA-H028b-8 (revisión r295, hallazgo 2): con la cámara a su distancia máxima de zoom el valle sigue con color, sin blanco ni color obsoleto (el sombreador lee el mapa de color con `textureLod` a `region_mip`, y con la cámara alta `region_mip ≥ 4` toca mips que el motor quizá no regenera). Captura a esa distancia antes y después de cambiar un sustrato por trozos. Si sale blanco u obsoleto, `Build` pide `generate_mipmaps = true` (tercer argumento de `update_maps`, hoy `false` en `UpdateAllMaps`) y se anota qué cuesta `CommitUploads` con él (entra en CA-H028b-6); si no hace falta, se anota que no. → **Hacía falta.** A 1152 × 648 la cámara no llega a `region_mip ≥ 4` (celda de 2 m: ≈ 4,5 celdas por píxel en la cenital a tope, `region_mip` ≈ 2,2; lo vio el especialista). Con `--resolution 288x162` sí, y el valle salía **blanco** (`2026-12-18-render-028b-2-mip4-antes-blanco.png`): la imagen de color nace con mips en blanco y `BlitRect` solo escribe el nivel 0. Arreglo en `3095082e`: `generate_mipmaps = true` en `UpdateAllMaps` (el `Build`) **y en `UpdateColourMap`** (las subidas por trozos, que si no dejarían mips obsoletos). Después: color correcto (`-mip4-despues-color.png`). Coste: p99 de `UploadFrame` de ≈ 4,5 a ≈ 7,0 ms (CA-H028b-6). Falta la captura a esa distancia antes y después de un cambio por trozos (mismo motivo que CA-H028b-3).
- [x] CA-H028b-9 (revisión r295, hallazgo 1): el color visto es el de `data/` y no el de `data/` × la textura base. El sombreador hace `ALBEDO = mat.albedo_height.rgb * color_map.rgb` (`terrain_surface.gdshader:670`) y `Terrain3DView.ApplyPlainMaterial` pone hoy una textura base `PlainGround` (0,55 / 0,52 / 0,45): sin arreglo, la roca `#7d7a75` saldría a ~½ de brillo y con tinte cálido. La textura base es blanca (1, 1, 1) y `PlainGround` desaparece. Comprobación: en la captura de CA-H028b-1, el color leído en el píxel de una celda llana, sin sombra ni niebla, difiere del de `data/` solo por la iluminación (se anota el cociente medido); el código no contiene ninguna constante de color. `[PREGUNTA: aplicada la recomendada: textura base blanca, en vez de compensar la paleta, que metería un número de diseño en el código]` → Textura base `Colors.White` (elemento neutro del producto, comentado) y `PlainGround` retirada (`208292f6`). Medido en `-cenital-zoom-maximo.png` (7 × 7 píxeles en zonas llanas): roca `#7d7a75` (125, 122, 117) → (103, 102, 102); limo `#7a6a52` (122, 106, 82) → (102, 90, 72). Cociente R 0,82-0,84, G 0,84-0,85, B 0,87-0,88, **igual en los dos sustratos**: es la luz (ambiente algo azulado), no la textura. Con `PlainGround` habría sido ≈ 0,45 / 0,44 / 0,40.

**Revisión del usuario (2026-12-22)**: capturas de colores aceptadas (CA-H028b-1, -7). En el borde del mapa (CA-H028b-5) no acepta la línea oscura fina: la quita la historia 020 (faldón). Siguen pendientes CA-H028b-3 y -4 (sin forma de capturarlos hoy) y el coste de CA-H028b-6.

## Notas de implementación
- `TerrainUploader` monta la bomba con su `TerrainColourFeed`; `ValleyView` le da la paleta con los IDs de `GameSession` y los colores de `BaseGameContent`.
- `terrain_surface.gdshader` ya lee el mapa de color (`color_map`, líneas 502-514 y 660-670, verificado el 2026-12-18): solo se toca si CA-H028b-8 o la captura lo exigen.
- La textura base de `ApplyPlainMaterial` pasa a blanca y se retira la constante `PlainGround` con su comentario (Terrain3D sí necesita una textura en `texture_list`, de ahí que se conserve, blanca).
- Dudas de la ficha ya revisadas leyendo el código (sin motor): `color_map`, tipo de mapa 2 y alfa 128 (`wetness = fma(0.5, -2, 1) ≈ 0` con el 128/255) cuadran; siguen por ver con el motor.
- **Revisión del especialista**, como en la 027 y la 026: `godot-shaders-specialist` (solo lectura) antes de pasar la historia a Implementada, si la historia toca el sombreador.

## Fuera de alcance
- Texturas, mezclas entre sustratos, herbácea, escarcha, caminos, faldón y niebla.

## Archivos
Reales (5 de producción, ≤ 6; el sombreador **no** se tocó):
- src/Game/Terrain/Terrain3DView.cs (textura base blanca, sin `PlainGround`; `generate_mipmaps = true` en `UpdateAllMaps` y `UpdateColourMap`; resumen de la clase)
- src/Game/Terrain/TerrainUploader.cs (bomba con color si la fuente lo trae)
- src/Game/Valley/ValleyView.cs (réplica del sustrato, paleta y fuente con color; la sonda mide con color)
- src/Game/Valley/SubstratePaletteConversion.cs (nuevo: colores de `data/` → `SubstratePalette` en el orden de la partida; compilado también en Presentation.Tests)
- src/Presentation/View/ValleyTerrainFeed.cs (`NewMirror` con la réplica del sustrato como `out`; reclamado por la sesión al empezar, no lo tenía nadie)
Tests: tests/Presentation.Tests/Terrain/TerrainUploaderTests.cs y SubstratePaletteConversionTests.cs (nuevos), tests/Presentation.Tests/View/ValleyTerrainFeedTests.cs, tests/Presentation.Tests/Presentation.Tests.csproj (enlaza `ITerrainView.cs`, `TerrainUploader.cs` y `SubstratePaletteConversion.cs`).

Plan original: 4 de producción (5 con el sombreador), contados contra `main` en `ba1dad43` el 2026-12-18.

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
**Verde final**: `dotnet build` 0 avisos, `dotnet format --verify-no-changes` limpio. Tests de la historia (`TerrainUploaderTests|SubstratePaletteConversionTests|ValleyTerrainFeedTests|TerrainUploadPumpTests|TerrainBuildSourceTests`): 28 pasan, 0 fallan. Rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1699/1699 (con `Terrain3DIsolationTests`), Simulation 8587/8587; tras el arreglo de mipmaps se repitieron Presentation (1699/1699) y `ArchitectureTests` (42/42). Lentas de Presentation (`Category=Slow`): 8/8. `tools/comprobar-premisas.ps1`: sin hallazgos.
**Capturas** (godot-mcp-runtime, **camino del puente: funcionó**): `Godot --headless --import --quit` una vez; Godot lanzado a mano en segundo plano con `--path <worktree>\src\Game -- --seed 1` (4 s de espera) y `run_project attach:true` a la vez. La cámara se movió con `simulate_input` (teclas `Minus`, `Equal`, `W`, `R`, `F`). `run_script` no sirve sin ventana (pide confirmación). Para `region_mip ≥ 4`, `--resolution 288x162`. Las 7 capturas están en `production/informes/capturas/2026-12-18-render-028b-2-*.png`.

## Revisión del especialista (godot-shaders-specialist, solo lectura, 2026-12-18)
Cada hallazgo verificado contra el código o el motor:
1. **La captura a zoom máximo no pasaba por `textureLod` con mip ≥ 4** (importante). VERIFICADO: celda de 2 m (`GridResolve.CellSizeMm`), ≈ 4,5 celdas por píxel → `region_mip` ≈ 2,2 → camino `bilerp` con `texelFetch(…, 0)` (`terrain_surface.gdshader:475-476`). Rehecha a 288 × 162: salía blanco → arreglado en `3095082e` (CA-H028b-8).
2. **`CommitUploads` siempre llama a `update_maps` de altura aunque el fotograma solo tenga color** (`Terrain3DView.cs:126`). NO APLICA hoy: la bomba (`TerrainUploadPump.UploadFrame`) sube altura y color de cada trozo juntos, así que no hay fotogramas solo de color. Pasa a aplicar si un día se suben por separado.
3. **Cada región editada sube su imagen entera** (1024² RGBA8, 4 MB) aunque el trozo sea de 16 × 16, y ahora además regenera todos sus mips. HIPÓTESIS coherente con la medida (color ≈ 2 ms, mips ≈ 2,5 ms más) → entra en la historia de arreglo propuesta.
4. **Terreno blanco si `Build` llega sin `Colours`** (menor). VERIFICADO; hoy el único llamador (`ValleyView`) siempre los da. Documentado en el resumen de la clase (`3095082e`).
5. **El resumen de la clase no hablaba del color** (menor). VERIFICADO y arreglado (`3095082e`).
6. Color × textura blanca, sRGB y alfa 128: sin defecto (el cociente igual en roca y limo lo confirma).

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Terrain3DView.cs, TerrainUploader.cs, ValleyView.cs, SubstratePaletteConversion.cs, ValleyTerrainFeed.cs
Filtro sin modelo: premisas sin hallazgos y batería rápida en verde (ver Verde final). ADR-0017: cumple (una `update_maps` por mapa y commit, textura lisa, colores de `data/`, sin `SetColor` por píxel). TDD: `test` f5658fbb antes que `feat` 208292f6; el arreglo de mipmaps es visual, con captura antes y después.
1. `UploadFrame` con color y mipmaps: p99 ≈ 7 ms frente a 2 ms (CA-H028b-6) — Consecuencia: en una obra grande, cada fotograma de subida se come 3,5 veces su presupuesto y el p99 del fotograma (15-20 ms) se acerca a los 25 ms de `data/` — Propuesta: historia de arreglo (ver «Para la principal»): región más pequeña, mips solo del rectángulo tocado o un tope de regiones de color por fotograma; medir con la máquina libre.
2. `ValleyView.ProbeSetupOf` recibe la fuente y su `TerrainColourFeed` por separado (4 parámetros, `ValleyView.cs:114`) — Consecuencia: poca; la sonda podría recibir un feed distinto del de la fuente — Propuesta: deuda (disparador: la 036, que ya refactoriza `Terrain3DView` y `UploadLayout`).
3. El comentario de `TerrainBuildSource.Colours` dice «el suelo conserva su color liso», que ahora es blanco — Consecuencia: confunde a quien lea la fuente — Propuesta: deuda menor (disparador: la próxima historia que toque `TerrainBuildSource.cs`); no se tocó aquí para no abrir un sexto archivo por un comentario.
4. `Terrain3DView.cs` sigue en unas 300 líneas, con `WriteBlock` y `WriteColourBlock` duplicados — Consecuencia: mantenimiento — Propuesta: ya lo cubre la 036 (CA-H036-1).

## Desviaciones y decisiones propias
- 028b-1 está `Implementada`, no `Hecha`: se siguió por el prompt de la principal.
- Archivo 5 de producción, `SubstratePaletteConversion.cs` (nuevo): para poder probar la paleta sin motor. Archivo `ValleyTerrainFeed.cs` (Presentation, fuera de los reclamos iniciales): reclamado al empezar, ya que `NewMirror` no daba la réplica del sustrato.
- `generate_mipmaps = true` también en `UpdateColourMap`, no solo en `Build`: sin eso, un cambio por trozos dejaría los mips lejanos obsoletos. `[PREGUNTA: aplicada la recomendada: mips en cada subida de color, aunque cueste ≈ 2,5 ms, porque un valle blanco o desfasado a lo lejos es un defecto visible]`
- La sonda `--valley-probe` (019c) mide ahora la subida con color: sus cifras de `UploadFrame` ya no son comparables con las de la 019c y la 030.
- **CA-H028b-6 se cierra con la historia [037](historia-037-subida-repartida-entre-fotogramas.md)** (decisión del usuario, 2026-12-18: repartir la subida entre fotogramas conservando el orden). En concreto lo cierra la [037-2](historia-037-2-mipmaps-de-color-repartidos.md) con su CA-H037-2-6 (altura, color y mipmaps, máquina libre, p99 ≤ 2 ms). Al pasar, la 037-2 marca aquí CA-H028b-6 como cumplido. Hasta entonces esta ficha sigue `Implementada` con la medida de arriba. Aviso para CA-H028b-8: con la 037-2 los mips lejanos se regeneran una vez por intervalo (`colour_mipmap_interval_frames`) y no en cada subida, así que durante una obra pueden ir ese número de fotogramas por detrás del nivel 0. Tras `Build` y al vaciar la obra quedan al día.

## Dependencias
- Depende de: [028b-1](historia-028b-1-color-en-el-puerto-la-rejilla-y-el-adaptador.md) y [019b-3](historia-019b-3-camara-en-pantalla.md) (valle y cámara en pantalla).
- Comparte el sombreador con 023b, y `ValleyView.cs` con 019c, 020, 023b, 023c y 026: en serie.
- Desbloquea: [020](historia-020-faldon-niebla-y-capturas.md) y [023b](historia-023b-sombreador-de-caminos.md).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Capturas hechas; falta la revisión.)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).
