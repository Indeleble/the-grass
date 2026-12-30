# Historia 011: Los canales en la GPU: formato TF(x), subida y marca por trozo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH3
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1110-acequia-gpu
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1110: arreglos de la revisión previa)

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
- [x] `GpuChannelRecords` (C#, sin Godot): de la tabla cuantizada de la 002 y las zanjas de la 007, empaqueta por trozo la cabecera (base de sus registros, máscara de 256 bits, recuentos previos, marca «tiene canales» y bit «extendida») y, por celda con canal, el registro de 16 B (zanja; cara este; cara sur; palabra con tres largos de 9 bits y marcas). Test antes, en `Simulation.Tests` o en el arnés si necesita Godot (aserción que falla: el registro de una celda con su cara este de 1.414 mm da el largo 141 en los bits 0–8); el largo 511 (máximo de 9 bits) se empaqueta y 512 cm lanza. La máscara y la marca «tiene canales» de cada trozo, desempaquetadas, coinciden con la marca de `DitchCells` (007) tras las mismas 100 ediciones. → `Record_OfAFaceOf1414Mm_…`, `Length511_IsPacked_And512Throws`, `Masks_Marks_AndTable_…After100Edits`
- [x] `GpuWaterSolver` quita la guarda de la 002: en cada `ChannelEdit` actualiza registros y marcas de los trozos tocados (y de los que están a ≤ 2 celdas) y sube solo lo cambiado: un contador de bytes subidos por paso (expuesto para el arnés) da, para una edición aislada, ≤ los registros de los trozos tocados y sus vecinos a 2 celdas; tras `Load`, todo. → `channel-bytes`; `channels-rejected` (ahora un conducto)
- [x] Ida y vuelta en el arnés: lo leído de los búferes de la GPU desempaquetado es igual a la tabla de la gemela, bit a bit, tras 100 ediciones barajadas de semilla fija. → `channel-table`
- [x] El caudal de canal y su resto (estado desde la 008) pasan por la GPU sin perderse: `WaterState` los da y los toma en búferes, el caudal por sus bits, junto a `CopyTo` y `LoadFrom`; `GpuWaterSolver.Load` los sube y `ExportState` los devuelve. Test antes en `Simulation.Tests` (ida y vuelta de los búferes de `WaterState` con 0, 1 y 50 canales; un caudal no finito o un resto de una unidad o más se rechaza sin cambiar nada) y caso en el arnés (aserción que falla: tras `Load` y `ExportState` con dos canales, caudal y resto son los cargados, bit a bit). Como en la gemela (008): una fila borrada pierde su caudal, una con apertura 0 lo pone a 0, y la primera entrada tras `Load` borra el de las caras que no vengan en ella; un caso del arnés por cada una. → `WaterStateChannelBufferTests`; `channel-flows`, `-removed`, `-shut`, `-first-input`, `-first-input-shut`, `-moved`; `channel-table-load`
- [x] Criterio 5 de ADR-0020: el coste de 100 `ChannelEdits` en un paso se mide y se anota como dato (el ADR no fija umbral; no es condición de paso del test); si es caro, se anota para PF (recambio) sin cambiar nada más. → `channel-cost`: ver Evidencias
- [x] Memoria con 0, 200 y 2.000 acequias a 4 km, anotada (referencia: 0,7 / 1,3 / 6,7 MB). → `channel-memory`: ver Evidencias
- [x] El núcleo de hoy no lee aún los búferes nuevos: el arnés de paridad sin canales sigue en verde. → arnés entero sin canales en verde

## Archivos
Producción: 6 (uno más de 5: `DitchCells.cs` entró con el hallazgo 6 de la revisión previa, sin cambio de comportamiento).
- src/Simulation/Water/GpuChannelRecords.cs (nuevo: empaquetado, máscara, marcas y bloques; en `Simulation.Water` para probarlo sin Godot)
- src/Simulation/Water/DitchCells.cs (dice qué celdas y marcas cambian, para no repetir el recorrido)
- src/Simulation/Water/WaterState.cs (el caudal de canal y su resto en búferes)
- src/WaterGpu/GpuWaterChannels.cs (nuevo: los búferes de la GPU y la subida)
- src/WaterGpu/GpuWaterSolver.cs (subida en `BeginStep`, `Load`, `ExportState`)
- src/WaterGpu/GpuWaterBuffers.cs (arreglo: búferes a cero)
Tests: `tests/Simulation.Tests/Water/` (`GpuChannelRecordsTests`, `WaterStateChannelBufferTests`) y `tests/WaterGpu.Harness/` (`ChannelCases`).

## Decisiones (sesión sin usuario; `/story-done` pregunta si se quedan)
- `[PREGUNTA: aplicada la recomendada]` **Registro.** ADR-0020 D3 pide tres largos en la cuarta palabra; el tercero (el de la zanja, S-7b) lleva los 9 bits bajos de su **superficie en cm²**, para que la superficie sea la entera de `DitchCells`. Palabra de zanja: superficie alta (bits 0–9) y hondo bajo la cota de la celda en 0,1 mm (10–31). Caras: ancho en cm (0–15) y solera (16–31). Marcas: bits 27 y 28, compuerta este y sur cerradas. **Pendiente: nota posterior en ADR-0020 D3**, que está aprobado y dice otra cosa (tercer largo → superficie; hondo de 22 bits; 32 B de caudal y resto por registro; memoria medida). La escribe la principal en modo admin, tras el sí del usuario al cerrar esta historia.
- `[PREGUNTA: aplicada la recomendada]` **Lo que el registro no puede decir se rechaza** antes de cambiar nada: conducto, compuerta a media apertura, ancho mayor que la celda, solera de más de 6,5 m, largo de más de 511 cm (OH5 y OH7 traen el registro extendido).
- `[PREGUNTA: aplicada la recomendada]` **Los enlaces de `GpuWaterCore` pasan a la 012**: Godot exige que el conjunto coincida con lo que declara `water_step.glsl`, que es de la 012 (sería el sexto archivo aquí). La 012 lo recoge (archivos, conjuntos que caducan y formato); con eso se pasaba de 5 archivos y la lámina va en la [012b](historia-012b-la-lamina-de-la-acequia-en-la-gpu.md).
- `Load` guarda los caudales en la CPU hasta el primer paso, que trae la tabla: el registro de cada cara no existe antes. También vacía las cabeceras de la GPU: entre la carga y ese paso no queda tabla.
- El caudal y el resto de canal van en dos copias, como los de cara.

## Fuera de alcance
- Usar los registros en `water_step.glsl` (012); conductos y registro extendido (OH5).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de `src/WaterGpu/`.

## Qué cambia en el hash, la huella y el soak
Nada en la gemela; la GPU sube datos que aún no usa.

## Dependencias
- Depende de: 002, 007, 008.
- Desbloquea: 012 (y, tras ella, 012b).
- En serie con: historias de hidrología que toquen `src/WaterGpu/`.

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde; el test antes que la implementación; las dos medidas o su pendiente en reposo.
**Fallo inicial**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~GpuChannelRecords|FullyQualifiedName~WaterStateChannel"` (solo firmas): `Record_OfAFaceOf1414Mm_HasLength141InBits0To8` → `Expected: 141 · Actual: 0`; `Record_CarriesTheDitchOfTheCell` → `Expected: 3000 · Actual: 0`; los de `WaterState` → `NotImplementedException`.
- Arnés (`--case channel-table,channel-flows,…`, RTX 4070): `case channel-table: FAIL - NotSupportedException: The GPU solver has no channels yet`; `case channel-flows: FAIL - NotImplementedException`.
- Arreglos de la revisión previa (arnés): `case channel-flow-first-input-shut: FAIL - channel flows: (0, 1065353216, 1234) …, expected (0, 0, 0) …`; `case channel-table-load: FAIL - 1 faces on the GPU after loading a state without a step; 0 expected`.
**Verde final** (2026-12-29, RTX 4070 portátil):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3.677 de Presentation y 11.464 de Simulation en verde (1 omitido); lentas del agua en Release: 47/47. `dotnet format --verify-no-changes` limpio.
- Arnés entero menos los casos `no-compute`: 84 PASS, 0 FAIL.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 `b51f042d117a7f13`, sin cambio.
- **Coste** de 100 `ChannelEdits` al empezar el paso (criterio 5 de ADR-0020, dato; dos o tres medidas, con ruido): mapa vacío, 0,5–1,4 ms (15 ms la primera vez que se ejecuta el código); con 2.000 acequias puestas, 0,6–0,8 ms en una acequia que cruza otras 10, 3,2–5,8 ms repartidas por el mapa y 10–16 ms el paso en que crecen los búferes. No justifica pasar a PF.
- **Primer paso tras cargar**, una vez: 0 / 200 / 2.000 acequias → 3–5 / 36–54 / 364–383 ms (627 ms antes del hallazgo 4, medido igual).
- **Memoria** a 4 km (dato): 0 / 200 / 2.000 acequias → 0,79 / 1,81 / 10,96 MB (referencia 0,7 / 1,3 / 6,7); tras 100 ediciones más, con los búferes crecidos al doble, 0,88 / 2,83 / 21,14 MB. La diferencia son las dos copias de caudal y resto (48 B por registro reservado) y el redondeo de los bloques.
- **Arreglo encontrado al probar:** un solver de GPU sin cargar exportaba la memoria del dispositivo (`new-solver-dry` en rojo: `water ('-1182963737') must be a non-negative value`). Commit aparte.
- **Deuda:** solo CARPETA (TD-434, TD-452, TD-485, TD-490); ningún disparador se cumple.

## Revisión de código
Fecha: 2026-12-29 · Revisión independiente de r1113 (`production/informes/revisiones/previa-r1110-acequia-gpu.md`): CON DEFECTOS, 7 hallazgos; arreglados en la rama · Archivos: `GpuChannelRecords.cs`, `DitchCells.cs`, `WaterState.cs`, `GpuWaterChannels.cs`, `GpuWaterSolver.cs`, `GpuWaterBuffers.cs`
1. (Medio) Una cara cerrada en la primera entrada tras cargar conservaba su caudal. — **Corregido**: `GpuWaterChannels.Apply` pone a 0 las caras cerradas después de subir los caudales cargados; `channel-flow-first-input-shut`.
2. (Medio) La 012 no recogía lo que le pasa la 011. — **Corregido**: ficha 012 (4 archivos, conjuntos que caducan, formato) y ficha nueva 012b para la lámina.
3. (Menor) Tras `Load` la GPU conservaba la tabla anterior. — **Corregido**: `Load` vacía las cabeceras; `channel-table-load`.
4. (Menor) Trabajo de más en el primer paso. — **Corregido**: solo se reescriben las celdas que `DitchCells` recalcula; `Records_After200EditsOfChannelsAndBed_AreThoseBuiltAtOnce` lo cubre.
5. (Menor) Las medidas no incluían el caso caro. — **Corregido**: `channel-cost` y `channel-memory` lo miden; ver Evidencias.
6. (Menor) Recorrido de marcas duplicado y búferes sin liberar si falla el constructor. — **Corregido**: el recorrido es solo de `DitchCells`; el constructor libera lo creado (sin test: no se puede provocar el fallo del dispositivo desde el arnés).
7. (Menor) Faltaban esta sección y la nota de ADR-0020. — **Corregido**: la nota queda apuntada en la decisión 1.

Repaso del revisor: aprobado (2026-12-29).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La gemela no cambia: N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
