# Historia 011: Los canales en la GPU: formato TF(x), subida y marca por trozo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1110-acequia-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1105: criterio del caudal de canal, hallazgo 3 de la previa)

## Contexto
**Origen**: el juego usa el solver de GPU (ADR-0001 D13); hasta esta historia rechaza los canales (002). Aquí solo llegan los datos: registros, marca por trozo y caudal de canal en búferes, con la **misma cuantización** que la gemela. El núcleo que los usa es la 012. Historia de núcleo (criterios revisados por `qa-tester` antes de `Lista`).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2.
**Pruebas**: CA-24 (canales en la GPU: lo que se sube es lo de la tabla), CA-46 (memoria, como dato).
**Requisitos**: TR-agua-015.
**ADR**: ADR-0020 (aprobado), D3 (TF: por trozo 48 B, por celda con canal registro de 16 B más 8 B de caudal; largos en cm, 9 bits) y nota de S-7d (TFx: bit «extendida», aquí siempre 0 sin conductos); «Criterios de validación» 5 (coste de un `ChannelEdit`); ADR-0001 (aprobado), D11 y D13, nota del 2026-12-02 (APIs de `RenderingDevice` verificadas).
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice` (búferes de almacenamiento, `BufferUpdate`), ya en uso

### Qué hay hoy (leído en el código, `cda6f72d`)
- `GpuWaterSolver.BeginStep` (`src/WaterGpu/GpuWaterSolver.cs:133`) aplica cotas y llama a `GpuWaterCore.BeginStep` (`GpuWaterCore.cs:72`); los búferes están en `GpuWaterBuffers.cs`; `water_step.glsl` tiene los enlaces 0–9 del conjunto 0 y 0–3 del 1. La guarda de la 002 rechaza `ChannelEdits`.
- La paridad con la gemela se prueba en `tests/WaterGpu.Harness/` (`CoreCases.cs`, con los umbrales de ADR-0001).

## Criterios de aceptación
- [ ] `GpuChannelRecords` (C#, sin Godot): de la tabla cuantizada de la 002 y las zanjas de la 007, empaqueta por trozo la cabecera (base de sus registros, máscara de 256 bits, recuentos previos, marca «tiene canales» y bit «extendida») y, por celda con canal, el registro de 16 B (zanja; cara este; cara sur; palabra con tres largos de 9 bits y marcas). Test antes, en `Simulation.Tests` o en el arnés si necesita Godot (aserción que falla: el registro de una celda con su cara este de 1.414 mm da el largo 141 en los bits 0–8); el largo 511 (máximo de 9 bits) se empaqueta y 512 cm lanza. La máscara y la marca «tiene canales» de cada trozo, desempaquetadas, coinciden con la marca de `DitchCells` (007) tras las mismas 100 ediciones.
- [ ] `GpuWaterSolver` quita la guarda de la 002: en cada `ChannelEdit` actualiza registros y marcas de los trozos tocados (y de los que están a ≤ 2 celdas) y sube solo lo cambiado: un contador de bytes subidos por paso (expuesto para el arnés) da, para una edición aislada, ≤ los registros de los trozos tocados y sus vecinos a 2 celdas; tras `Load`, todo.
- [ ] Ida y vuelta en el arnés: lo leído de los búferes de la GPU desempaquetado es igual a la tabla de la gemela, bit a bit, tras 100 ediciones barajadas de semilla fija.
- [ ] El caudal de canal y su resto (estado desde la 008) pasan por la GPU sin perderse: `WaterState` los da y los toma en búferes, el caudal por sus bits, junto a `CopyTo` y `LoadFrom`; `GpuWaterSolver.Load` los sube y `ExportState` los devuelve. Test antes en `Simulation.Tests` (ida y vuelta de los búferes de `WaterState` con 0, 1 y 50 canales; un caudal no finito o un resto de una unidad o más se rechaza sin cambiar nada) y caso en el arnés (aserción que falla: tras `Load` y `ExportState` con dos canales, caudal y resto son los cargados, bit a bit). Como en la gemela (008): una fila borrada pierde su caudal, una con apertura 0 lo pone a 0, y la primera entrada tras `Load` borra el de las caras que no vengan en ella; un caso del arnés por cada una.
- [ ] Criterio 5 de ADR-0020: el coste de 100 `ChannelEdits` en un paso se mide y se anota como dato (el ADR no fija umbral; no es condición de paso del test); si es caro, se anota para PF (recambio) sin cambiar nada más.
- [ ] Memoria con 0, 200 y 2.000 acequias a 4 km, anotada (referencia: 0,7 / 1,3 / 6,7 MB).
- [ ] El núcleo de hoy no lee aún los búferes nuevos: el arnés de paridad sin canales sigue en verde.

## Archivos
Producción: 5 (≤ 5).
- src/WaterGpu/GpuChannelRecords.cs (nuevo: empaquetado; o en `Simulation.Water` si el ensamblado lo pide para la prueba)
- src/WaterGpu/GpuWaterBuffers.cs
- src/WaterGpu/GpuWaterCore.cs (los enlaces nuevos)
- src/WaterGpu/GpuWaterSolver.cs (subida en `BeginStep` y tras `Load`; `ExportState`)
- src/Simulation/Water/WaterState.cs (el caudal de canal y su resto en búferes)
Tests: `tests/WaterGpu.Harness/` (caso nuevo de ida y vuelta) y los de empaquetado.

## Fuera de alcance
- Usar los registros en `water_step.glsl` (012); conductos y registro extendido (OH5).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de `src/WaterGpu/`.

## Qué cambia en el hash, la huella y el soak
Nada en la gemela; la GPU sube datos que aún no usa.

## Dependencias
- Depende de: 002, 007, 008.
- Desbloquea: 012.
- En serie con: historias de hidrología que toquen `src/WaterGpu/`.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde; el test antes que la implementación; las dos medidas o su pendiente en reposo.
**Fallo inicial**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~GpuChannelRecords|FullyQualifiedName~WaterStateChannel"` (solo firmas): `Record_OfAFaceOf1414Mm_HasLength141InBits0To8` → `Expected: 141 · Actual: 0`; `Record_CarriesTheDitchOfTheCell` → `Expected: 3000 · Actual: 0`; los de `WaterState` → `NotImplementedException`.
- Arnés (`--case channel-table,channel-flows,…`, RTX 4070): `case channel-table: FAIL - NotSupportedException: The GPU solver has no channels yet`; `case channel-flows: FAIL - NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La gemela no cambia: N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
