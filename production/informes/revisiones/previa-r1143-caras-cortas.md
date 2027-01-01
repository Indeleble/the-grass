# Revisión previa: sesion/r1143-caras-cortas (obras-hidraulicas 047 y 048, largo mínimo de cara)

> **Fecha**: 2026-12-30 · **Revisor**: sesión r1147-rev-caras (solo lectura, Opus) · **Diff**: `main...sesion/r1143-caras-cortas` (8 commits, `bbb026616`..`203731828`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (2026-12-30), `cdea3feb3`: los dos hallazgos, cerrados (causa y error real en la ficha y el test; caso ×100). La primera revisión sigue debajo tal como se escribió.

**El código está bien y 1 m es razonable.** Los dos hallazgos son de la ficha y de un comentario de test: la explicación del criterio 4 es falsa, y con ella tiene que decidir el usuario. Caben en la vía corta.

## La medida del criterio 4
**¿Se sostiene descartar la referencia?** Sí, pero no por el motivo escrito. Las caras diminutas no estrangulan el caudal, y el Courant > 1 no es la causa. Es la difusión θ (`diffusion_theta` = 0,9), que se aplica una vez por subpaso: con 12.000 subpasos frena cien veces más que con 100. Medido con la gemela en el montaje del test (caudal de los pasos 11 a 20, en 0,1 L):

| Caso | 10 caras | 30 caras |
|---|---|---|
| Caras reales, θ = 0,9 (la referencia de la ficha) | 71.569 | 61.057 |
| Caras **iguales**, sin ninguna corta, θ = 0,9 y 90 veces más subpasos | 79.753 | sin medir |
| **Caras reales, θ = 1** | **162.641** | **121.649** |
| Caras reales, mismas ecuaciones en `double`, sin θ ni enteros | 162.635 | 121.004 |

Sin θ, la referencia que pedía la ficha es buena: coincide con el cálculo independiente (≤ 0,6 %), que no cambia al triplicar los subpasos.

**Error real del mínimo de 1 m** (siempre lleva algo menos de agua, no un 92-96 % más):

| Frente a las caras reales con θ = 1 | 10 caras | 30 caras |
|---|---|---|
| Solo el recorte (mínimo de 1 m, θ = 1, 16 veces más subpasos) | −4,9 % | −1,2 % |
| Con los subpasos del planificador y θ = 0,9, como en el juego | −15,2 % | −3,6 % |

- La diferencia entre filas no es del recorte: es del paso de tiempo y de θ. Con caras iguales también sale (−15,4 % y −3,0 %).
- La comparación de la sesión (+0,3 % y −0,6 %) es válida como test de regresión, porque los dos lados tienen casi los mismos subpasos y el mismo sesgo. Pero **no mide el error del recorte**: parte se compensa. Su propia fila «por 4» (−5,3 %) se acerca más, y pasa del 5 % sin que la ficha lo comente.

## Muchas caras cortas seguidas
El recorte alarga la acequia, y el error crece con los metros añadidos. Cálculo en `double`, sin θ, 30 caras, mínimo de 1 m:

| Caras cortas | Largo real → recortado | Caudal |
|---|---|---|
| 4 seguidas de 10 cm | 37,1 → 40,7 m | −3,2 % |
| 10 seguidas de 10 cm | 29,2 → 38,2 m | −8,8 % |
| Una de cada dos, de 10 cm | 22,7 → 36,2 m | −16,2 % |
| Las 30 de 70 cm | 21,0 → 30,0 m | −12,3 % |

**Un solo trazo no llega a los casos malos.** `ChannelResolve` da a todas sus caras el mismo largo (T/n), así que tampoco puede tener una de 10 cm junto a otra de 1 cm: el montaje de la ficha solo sale de trazos distintos. Con unos 550.000 trazos al azar (1 cm a 30 m) resueltos con el código:
- **Rectas y arcos sueltos de 2 a 5 m de radio** (el mínimo es 2 m): caras de menos de 1 m solo con 8 caras o menos. El recorte añade como mucho 2,1 m al trazo.
- **Quebrados con vértices sin arco:** solo con 9 caras o menos, y como mucho 3,8 m. Las curvas largas no se recortan. S-7c ya medía 1,57 m por cara en meandros de 2 m de radio.
- Los casos malos exigen encadenar muchos trazos de una o dos caras. Ahí el largo real tampoco es buena referencia: un trazo de 1 cm une dos celdas cuyos centros distan 2 m, y contar 1 m se acerca más a esa distancia.

## ¿Es razonable 1 m?
Sí. Recomiendo darlo por bueno. Montaje de la ficha, caudal en `double`:

| Mínimo | Error, 10 caras | Error, 30 caras | Subpasos del planificador (10 caras) |
|---|---|---|---|
| 0,5 m | −2,8 % | −0,8 % | 227 |
| **1 m** | −5,3 % | −1,6 % | 108 |
| 1,41 m | −7,0 % | −2,2 % | 77 |

Bajar a 0,5 m ahorra 2,5 puntos en una acequia de 10 caras y duplica los subpasos de todo el mapa cuando manda la acequia.

**Área (`DitchCells`).** Las cifras de la ficha son correctas (×1,7 y ×18), pero falta el peor caso: una acequia de una sola cara de 1 cm pasa de 50 a 5.000 cm² con 0,5 m de ancho (**×100**), porque una cara única no se divide entre dos. Con 1 m de hondo caben 500 L en cada una de sus dos celdas, y no 5 L. Queda acotado: nunca supera la zanja de una cara normal de 1,41 m (7.050 cm²). El balance es exacto en todas las pasadas. La excavación usa el largo real, así que en esas celdas cabe más agua que tierra se sacó.

## Hallazgos
1. **[MEDIO] La ficha y el test explican mal la medida del criterio 4.**
   - **Dónde**: ficha 048, «Medida» («Las caras diminutas estrangulan el caudal; el mínimo lo corrige», «no converge»), y el resumen de `tests/Simulation.Tests/Water/ChannelShortFaceTests.cs:11-14` («those choke the flow, and the more substeps the less of it»).
   - **Escenario**: el usuario da el valor por bueno creyendo que el mínimo corrige un defecto de las caras cortas y que el error es del 0,3 %. Es una aproximación que quita hasta un 5 % en ese montaje, y el defecto es de θ.
   - **Arreglo**: cambiar la causa en los dos sitios, poner el error real (−4,9 % y −1,2 %) y el de muchas caras cortas, y ajustar la `[PREGUNTA]`. El test puede quedarse igual, diciendo que compara con los mismos subpasos. Recomendado, no obligatorio: un caso con θ = 1 y las caras reales como referencia.
2. **[MENOR] Falta el peor caso del área.** Ficha 048, criterio 5: añadir la acequia de una sola cara (50 → 5.000 cm², ×100) y su cota. Un caso más en `TheDitchOfACellByAFaceOfOneCentimetre_GrowsToTheMinimum` basta.

## Queda para la principal (no se puede hacer en la rama)
- **θ depende del número de subpasos.** Es anterior a esta rama. Una acequia que sale de un estanque recibe menos agua cuantos más subpasos haya, aunque no tenga caras cortas: con 10 iguales, 155.727 con 206 subpasos, 144.328 con 816 y 79.753 con 7.470; con θ = 1 se queda en unos 162.000. Causa probable, leída y no probada: `FaceMoves.NeighbourFlow` y `LeavingSideways` no cuentan lo que sale por el canal de la celda. El arreglo toca ADR-0001 y el hash. Propongo gravedad media, apuntarlo en `hallazgos-abiertos.md` junto a J4 (misma difusión θ) y escribirle historia antes de la 037 (la boca). La 034 compara con 8 veces más subpasos, así que se lo encontrará.
- **Especificación aprobada**, regla 3 y caso límite 18: dicen «sin largo mínimo». Sigue siendo cierto para el trazo, no para el agua. Conviene una frase, con permiso.
- **Usuario**: dar por bueno 1 m con las cifras de este informe. Tabla de la épica: 047 y 048 a `Implementada`.

## Resto de la revisión, filtro y pruebas
- **Dónde se recorta**: `ChannelQuantisation.Of` es el único paso de la rejilla al agua, tanto con la tabla entera como con ediciones. El flujo, `DitchCells`, el planificador y la GPU reciben el mismo largo.
- **Rejilla, guardado, trazo y excavación** siguen con el largo real. Una cara de menos de 5 mm se sigue rechazando.
- **Determinismo y datos**: el mínimo sale de `data/`, se redondea con enteros y entra en `data_hash`. Sin acequias no cambia nada.
- **TDD**: test antes que código en las dos historias, con aserción en el fallo inicial. Cinco archivos de producción en la 048, explicado.
- `comprobar-premisas`, `comprobar-historia` (las dos), `validar-docs` y `git diff --check`: sin hallazgos. Se fusiona con `main` sin conflictos. `comprobar-deuda`: TD-422 está pagada y TD-485 ya tiene historia.
- 195 tests en Release, sin fallos (`Channel*` afectados, `WaterCoreData`, `SessionWater*`, `GpuChannelRecords`), incluidos los dos lentos nuevos, que repiten las cifras de la ficha. Se citan de la ficha: rápidas completas, demás lentas y SimCli con río. Sin pasar: soak y arnés de GPU.
- La sonda fue temporal, fuera del repo, contra la DLL de Release de la rama. El cálculo en `double` es propio: sirve para comparar, no es código revisado.
