# Revisión previa: sesion/r1128-agua-gpu (obras-hidraulicas 012)

> **Fecha**: 2026-12-29 · **Revisión independiente** (r1131-rev-gpu, solo lectura) · **Commit revisado**: `bd109b185` frente a `main` `4657260ee`
> El GLSL lo revisa aparte `godot-shaders-specialist`; aquí solo se ha leído para la paridad con la gemela.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5
Deuda solucionable pendiente: 0

No he encontrado ningún fallo en el código de producción. Los cinco hallazgos son del arnés y de la ficha: hay código nuevo o reutilizado que se puede romper sin que falle ningún caso.

## Hallazgos

**1. (medio) Ningún caso comprueba que la GPU deje en reposo el canal de un trozo que se apaga.** `src/WaterGpu/water_step.glsl`, `still()` → `still_channels()`.
- Quitada la llamada a `still_channels`, pasan los 21 casos de canal que ejecutan pasos o tabla.
- Escenario: una zanja queda en película al refrescar los trozos; su último caudal se queda en la cara, sale en el guardado y vuelve a empujar al despertar el trozo. La gemela sí lo prueba: `ChannelFlowTests.AChannelWhoseChunkGoesStill_IsLeftAtRest` (21 unidades, película de 80).
- El comentario de `ChannelCases.cs:11-15` («a step stills every chunk») despista: las ediciones activan los trozos de los canales, y quien pone sus caudales a 0 es el pase de movimiento.
- Arreglo: llevar ese test al arnés con la pareja GPU/gemela (caudal distinto de 0 antes, 0 después, dos veces por las dos copias) y corregir el comentario.

**2. (medio) Un bloque de registros reutilizado puede traer caudal viejo y nadie lo vería.** `src/WaterGpu/GpuWaterChannels.cs`, `Move()`, el `Clear` del bloque nuevo.
- Quitado ese `Clear`, pasan los mismos 21 casos.
- Escenario: un trozo deja su bloque con agua corriendo; en un paso posterior otro trozo recibe ese bloque con acequias nuevas, que arrancan con el caudal de las anteriores.
- `channel-water-moved` (`ChannelWaterCases.cs`, `RecordsThatMove`) dice que «what they leave behind must not move water again», pero no llega a ese escenario.
- Arreglo: un caso que libere un bloque con caudal y lo reutilice, en otro paso, para caras **nuevas**; debe fallar sin el `Clear`.

**3. (medio) `Compare` no limita la diferencia de agua ni de caudal, y varios casos dependen solo de él.** `ChannelWaterCases.cs`, `Pair.Compare`; lo usan solo `-shut`, `-grow`, `-moved`, `-wakes` y `-film-*`.
- El criterio 3 pide «agua, caudal y resto iguales a los de la gemela». Solo se exige IoU ≥ 0,997 sobre 5 cm, balance, mismas caras y mismos trozos activos.
- Si se pierden los caudales al mover un bloque, `-moved` pasa los pasos 10 y 11 con 851 y 1.066 unidades y 0,28 m²/s de diferencia. Falla en el 20 por poco: IoU 0,990. `-grow` no lo nota, porque el bloque de su cadena no se mueve.
- Si se tira el resto del canal, `-grow` y `-moved` también pasan (sí lo cazan `-tank`, `-river` y `-straight0`).
- `channel-flow-moved` ya no protege esto: antes exigía los caudales cargados bit a bit tras mover los bloques; ahora los dos solvers acaban a 0 en un valle seco y pasa aunque se pierdan. Le ocurre lo mismo a `-removed`, `-shut`, `-first-input` y `-first-input-shut`: comparan las caras con fila, pero todos los caudales son 0.
- Arreglo: límites de agua y caudal en los casos cortos. En lo medido hasta el paso 50, la diferencia sana es ≤ 5 unidades y ≤ 7,5e-4 m²/s. O añadirles `OneStep`, que ya funciona bien.

**4. (menor) En las rectas y los arcos, el IoU y la llegada del agua no comprueban nada.** `ChannelWaterCases.cs`, `Parity`; `ChannelWaterMaps.cs`, `Stroke`.
- En `-straight0`, `-straight45` y `-arcs5` hay **0 celdas** por encima de 5 cm en todos los pasos comprobados (máximo 1.957 unidades; el umbral es 2.000). `WetIoU` devuelve 1 si no hay ninguna, así que el «IoU 1,00000» de la ficha es vacío en esos tres. La paridad la sostiene `OneStep`, que sí es estricto (0 unidades).
- `Far = chain.Faces.Count > 0 ? head : tail` siempre da la **cabecera**, donde entra el agua: «no water at the far end» no puede saltar. El agua sí llega: 150, 212 y 172 celdas mojadas al final.
- Arreglo: `Far` = la celda anterior al desagüe, y en los trazos un umbral de IoU que tenga celdas (por ejemplo, la película).

**5. (menor) La ficha no permite repetir la medida de coste y afirma algo sin comprobar.** Historia 012, «Coste».
- La referencia es «`558133fae`», pero ese commit no tiene las cargas de S-7d (llegan en `7ac9218ca`). Falta decir que es el arnés actual con el `src/WaterGpu` anterior, que es como lo he repetido yo.
- Falta decir que el tiempo por subpaso incluye el resumen del paso y una lectura bloqueante (repartidos entre 20) y que no hay render, que ADR-0020 criterio 1 menciona.
- «El terreno del juego es irregular» sostiene que el +76 % del denso liso no cuente. Debe quedar como supuesto, con destino (la medida en el valle real al montar la 016) o con una medida.

## Comprobado y correcto
- **Paridad de fórmula** con `FaceMoves`, `ChannelFlux`, `SurfaceFlux`, `DitchLevel` y `DitchCells`: superficie de zanja (redondeos incluidos), lado − ancho, solera, dos restos, los dos topes del cuarto con cesión del canal, película, borde, compuerta cerrada y cara sin fila. `mul_div` no desborda con los campos del registro. En `OneStep`: 0 unidades y ≤ 1,1e-4 m²/s.
- **No exigir «bit a bit»** en agua y resto es coherente con ADR-0020 D9 (igualdad solo en extracciones, traslados y servido). Es una lectura del criterio 2: la confirma el usuario.
- **Búferes**: `Generation` sube antes de liberar el primero, así que un crecimiento a medias también se ve; `BindChannels` va tras `Apply` y antes de cualquier despacho; las dos copias siguen a `Current`; el núcleo se libera antes que los canales. La carga de caudales está cubierta (sin ella fallan `-tank`, `-straight0` y `-river`).
- **Mutaciones sin efecto real**: no limpiar `StillSlots`, o conservar solo la copia actual, no cambia nada, porque el pase de movimiento reescribe la otra copia. No son hallazgos.
- **Partida sin acequias**: el trozo sin marca sigue el camino de antes, con una lectura más de cabecera por celda; todos los casos sin canales pasan.
- **Coste repetido** (una tanda por núcleo, GPU al 0 % antes, sin otro Godot; ms por subpaso, misma posición de la serie):

| Carga | Sin canales | Este núcleo | Diferencia | Tope |
|---|---|---|---|---|
| 0 | 1,189 / 1,196 | 1,176 / 1,193 | −1,1 / −0,3 % | 5 % |
| 200 dispersas | 1,195 / 1,194 | 1,195 / 1,202 | 0 / +0,7 % | 5 % |
| 200 agrupadas | 1,195 / 1,185 | 1,184 / 1,193 | −0,9 / +0,7 % | 5 % |
| 2.000 | 1,197 / 1,192 | 1,262 / 1,261 | +5,4 / +5,8 % | 10 % |

  Coincide con la ficha. El caso denso no lo he repetido.

## Filtro y pruebas
- `comprobar-premisas`, `comprobar-historia` y `comprobar-deuda`: sin hallazgos nuevos. TD-490 y TD-485, las dos M, ya van en la 046b de hidrología.
- Build sin avisos. Rápidas: 15.366 pasan, 0 fallan, 1 omitida.
- Arnés: 91 casos pasan, 0 fallan. No pasados: los `measure-*`, `channel-cost`, `channel-core-cost-dense` y los `no-compute`.
- Mutaciones hechas y deshechas en el worktree del revisor; la rama no se ha tocado.

## Pendiente fuera de esta revisión
- El informe de `godot-shaders-specialist`. `MaxChannelDepth` y el N van en la 012a; la lámina de la vista, en la 012b.
