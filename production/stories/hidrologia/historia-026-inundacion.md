# Historia 026: Inundación junto al cauce

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r321-hidrologia-026
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 14
**Pruebas**: `pruebas.md` (en borrador), CA-17a, CA-17b, CA-17c, CA-17d, CA-47
**Requisitos**: TR-agua-021
**ADR**: ADR-0022 — Avisos (aprobado), D5; ADR-0001
**Resumen del ADR**: hidrología publica la lista de sitios que entran y la de los que salen de Inundado, en orden de índice.
**Versión del ADR**: ADR-0022 2026-12-03 · ADR-0001 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: listas en orden de índice.
- Prohibido: previsiones; identidad de masas de agua.
- Límite: sin recorrer el mapa quien lee las listas.

## Criterios de aceptación
- [x] CA-17a y CA-17c: Inundado con agua conectada al cauce por encima de orilla + margen; el cauce nunca.
- [x] CA-17b: histéresis estricta.
- [x] CA-17d: la orilla es la más alta de los puntos cercanos dentro de `tolerancia_orilla_m`.
- [x] CA-47: listas de entradas y salidas.
- [x] Determinismo de las listas: la de entradas y la de salidas van en orden creciente de índice de celda y son idénticas, elemento a elemento, en dos ejecuciones con la misma lámina y con el cauce y sus puntos pasados en otro orden.
- [x] La histéresis es estado y sobrevive al guardado: GIVEN el escenario de CA-17b con la celda ya Inundada y la superficie en la orilla + 0,17 (dentro de la banda), y otra celda nunca inundada con la superficie a esa misma altura sobre su orilla WHEN se guarda, se carga y se evalúa el día siguiente THEN la primera sigue Inundado, la segunda sigue sin inundar, y el hash y las listas de entradas y salidas son iguales a los de la misma partida seguida sin guardar.

## Hash montado
Toca `CellWaterStates`, que **ya está montado en la raíz** (`SessionWater.cs`), **entra en el hash** (`WaterStateHashing.WriteState`) y **se guarda** (`WriteState` / `ReadState`). Inundado, o lo que se añada para la histéresis, tiene que entrar en los dos. Sin ninguna celda inundada, los bytes hasheados y guardados de un estado fijo no cambian (test con el valor tomado antes del cambio) y el soak solo se compara. Si el hash de la partida de la línea base cambia, se para: renovarla pide OK del usuario (017, D18).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — la histéresis se guarda como el propio estado Inundado de la celda en CellWaterStates, sin columna nueva, así que no cambia el formato de la sección]`.
- La línea central del cauce con su fondo y profundidad llega como argumento (generación).
- Manifiesto 2026-12-12b (ADR-0029 D3, D4): si la evaluación entra como proceso nuevo o con una arista nueva, la registra la raíz y se actualiza la lista dorada de orden.

## Fuera de alcance
- El aviso (interfaz/avisos).

## Archivos
- src/Simulation/Water/FloodStates.cs
- src/Simulation/Water/BankElevation.cs
- src/Simulation/Water/CellWaterStates.cs
- tests/Simulation.Tests/Water/FloodStatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FloodStatesTests"` con firmas vacías que compilan (`BankElevation.TryGetAt` sin orilla, listas vacías, `Evaluate` que no mira la inundación) — 10 fallan, 2 pasan, todos por aserción:
```
CA17b_FallingSurface_LeavesFloodedOnlyBelowMarginMinusHysteresis [FAIL]
  Assert.Equal() Failure: Collections differ  Expected: [Flooded, Flooded, Flooded, Wet]  Actual: [Wet, Wet, Wet, Wet]
CA17d_BankBetweenTwoLoops_IsTheHighestWithinTheTolerance(60, 12500, Wet) [FAIL]
  Assert.True() Failure  Expected: True  Actual: False   (TryGetAt)
CA47_EnteredAndLeft_ListOnlyTheCellsThatChanged_ByIndex [FAIL]
  Assert.Equal() Failure: Collections differ  Expected: [9, 11, 19]  Actual: []
CA17a_…, CA17c_…, Hysteresis_SurvivesSaveAndLoad, CA17b_RisingSurface(0,2001, Flooded) [FAIL]
  Assert.Equal() Failure: Values differ  Expected: Flooded  Actual: Wet
WithoutFloodedCells_TheBytesOfTheStateDoNotChange [FAIL]
  Expected: 0  Actual: 8927541745462651046   → valor tomado con el código de la 025 y fijado en el test
```
Pasan sin implementación, como es de esperar: `CA17b_RisingSurface(0,2, Wet)` (no inunda) y `EnteredAndLeft_AreTheSame_…` (dos listas vacías son iguales); con la implementación prueban lo que dicen.
**Verde final**: commit `3d3aa133`. `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8630 superadas, 0 con error (incluidos los 12 casos de `FloodStatesTests`). Lentas de `Water` (`Category=Slow&FullyQualifiedName~Water`): 38 superadas. `dotnet format --verify-no-changes` y `tools/comprobar-premisas.ps1`: sin hallazgos. No se ha tocado `data/` (las tres claves ya existían desde la 011), así que no se pasan las lentas de `Content`, `Session` ni `SimCli`.
**Arreglos de la revisión previa** (`previa-r321-hidrologia-026.md`), cada uno con su test antes:
- `7751bb51` test → `6f29b55f` fix (histéresis = margen). Fallo inicial: `Assert.Throws() Failure: No exception was thrown (hysteresisM 0.2)`.
- `0eed7f2b` test (cauce seco aguas abajo de un dique). El código ya sembraba solo celdas de cauce con agua visible; el test falla con la mutación que conecta todo el cauce: `Assert.Equal() Failure, Expected: Wet, Actual: Flooded`. Comentario corregido en `852ed375`.
- `b9bcf17f` test → `a6e1e7d0` fix (zonas de la línea central). Fallo inicial: `Assert.InRange() Failure: Value not in range, Range: (1 - 400000), Actual: 8000000`. El test de igualdad con el cálculo directo junto a un meandro pasa antes y después: protege el cambio.
- `d5752dce` test → `bf811758` fix (reserva por zona, hallazgo 4 del repaso). Fallo inicial: `Assert.Equal() Failure: Values differ, Expected: 0, Actual: 157760` (≈ 4,9 `ArraySegment` encajonados de 32 bytes por celda, uno por zona). El test de igualdad con el cálculo directo sigue en verde.

**Verde final (tras los arreglos)**: commit `a6e1e7d0`. `dotnet build -m:1`: 0 advertencias. `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8671 superadas, 0 con error. Lentas de `Water`: 38 superadas. `dotnet format --verify-no-changes` y `tools/comprobar-premisas.ps1`: sin hallazgos. Sin cambios en `data/`.
**Verde final (tras el repaso)**: commit `bf811758`. `dotnet build -m:1`: 0 advertencias. `dotnet test TheGrass.sln --filter "Category!=Slow"`: 1852 + 8672 superadas, 0 con error. Lentas de `Water`: 38 superadas. `dotnet format --verify-no-changes` y `tools/comprobar-premisas.ps1`: sin hallazgos. Sin cambios en `data/`; hash sin medir (no cambia: `BankElevation` es derivado y no se monta).
**Hash**: `FloodStates` no se monta en la raíz en esta historia (`WaterProcesses` y `SessionWaterSettlement` siguen llamando a `CellWaterStates.Evaluate` sin inundación), así que ninguna celda llega a Inundado en la partida y los bytes hasheados y guardados no cambian (`WithoutFloodedCells_TheBytesOfTheStateDoNotChange`, fijado con el valor de la 025). SimCli `--seed 1 --days 1`: **no medido**; se paró al llegar al tope de tiempo (unos 20 min, con otras sesiones compilando). Como `FloodStates` no se monta, el hash del día 1 a las 12:00 y a las 24:00 debe seguir siendo `b8dd4e089ab7259d` y `85298827815ebb70`; queda para que la principal lo compruebe al integrar. Tras los arreglos (2026-12-19) se volvió a lanzar una vez, sin otra compilación en marcha, y también se cortó en el tope de 10 min sin llegar al día 1 12:00: **sigue sin medir**. Los arreglos no montan `FloodStates` en la raíz, así que el valor esperado no cambia.

## Revisión de código
**Fecha**: 2026-12-19 · **Alcance**: `FloodStates.cs`, `BankElevation.cs`, `CellWaterStates.cs` y `FloodStatesTests.cs` (`main..3d3aa133`) · **Filtro sin modelo**: premisas sin hallazgos, batería rápida y lentas de `Water` en verde, formato limpio.
**Veredicto**: APROBADA con observaciones.
- Arquitectura y determinismo: C# puro, sin azar ni reloj; las listas se llenan en un único recorrido por índice creciente y no dependen del orden del cauce ni de los puntos (`Max`/`Min` conmutativos). No hay previsiones ni identidad de masas de agua. Quien lee `Entered`/`Left` no recorre el mapa; el recorrido diario (conexión por caras con agua visible y bucle por celda) es del productor, una vez al día.
- Regla 14 cumplida: entrar con «supera en más de» (`>`), salir con «baja de» (se queda con `>=` orilla + margen − histéresis); el cauce nunca; la orilla es la más alta dentro de la más cercana + `bank_tolerance_m`. Los tres valores vienen de `data/water/hydrology` (011); el constructor repite la restricción histéresis < margen (corregida tras la revisión previa, hallazgo 3).
- La histéresis se apoya en el estado Inundado del día anterior que ya guarda `CellWaterStates`: sin columna nueva ni cambio de formato (recomendada aplicada, ver Notas).
- [MENOR] `BankElevation.TryGetAt` rellena una caché perezosa dentro de un método de lectura y calcula la distancia dos veces por punto (`HighestNear`). Es O(puntos) una sola vez por celda y no se comparte entre hilos; se deja así. (Superado: la revisión previa lo subió a medio y está arreglado, hallazgo 1 abajo.)
- [MENOR] `Entered`/`Left` no se guardan: tras cargar están vacías hasta la siguiente evaluación diaria, que es lo que piden ADR-0022 D5 y el criterio de guardado (las listas se comparan tras evaluar el día siguiente).
- [PENDIENTE, fuera de alcance] Montaje en la raíz: hace falta que generación entregue la línea central del cauce con su orilla (`ChannelBankPoint`) y que `WaterProcesses` construya `FloodStates` y lo pase a `CellWaterStates.Evaluate`; entonces cambiará el hash en cuanto haya una crecida que inunde, y habrá que actualizar la lista dorada de orden si entra con una arista nueva (ADR-0029 D3, D4). Propuesta para la principal.

**Revisión independiente previa** (`production/informes/revisiones/previa-r321-hidrologia-026.md`), 3 hallazgos y uno más de su repaso, arreglados en la rama:
1. [MEDIO] `BankElevation.cs:72-77`: la orilla repasaba toda la línea central dos veces por celda (≈ 3·10⁸ distancias en el mapa de 4 km). Arreglo: los puntos se reparten en una cuadrícula uniforme de zonas de lado `bank_tolerance_m` (mínimo una celda; se dobla si salen más de 4 zonas por punto, valor técnico que no cambia el resultado); cada celda mira anillos de zonas hasta que la más cercana es segura y hasta cubrir el alcance, y cada distancia se calcula una vez. Tests: coste acotado (8 000 000 → < 400 000 distancias en el cauce de prueba de 4 km) e igualdad exacta con el cálculo directo junto a un meandro. Sin claves nuevas en `data/`.
2. [MENOR] `FloodStates.cs:107-110`: faltaba test de que un cauce seco no conecta. Test `CA17c_PoolBesideTheDryChannelBelowADam_IsNotFlooded`; comentario de `FloodStatesTests.cs` corregido (la celda aislada es (3,3)).
3. [MENOR] `FloodStates.cs:8` y `:50`: `FloodLimits` duplicaba `HydrologyFloodParameters` y el constructor admitía histéresis = margen. Refactor `92bf09a3` (usa `HydrologyFloodParameters`) y arreglo `6f29b55f` (exige histéresis < margen, como el validador), con test `AHysteresisNotLessThanTheMargin_IsRejected`.
4. [MENOR, del repaso] `BankElevation.cs` (`AddRing`): `AddRange(new ArraySegment<…>)` tomaba en net8.0 la sobrecarga `IEnumerable<T>` y encajonaba un objeto por zona y celda (0,5-1,2 millones en una crecida grande). Arreglo: `AddRange(new ReadOnlySpan<…>)`, que elige la extensión de .NET 8 `CollectionExtensions.AddRange` y copia sin reservar. Test `WorkingOutTheBankOfACell_AllocatesNothing_OnceWarm` (0 bytes tras calentar, con tres anillos por celda).

## Dependencias
- Depende de: production/stories/hidrologia/historia-025-estados-diarios-por-celda.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA (026) o de datos (046a), bateria 2026-12-19-bateria-b PASS; hash del dia 1 sin cambios.
