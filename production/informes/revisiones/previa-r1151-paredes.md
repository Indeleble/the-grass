# Revisión previa: r1151-paredes (obras 036, roce de las paredes)

Sesión r1155-revisar-paredes, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1151-paredes`, commit `44199117c`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

Serios 0 · medios 1 · menores 1. La deuda solucionable son esos mismos dos hallazgos.

## Hallazgos

### 1. Medio: con la acequia inundada, el agua roza con paredes que no existen
`src/Simulation/Water/SurfaceFlux.cs:142` y `src/WaterGpu/water_step.glsl:328`. El perímetro es `ancho + 2 × altura`, y la altura va del fondo de la acequia a la superficie, también por encima del terreno. Ahí no hay tierra a los lados, solo agua.

**Escenario:** una crecida o un embalse cubre una acequia. Excavarla hace que pase **menos** agua por ese terreno. Medido con `ChannelFlux.Move` en régimen (cara de 2 m, pendiente 0,003, test temporal sin commit), en m³/s:

| Acequia | Agua sobre el terreno | Sin acequia | Con acequia, hoy | Con pared solo hasta el terreno `[cálculo]` |
|---|---|---|---|---|
| 0,5 × 0,3 | 1 m | 3,130 | 2,706 (−14 %) | 3,06 |
| 0,2 × 0,2 | 1 m | 3,130 | 2,894 (−8 %) | 3,02 |
| 0,2 × 1 | 1 m | 3,130 | 2,947 (−6 %) | 3,02 |
| 0,2 × 0,2 | 0,3 m | 0,421 | 0,409 (−3 %) | 0,426 |

Con 10 cm o menos sobre el terreno, la acequia suma caudal en los cuatro tamaños probados.

**Arreglo:** en el perímetro, `min(altura, hondo de la cara)`, en la gemela y en la GPU, con un test antes (acequia bajo 1 m de agua) y un caso del arnés inundado. El hondo es `BedUnits` pasado a unidades de agua. La 037 traerá soleras negativas: el mínimo no puede bajar de 0. Hasta el borde no cambia nada, así que las referencias nuevas valen.

**Decisión:** la nota del ADR-0020 (2026-12-29) dice «altura» sin distinguir este caso. `[PREGUNTA: recomendada, la pared cuenta solo hasta el terreno]`. Si se prefiere la fórmula literal, el hallazgo se descarta con ese motivo.

### 2. Menor: dos comentarios sin partir
`src/Simulation/Water/DepthCubeRoots.cs:5` (160 caracteres) y `tests/Simulation.Tests/Water/ChannelNarrowFailures.cs:5` (194). El resto de esos archivos corta a 120.

## Lo que se pidió mirar

**Paridad gemela/GPU: bien.** Misma fórmula, con ancho y perímetro en unidades enteras en los dos lados. La gemela divide dos raíces y la GPU saca la raíz del cociente: es lo mismo salvo redondeo. Arnés, un paso desde el mismo estado (límite: 2 unidades y 5e-4 m²/s):

| Caso | Unidades | Caudal (m²/s) |
|---|---|---|
| `narrow` | 0 | 9,3e-9 |
| `wide` | 2 (justo en el límite) | 1,5e-4 |
| `straight0` | 0 | 1,9e-8 |
| `straight45` | 0 | 2,2e-8 |
| `river` | 1 | 7,5e-8 |

**Sin canal, igual que antes:** el factor es 1 y multiplicar por 1 no cambia ningún bit. No he repetido el hash con río; me apoyo en esto y en el `53c88b320adbd892` de la ficha.

**Listas de fallos conocidos: no esconden nada.** Temblor, caudal, altura y llegada solo pierden casos; las tolerancias no cambian. `TheKnownFailures_StillFail` pasa, así que todo lo listado sigue fallando. Lo que queda en caudal (6), altura (20) y llegada (18) está todo a pendiente 0,02 y es de la 050. Solo crece Courant, con un caso, el mismo de `LaterCourant`.

**Courant 1,004: real, breve y sin daño.** Es 1,0037 en 0,2 × 0,2 a 0,003, 45°, 80 %. Pasa de 1 en un único paso (el 7, a los 14 s), con 2 subpasos. En ese caso no hay agua fuera, el balance es exacto, el temblor es de 1,06 mm como mucho y la altura sigue la curva. Es el retardo del planificador al llenar en seco, ya conocido; los otros 119 casos quedan ≤ 1 tras los 10 primeros segundos. La lista aparte es correcta: subir el margen de 10 s lo habría tapado. No se arregla aquí porque exige cambiar el planificador; destino, la 037.

**Referencias de `ChannelFidelityTests`: reproducidas** con 32 subpasos: 13 min y 34,9 m³ (0,5 m); 12 min y 62,5 m³ (1 m).

## Comprobado
- Filtro sin modelo: premisas, `comprobar-historia` y `validar-docs`, limpios. Deuda: ninguna EXACTA; 4 CARPETA, sin disparador cumplido.
- Release, tests de canal (lentos incluidos) y rápidos de agua: 1.226 pasan, 5 omitidos (los de fallos conocidos), 0 fallan. Compila sin avisos; `dotnet format` limpio en las dos carpetas de agua.
- TDD: `1739df91a` (test) va antes que `da27ab3db` (código), y el fallo inicial es una aserción.
- No pasado: la solución entera, SimCli y las lentas de otras carpetas.

## Queda apuntado (no se puede solucionar en la rama)
- Coste con 200 acequias (≤ 2 %): medir en reposo; está en la ficha.

## Para la principal
- 037: añadir a su criterio de llenado en seco el caso de 1,004, que ocurre a los 14 s y no en los 10 primeros.
- 050: su segundo criterio (tres casos al 80 % a 0,003) ya lo cumple la 036.
