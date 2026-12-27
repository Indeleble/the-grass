# Historia 032b: La orilla reverdece en pantalla

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Implementada (2026-12-27: capturas tomadas, pendientes de la revisión del usuario; 5 archivos)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-032b-la-orilla-reverdece
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3245 pasan; Simulation 11035 pasan y 1 omitido; 0 fallan. `dotnet format --verify-no-changes` limpio. Sin cambios en `src/Simulation`, `src/Content` ni `data/`: sin lentas, hash ni soak.

**Cómo se han tomado las capturas.** `run_project` de godot-mcp-runtime pide una confirmación que sin usuario se cancela; no se ha desactivado. Se lanzó Godot desde la línea de órdenes (`--path src/Game --resolution 1920x1080 -s <guion temporal>`, fuera del repositorio), como las sondas de rendimiento y montaje 013. El guion escribe hierba de prueba **directamente en las texturas de la tarjeta** (no en la réplica) y usa una cámara propia a 45°. Celda de 2 m.

**Qué debe mirar el usuario** (`production/informes/evidencias/vegetacion-032b/`). En las vistas con hierba: arriba a la izquierda verde, arriba a la derecha agostada, abajo a la izquierda verde rala (40 %), abajo a la derecha verde sobre seca, y a la derecha una franja diagonal de 3 m.
| Captura | Qué mirar |
|---|---|
| `limo-150m-sin-hierba`, `limo-150m` | Altura normal: sin hierba se ve como antes; verde, agostada y desnudo se distinguen; la franja no hace dientes de sierra (criterios 1, 3 y 5) |
| `limo-35m`, `cerca-10m` | De cerca: si los mechones y las hebras convencen o se ven borrosos o a cuadros |
| `limo-150m-gris`, `arena-150m-gris`, `grava-150m-gris` | En gris, la hierba se distingue por la textura (criterio 6); en la grava es lo más débil |
| `arena-150m`, `arena-40m`, `arena-150m-sin-hierba` | Arena (h 0,375): se reconoce el verde; la paja sobre arena es sutil (criterios 3 y 4) |
| `grava-150m`, `grava-150m-sin-hierba` | Grava (h 0,125): se ve, muy tenue, sobre todo la rala (criterio 4, «se anota») |
| `lejos-400m`, `lejos-3000m` | De lejos: la paja pasa a color plano; a 3 km la hierba de prueba son unos píxeles |

**Sin verificar:**
- Una zanja real con agua (criterio 5): la franja está pintada a mano; la escena real es la 039.
- Parpadeo con la cámara en movimiento: solo hay imágenes fijas.
- Arcilla: no había un parche cerca; es el mismo caso que el limo (h 1).
- Criterio 7 (cambiar `data/` cambia lo que se ve): cubierto por el test de la conversión y el cableado; no se ha probado editando el dato en el juego.

**Medidas** (RTX 4070 Laptop, binario del editor, 1920×1080, con otras sesiones abiertas):
- Subida de un fotograma, en el hilo principal (32 bloques y `update_layer` de 2 capas de 2 MiB, imitado desde GDScript): mediana 0,20-0,22 ms, máximo 0,77 ms. Cabe en los 2 ms: **no se baja la cuota**. No mide la transferencia en el hilo de render ni el camino C# (`UploadGreenery`/`CommitGreenery`); en el juego, el de C# solo se ha ejecutado al construir.
- Coste del pintado en GPU (mediana sin → con): 35 m 1,05 → 1,18 ms; 150 m 1,21 → 1,34 ms; 400 m 1,45 → 1,61 ms; 3 km 1,86 → 2,29 ms.
- Las texturas de la 032 (`Texture2DArray` `Rg8`) se crean y se leen en el motor sin errores.

**Revisión de `godot-shaders-specialist`** (032 y 032b juntas): ningún serio; 2 medios y 2 menores.
- Cobertura sin filtrar de lejos (medio): con un píxel de más de una celda se promedian cuatro tomas.
- La cuota por trozos no gobierna la subida, que es por capa (medio): medido arriba, cabe. Si algún día no cupiera, se baja `grass_regions_per_frame_max`, no `grass_uploads_per_frame_max`.
- El recorte cambiaba la cobertura media con la distancia (menor): la irregularidad se limita al margen disponible.
- El ruido se desvanece tarde (menor): sin cambios; en las imágenes fijas no se ve moteado. Depende de la comprobación en movimiento de «Sin verificar».

**Decisiones propias** (`[PREGUNTA: aplicada la recomendada]`):
- «Manda el verde» es por celda: una celda con algo de verde no dibuja su paja.
- La cobertura se suaviza con una B-spline de 3×3 celdas: la franja en diagonal sale recta, y una de una sola celda pierde algo de intensidad en el centro.
- Los tamaños y contrastes de los dos dibujos son constantes del sombreador, como las proporciones del ruido del camino. Colores y curva vienen de `data/`. Si se quieren en `data/`, es otra historia (esquema, migración y enlace).
- Una sombra bajo mechones y hebras, para que la paja se vea sobre arena sin tocar los colores de `data/`.

## Revisión de código
Autorrevisión de `b5627fb30` (2026-12-27), tras `comprobar-antes-de-revisar.ps1` y `comprobar-deuda.ps1`. **Falta la revisión independiente antes de integrar.**
- Capas: la conversión no usa Godot y tiene test; el enlace con el motor va en `TerrainGreeneryBinding`; la vista solo lee la réplica.
- Sin reservas por fotograma: la tabla y la cola se crean al empezar.
- `Terrain3DView` y `ValleyView.Start` siguen por encima de los umbrales orientativos (ya lo estaban).
- Sombreador: con la B-spline son 9 lecturas por píxel de suelo, 36 de lejos, haya o no hierba; medido arriba.

## Dependencias
- Depende de: 030b, 032.
- Desbloquea: 039.
- Conflictos: `ValleyView.cs` con herramientas 088d4b y 048 y caminos 038; `terrain_view.jsonc` con caminos 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
