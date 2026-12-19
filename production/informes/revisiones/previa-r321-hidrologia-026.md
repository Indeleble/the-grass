# Revisión previa: sesion/r321-hidrologia-026 (historia hidrología 026, inundación junto al cauce)

> **Fecha**: 2026-12-19 · **Revisor**: sesión r329-previa-r321 (solo lectura, Opus) · **Diff**: `main...sesion/r321-hidrologia-026` (31a887ed test → 3d3aa133 feat → dc1790d4 docs)
> **Referencias**: hidrología regla 14, Estados y validación (especificación, l. 85-86, 124, 383); `pruebas.md` CA-17a-d y CA-47; ADR-0022 D5; ADR-0029 D3/D4.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Water` en el worktree de la rama: sin hallazgos.
- La batería: la cita la ficha (rápidas 8630 en verde, lentas de `Water` 38 en verde en `3d3aa133`); el último registro de `production/informes/baterias/` (2026-12-19) es de `main`. No se ha compilado ni ejecutado ningún test.

## Lo comprobado sin hallazgo
- **Regla 14**: entra con `>` orilla + margen y sigue con `>=` orilla + margen − histéresis (`FloodStates.cs:158`), lo que corresponde a «supera en más de» y «baja de». Las celdas del cauce nunca están Inundado, y se pide conexión por caras con agua visible desde las celdas del cauce que tienen agua. La orilla es el máximo dentro de la distancia mínima + tolerancia (`BankElevation.cs:72-77`). Los valores vienen de `data/water/hydrology` (011), con la restricción estricta en `HydrologyValidator.cs:55`.
- **Mutaciones**, todas detectadas por los tests:
  - invertir la histéresis: `CA17b_Falling…` (0,17 → Wet) y `CA17b_Rising(0,2)` (→ Flooded);
  - `>` → `>=` en el margen: `CA17b_Rising(0,2, Wet)`;
  - `>=` → `>` al seguir: `CA17b_Falling…` en 0,15;
  - orilla = mínimo: `CA17d(60, 12500)`;
  - `Min` → `Max` de la distancia: `CA17d(20, 10000)`;
  - quitar la exclusión del cauce: `CA17a…` (el cauce está a orilla + 0,3);
  - quitar la conexión: `CA17a_WaterNotConnected…`.
- **Determinismo**: las listas se llenan en un único recorrido de índice creciente (`FloodStates.cs:89-98`). El relleno con `Stack` solo marca un conjunto y `Min`/`Max` son conmutativos. No hay azar, reloj ni colecciones sin orden. Hay un test con el cauce y los puntos en orden inverso.
- **Hash y guardado**: `Flooded` se añade al final del enum (valor 3), así que los bytes de Dry/Damp/Wet no cambian. `WaterProcesses.cs:400` sigue llamando a `Evaluate(photo, moisture)` sin inundación, de modo que en la partida nunca aparece Flooded y el hash no cambia. El test `WithoutFloodedCells…` fija el valor de la 025. `ReadState` acepta ya el 3, que ahora es válido. La histéresis sobrevive a la carga porque se lee de `_states`, que se guarda, y las listas tras cargar se calculan contra ese estado cargado (test `Hysteresis_SurvivesSaveAndLoad`).
- **Cruce con 025**: una celda Inundado tiene lámina visible y sus días sin lámina se ponen a 0, como Wet. Fuera de los tests, nadie compara con `CellWaterState.Wet` en `src/` ni en `tools/`. ADR-0029 D3/D4: no hay proceso ni arista nuevos (sin montar), así que la lista dorada no cambia.
- **Observaciones de la autora**:
  - **(a) caché perezosa y distancia calculada dos veces**: es cierta, pero se queda corta en el coste; se recoge en el hallazgo 1.
  - **(b) `Entered`/`Left` no se guardan**: es cierta y correcta. ADR-0022 D5 las lee en el mismo paso y tras cargar se recalculan contra el estado cargado. **Descartada**: no es un defecto.

## Hallazgos
1. **[MEDIO] Coste de la orilla en un mapa real: punto caliente al montar la inundación.**
   - **Dónde**: `BankElevation.cs:72-77`.
   - **Qué pasa**: `HighestNear` recorre todos los puntos de la línea central dos veces por celda (`Min` y `Where…Max`, con dos `sqrt` por punto). Además, LINQ crea cierres que reservan memoria. El cálculo se hace la primera vez que una celda conectada se pregunta, dentro de `Evaluate`, es decir, en el paso diario.
   - **Escenario**: mapa de 4 km con celdas de 2 m (2000 × 2000, `map_size_m`, `GridResolve.CellSizeMm`) y un cauce de unos 4-6 km con un punto por celda (unos 2-3 mil puntos). La primera crecida que conecta unas 50 000 celdas de llanura (unas 20 ha) calcula unos 3·10⁸ distancias con raíz en un solo paso diario. Es un pico de segundos, y el agua o el embalse conectados por primera vez lo repiten.
   - **Memoria**: se suman 20 MB de `int[]` + `bool[]` por celda en `BankElevation.cs:47-48` y 12 MB de tres `bool[]` en `FloodStates`. No rompe nada hoy, pero conviene anotarlo frente al presupuesto.
   - **Arreglo**:
     - repartir los puntos en cubos de rejilla (de lado ≈ `bank_tolerance_m` o fijo, valor técnico) y buscar por anillos hasta el más cercano, y después los cubos dentro de mínimo + tolerancia;
     - calcular cada distancia una sola vez, sin LINQ;
     - test que fije el resultado igual al de fuerza bruta en un caso con meandro.
   - No hace falta medir ahora (sin montar), pero se arregla antes de montarlo en la raíz.
2. **[MENOR] Un cauce seco no debería sembrar la conexión, y ningún test lo exige.**
   - **Dónde**: `FloodStates.cs:107-110` y `Reach`, `:138-145`.
   - **Qué pasa**: el código es correcto: solo siembra las celdas del cauce con agua visible. Pero la mutación «marcar conectadas todas las celdas del cauce» sobrevive a los 12 tests. En `CA17c` (`FloodStatesTests.cs:95-111`) las celdas junto al cauce seco aguas abajo del dique no tienen agua, así que no prueban nada.
   - **Escenario que quedaría sin red**: aguas abajo de un dique, con el cauce seco, un charco de tormenta en la terraza junto al cauce, por encima de orilla + margen. Con la mutación se marcaría Inundado y avisaría de una inundación inexistente.
   - **Arreglo**: en `CA17c`, poner agua visible a orilla + 0,4 en `Cell(6, 1)` y exigir que no esté Inundado.
   - **De paso**: el comentario de `FloodStatesTests.cs:152` dice «(3,2) is cut off», pero `(3,2)` se seca; la que queda aislada es `(3,3)`.
3. **[MENOR] `FloodLimits` duplica `HydrologyFloodParameters`, y su restricción no es la de la especificación.**
   - **Dónde**: `FloodStates.cs:8` y `:50`.
   - **Qué pasa**: el record repite `MarginM` y `HysteresisM`, que ya están en `HydrologyFloodParameters` (`HydrologyParameters.cs:24-36`, con `BankToleranceM`). Quien lo monte tendrá que copiarlos campo a campo (CLAUDE.md: sin duplicación).
   - El constructor admite histéresis = margen (`ThrowIfGreaterThan`), mientras que la especificación (l. 383) y `HydrologyValidator.cs:55` exigen histéresis < margen.
   - **Escenario**: un test o un mod que construya `FloodStates` con 0,2/0,2 obtiene «seguir con ≥ orilla». No falla, pero contradice el validador.
   - **Arreglo**: recibir `HydrologyFloodParameters`, o al menos usar `ThrowIfGreaterThanOrEqual` con un test del límite.

## Pendiente fuera de alcance (no es un hallazgo)
- El montaje en la raíz, tal como lo anota la ficha (`ChannelBankPoint` desde generación, `WaterProcesses` con `FloodStates`, lista dorada si entra una arista nueva) y el SimCli del día 1, que la principal compara al integrar con `b8dd4e089ab7259d` / `85298827815ebb70`.

## Repaso (2026-12-19, sesión r338-repaso-r321, solo lectura; `f98b299e..703b6f5b`; sin compilar ni pasar tests)
- **1 [MEDIO] coste de la orilla: CERRADO.** `BankElevation.cs` reparte los puntos en zonas (recuento y prefijo, sin LINQ) y recorre anillos de Chebyshev. Cada distancia se calcula una vez y se guarda en `_seen`, y los anillos no se solapan.
  - **Parada**: un punto de una zona fuera de los anillos 0..r está a más de r·lado, también si la zona está antes del origen (`ZoneAlong` redondea hacia abajo: el centro queda estrictamente dentro de su zona y el punto de la frontera cae en la zona siguiente). Por eso, `nearest ≤ r·lado` asegura que ya se vio el más cercano. Después se sigue hasta que r·lado ≥ mínimo + tolerancia, de modo que todo punto con distancia ≤ alcance ya está visto.
  - **Igualdad exacta**: el mínimo y el máximo son funciones del conjunto, se usan la misma `DetMath.Sqrt`, el mismo `≤` y el mismo alcance que en la fuerza bruta. Los empates de distancia o de orilla no necesitan desempate porque el resultado es el valor, no el punto.
  - **Casos límite**:
    - cauce de un punto: zona 1×1;
    - cauce vacío: `TryGetAt` falso;
    - celda fuera de la extensión del cauce o en el borde: filas acotadas y columnas saltadas, y los anillos crecen hasta cubrir las zonas.
  - **Test de igualdad**: un meandro barajado, con 64×64 celdas (muchas fuera de la extensión) y tolerancias de 0, 0,7 (lado de una celda), 15, 60 y 500 (una sola zona). Basta.
  - **Constante `MostZonesPerPoint = 4`**: es aritmética entera y siempre termina (1×1 ≤ 4). La prueba de corrección vale para cualquier lado > 0, así que no cambia el resultado. Está justificada como valor técnico.
  - **Test de coste**: cuenta distancias (`DistancesMeasured` ≤ 2000·200), no tiempo.
- **2 [MENOR] cauce seco: CERRADO.** Con la mutación «sembrar todo el cauce», `(6,0)` queda conectada sin agua, alcanza `(6,1)` a orilla + 0,4 (> margen 0,2) y la marca Inundado. El test exige Wet, así que la mutación falla. El comentario de CA-47 ya es cierto: `(3,2)` se seca y `(3,3)` queda aislada.
- **3 [MENOR] `FloodLimits`: CERRADO.**
  - El record ya no existe (sin usos en `src/`, `tests/` ni `tools/`). `FloodStates` recibe `HydrologyFloodParameters`, y no queda otra copia de los campos.
  - El constructor aplica `ThrowIfGreaterThanOrEqual`, lo mismo que `HydrologyValidator.cs:55` (`>=` → error) y que la especificación (l. 383). Lo cubre un test con 0,2 y 0,3.
- **Determinismo de lo nuevo**: los arrays se rellenan en el orden de entrada y no hay diccionarios ni conjuntos. El orden de las zonas no afecta a `Min`/`Max`.
- **Hash y guardado**: no cambian. `BankElevation` es derivado y no se guarda, y `WaterProcesses` sigue sin inundación. Lo medirá la principal al integrar.
- **4 [MENOR, nuevo] reserva de memoria por zona en el bucle por celda.**
  - **Dónde**: `BankElevation.cs`, `AddRing`, `into.AddRange(new ArraySegment<ChannelBankPoint>(…))`.
  - **Qué pasa**: en net8.0 se elige el método de instancia `List<T>.AddRange(IEnumerable<T>)` antes que la extensión con `ReadOnlySpan<T>`, así que cada `ArraySegment` se encajona (una reserva por zona visitada y por celda).
  - **Escenario**: la crecida de 50 000 celdas del hallazgo 1, con unas 10-25 zonas por celda, genera de 0,5 a 1,2 millones de objetos efímeros en el paso diario, justo la basura de LINQ que el hallazgo 1 pedía quitar.
  - **Arreglo**: `into.AddRange(_sorted.AsSpan(start, count))` (se elige la extensión de .NET 8) o un `for`. Si se quiere red, un test con `GC.GetAllocatedBytesForCurrentThread` alrededor de `TryGetAt` tras calentar.

## Segundo repaso (2026-12-19, sesión r340-repaso2-r321, solo lectura; `d5752dce..83324d98`; sin compilar ni pasar tests)
- **4 [MENOR] reserva por zona: CERRADO.**
  - **Sobrecarga**: todos los `.csproj` son `net8.0`. `ReadOnlySpan<T>` es un `ref struct` y no se convierte a `IEnumerable<T>`, así que el método de instancia no es aplicable y se elige `CollectionExtensions.AddRange(this List<T>, ReadOnlySpan<T>)` (.NET 8, `System.Collections.Generic`, ya importado).
  - **Alias**: el span se toma sobre `_sorted`, que no se toca después del constructor; se copia en `_ring`, otra lista; y no sale de la expresión.
  - **Test**: 2000 puntos con zonas de 60 m (30 puntos; la última tiene 20) y la fila a 20 m, de modo que cada celda recorre los anillos 0-2 (5 zonas, 150 puntos y como mucho 60 por anillo). La primera mitad lleva `_seen` y `_ring` a su capacidad máxima e instancia y compila las mismas rutas; la segunda no supera esas cuentas.
  - **Estabilidad**: `GetAllocatedBytesForCurrentThread` es exacto y solo cuenta el hilo del test, que es síncrono. El JIT por niveles y el OSR reservan memoria nativa, no del montón gestionado. La carga de otras sesiones no interviene, así que no veo causa de intermitencia, salvo que se ejecute con instrumentación de cobertura.
  - **Fallo inicial**: 157 760 B / 1000 celdas ≈ 4,93 encajonados de 32 B (`ArraySegment`: cabecera + referencia + dos `int`), que cuadra con 5 zonas por celda y menos en el extremo. El test va antes que el arreglo (`d5752dce` → `bf811758`).
- **Resultado**: el test de igualdad con la fuerza bruta (meandro y 5 tolerancias) no cambia; el diff de tests solo añade líneas.
- **Ficha y comentarios**: el comentario de `AddRing` dice la verdad. `## Revisión de código` y las `## Evidencias` (con su «Verde final (tras el repaso)») recogen el hallazgo 4. **Sin hallazgos nuevos.**

Veredicto: APROBADA
Hallazgos abiertos: 0
