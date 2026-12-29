# Revisión previa: sesion/r1110-acequia-gpu (obras-hidraulicas 011)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1113-revision-gpu (solo lectura, Opus) · **Diff**: `main...sesion/r1110-acequia-gpu` (`490842363`..`d7902dc15`, 7 commits, 5 archivos de producción)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
Deuda solucionable pendiente: 7

Los registros, la máscara, la subida y los movimientos de bloque son correctos. Falla un caso de la carga, y la ficha 012 no recoge lo que se le pasa. Ninguno de los dos se nota hoy: el núcleo aún no lee estos búferes.

## Hallazgos
Rutas: `GpuWaterChannels.cs` en `src/WaterGpu/`; `GpuChannelRecords.cs` y `DitchCells.cs` en `src/Simulation/Water/`.

1. **[MEDIO] Una cara cerrada en la primera entrada tras cargar conserva su caudal.**
   - **Dónde**: `GpuWaterChannels.cs:76-85`. `Apply` pone a 0 las caras cerradas y después `UploadLoadedFlows` escribe encima el caudal cargado.
   - **Escenario, comprobado**: `Load` con caudal en la cara 0 y primer paso con esa cara a apertura 0. La gemela exporta caudal 0 y resto 0; la GPU, `3F800000` y 1.234. En el juego: se cierra una compuerta entre el último paso y el guardado (OH7). La partida cargada diverge de la gemela, y al abrir vuelve el caudal viejo.
   - **Criterio**: «una con apertura 0 lo pone a 0». `channel-flow-shut` solo cierra en el paso 2.
   - **Arreglo**: subir los caudales cargados antes de poner a 0 las caras cerradas; caso del arnés antes.
2. **[MEDIO] La ficha 012 no recoge lo que la 011 le pasa.** La rama no la toca, y dice lo contrario: «Los enlaces del conjunto del paso los añade la 011». Falta:
   - **Archivos**: a los 3 de su lista se suman `GpuWaterCore.cs` (enlaces), `GpuWaterChannels.cs` (dar los búferes) y `GpuWaterSolver.cs` (pasarlos al núcleo y a la lámina). Son 6, más de 5: hay que partirla o mover una parte a otra historia.
   - **Conjuntos que caducan**: `Grow` libera búferes, y Godot libera con ellos los conjuntos que los enlazan. Hace falta un aviso para rehacer los del núcleo y la lámina, y un caso del arnés que crezca entre dos pasos.
   - **Formato**: superficie partida (`word0[0-9] << 9 | word3[18-26]`), hondo de 22 bits y compuertas en los bits 27 y 28, con enlace a `ChannelRecordFormat`.
3. **[MENOR] Tras `Load`, la GPU conserva la tabla anterior hasta el primer paso.**
   - **Dónde**: `GpuWaterChannels.cs:58`; se vacían los registros de la CPU, no las cabeceras de la GPU.
   - **Escenario, comprobado**: con una cara en la tabla y un `Load` de un estado vacío, `ReadChannelTable` aún da 1 cara. Con la 012, la lámina pintada entre la carga y el primer paso usaría zanjas de la partida anterior.
   - **Arreglo**: poner a 0 las cabeceras en `Load`; caso del arnés antes.
4. **[MENOR] El primer paso con 2.000 acequias hace trabajo de más en la CPU.**
   - **Dónde**: `GpuChannelRecords.cs:253`. `AddAround` revisa 9 celdas por cara editada; solo cambian las dos de la cara, las mismas que `DitchCells.UpdateFace`.
   - **Medido**: unos 420 de los 510 ms son de `GpuChannelRecords.Apply`. Con solo esas dos celdas, el paso baja a unos 330 ms (la medida más estable de tres; hay ruido). Los 27 tests y los 4 casos `channel-*` que repetí siguen en verde.
   - **Arreglo**: ese cambio. En la edición del fondo bastan la celda y sus 4 vecinas.
5. **[MENOR] Las medidas de la ficha no incluyen el caso caro.**
   - **Dónde**: `ChannelCases.cs:167` y `:183`. `channel-cost` edita un mapa sin canales, así que no mueve ningún registro, que es lo que ADR-0020 dejó «sin medir». `channel-memory` lo carga todo de una vez y no ve crecer los búferes al doble.
   - **Medido con 2.000 acequias ya puestas** (100 ediciones): 1,1–3,5 ms en una acequia que cruza otras; 2,8–4,9 ms repartidas por el mapa; 18,8 ms el paso en que crecen los búferes. Tras crecer, 21,1 MB en vez de 10,96.
   - **Arreglo**: que los dos casos midan también esto y la ficha lo anote. No justifica pasar a PF.
6. **[MENOR] Dos limpiezas de código.**
   - `GpuChannelRecords.cs:53` y `:314` repiten la constante `MarkReachCells` y el recorrido de trozos de `DitchCells`. Si OH5 cambia solo uno, la marca de la GPU y la de la gemela dejan de coincidir. Conviene un solo recorrido.
   - `GpuWaterChannels.cs:43`: si falla la creación de un búfer en el constructor, los ya creados no se liberan (`GpuWaterBuffers` sí lo hace).
7. **[MENOR] Ficha 011 incompleta.**
   - Falta la sección `## Revisión de código`: `comprobar-historia.ps1 -Rama` da error e `integrar.ps1` pararía.
   - No dice que la decisión 1 pide una nota posterior en ADR-0020 (ver abajo).

## Lo que se pidió juzgar
- **Desviación de ADR-0020 D3 (decisión 1): aceptable, y mejor que la letra.**
  - El tercer largo del ADR obliga a reconstruir la superficie con un largo redondeado a cm. `DitchLevel` usa la superficie exacta, y D9 exige igualdad en lo entero.
  - Cabe: el máximo es 204.400 cm² y hay 19 bits. El hondo llega a 419 m. El registro sigue en 16 B.
  - El ADR está aprobado: la letra de D3 necesita una nota posterior con el sí del usuario.
- **Memoria por encima de la referencia: aceptable.** El ADR contaba 8 B de caudal por registro. La 008 añadió el resto y hacen falta dos copias, como en las caras: 32 B. Son 48 B por registro en total. Con los búferes crecidos son 21 MB, por debajo de los 32 MB densos que el ADR sustituyó.
- **Primer paso de 500 ms: aceptable como dato.** Ocurre una vez por carga y con la carga de estrés; con 200 acequias medí 42 ms. La gemela tarda unos 150 ms en el mismo paso. Se arregla lo barato (hallazgo 4).
- **Ficha 012:** no lo recoge; hallazgo 2.

## Queda apuntado (no se puede resolver en la rama)
- **Nota posterior en ADR-0020 D3**: tercer largo → superficie, hondo de 22 bits, 32 B de caudal y resto, memoria medida. Destino: la principal, en modo admin, tras preguntar al usuario al cerrar la 011.
- **Coste en la GPU con el núcleo real**: criterio de la 012.

## Filtro y comprobaciones
- `comprobar-premisas.ps1` y `git diff --check`: sin hallazgos. `comprobar-deuda.ps1`: solo CARPETA (TD-434, 452, 485, 490); ningún disparador se cumple.
- Tests antes que la implementación en el historial, y el fallo inicial con aserción.
- Sin defectos al leer: el orden de liberación de bloques (uno nuevo no pisa otro por copiar), las copias entre las dos versiones, el prefijo de 8 bits, los bordes del mapa, el rechazo antes de cambiar nada y la validación de `LoadChannelsFrom`.
- Probado con casos temporales en este worktree, ya descartados: build Debug, RTX 4070 portátil, con otra sesión abierta (los tiempos tienen ruido). La batería no se ha repetido.
