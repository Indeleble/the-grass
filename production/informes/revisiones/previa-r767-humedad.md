# Previa r768: `sesion/r767-humedad` (hidrología 032a, 032b y 056)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera revisión: diff `main...c38316d9`, 2026-12-24, con 6 hallazgos. Repaso: solo lo cambiado hasta `35c00983`, 2026-12-25. `comprobar-historia.ps1` sin problemas (5 fichas). Sin `dotnet` en ninguna de las dos: el verde y las medidas son los de las fichas (rápidas de la solución, 9.391 y 2.408; lentas de `Water` y `Session`; mismo hash de SimCli a las 12:00 y 24:00 del día 1). Los tests van antes que los arreglos y el fallo inicial es de aserción.

## Los seis hallazgos
1. **Subpaso de humedad por encima de 40 ms (medio): resuelto** en la 056. Infiltración, evaporación libre y copia del lateral van por filas. Mediana a 4 km: de 47,7 a 36,4-37,7 ms con el 3 % de agua y de 62,3 a 29,8-33,5 ms inundado, con el mismo hash tras 60 pasos.
2. **32 MB sin uso en `SoilBucket`: resuelto.** `_percolated` y `PercolatedAt` ya no existen; `Run` devuelve la suma. Test `ABucket_KeepsNothingPerCell`.
3. **`RiverlessWaterSolver` no reenviaba la humedad: resuelto** (`SessionWater.cs:137-139`), con test; la 033a ya lo da por hecho.
4. **La GPU ignoraba el trabajo de suelo: resuelto.** `GpuWaterSolver.BeginStep` lanza `NotSupportedException` antes de tocar nada, con las cinco entradas en el caso `soil-rejected` del arnés.
5. **`BeginStep` no validaba todo: resuelto.** Los negativos y una tormenta imposible se rechazan al construir la entrada; un suelo de otra rejilla o un umbral de seco que no es fracción, en `ThrowIfNotFitting`, antes de mover agua. Los tests comprueban que el agua no cambia. Los tramos solo se comparan por número de celdas; basta, porque con el mismo número no hay índice fuera de rango ni se pierde agua.
6. **Factor de infiltración de los caminos sin destino: resuelto.** Es el criterio CA-MON019c1b-7 de montaje 019c-1b, que depende de la 033a, y la 032b lo cita.

## Defectos nuevos buscados y no encontrados
- **Reparto por hilos:** las particiones son las filas del mapa, no dependen de los hilos. Infiltración y evaporación escriben solo su celda. La evaporación lee todas las orillas en una pasada previa, y el lateral toma todo el inicio antes de que ninguna celda recoja; `runner.Run` termina una pasada antes de empezar la otra.
- **Determinismo:** solo enteros; la evaporación suma un `long` por fila y luego en orden. Tests en orden inverso y con 1 y 16 hilos, también con cobertura y orilla.
- **Lateral con H calculada una vez:** mismo resultado que antes. Recortar a 32 bits lo que cede una lámina honda no cambia nada, porque lo que admite la otra celda es siempre menor. La división por `MaxWater` corre ahora también en celdas con todas las caras cerradas, pero la retención mínima del esquema es 5 mm/m, así que no es 0.
- **Memoria:** el lateral guarda cuatro valores de 32 bits por celda en vez de dos: 32 MB más a 4 km, los mismos que deja el cubo. **El total no baja**, pero ahora se usan. La evaporación reservará otros 16 MB a 4 km solo cuando haya cobertura (vegetación 035).

## Queda apuntado (no se puede resolver aquí)
- **Presupuesto de 40 ms, decide el usuario:** con el 3 % de agua cumple la mediana, pero el p90 es de 39,1-40,9 ms. La ficha 032a no dice con qué estadístico se mide, y el presupuesto sigue como `[PREGUNTA]`.
- **`RenderThreadWaterSolver` no reenvía `RunsSoilMoisture` ni `TakePercolation`.** Hoy es correcto: la GPU no ejecuta la humedad y el valor por defecto dice lo mismo, así que reenviarlo no tendría efecto comprobable. Hará falta en la 039c, cuyo criterio de la partida con GPU fallaría sin ello; ese archivo no está en su lista.
- Factor de los caminos: espera a la 033a (019c-1b, CA-7; la ficha prevé separarlo en una 019c-1d).
- Recorte de W cuando baja W_max tras una edición (ADR-0013 D9): hidrología 035. Hash y guardado del suelo: 033b. Cobertura y consumo de las plantas: vegetación 035.
- Deudas EXACTAS: TD-426 en la 053, TD-487 en la 052 y TD-488 en la 054, con historia propia. TD-434 (molino) y TD-489 (qué hacer tras un fallo) esperan su disparador, que la rama no cumple.

## Para la principal
- Al integrar: cerrar TD-492 y poner la 056 en la tabla de la épica de hidrología si no está.
- Añadir `src/WaterGpu/RenderThreadWaterSolver.cs` a los archivos de la 039c, con el reenvío de `RunsSoilMoisture` y `TakePercolation`.
- Preguntar al usuario si los 40 ms se miden con la mediana (cumple) o con el p90 (en el límite).
