---
titulo: Revisión independiente previa de r401-hidrologia-050
sistema: agua/hidrologia
estado: borrador
fecha: 2026-12-19
relacionados:
  - production/stories/hidrologia/historia-050-limpieza-de-carga-y-coste-por-paso.md
  - production/informes/revisiones/2026-12-19-hidrologia-revision-independiente.md
---

# Previa de `sesion/r401-hidrologia-050` (historia 050)

Revisor: r402-previa-r401 (Opus, solo lectura). Diff `main...sesion/r401-hidrologia-050`, 8 commits (bbe63091..226d70d1).
Repaso: r404-repaso-r401 (Opus, solo lectura), 2026-12-19, sobre el arreglo `c7f78bc1..c3064ddb` (ver «Repaso»).

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Simulation/Water` y `-Ruta tests/Simulation.Tests/Water` (sobre el código de la rama): sin hallazgos.
- Sin compilar ni pasar tests: se toma el Verde final de la ficha (9c91107a; Water 589/589, rápidas 8735 + 1872, lentas Water 38 y Session 30).

## Lo comprobado
- **CA-H050-1.** `WaterState.cs:128-134` rechaza `r <= -2^30 || r >= 2^30`: exacto (±(2^30−1) pasa, ±2^30 e `int.MinValue` fallan), coherente con `FaceCarry` (`SurfaceFlux.cs:37-41`, ambos sumandos < 2^30). El límite es `WaterKernelCoefficients.RemainderScale` (D20), constante técnica, no balance. La carga (`WaterSaving.cs:149-150`) lee en un `WaterState` nuevo dentro de `ReadSheet`, antes de tocar río, bordes, peticiones o solver: un resto dañado no deja nada a medias y sale como `InvalidDataException` «cannot load a remainder of …». `LoadFrom` valida todo antes de copiar (el test lo afirma con el agua a 0).
- **CA-H050-4.** Las claves de fusión cubren todos los campos salvo `Units` (`WaterStepInput.cs:12-17`, `WaterProcesses.cs:85`), así que `OrderBy(key).ThenBy(units)` da un orden total: se deja fuera la mayor (o las mayores) sin depender de la llegada ni de ningún `Dictionary`; los dos órdenes se prueban en traslados y retiradas. Traslados a `RejectedTransfers` con `water.transfer_units_overflow`, en orden canónico junto a los de la 049; el resto a `OverflowedRequests`. `Granted` (`WaterProcesses.cs:210-239`) recorre devoluciones y depósitos ya ordenados por celda y deja fuera la que no cabe **antes** de `GrantCanonical`; lo concedido se acumula, por lo que la fusión final no puede desbordar (el refactor 9c91107a solo mueve la asignación del contador). Tras `Granted` nada puede lanzar; el `finally` vacía las listas una vez: no se duplica ningún efecto ni se repite el descuento del libro, y una petición válida solo se perdería ante una excepción inesperada que antes bloqueaba el paso para siempre. `WriteState` fusiona igual que el cierre: sin desbordes, el hash del día 1 no cambia por construcción; el contador ni se guarda ni se hashea, como `RejectedTransfers` (049).
- **Texto e identificador.** `water.transfer_units_overflow` no está en `data/locale` ni en el glosario. Es un diagnóstico técnico sin texto para el jugador, como `water.transfer_source_repeated` de la 049 (que tampoco está): no va a localización. Lo del glosario se deja como propuesta a la principal (abajo), no como defecto de la rama.
- **CA-H050-2.** `Summarize` copia `_still` entero sobre `_chunks` en cada llamada y sobrescribe los activos: no arrastra estado entre pasos. Único consumidor interno: `CpuWaterSolver.cs:376`, que lo pasa a `WaterChunkSummary`, y este lo copia (`ToArray`, `WaterChunkSummary.cs:26`): nadie conserva la referencia. `Of` recorre las filas sin delegado. `Apply` suma por listas: con unidades ≥ 0, `ThrowIfAnyCellWouldOverflow` (en `BeginStep`, la única agrupación que queda) acota lo pedido y lo servido ≤ lo pedido, así que el agua final de cada celda es igual y `SetWater` no lleva efectos que dependan del orden. El test de reservas mide `Apply` y `Summarize` en caliente y en el hilo, por llamada (= por paso).
- **Forma.** Cada CA lleva su `test(...)` antes del `feat(...)`; en el test de CA-4 solo van las firmas vacías. El Fallo inicial anota las aserciones (`No exception was thrown`, `Assert.Null … OverflowException`, `Expected: 0 Actual: 2328`). Hay 5 archivos de producción y nada de balance hardcodeado. Los comentarios explican el porqué. Lo nuevo por paso (cierre que captura el contador y una `List` en `Close`) es una vez por paso, no por celda ni por trozo; ya está anotado en la autorrevisión, punto 3. La ficha es honesta: hash no medido y revisión independiente pendiente.

## Hallazgos

1. **Menor. El límite del resto no está fijado por test por el lado que pasa.** `tests/Simulation.Tests/Water/WaterPublicAccessTests.cs:81-95` y `WaterSavingTests.cs:163-180` solo prueban valores que se rechazan (±2^30, `int.MinValue`). Escenario: si alguien cambia la condición a `>= RemainderScale - 1` o a `> RemainderScale`, la batería sigue en verde. Con un resto legítimo de 2^30−1, la carga se rompería y nadie lo vería. Arreglo: añadir casos que **se aceptan** (`RemainderScale - 1` y `-(RemainderScale - 1)`) a los dos tests. En el de guardado, afirmar además que el `target` queda igual tras el fallo (por ejemplo, su hash antes y después). Solo tests; el código ya es correcto.
   **Estado: cerrado en `c7f78bc1`** (ver «Repaso»).

## Repaso del arreglo (r404)
- `git diff 226d70d1 sesion/r401-hidrologia-050 -- src`: vacío. El arreglo solo toca los dos tests y la ficha.
- **`LoadFrom`.** `LoadingTheLargestRemainderBelowAWholeUnit_IsAccepted` (`WaterPublicAccessTests.cs:97-111`) carga ±(2^30−1) en la última cara; `LoadFrom` recorre todos los restos en `ThrowIfNotARemainder` (`WaterState.cs:92-95`) antes de copiar, así que el valor llega a la condición. Afirma que `CopyTo` lo devuelve tal cual.
- **Carga de la sección.** `SectionWithTheLargestRemainderBelowAWholeUnit_Loads` (`WaterSavingTests.cs:184-198`) escribe ±(2^30−1) en el resto de la primera cara (`FirstRemainderOffset` = celdas 8×8, recuento y primer flujo), que `ReadSheet` pasa a `LoadRemainder` (`WaterSaving.cs:149-150`). Afirma que la exportación del destino es idéntica byte a byte a la sección cargada, resto incluido.
- **Estado intacto tras el rechazo.** El test de rechazo (`WaterSavingTests.cs:175-181`) compara la exportación del `target` antes y después. No es vacuo: el `target` está en el paso 0 y la sección en el 3 (el paso siguiente difiere, como mínimo), así que una carga parcial o completa cambiaría los bytes. Hoy se cumple por construcción (`ReadSheet` lee en un `WaterState` nuevo y lanza antes de río, bordes y `water.Load`), y el test lo deja fijado.
- **Mutaciones de la ficha.** Son creíbles. Con `>=` cambiado por `>`, 2^30 pasa a aceptarse: caen los dos casos `+RemainderScale` (público y guardado). Con `>= RemainderScale - 1`, 2^30−1 pasa a rechazarse: caen los dos casos nuevos positivos. Juntas fijan el borde superior por los dos lados. El inferior tiene los mismos casos simétricos (−2^30, −(2^30−1)), aunque no se mutó. La frase «(los de 2³⁰ se rechazan)» se entiende como «los tests de 2³⁰ fallan». No se trata como hallazgo.
- **Ficha.** Tiene un solo bloque **Verde final** (9c91107a). La evidencia del arreglo es una línea dentro de él, con Water 589 + 4. Es suficiente para un cambio que solo toca tests. La batería completa la pasa la principal al integrar.
- Sin defectos nuevos.

## Descartado con motivo
- **D1. El diagnóstico de desborde no sobrevive a guardar y cargar.** Si se guarda entre la petición y el cierre, `WriteState` no escribe la culpable. Tras cargar, `OverflowedRequests` vale 0 y `RejectedTransfers` no trae la entrada (en la 049 sí se reproduce). Se descarta: es un diagnóstico que ni se guarda ni se hashea, nadie lo lee todavía y el agua y el libro quedan iguales.
- **D2. Depósitos y devoluciones se prueban en un solo orden de llegada.** Se descarta: usan el mismo `Merged` que traslados y retiradas, que se prueban en los dos órdenes.

## Para la principal
- Glosario: hecho en `main` (e7d4905d).
- El hash del día 1 (`f0111ffd7b28c296`) debe medirse con SimCli al integrar (CA-H050-3).

Veredicto: APROBADA
Hallazgos abiertos: 0
