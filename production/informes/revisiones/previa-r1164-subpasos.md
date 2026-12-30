# Revisión previa: r1164-subpasos (obras 012a, subpasos con acequias en la GPU)

Sesión r1165-revisar-subpasos, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1164-subpasos`, commit `4f39120c6`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, commit `d69828980`; una constante movida, tests y fichas): los 4 hallazgos están cerrados y `comprobar-antes-de-revisar.ps1` da 0 avisos. Lo que sigue es la primera revisión.

Serios 0 · medios 1 · menores 3. **El código de producción calcula bien:** la GPU da la misma `MaxChannelDepth` y el mismo N que la gemela. Lo que falla es la explicación del coste en el valle (1) y tres repeticiones o formatos (2 a 4, que son la deuda solucionable).

## Hallazgos

### 1. Medio: el N = 170 no es del río ni es el de una partida en marcha
`historia-012a-…md` («Coste en el valle» y criterio 4) y `tests/WaterGpu.Harness/ValleyCostCases.cs:62`.

La ficha dice que «el río solo pide N = 170 y la acequia no lo sube». Sonda temporal con la gemela y la partida completa, con río (unos 50 s por semilla):

| Semilla | Paso 1 | Paso 19 | Paso 56 | Paso 119 | Final | Celda más honda |
|---|---|---|---|---|---|---|
| 1 | 166 | 175 | 183 | 187 | 189 (paso 179) | 1,09 → 1,43 m |
| 7 | 166 | 176 | 184 | 188 | 189 (paso 152) | 1,10 → 1,43 m |

- **Lo pide la charca de inicio, no el río.** Las más hondas forman una mancha compacta junto al centro del mapa: unas 190 celdas de más de 1 m al empezar, 280 al final. Encaja con `pond_depth_m: 1`. `[deducido de la forma y el sitio; no se ha leído el tipo de esas celdas]`
- **170 es una foto del arranque.** El caso pasa `WaterStepInput` vacío: no entra el río y N se fija tras 3 pasos. En la partida la charca sigue subiendo; al cortar la sonda N crecía aún, cada vez más despacio. No se ha medido el máximo.
- **«La acequia no lo sube» solo vale con caras de 1,77 m.** Con 1 m de agua, una recta de 2 m pide 139; a 45° (1,41 m), 197; con el mínimo de 1 m, 278 `[los dos primeros, de los tests de la 010; el último, cálculo]`. Una diagonal llena sí manda sobre la charca.
- **El criterio de 4 ms se sigue cumpliendo de media:** a 0,146 ms por subpaso, 189 son 1,1 ms por fotograma a 1x y 278 son 1,6 `[cálculo]`. En un solo fotograma serían unos 28 y 41 ms, no 22-25. Lo reparte la 046b (TD-485), que está `Lista`.

**Arreglo:** corregir esos dos puntos de la ficha con estas cifras y decir en el comentario del caso que mide sin la entrada del río. No hace falta tocar producción ni el planificador.
**Casos parecidos, para la principal** (documentos fuera de la rama, uno aprobado): «2-10 cm, 28-50 subpasos» está también en la nota de D4 de `adr-0020-canales-y-obras-hidraulicas.md:468` y en `toma-y-tamano-de-acequias-2026-12-29.md:75`. Olvidan la charca.

### 2. Menor: `CellSideCm` repetida. Sí, se arregla en la rama
`src/WaterGpu/GpuWaterSummary.cs:29` copia `GpuWaterCore.cs:35`, y las dos alimentan la misma función de `water_ditch.glsl`: si una cambia, resumen y núcleo discrepan.
- La ficha la deja porque sería el séptimo archivo. «Antes de integrar, todo lo solucionable», punto 3, dice que el tamaño no la convierte en deuda. La copia la introduce esta rama.
- **Arreglo:** una sola constante `internal` en `GpuCompute.cs` (ya tocado) y quitar las dos privadas. Son unas 5 líneas, en un commit `refactor`.
- `CLAUDE.md` pide consultar al pasar de 6 archivos: **la principal tiene que dar el visto bueno al séptimo** y ampliar el reclamo a `src/WaterGpu/GpuWaterCore.cs`.
- **Casos parecidos, ya en `main` y en archivos que la rama no toca:** `DitchLevel.cs:15`, `WorkOrderValidation.cs:75`, `GpuChannelRecords.cs:50` y `TerrainEditor.cs:257`. No se exigen aquí.

### 3. Menor: tres líneas nuevas de más de 120 caracteres
`GpuHarness.cs:25` (la más larga), `ChannelSubstepCases.cs:176` y `ValleyCostCases.cs:87`. Son todas las que añade la rama; las anteriores del arnés no se exigen.

### 4. Menor: código repetido entre los dos archivos de casos nuevos
- `SubstepRecorder` (`ChannelSubstepCases.cs`) y `CapturingSolver` (`ValleyCostCases.cs`) son el mismo envoltorio de `IWaterSolver`, con 9 métodos que solo reenvían. Basta uno que anote los subpasos y el estado cargado.
- El lecho en unidades de agua y su `Summarize` están en `ChannelSubstepCases.Cells` y otra vez en `ValleyCostCases.Measure`. Su sitio es `CoreValley`.
- `GC.KeepAlive(session)` en `NewValley` no hace falta: el estado capturado ya está referenciado.

## Reclamos y número de archivos: correcto
- Los 6 archivos de producción y el arnés están reclamados. La ampliación es de las 12:24 y el primer commit, de las 12:27. No se cruza con ninguna otra sesión.
- 6 archivos no pasa el límite de `CLAUDE.md` («más de 6»), aunque sí el orientativo de 5 para una historia. Los 3 de más están justificados: sin `water_ditch.glsl` habría 60 líneas de cálculo copiadas entre dos sombreadores. `GpuWaterChannels.cs` es solo un comentario.
- `GpuWaterSolver.cs`, previsto en la ficha, no hacía falta: `WaterSimulation` ya pasa la cara más corta con cualquier solver.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1 -SinCompilar`, 0 avisos. No se ha pasado su búsqueda de `using` sin uso, porque cambia `.editorconfig` del worktree ajeno; leídos a mano, no sobra ninguno.
- **Rápidas:** Simulation 11.781 pasan y 1 omitida; Presentation 3.801 pasan. El arnés compila con 0 avisos.
- **Arnés** (RTX 4070 Laptop): pasan los 4 casos nuevos, las regresiones de canal, fuentes, núcleo, activación, resumen, lámina, fallos e hilos, y los 3 sin cómputo con `gl_compatibility`. De los de medida solo se ha pasado `channel-valley-cost`.
- **Coste repetido:** 24,8 ms por paso sin acequia y 22,5 con ella, dentro de lo que dice la ficha.
- **Refactor del sombreador:** `ditched_surface` da lo mismo que antes con agua ≥ 0 (leído caso a caso). La cuenta sin signo no desborda con el hondo de 22 bits y agua int32. El descarte del menor sobre agua negativa es correcto: el resumen la marca y detiene.
- **Orden:** el commit de tests va antes que la implementación, y el fallo inicial es de aserción.
- **Sin lentas, hash ni soak:** correcto. No cambian `src/Simulation`, `src/ModApi`, `src/Content`, `data/` ni SimCli.

## Queda apuntado (no se puede solucionar aquí)
- El paso entero en un fotograma: historia 046b de hidrología (`Lista`), por TD-485 y TD-490. Conviene que mida con la charca llena y una diagonal de 1 m.
- La decisión del usuario sobre medir los 4 ms como media por fotograma, marcada en la ficha.
