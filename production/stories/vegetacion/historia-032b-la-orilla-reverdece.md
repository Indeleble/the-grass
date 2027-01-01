# Historia 032b: La orilla reverdece en pantalla

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-032b-la-orilla-reverdece
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»; «Fantasía del jugador»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (hierba)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: Las de ADR-0017 D3 (a verificar en la historia)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Donde hay hierba, el suelo se ve verde sobre el color de su sustrato, más cuanto mayor es h; sin hierba se ve como hoy.
- [ ] Con h fuera de los extremos de la curva de `terrain_view` (no tiene que empezar en 0 ni acabar en 1; 030b), la fuerza del color es la del extremo más cercano; sin hierba (h = 0) no hay tinte.
- [ ] La hierba agostada se ve pajiza y más rala; las tres situaciones (verde, agostada y suelo desnudo) se distinguen. Donde hay verde y seca, manda el verde `[PREGUNTA: aplicada la recomendada]` (épica, pregunta 13).
- [ ] La hierba rala de la arena (h 0,375 como mucho) se reconoce como verde a la altura normal de juego. En la grava (0,125) se anota cómo se ve. Decidido (usuario, 2026-12-24): la cobertura máxima se respeta (37 % en arena, 12 % en grava) y solo se refuerza el color (épica, pregunta 14).
- [ ] La franja de 2 a 4 m junto a una zanja con agua se distingue con la cámara a la altura normal de juego, sin dientes de sierra.
- [ ] La hierba se distingue también en gris, por la textura y no solo por el color.
- [ ] Los colores y la curva entre h y el color son los de `data/` (030b): cambiarlos allí cambia lo que se ve, sin tocar el código. Capturas sin hierba, verde y agostada, revisadas por el usuario.
- [ ] Rendimiento: se mide y se anota cuánto tarda en subir la cuota de verdor de un fotograma; si con la cuota de la 030b (`grass_uploads_per_frame_max`, 32) no cabe en los 2 ms de subida de ADR-0017, se baja la cuota. Con la cuota bajada, el test de vaciado de la 031 sigue en verde (a 4 km la cola se vacía antes de un día a 50x, unos 22 trozos por fotograma como mínimo); si la cuota que cabe en 2 ms no lo cumple, la historia para y lo dice con los números.

## Notas de implementación
- `godot-shaders-specialist` revisa antes de `Implementada`.
- Hierba con volumen (briznas): después del MVP.
- Las capturas de esta historia se hacen con datos de hierba de prueba, escritos en el juego en marcha con `run_script` del MCP (sin archivo de producción para ello); la escena real con agua es de la 039. Así no espera a hidrología.
- Aquí se crea la cola de la 031 en `ValleyView.Start` y se pasa a `ValleyTerrainFeed`. El aspecto llega a `Terrain3DView` por un método, con el tipo declarado en `GreeneryLookConversion.cs`, sin tocar `TerrainBuildSource.cs`.
- `Terrain3DView.cs` tiene 349 líneas: el enlace con el sombreador va como `TerrainRoadBinding` si crece, en un archivo propio. Ese archivo es el quinto de producción; si además hay que bajar la cuota (`terrain_view.jsonc`) serían 6: la historia para, lo dice y se parte.
- El test enlaza `GreeneryLookConversion.cs` en `Presentation.Tests.csproj`, como `SubstratePaletteConversion.cs`.
- La curva entre h y el color (030b) es lo que permite que una hierba rala se note sin tocar la simulación.

- De la 032c (2026-12-27): `ValleyView` debe dar **las dos cosas**, `ValleyConsumers.Greenery` y `TerrainBuildSource.Greenery`; sin la segunda no se pinta el verde inicial. Las texturas de la 032 no se han ejecutado todavía en el motor: esta historia las ejecuta y mide la subida.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Terrain3DView.cs (da al sombreador las texturas de la 032 y el aspecto)
- src/Game/Valley/GreeneryLookConversion.cs (nuevo; de los datos de la 030b a lo que lee el sombreador)
- src/Game/Valley/ValleyView.cs
- src/Game/Terrain/TerrainGreeneryBinding.cs (nuevo; el enlace con el sombreador, ver «Notas de implementación»)
- data/game/terrain_view/terrain_view.jsonc (solo si hay que bajar la cuota; no ha hecho falta)
- Test: tests/Presentation.Tests/Terrain/GreeneryLookConversionTests.cs (nuevo)

## Casos de prueba
Preparación: partida con la semilla de prueba y la escena de los criterios. Qué mirar y condición de paso: cada criterio, en captura.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/vegetacion-032b/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~GreeneryLookConversionTests" -m:1` (commit `8a87b2544`, conversión que devuelve una tabla vacía): 7 de 9 fallan por aserción. Entre ellas:

```
LookOf_CoverBetweenTwoPoints_IsLinearBetweenThem(entry: 204, strength: 0,875)
   Expected: 0,875
   Actual:   0
LookOf_NoView_IsRefused
   Assert.Throws() Failure: No exception was thrown
   Expected: typeof(System.ArgumentNullException)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3285 pasan; Simulation 11037 pasan y 1 omitido; 0 fallan (tras los arreglos de la revisión previa y el `git merge main`). `dotnet format --verify-no-changes` limpio. Sin cambios en `src/Simulation`, `src/Content` ni `data/`: sin lentas, hash ni soak.

**Cómo se han tomado las capturas** (rehechas todas tras la revisión previa, 2026-12-27). Godot desde la línea de órdenes (`--path src/Game --resolution 1920x1080 --disable-vsync -s <guion temporal>`), con cámara propia a 45° y celda de 2 m. Dos series: **camino real** (partida de la semilla `development` a 50x durante 150 s, hasta el día 4; la hierba sale por publicación → réplica → cola → textura) y **hierba de prueba** (partida en pausa, escrita directamente en las texturas de la tarjeta).

**Qué debe mirar el usuario** (`production/informes/evidencias/vegetacion-032b/`). Las cinco manchas en fila (o en columna en arena y grava) son, en este orden, verde/seca: 1/0 · 0,5/0,5 · 0,13/0,87 · 0,07/0,93 · 0/1. Junto a ellas, verde rala (40 %) y una franja diagonal de 3 m.
| Captura | Qué mirar |
|---|---|
| `real-orilla-40m`, `-150m`, `-400m`, `-150m-sin-hierba` | La orilla reverdecida por la partida: franja continua y sin dientes de sierra (criterio 5, en el río). **Sobre grava (h 1/15) es muy tenue**; sobre limo, viva |
| `limo-150m-sin-hierba`, `limo-150m`, `limo-35m-mezclas` | Al agostarse, la paja asoma poco a poco bajo el verde (criterio 3) |
| `cerca-10m` | **A 10 m los mechones se ven borrosos y a cuadros**: decidir si vale |
| `limo-150m-gris`, `arena-150m-gris`, `grava-150m-gris`, `real-orilla-150m-gris` | En gris se distinguen por la textura (criterio 6) |
| `arena-150m`, `arena-40m`, `arena-150m-sin-hierba` | Arena: se reconoce el verde; la paja sola es sutil (criterios 3 y 4) |
| `grava-150m`, `grava-150m-sin-hierba` | Grava: las mezclas se leen con hierba densa de prueba; la de la partida es la de `real-orilla` |
| `lejos-400m`, `lejos-3000m` | De lejos la paja pasa a color plano; a 3 km la hierba de prueba son unos píxeles |
| `llenas-150m`, `-400m`, `-3000m` | Escenas de la medida de GPU: todas las capas llenas (0,5/0,5). El faldón no copia la hierba (mirar en la 039) |
| `movimiento-150m`, `movimiento-400m` | 8 fotogramas seguidos, en gris, con la cámara deslizándose |

**Parpadeo en movimiento.** La cámara avanza 0,37 píxeles por fotograma durante 16 fotogramas; cada uno se compara con la misma vista dibujada al doble de resolución, y se mide cuánto cambia ese error de un fotograma al siguiente (recorte de 800×420, niveles de 0 a 255). A 150 m: media 0,18 con hierba y 0,001 sin ella; ningún píxel salta más de 12. A 400 m: 0,06 y 0,006; 0,0001 % de píxeles sobre 12. No se ve hervor en las series. El ruido que se desvanece tarde se queda como está.

**Sin verificar:**
- Una zanja cavada por el jugador (criterio 5): la orilla comprobada es la del río y el brazo muerto; la escena de la zanja es la 039.
- El movimiento visto por una persona en el juego: solo está medido y en series.
- Una agostada salida de la partida (haría falta que el agua se retirara): la mezcla se comprueba con hierba de prueba.
- Arcilla: no había un parche cerca; es el mismo caso que el limo (h 1).
- Criterio 7 (cambiar `data/` cambia lo que se ve): cubierto por el test de la conversión y el cableado; no se ha probado editando el dato en el juego.

**Medidas** (RTX 4070 Laptop, binario del editor, 1920×1080, sin vsync):
- **Subida real** (cronómetro temporal en `Terrain3DView`, no commiteado), 20 fotogramas con subida, 17 de ellos con los 32 trozos: escribir 0,15 ms de mediana (máximo 0,22); `CommitGreenery` 0,26 ms (máximo 0,61); juntos 0,44 ms (máximo 0,79). Fotograma entero al subir: mediana 3,0 ms y máximo 9,0, frente a 2,0 de los de alrededor; GPU sin cambio (1,59 y 1,60 ms). Cabe en los 2 ms: **no se baja la cuota**.
- **Coste en GPU** (mediana de 3 × 240 fotogramas), sin pintado / capas a cero / **capas llenas**: 150 m 1,16 / 1,27 / 1,33 ms; 400 m 1,43 / 1,57 / 1,65 ms; 3 km 1,91 / 2,34 / 2,42 ms. Peor caso +0,51 ms, casi todo lecturas de textura. En la GPU mínima de ADR-0017 (≈ 0,45 veces) serían unos 1,1 ms, estimado y no medido.

**Revisión de `godot-shaders-specialist`** (032 y 032b juntas): ningún serio; 2 medios y 2 menores.
- Cobertura sin filtrar de lejos (medio): con un píxel de más de una celda se promedian cuatro tomas.
- La cuota por trozos no gobierna la subida, que es por capa (medio): medido arriba, cabe. Si algún día no cupiera, se baja `grass_regions_per_frame_max`, no `grass_uploads_per_frame_max`.
- El recorte cambiaba la cobertura media con la distancia (menor): la irregularidad se limita al margen disponible.
- El ruido se desvanece tarde (menor): sin cambios; en las imágenes fijas no se ve moteado. Depende de la comprobación en movimiento de «Sin verificar».

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
- «Manda el verde» es por cobertura: el verde se pinta encima de la paja, así que la paja asoma en la parte que el verde deja libre (con verde pleno, nada). No se multiplica además la paja por (1 − verde): la atenuaría dos veces.
- La cobertura se suaviza con una B-spline de 3×3 celdas: la franja en diagonal sale recta, y una de una sola celda pierde algo de intensidad en el centro.
- Los tamaños y contrastes de los dos dibujos son constantes del sombreador, como las proporciones del ruido del camino. Colores y curva vienen de `data/`. Si se quieren en `data/`, es otra historia (esquema, migración y enlace).
- Una sombra bajo mechones y hebras, para que la paja se vea sobre arena sin tocar los colores de `data/`.

## Revisión de código
Autorrevisión de `b5627fb30` (2026-12-27), tras `comprobar-antes-de-revisar.ps1` y `comprobar-deuda.ps1`. **Falta la revisión independiente antes de integrar.**
- Capas: la conversión no usa Godot y tiene test; el enlace con el motor va en `TerrainGreeneryBinding`; la vista solo lee la réplica.
- Sin reservas por fotograma: la tabla y la cola se crean al empezar.
- `Terrain3DView` y `ValleyView.Start` siguen por encima de los umbrales orientativos (ya lo estaban).
- Sombreador: con la B-spline son 9 lecturas por píxel de suelo, 45 con píxeles de entre 1 y 2 celdas (cuatro tomas y la central) y 36 de más lejos, haya o no hierba; medido arriba.
- Revisión previa (`previa-r1029-veg032b.md`): los seis hallazgos, arreglados o medidos en esta rama; falta el repaso del revisor.

## Dependencias
- Depende de: 030b, 032.
- Desbloquea: 039.
- Conflictos: `ValleyView.cs` con herramientas 088d4b y 048 y caminos 038; `terrain_view.jsonc` con caminos 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buena la hierba de la orilla.
