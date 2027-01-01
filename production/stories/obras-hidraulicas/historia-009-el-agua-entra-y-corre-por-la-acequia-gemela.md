# Historia 009: El agua entra y corre por la acequia (caudal de canal en la gemela)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH1, OH3 (gemela) y OH12
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r1119-agua-acequia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1119: arreglos de la revisión previa)

## Contexto
**Origen**: el momento de referencia de la especificación: «el agua entra en la acequia sin que nadie la ordene» (pilar 2). Es la física del canal de cara en la gemela; la GPU hace lo mismo en la 012 y se compara con esta. Historia de núcleo: `qa-tester` revisa los criterios antes de `Lista` (`.claude/rules/sesiones.md`, revisión independiente, punto 2) y la implementa Opus.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 9; casos límite 1, 4 y 17 con criterio propio abajo; los casos 2, 3 y 18 (compuertas, conductos, uniones) quedan fuera de esta historia (OH5, OH7, OH11).
**Pruebas**: CA-10, CA-17 (sin lámina en el arranque no entra), CA-23 (hash), CA-45 solo la parte sin uniones `[PREGUNTA: aplicada la recomendada: uniones con agua (OH11) fuera de lo jugable mínimo]`.
**Requisitos**: TR-agua-015, TR-agua-016.
**ADR**: ADR-0020 (aprobado), D1, D3 (un trozo sin marca ejecuta el núcleo sin canales), D9 y «Criterios de validación» 2 y 8; nota de S-7d; ADR-0001 (aprobado), D4, D11 y nota del 2026-12-04 (la difusión θ solo en la superficie); `docs/20-arquitectura/agua-nucleo.md` §3 («`step_fused` por dentro») y §6.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `FaceMoves.MoveFace` (`src/Simulation/Water/FaceMoves.cs:50`) calcula una sola lámina por cara con `SurfaceFlux.MoveSheet` (`SurfaceFlux.cs:97`) y el lado `FaceSide(bed + water, bed, water)` (`FaceMoves.cs:78`). Es el bucle más caliente de la gemela (comentario de `FaceMoves.cs:10`).
- El algoritmo de referencia medido está en el prototipo `prototypes/spike-nucleo-canales/godot/` (TFx) y sus fichas `docs/30-investigacion/spike-esquina-canales.md`, `spike-acequias-libres.md` y `spike-nucleo-canales.md`: se **reescribe** con TDD, no se copia.

## Criterios de aceptación
- [x] En un trozo marcado (007), el lado de una celda con zanja usa η de `DitchLevel` como superficie, para sus cuatro caras; y cada cara con fila suma el **caudal de canal**: sección rectangular del ancho de la fila, solera en `channelBed`, misma superficie libre de las dos celdas, el largo `L_k` cuantizado como distancia de la pendiente, fricción semiimplícita como la superficie y sin difusión θ. El tope del donante (1/4) se aplica a la suma de los dos caudales. Test antes (aserción que falla, CA-10 reducido: una cadena recta de 10 caras de 0,5 m, solera 0,3 m bajo la superficie de un depósito de 1 m de hondo y 20×20 celdas, R y fricción de `data/water/core`; tras 600 pasos la última celda tiene ≥ 10 mm de lámina sobre su fondo; hoy, 0). — `ChannelFlowTests.AChainBelowTheSurfaceOfAPit_FillsItsLastCell`
- [x] Borrar la fila de una cara con agua en la zanja en mitad de la corrida: balance 0, sin celdas negativas, el agua queda en la celda (η vuelve a cota + W) y el caudal de canal y su resto van a 0 (D1). — `ChannelFlowTests.RemovingARowWithWaterInIt_...`
- [x] La película se mira con η − fondo en las celdas con zanja: una zanja con 1 mm de agua sobre su fondo y la celda seca no mueve nada si la película es mayor; test de frontera con película − 1 y + 1. — `ChannelFlowTests.AThinSheetOnTheFloorOfADitch_MovesOnlyAboveTheFilm`
- [x] Un trozo **sin marca** ejecuta exactamente el código de hoy: el estado tras 1.000 pasos de un escenario sin canales es igual a un hash dorado fijado en el test con el código de antes de la historia (como el `53c88b320adbd892` del día 1 12:00) y ese punto no cambia. CA-23: mismo hash tras 1.000 pasos con el paso hecho de una vez y repartido en N trozos (como el criterio 8 de la 012). — `ChannelFreeGoldenTests`; `AStepRunInPieces_LeavesTheSameState`; punto del día 1 en «Verde final»
- [x] CA-10 completo: con la solera por encima de la superficie del depósito no entra nada (caso 1); con el depósito vacío tampoco (CA-17, caso 4). — `AChainWithASillAboveTheSurfaceOfThePit_GetsNothingBeyondIt`, `AChainFromAnEmptyPit_GetsNothing`
- [x] Balance 0 con saldos y 0 celdas negativas en todos los casos; mismo hash con 1 y 16 hilos (criterio 8). — `WithOneAndSixteenThreads_TheStateIsTheSame` y el balance de cada test
- [x] Criterio 2 de ADR-0020, con los escenarios del spike S-7c como tests de la gemela (recta a 0° y a 45°, arco de 5 m, giro de 90°, con aporte constante en la cabecera): caudal en régimen ≤ 5 %, llegada ≤ 10 % y almacenado ≤ 10 % frente a las referencias de su ficha, con balance 0 y 0 celdas negativas en cada escenario. Sin el planificador de la 010, los tests fijan a mano un número de subpasos suficiente para que el Courant del canal sea ≤ 1; que el planificador lo garantice solo es criterio de la 010. Si pasan de 10 s, `[Trait("Category", "Slow")]`. — `ChannelFidelityTests`: llegada 11 min (ref. 11), régimen 0,0300 m³/s, almacenado 27,5–27,8 m³ (ref. 28,7), balance 0
- [x] OH12: arranque en seco con 1 m de ancho y R = 8: se mide la llegada y se anota (dato aceptado: +20 %; no falla el test). — `AWideDitch_FilledDry_Arrives`: llegada 11 min (ref. 10, +10 %), 55,1 m³
- [x] En el valle (semilla 1, el escenario de la 006): el agua del río entra en la acequia y la última celda llega a ≥ 10 mm antes de 2 días de juego `[PREGUNTA: aplicada la recomendada: tope generoso para que falle si no llega; el tiempo real se anota]`. Test de `Session`, lento. — `SessionDitchesValleyTests.TheWaterOfTheRiver_...`: 0,514 m en el extremo a los 110 pasos (primera comprobación a los 10, cada 10)
- [ ] Coste: la medida de la gemela sin acequias y con 200 de 200 m frente a `main` se anota (≤ 5 %, ADR-0020 criterio 1); si la máquina está cargada, queda pendiente en reposo. — **PENDIENTE**: la principal pasaba la batería durante la sesión; medir en reposo

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Water/SurfaceFlux.cs (la ecuación de la lámina, compartida con el canal)
- src/Simulation/Water/ChannelFlux.cs (nuevo: el caudal de canal de una cara)
- src/Simulation/Water/FaceMoves.cs (η en el lado y el segundo caudal en los trozos marcados)
- src/Simulation/Water/CpuWaterSolver.cs (pasa zanjas y marcas a `FaceMoves`; pone a 0 caudal y resto al borrar una fila)
Tests: `tests/Simulation.Tests/Water/` (nuevos; los de S-7c en una clase aparte, lentos si hace falta), el de `Session` del valle y `tests/WaterGpu.Harness/ChannelCases.cs`.

## Fuera de alcance
- Planificador con canales (010): hasta entonces N sale solo de la superficie; los tests fijan el número de subpasos a mano (criterio 5) o usan casos donde el río es el agua más honda (ADR-0020 D4: con río, N₂ no añade nada).
- **Qué ven los demás sistemas de una celda con agua solo en la zanja** (caminos, obras bajo agua, inundación): hoy leen el agua de la celda como lámina sobre 4 m² `[PREGUNTA: aplicada la recomendada: no se cambia aquí; una celda con la zanja llena puede contar como «con agua visible» para ellos; se decide con el usuario antes de que haya obra con colonos]`.
- GPU (011, 012), compuertas, conductos, uniones con agua.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres; mirar las de CARPETA de `src/Simulation/Water/` por si el disparador es «cuando lleguen los canales».

## Qué cambia en el hash, la huella y el soak
Con acequias, el agua cambia; sin ellas, nada (test de igualdad bit a bit y punto del día 1). La principal pasa el soak corto en la tanda.

## Dependencias
- Depende de: 006, 007, 008.
- Desbloquea: 010, 012 (la referencia de la paridad).
- En serie con: cualquier historia de hidrología que toque `FaceMoves.cs`, `SurfaceFlux.cs` o `CpuWaterSolver.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación; medida de coste o su pendiente.
**Fallo inicial** (2026-12-29, antes de implementar): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChannelFreeGolden|FullyQualifiedName~ChannelFlowTests"` y, en Release, `--filter "FullyQualifiedName~SessionDitchesValleyTests.TheWater|FullyQualifiedName~ChannelFidelity"`.
```
ChannelFlowTests.AChainBelowTheSurfaceOfAPit_FillsItsLastCell                 0 m
ChannelFlowTests.AThinSheetOnTheFloorOfADitch(unitsFromTheFilm: 1)            Assert.Equal() Expected: True  Actual: False
ChannelFlowTests.RemovingARowWithWaterInIt_...                                Assert.NotEqual() Expected: Not 0  Actual: 0
ChannelFidelityTests (straight0, turn90, arcs5, straight45)                   Assert.InRange() Range: (0,0285 - 0,0315)  Actual: 0
ChannelFidelityTests.AWideDitch_FilledDry_Arrives                             Assert.True() Expected: True  Actual: False
SessionDitchesValleyTests.TheWaterOfTheRiver_...                              0,007 m at the end of the ditch after 2880 steps.
```
`ChannelFreeGoldenTests` no falla antes: es la guarda de que sin acequias no cambia nada (su hash se tomó con el código anterior).
**Verde final** (2026-12-29):
```
dotnet build / dotnet format --verify-no-changes                      sin avisos
dotnet test TheGrass.sln --filter "Category!=Slow"                    11544 pasan, 0 fallan, 1 omitido (11539 de la tanda más 5 casos de la 008 recuperados después y pasados con su clase)
Release, Category=Slow, carpeta Water                                 27 pasan, 0 fallan
Release, Category=Slow, carpeta Session                               39 pasan, 0 fallan
SimCli --seed 1 --days 2 (Release): día 1 12:00 = 53c88b320adbd892 (sin cambio), sin violaciones
```
El soak (`/soak-test`) lo pasa la principal en la tanda.

**Arreglos de la revisión previa** (2026-12-29, r1121: 4 hallazgos):
1. **Arnés de GPU**: los 5 casos que la rama rompía comparan la GPU con el resultado escrito en cada uno, hasta la 012. `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <casos>` (RTX 4070 Laptop):
```
channel-flow-removed: PASS
channel-flow-shut: PASS
channel-flow-first-input: PASS
channel-flow-first-input-shut: PASS
channel-flow-moved: PASS
```
   También pasan `new-solver-dry`, `channel-table`, `channel-flows`, `channel-table-load` y `channel-bytes`. Este último cerraba Godot con una violación de acceso, y no por la rama (ni el caso ni `src/WaterGpu` habían cambiado en ella): terminaba con una lectura en vuelo (TD-514). Ahora espera a la GPU.
2. **Fórmula y criterios**: tests nuevos. Se ha roto el código a propósito, una pieza cada vez, y cada rotura hace fallar al menos un test:
   - tope de la suma de caudales, tope de los enteros, `L_k` y lado − ancho: `ChannelFluxTests`;
   - conducto: `ChannelFlowTests.AShutFaceOrAConduit_LetsNothingThrough`;
   - restos al cargar: `ChannelSweepTests` (6 mapas aleatorios con ediciones y guardado cada 7 pasos, trozos activos frente a todos);
   - `IsAboveFilmInItsDitch`: `ChannelSweepTests`;
   - `StillChannel`: `ChannelFlowTests.AChannelWhoseChunkGoesStill_IsLeftAtRest`;
   - `FirstChunks`: `ChannelFlowTests.AChannelDugUnderAFilmInAStillChunk_LetsItOut`.

   Ninguna de las tres últimas sobra. Sí es redundante hoy en la gemela poner a 0 el caudal al cerrar una compuerta (`PutChannel`): la cara cerrada ya se escribe a 0 en el paso. Se deja porque lo pide ADR-0020 D1.
3. **Tests de la 008**: `ShutGate_...` reabre con agua y compara con una cara que arranca de 0; `FirstStepAfterALoad_...` carga con agua en la acequia y compara con la partida sin cortar.
4. **Comentarios** de `SurfaceFlux` corregidos.

Tras los arreglos: formato sin avisos; rápidas de la solución, 11562 y 3677 pasan, 0 fallan, 1 omitido; lentas de `Water` en Release, 27 pasan, 0 fallan. En producción solo cambian comentarios: no se repiten el punto del día 1 ni las lentas de `Session`.

**Coste** (pendiente en reposo): gemela sin acequias y con 200 de 200 m frente a `main`, ≤ 5 % (ADR-0020, criterio 1).

**Decisiones propias** `[PREGUNTA: aplicada la recomendada]`:
1. En una cara con canal que conduce, la lámina ocupa lado − ancho (como S-7c): sin contar dos veces el agua sobre la zanja (`ChannelFlux.Move`).
2. Lámina y canal llevan cada uno su resto; si la suma entera pasa del cuarto del donante, cede el canal y pierde su resto (S-7c usaba un solo resto).
3. Una cara con apertura 0 o de conducto no lleva caudal de canal; una apertura intermedia cuenta como abierta hasta la historia de compuertas (`ChannelFlux.Carries`).
4. Un trozo con zanja sigue activo por la lámina sobre el fondo de zanja, no por las unidades de la celda; una cara con canal editada activa su trozo (`CpuWaterSolver`).
5. Tests de la balsa: borde 0,1 m sobre el agua, cara de salida 0,3 m bajo el fondo de la balsa y 200 subpasos de 60 s (con 120, el metro de agua oscilaba solo). CA-10 con 0,1 m de agua.
6. Tres tests de la 008 cambiados: esperaban caudales puestos a mano en caras secas, que ahora se calculan. Los dos que quedaron más débiles se han completado (arreglo 3).

**Deuda**: `comprobar-deuda` solo da TD-434, TD-452 y TD-485, de carpeta; ningún disparador cumplido.

## Revisión de código
Revisión independiente (r1121, `previa-r1119-agua-acequia.md`): CON DEFECTOS, 4 hallazgos, arreglados en la rama (ver «Arreglos de la revisión previa»). Repaso del revisor: APROBADA, 0 hallazgos (2026-12-29).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
