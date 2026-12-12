## Revisión adversaria del núcleo del agua (`sesion/r35-revision-agua`, 2026-12-12)

**Alcance.** `src/Simulation/Water` (historias de hidrología 003 a 006, 030 y 031) frente a ADR-0001, ADR-0004, `agua-nucleo.md` §2–§5, la especificación y `pruebas.md`. Revisión de lectura más 15 sondas temporales (`tests/Simulation.Tests/Water/ProbeAdversarialTests.cs`, ejecutadas en Release y filtradas; borradas). Todas con el planificador real, los parámetros de `data/water/core` y **R = 8** (los tests de la gemela usan R = 1).

**Veredicto.** No he conseguido romper el núcleo en lo que exige hoy: **ninguna sonda perdió ni creó una sola unidad de agua**, y el resultado es bit a bit igual con trozos de 4, 8, 16 y del mapa entero, con periodo de activación igual al lado del trozo, con 1, 5 y 7 hilos, en mapas no cuadrados y tras guardar y cargar a mitad de partida. Hay **un hallazgo de coste importante (H1, decisión del usuario)**, **uno preventivo para los canales (H2)**, **uno de robustez (H3)** y una lista de riesgos para la GPU (§ GPU).

### Lo que resiste (con cifras)
| Sonda | Caso | Resultado |
|---|---|---|
| P1 | Rotura de presa de 4 m en ladera del 25 % con escalón de 3 m, 64 × 64, 40 pasos | Igual al mapa de un solo trozo en cada paso (agua, caudal y resto) con trozo/periodo 4/4, 8/8, 16/8, 16/16 y 16/8 con 7 hilos. Balance 0 |
| P12 | 48 × 12, trozos de 4 (12 × 3), periodo 4, 5 hilos, frente a trozos de 12 | Idéntico |
| P2 | 30 pasos con extracciones en celdas secas y mojadas, traslados encadenados A→B→C entre trozos lejanos e inactivos y aporte en una esquina seca | Igual al denso; total = inicial + aportes − servido, exacto |
| P3 | Guardar en el paso 15 (estado + los 8 resúmenes pendientes) y cargar en un solver nuevo | Los 15 pasos siguientes, idénticos al que no se cortó |
| P4 | Aporte súbito de 1, 5 y 20 m en una celda de un llano seco, con el planificador 8 pasos atrás (2 subpasos durante 8 pasos con Courant ≈ 200) | Sin excepción, balance 0; el tope del donante lo absorbe. Al cabo de 30 pasos, nivel a ± 2,1 / 0,8 / 1,3 mm |
| P6 | Embalse de 30 m sobre un escalón de 10 m | Balance 0; nivel final 20,0000 ± 0,3 mm. **865 subpasos por paso** (ver H1b) |
| P7 | Lámina estacionaria por pendientes del 1, 10 y 50 % alimentada arriba | Perfil liso, sin dientes de sierra; balance 0 |
| P8 | Rotura simétrica este-oeste (las caras se evalúan solo de oeste a este) | Espejo exacto: 0 unidades de diferencia |
| P9 | Cinco extracciones de `int.MaxValue` sobre una celda de 50 m | Reparto exacto (400.000 cada una), sin desbordar |
| P11 | Lluvia (como aportes) de 100 y 1.000 unidades/celda/paso (150 y 1.500 mm/h) 60 pasos sobre lámina de 2 cm en llano con baches, y 140 pasos de calma | Balance 0; nivel a 1,95 mm y **3,00 mm** (en el borde de CA-01b, pero con una lluvia irreal) |
| P13 | Lago con playa del 2 % tras arranque brusco | Ni una celda pasa de mojada a seca en 50 pasos tras asentar |
| P14 | Escalera de 7 pozas con labio de 0,3 m, llenada y 300 pasos de calma | Balance 0; cada poza queda 0,1–0,9 mm sobre su labio (vertido asintótico, físico) |
| P10 | Película de 0,07 mm (bajo `lamina_minima`) junto a una poza de 0,5 m | La poza la absorbe; 0,38 mm de diferencia final |

Revisado además a mano: el resto nunca invierte el signo del movimiento (|resto| < 1 unidad), así que el tope de 1/4 del donante garantiza agua ≥ 0; la regla «período ≤ lado del trozo» es exacta (el agua avanza una celda por subpaso y la activación se refresca por índice de subpaso y siempre en el 0); el reparto BT de `WaterSources` no puede quedarse con unidades sin repartir; las caras de celdas secas siempre quedan con caudal y resto 0, por eso apagar un trozo y limpiar sus celdas no cambia nada.

### H1 — Importante (coste; decisión del usuario): las películas que no pueden moverse mantienen activos los trozos para siempre
- **Qué pasa.** Un trozo está activo si alguna celda tiene agua > 0 (`HoldsWater`). Pero una cara no mueve nada si su lámina es ≤ `lamina_minima` (0,1 mm = 4 unidades). Después de que el agua escurre por una ladera, cada celda se queda con una película de 1–4 unidades que **no puede moverse nunca** y que mantiene su trozo y los 8 vecinos activos.
- **Cifras (P5).** Ladera del 2 % de 64 × 64 con 1 cm de agua, 400 pasos: las **3.584 celdas de la ladera siguen mojadas** (máx. 4 unidades), con el 1,0 % del agua, y **16 de 16 trozos siguen activos**. A 4 km, tras una tormenta en todo el mapa, el solver calcula el mapa entero en cada subpaso hasta que algo quite las películas.
- **Por qué importa.** La activación (TR-agua-004) es lo que hace caber el presupuesto de ADR-0001 D14; hoy nada retira las películas (la evaporación y la infiltración, F4 y ADR-0013, no existen aún), y aun con ellas, de noche o en invierno (ET0 ≈ 0) tardarían horas de juego. Es el escenario «la lluvia acumulada activa todo el mapa» de D14, pero permanente.
- **Corrección propuesta (exacta).** Contar como «con agua», para activar, solo la celda con más de `lamina_minima` en unidades (> 4). Demostración: entre dos celdas con ≤ 4 unidades la lámina de la cara (`máx(superficie) − máx(fondo)`) es ≤ la mayor de las dos películas ≤ 4 unidades, así que la cara devuelve `default`; un trozo con solo películas y sin vecinos por encima del umbral está quieto y apagarlo no cambia el resultado bit a bit. El umbral en unidades se calcula con la misma comparación que `SurfaceFlux.Move` (`unidades × profundidad_por_unidad ≤ lamina_minima`, en `double`), no con un 4 escrito a mano: si el producto redondea por encima, la frontera se mueve una unidad. Hay que mantener (a) las películas en el estado (no limpiarlas al apagar: hoy `ClearCell` las borraría y perdería agua), (b) el resumen de esos trozos (hoy `FinishStep` solo resume los activos: las películas desaparecerían de `volume` y `wetCells`) y (c) cuando llegue F4, una pasada barata de evaporación sobre las películas.
- **Decisión.** Cambia la regla de `agua-nucleo.md` §3 («marca activo cada trozo con agua»). **Recomendada: aplicar el umbral** en una historia corta antes de la 029 (afecta al núcleo `activate` de GPU). Alternativa: dejarlo y confiar en F4 (coste de mapa entero tras cada tormenta).

**H1b — Nota de coste (sin decisión urgente).** El número de subpasos es global (§4): un embalse de 30 m en cualquier rincón obliga a 865 subpasos por paso a todo el mapa activo (frente a 158 con 1,3 m; P6). Con presas del jugador, una lámina honda local encarece todo el mapa ×5. Conviene que el spike o la historia de presupuesto de GPU midan ese caso; la salida natural sería un subpaso local por trozo, que hoy ADR-0001 no contempla.

### H2 — Preventivo (historias de canales, ADR-0020): la regla «período ≤ lado del trozo» deja de valer con conductos y enlaces diagonales
`ThrowIfWaterCouldOutrunTheActiveChunks` supone que el agua cruza una sola cara por subpaso. El enlace de conducto salta la celda de muro (2 celdas por subpaso) y los enlaces extendidos (TFx) son diagonales. Con trozos de 16 y período 8 (los de `data/`), un conducto en el borde de un trozo llega justo al límite; con otros datos, el agua saldría de los trozos activos y se **perdería** (la cara la calcula su dueña activa y la celda de destino inactiva no aplica la entrada). **Propuesta:** en la historia de canales, validar `período × salto_máximo ≤ lado` (salto 2 con conductos) y añadir la sonda P1 con un conducto en el borde de un trozo.

### H3 — Menor (robustez): una excepción en el subpaso 0 deja el solver bloqueado y reaplica las extracciones
- **Reproducción (P15).** Celda con `int.MaxValue − 10` unidades y un aporte de 100: `Advance` lanza `OverflowException` desde `WaterSources.Apply` **después** de haber restado las extracciones de `_current`. El paso queda pendiente: un segundo `Advance` vuelve a ejecutar el subpaso 0 y **resta las extracciones otra vez** antes de volver a fallar; `ExportState` y `BeginStep` lanzan `InvalidOperationException` para siempre.
- **Gravedad.** Baja: hace falta una lámina de ~53 km. Pero cualquier excepción futura dentro de un subpaso (p. ej. `SetFlow` con NaN) deja el mismo estado a medias sin forma de salir ni de guardar.
- **Corrección propuesta.** Validar en `BeginStep`, antes de tocar el estado, que ningún destino de traslado ni aporte desborda (suma en `long`), y documentar que un fallo dentro de `Advance` invalida el solver (hay que volver a `Load`).

### Menores (sin consecuencia hoy)
- `FinishStep` reserva un `ChunkWater[ChunkCount]` (≈ 375 KB a 4 km) y un cierre por trozo activo en cada paso; a 120 pasos/s son ≈ 45 MB/s para el GC en SimCli y /soak-test. Basta con reutilizar el arreglo (el resumen ya copia con `ToArray`). Disparador: la primera medida de SimCli a 4 km.
- `TryTakeSummary` es el único que vacía `_summaries`: un llamador que no recoja algún resumen deja crecer el diccionario sin límite. El contrato lo da por hecho; conviene un tope de R + 1 o una aserción.
- `RequestSheet(k)` con k anterior al paso en curso no se cumple nunca y no avisa.
- Los tests de la gemela (`WaterTestValley`) usan R = 1; el retardo real es 8. P4 muestra que R = 8 se absorbe bien, pero ningún test del repositorio lo ejerce: `agua-nucleo.md` §4 pide «con R = 8 se revalida en la primera historia del agua».
- La lluvia y las ediciones de cota lanzan `NotSupportedException`: correcto mientras no haya historia, pero «lluvia fuerte sobre lámina fina» solo se ha podido probar como aportes (P11).

### Qué romperá la versión de GPU (029, 029b, 029c)
1. **El mismo entero por cara en las dos celdas.** La gemela calcula cada cara una vez (dueña, oeste→este, norte→sur) y luego aplica en una segunda pasada: la conservación es estructural. `step_fused` calcula las cuatro caras de cada celda, es decir, **cada cara dos veces, en dos invocaciones distintas**. Si el compilador del sombreador contrae de otra forma (FMA) o reordena en una de las dos, los dos lados redondean distinto y se crea o se pierde agua. **Exigir:** una sola función con los argumentos orientados como en `SurfaceFlux.Move` (`from` = oeste/norte siempre), cálculo marcado `precise`, y un test de balance exacto en GPU de ≥ 10⁵ pasos en un mapa rugoso (P1 vale de plantilla). Si no se puede garantizar, núcleo en dos pasadas como la gemela.
2. **El resto por cara.** La gemela lo guarda en coma fija de 2⁻³⁰ (`int`); `agua-nucleo` §2 dice `float` en el núcleo medido y «la conversión está por fijar». ADR-0001 D13.5 pide el mismo formato de estado con los dos solvers, así que un guardado de GPU cargado en SimCli no continuaría igual. **Recomendada:** usar en la GPU el mismo `int` en coma fija (aritmética entera exacta en el sombreador) y cerrar ese «por fijar» en 029b.
3. **Trozos apagados.** La gemela limpia agua, caudal y resto de las dos copias al apagar un trozo. La GPU tiene que hacer lo mismo (o garantizar que nunca quedan valores), porque `NeighbourFlow` y la cara oeste/norte de una celda activa leen caudales de celdas de trozos apagados.
4. **El planificador lee el resumen del solver.** `maxDepth` debe ser exactamente `techo(agua / 4)` en entero; un `float` intermedio daría otro número de subpasos y el hash divergiría en cascada (D11 tolera diferencias entre G y la gemela, pero no dentro del mismo solver).
5. **Coste.** H1 (películas) y H1b (embalse hondo: 865 subpasos) son los dos casos que más pesan en el presupuesto de D14; conviene que 029 los mida.
6. **Fallo a mitad de paso (H3).** En GPU, un despacho fallido o un dispositivo perdido deja el mismo estado a medias: definir qué hace la simulación (recargar desde el último guardado o la última exportación).

### Decisiones para el usuario
1. **H1: ¿activar solo con agua por encima de `lamina_minima`?** Recomendada: sí, en una historia corta antes de 029 (cambia `agua-nucleo.md` §3; resultado idéntico, coste mucho menor tras la lluvia).
2. **GPU, punto 2: ¿resto por cara en `int` de coma fija también en la GPU?** Recomendada: sí (cierra el «por fijar» de §2 y el formato único de D13.5).

### Para la principal
- Abrir las historias o anotaciones de H1 (tras la decisión), H2 (en la historia de canales) y H3 (corta, de robustez).
- Pasar los puntos 1 a 4 de «GPU» a los criterios de 029b y 029c.
