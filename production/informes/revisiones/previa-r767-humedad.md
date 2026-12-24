# Previa r768: `sesion/r767-humedad` (hidrología 032a y 032b)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 6 (los mismos seis hallazgos)

Diff `main...c38316d9` (8 commits), 2026-12-24. Filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos en `Water` y `Session`; `comprobar-historia.ps1` sin problemas (2 fichas). Sin `dotnet`: el verde es el de las fichas (28 de las dos clases, 623 rápidas de `Water`, lentas de `Water` y `Session`, mismo hash de SimCli). Los tests van antes que la implementación en las dos historias.

## Hallazgos
1. **Medio. El subpaso de humedad pasa de 40 ms a 4 km** (`SoilStep.cs:147-169`): 42 ms con el 3 % del mapa con agua y 55-57 ms inundado. Con N = 25, son 1,05-1,4 s por día de juego en la gemela en cuanto la 033a monte el suelo. Tres pasadas de todo el mapa van en un hilo: `Infiltration.RunSheet`, `OpenWaterEvaporation.Run` y la copia inicial de `LateralMoisture.Run`. **Arreglo:** historia en esta misma rama, 5 archivos de producción (`Infiltration`, `OpenWaterEvaporation`, `LateralMoisture`, `SoilBucket`, `SoilStep`):
   - Repartir las tres pasadas con `IPartitionRunner`, por filas o trozos fijos del mapa, nunca según los hilos. En la infiltración cada celda solo escribe lo suyo.
   - Evaporación libre: una suma `long` por partición y total al final. Ojo: con cobertura, `ShoreCover.At` lee la lámina de las vecinas mientras la pasada la cambia (hoy depende del orden de celdas; en paralelo, de los hilos). Hoy la cobertura llega vacía; la pasada repartida tiene que leer la lámina del inicio.
   - Lateral: si no basta, calcular H de cada celda una vez en la pasada de copia. Hoy `MoistureQ16` divide dos veces por cara.
   - Test antes: mismo resultado con 1 y 16 hilos, también con cobertura y orilla. Repetir la medida en los dos casos; si aún pasa de 40 ms, decide el usuario.
2. **Menor. 32 MB sin uso a 4 km** (`SoilBucket.cs:83`): `_percolated` reserva un `long` por celda que la gemela nunca lee, porque llama a `Step` y no a `Run`. **Arreglo:** con el 1; reservarlo en el primer `Run` o quitar `PercolatedAt` y sumar en el test.
3. **Menor. `RiverlessWaterSolver` no reenvía `RunsSoilMoisture` ni `TakePercolation`** (`SessionWater.cs:115`). Escenario: partida con `River = false` y la gemela; el decorador responde `false` y `TakePercolation` lanza `NotSupportedException`, así que la 033a no montaría el suelo. El defecto lo crean los cuerpos por defecto de la 032b. La 033a lo tiene como criterio, pero son dos líneas en un archivo que la rama ya toca. **Arreglo:** reenviar los dos, con test; quitarlo entonces de la 033a.
4. **Menor. La GPU ignora sin avisar el trabajo de suelo** (`GpuWaterSolver.cs:133-160`). Escenario: un paso con `Storm` o `SoilAdditions`; esa agua no entra en el mapa ni da error. En el mismo método, `ChannelEdits` sí se rechaza por este motivo. **Arreglo:** `NotSupportedException` si llega `SoilGround`, `SoilSubstep`, `SoilAdditions`, `Storm` o `PercolationFactorsQ16`, con un caso en `tests/WaterGpu.Harness`; lo quita la 039c.
5. **Menor. `BeginStep` no valida todo lo nuevo** (`WaterStepInput.cs:29`, `:41`, `:148`; `SoilStep.cs:103-120`). Las listas rechazan cantidades negativas; `SoilSubstepInput` y `StormStep`, no.
   - `Et0PerDay` negativa: en una celda con lámina, `OpenWaterEvaporation` saca una cantidad negativa y **crea agua**; en una seca, `BucketTables` lanza a mitad de paso y deja el solver en fallo.
   - `NaturalDaysQ16` negativo, o `SoilGround` de otra rejilla (capas, caras o tramos): el error, si salta, llega con el paso empezado, no antes de mover agua.

   **Arreglo:** rechazar los negativos al construir la entrada y comparar la rejilla en `ThrowIfNotFitting`, con un test por caso que compruebe que el agua no cambia.
6. **Menor. El factor de infiltración de los caminos no tiene destino vivo** (ficha 032b, sugerencia 3). La ficha remite a la sugerencia 3 de caminos 015, historia ya `Hecha`; no he encontrado ninguna historia ni entrada de deuda que lleve `RoadFactorQ16` a la gemela (sí la cobertura: vegetación 035). Con el suelo montado, un camino infiltraría como el terreno. **Arreglo:** la principal lo pone como criterio en una historia viva de hidrología o montaje, y la ficha la cita.

## Comprobado y correcto
- Orden de F0 y ADR-0013 D2, D3, D4 y D6: infiltración, evaporación y percolación, lateral. El cubo antes que la evaporación libre evita la doble evaporación (CA-45). La percolación va en múltiplos de 4.096 f y lo que no pasa vuelve al suelo.
- Trozos quietos: el subpaso solo quita lámina, iguala las dos copias y rehace sus resúmenes. La tormenta y los aportes activan sus trozos.
- `Load` y `ExportState` copian suelo, restos, pendiente y sumas. `WithoutRiver()` conserva los demás campos y paga TD-492.
- CA-H032b-R1: el atajo es el de ADR-0013 D6, con test de conservación.
- `CpuWaterSolver` (475 líneas): se descarta como hallazgo; lo nuevo está en `SoilStep` y ahí solo queda la coordinación del paso.

## Queda apuntado (no se puede resolver aquí)
- Recorte de W cuando baja W_max tras una edición (ADR-0013 D9): hidrología 035. Entre tanto no se pierde agua.
- Hash y guardado del suelo: 033b. Cobertura y consumo de las plantas: vegetación 035.
- Deudas EXACTAS: TD-426 en hidrología 053; TD-434 (molino) y TD-489 (qué hacer tras un fallo) esperan su disparador, que la rama no cumple.

## Para la principal
- Cerrar TD-492 al integrar. Los hallazgos 3, 4 y 5 caben en un arreglo de 4 archivos (`SessionWater`, `GpuWaterSolver`, `WaterStepInput`, `SoilStep`).
- El repaso mira solo lo cambiado y la medida nueva.
