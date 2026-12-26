# Revisión previa: r832-veg-028 (`main...sesion/r832-veg-028`, `2c3666ff`)

> **Fecha**: 2026-12-26 · **Sesión**: r833 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historia**: vegetación 028, la hierba sigue al agua cada día

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
Deuda solucionable pendiente: 7

Son los siete hallazgos de abajo (0 serios, 3 medios, 4 menores), y todos caben en la rama. No he encontrado ningún resultado erróneo en la simulación.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `Vegetation` y `Roads` de la rama: sin hallazgos. `comprobar-historia.ps1 -Rama`: sin problemas (test antes que implementación).
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; 12 de CARPETA (`Roads`). La rama solo añade una lectura de celdas ya calculadas.
- Árbol limpio, `git diff --check` limpio, 5 archivos de producción.
- Tests: **no los he ejecutado**. Me apoyo en la ficha: rápidas 2492 y 9822 con 1 omitido, 0 fallan; 15 lentas de `Vegetation`; hash del día 1 igual que la referencia.

## Hallazgos

**H1 (medio). Ningún test comprueba las celdas libres con más de un trozo.** `HerbaceousDayStepTests.cs:39`: `Small` es de 16 × 16 con trozos de 16, o sea, un solo trozo y una sola partición.
- El caso `threads: 4` de `Run_WithEveryOwnerOnTheMap_GreensOnlyTheFreeCells` (línea 192) no reparte nada: es igual que el de 1 hilo.
- `Days_WithOneThreadOrMany_…` sí usa 64 trozos, pero sin agua, caminos, acopios, obras ni edificios, y solo compara 1 hilo con 8. Un fallo igual en los dos pasa.
- Escenario: si `FreeSoilMap.Read` o `RunChunk` tomaran mal la primera celda a partir del segundo trozo, la hierba crecería sobre roca o caminos y la batería seguiría en verde. El código actual es correcto, comprobado leyéndolo.
- Arreglo: pasar el caso de todos los dueños a un mapa de varios trozos en las dos direcciones, con sustrato mezclado y dueños en trozos distintos, contra `FreeCells.IsFree`.

**H2 (medio). El sobrante no llega al puerto en orden de celda.** `HerbaceousDayStep.cs:73` y `:127`: dentro de cada fila de trozos se entrega trozo a trozo.
- ADR-0008 (pautas) dice que toda iteración que «produzca una lista para otro sistema **debe** recorrer las celdas por índice canónico creciente (filas)». El primer commit (`74c03142`) lo cumplía; se perdió en `90e717ad`.
- El orden es fijo e igual con cualquier número de hilos, así que hoy no cambia el hash. Pero depende del lado del trozo, y lo heredaría el sistema de suelo.
- Arreglo: ordenar por celda lo de cada partición antes de entregarlo (son franjas de filas seguidas, basta con eso), y un test que exija celdas crecientes en `Received`.

**H3 (medio). La memoria derivada no tiene quien la mida.** `FreeCells.cs:97` y ficha, línea 53.
- D9 está en 128 de 128 MB. La rama añade 0,5 MB fijos de `_taken`, unos 0,8 MB por trozos uniformes y hasta unos 5 MB si todos están mezclados. D9 cuenta también capas derivadas (referencia de F3, copas).
- La ficha dice «se mide en la partida en la 029», pero la 029 no tiene ese criterio: su rendimiento es «el de la 028», que solo es tiempo. Nadie lo mediría.
- Arreglo: un test de memoria aquí, como `WholeMap_FitsItsMemory` de la 040, con la cifra en la ficha, y el criterio escrito en la 029. Si cuenta o no contra el tope es del usuario (ADR-0008, pregunta 11).

**H4 (menor). El día con la seca llena no está medido y reserva mucha memoria.** `HerbaceousDayStep.cs:64` y `:73`.
- Sin pudrición en el MVP, una celda que se agosta cada verano llena su seca en unos 23 años. Desde ahí, cada día de verano entrega sobrante.
- Son 8 bytes por celda, y `Combine()` hace otra copia. Con el mapa entero, unos 67 MB pasajeros por día; con solo la orilla, mucho menos. El banco dice «peor día», pero sus secas nunca están llenas.
- Arreglo: entregar partición a partición sin la copia (se une bien con H2), reutilizar los búferes y añadir al banco un caso con la seca llena.

**H5 (menor). El paso no comprueba lo que recibe.** `HerbaceousDayStep.cs:51` y `:96`.
- `elapsedNaturalDays`: con 0, `Rounded` mueve una unidad a cada celda que no esté en su objetivo; con negativo o NaN, los movimientos salen sin sentido. La humedad sí rechaza NaN, con test.
- `FertilityBySubstrate`: si trae menos valores que sustratos, no falla al crear el paso, sino a mitad de un día, con parte de las celdas ya movidas. La 029 es quien monta esa lista.
- `HerbaceousLayer.Shape` puede no coincidir con la del terreno y tampoco se comprueba.
- Arreglo: tres comprobaciones con su test, dos en el constructor y una en `Run`.

**H6 (menor). Falta escribir qué se consulta desde varios hilos.** `HerbaceousDayStep.cs:139` (`ICellMoisture.PercentAt`) y `FreeCells.cs:145` (`IRoadObstacleReader.At`).
- La sesión ya tropezó con esto: `RoadSurfaceCells` rehace sus celdas en la primera pregunta. Los dos puertos que quedan dentro de los hilos no avisan, y el lector de edificios aún no existe.
- Escenario: quien lo escriba con una caché perezosa como la de caminos corrompe la caché y rompe el determinismo.
- Arreglo: decirlo en `FreeCellSources.Buildings` y en el parámetro `moisture` de `Run`.

**H7 (menor). Dos datos de la ficha no cuadran.** Línea 84: cita `Run_AsksTheRoadsBeforeAnyThreadDoes`, que ahora es `Run_NeverAsksTheRoadsFromTheThreads`. Línea 53: las tablas son 0,72 MB, no 0,6 (6 filas × 60.001 × 2 bytes con 5 sustratos).

## Comprobado leyendo el código, sin defecto
- **Hilos:** las particiones salen del mapa, cada una escribe solo sus celdas y sus trozos, y caminos, acopios, obras y montones se preguntan antes de repartir. Agua, terreno y cercanía son lecturas de arreglos.
- **`FreeSoilMap` igual que `FreeCells`:** mismas condiciones de la regla 18. Las obras publicadas ya terminadas llegan con huella vacía, así que no marcan nada.
- **Versiones:** la rejilla solo cambia en la fase 1 y el registro la cierra, así que el máximo de los tres grupos detecta todo cambio. Tras cargar, un paso recién creado lo relee todo.
- **Conservación:** enteros en las tres salidas; `Clear` devuelve verde y seca, y repetir una celda no entrega dos veces.
- **Redondeo:** no se pasa del objetivo ni oscila, tampoco con humedad fraccionaria; las tablas dan la fórmula F8.
- **Bucle por celda:** sin reservas ni fórmulas repetidas; 11-12 ms con 8 hilos según la ficha, bajo los 15.

## Lo que queda apuntado (no se puede cerrar en la rama)
| Qué | Por qué | Destino |
|---|---|---|
| CA-18 al 6,5 %, puerto en unidades enteras, tope de 15 ms | `[PREGUNTA: aplicada la recomendada]`: decide el usuario | Cierre de la 028 |
| `OrganicMatterTally` ni se guarda ni entra en el hash | Sin sistema de suelo nadie lo lee | 029, al montarlo |
| Sombra del tablero y cultivos en curso | Faltan esos sistemas | Caminos 010d-1 y cultivos |
