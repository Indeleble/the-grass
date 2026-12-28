# Spike: difusión del agua en recodos y agua quieta

> **Pregunta**: ¿qué regla de difusión calma el agua quieta sin frenar el río en los recodos ni subirlo a sus orillas? · **Fecha**: 2026-12-28 · **Sesión**: r1065 · **Historia**: `production/stories/hidrologia/historia-059-el-rio-no-sube-a-sus-orillas.md` · **ADR**: ADR-0001 (nota del 2026-12-04)
> **Veredicto**: PARCIAL. Ninguna candidata cumple todo. Con estos criterios la más cercana es K3; si la referencia pasa a ser la 2D de 2 m, la mejor es K2.
> **Decidido por**: el usuario (2026-12-28): tormenta y recesión se juzgan contra la 2D de 2 m y se implementa K2.

## Criterios (fijados antes de medir)
| Id | Prueba | Umbral | De dónde sale |
|---|---|---|---|
| C1 | Agua por debajo de la orilla no sube a ella (`WaterBelowTheBank_…`) | ≤ 10 unidades | CA-H059-1 |
| C2 | Cauce que gira en cada celda frente a recto | ± 10 % | CA-H059-2 |
| C3 | Zanja a 12 m del cauce tras un día (1.440 pasos), valle `development` | seca | CA-H059-3 |
| C4 | `FullBasin_…` y `FlatSheetStabilityTests` | sus tolerancias de hoy | CA-H059-4 |
| C5 | Hidrograma frente a 2D de 0,5 m: IoU en la meseta y pico | ≥ 0,9 y ≤ 5 % | encargo, ADR-0001 |
| C6 | Tormenta de 20 mm frente a 2D de 0,5 m: IoU a 1 h (> 5 cm) | ≥ 0,9 | encargo, nota 2026-12-04 |
| C7 | Agua que queda tras la tormenta, 3 h | no peor que −11 % (≥ 4.600 de 5.168 m³) | nota 2026-12-04 |
| C8 | IoU del hidrograma tras la recesión | no peor que 0,78 | nota 2026-12-04 |
| C9 | GPU con la misma regla frente a la gemela | `tests/WaterGpu.Harness` en verde | CA-H059-5 |
| C10 | Coste por paso | anotado, sin umbral | CA-H059-6 |

El pico de la tormenta es un dato, no un criterio (nota del 2026-12-04).

## Candidatas (máximo 5)
Notación: `q` es el caudal de la cara. El desequilibrio de una celda es lo que sale por sus cuatro caras menos lo que entra; en un río estable es cero en todas las celdas, también en un recodo.

| Id | Regla |
|---|---|
| K1 | Amortiguar el desequilibrio: se mezcla con la diferencia de desequilibrio entre las dos celdas de la cara, en todas las caras. En una dimensión es la θ de siempre |
| K2 | K1 y, además, la mezcla no empuja agua desde una celda cuya superficie está por debajo del lecho de la otra (paso por la orilla) |
| K3 | θ de siempre entre láminas parecidas; donde no lo son, K2 |
| K4 | θ de siempre con solo el paso por la orilla de K2 |
| K5 | K2 con el doble de fuerza (reserva por si la tormenta no llega) |

Referencias: la θ anterior y la opción A.

**Orden:** C1, C2 y C4 (segundos), C7 (un minuto), C5, C8 y C6, y el valle (C3) solo para lo que quede.

## Resultados
Gemela de CPU en Release (C1 a C4) y banco de S-7g en CPU (C5 a C8). En negrita, lo que falla.

| Criterio | θ anterior | Opción A | K1 | K2 | K3 | K4 | K5 |
|---|---|---|---|---|---|---|---|
| C1, unidades en la orilla (≤ 10) | **101** | pasa | **101** | pasa | pasa | pasa | pasa |
| C2, lámina en recodos (± 10 %) | **+62 %** | pasa | pasa | pasa | pasa | **+62 %** | pasa |
| C3, zanja a 12 m tras un día | **llena** | seca | — | seca | seca | — | — |
| C4, balsa llena | pasa | **59.174 de 60.000** | pasa | pasa | pasa | pasa | pasa |
| C4, lámina estable (3 casos de 32 × 32) | pasa | pasa | pasa | pasa | pasa | pasa | **falla los 3** |
| C5, IoU en la meseta | **0,860** | 0,900 | — | 0,928 | 0,900 | — | — |
| C5, error del pico | 0,4 % | 0,3 % | — | 0,2 % | 0,3 % | — | — |
| C6, IoU de la tormenta a 1 h | 0,932 | **0,867** | **≤ 0,824** | **≤ 0,824** | **≤ 0,870** | ≈ 0,93 | **≤ 0,824** |
| C7, agua a las 3 h (≥ 4.600 m³) | 4.635 | **2.727** | **2.243** | **2.243** | **2.728** | 4.639 | **2.242** |
| C8, IoU tras la recesión (≥ 0,78) | 0,790 | **0,547** | — | **0,429** | **0,547** | — | — |

«—»: no medido, porque la candidata ya había fallado otra prueba.

- **C6 de K1 a K5 no se ha medido contra la 2D de 0,5 m.** La cota sale de contar celdas: la referencia moja 15.337 y K2 solo 12.645, así que su IoU no puede pasar de 0,824 (K3: 13.338, 0,870). K4 moja las mismas celdas que la θ anterior. Basta para decidir y ahorra los 45 min de la referencia.
- **C4:** de `FlatSheetStabilityTests` se han pasado los tres casos de 32 × 32 en cota 0, no los ocho.
- **C9 y C10 sin medir:** ninguna regla pasa a implementarse. La opción 2 de la historia, parecida a K3, costaba un 13 % más en CPU.

**Valle `development`, caudal base de primavera, paso 1.440, un día** (orillas de 0,498 m):

| | Opción A (paso 720) | K2 | K3 |
|---|---|---|---|
| Lámina mediana del cauce | 0,464 m | 0,411 m | 0,466 m |
| Fuera del cauce, 1-5 cm | 1,35 ha | 1,15 ha | 1,33 ha |
| Zanja a 12 m | seca | seca | seca |

## Por qué falla la tormenta: no son los charcos
La nota del 2026-12-04 supone que el agua que falta se va de los charcos por el ciclo límite de los enteros. La ficha de S-7g avisa de que se dedujo del volumen y «no se midió celda a celda». Medido ahora, misma tormenta, a las 3 h:

| Cálculo | Celda | Cauce | Hondonadas | Resto (llanura, en camino) | Total |
|---|---|---|---|---|---|
| Coma flotante, sin difusión (la referencia, a 2 m) | 2 m | 1.431 | 511 | 315 | 2.257 |
| Enteros, sin difusión | 2 m | 1.418 | 511 | 317 | 2.246 |
| K2 | 2 m | 1.416 | 511 | 316 | 2.243 |
| Opción A | 2 m | 1.864 | 511 | 352 | 2.727 |
| K3 | 2 m | 1.865 | 511 | 352 | 2.728 |
| θ anterior | 2 m | 2.306 | 511 | 1.819 | 4.636 |
| Coma flotante, sin difusión | 1 m | 2.091 | 510 | 1.714 | 4.315 |
| Coma flotante, sin difusión (la referencia) | 0,5 m | | | | 5.168 |

1. **Los charcos no se vacían con ninguna de las reglas medidas.** Todas guardan los 511 m³ que la tormenta deja en las hondonadas; en ese kilómetro caben 1.200 m³ como mucho.
2. **Los enteros no pierden el agua.** El mismo cálculo en coma flotante a 2 m acaba igual (2.257 frente a 2.246 m³).
3. **La diferencia es del tamaño de celda:** con el mismo cálculo quedan 2.257 m³ a 2 m, 4.315 a 1 m y 5.168 a 0,5 m. La celda fina desagua más despacio. No se ha aislado por qué.
4. **La θ anterior acierta la tormenta con el mismo defecto que desborda el río:** frena el agua en el cauce y la llanura, y ese freno se parece al retraso de la celda fina. K4, que conserva el freno, aprueba la tormenta y falla el recodo.

De ahí que C2 y C6-C8 tiren en sentidos contrarios. No demuestra que no exista una regla que cumpla todo: haría falta un freno que actúe en la llanura y no en el cauce, y sería un ajuste al efecto de la celda, no una difusión que calme el agua. El punto 3 tampoco dice que 0,5 m sea la verdad: de 1 a 0,5 m el resultado aún cambia un 20 %.

**Límites:** una semilla (42), una tormenta y una máquina. La inestabilidad de los depósitos hondos de S-7f sigue siendo real (la balsa de la opción A la muestra); lo refutado es que explique la tormenta.

## Contra la 2D de 2 m en coma flotante
Medida añadida después de ver los resultados; **no es el criterio fijado** y no cambia el veredicto. Aísla la regla del efecto del tamaño de celda.

| | θ anterior | Opción A | K2 | K3 |
|---|---|---|---|---|
| Tormenta, IoU a 1 h (> 5 cm) | 0,869 | 0,935 | **0,984** | 0,933 |
| Tormenta, agua a las 3 h | +105 % | +21 % | **−0,6 %** | +21 % |
| Tormenta, error máximo del pico (dato) | 11,9 % | 3,6 % | 5,7 % | 3,4 % |
| Hidrograma, IoU en la meseta | 0,927 | 0,969 | **1,000** | 0,969 |
| Hidrograma, IoU tras la recesión | 0,544 | 0,785 | **0,998** | 0,785 |

K2 da casi lo mismo que la ecuación sin difusión, y además no vacía la balsa. A y K3 aún conservan parte del freno, por la mezcla entre láminas parecidas. Esta referencia es una prueba más floja: no ve el error de usar celdas de 2 m, que contra 0,5 m sigue siendo grande.

## Conclusión
- **Con los criterios fijados no cumple ninguna.** La más cercana es K3: cumple lo mismo que la opción A y además conserva la balsa llena. Falla C6 por 0,03 o más (≤ 0,870), C7 (−47 % frente al −11 % admitido) y C8 por 0,23 (0,547), como la A.
- **K2 se aleja más de la 2D de 0,5 m** (≤ 0,824, −57 % y 0,429), pero cumple todo lo del río y el agua quieta, y es la que menos añade al cálculo.
- **Recomendado: K2, si el usuario acepta juzgar tormenta y recesión contra la 2D de 2 m.** Lo que se pierde: tras una lluvia fuerte, el agua del cauce y la llanura se irá antes que en la referencia fina. Los charcos en hondonadas no se vacían.
- Si se mantiene la referencia de 0,5 m, hay que atacar el efecto de la celda de 2 m, que es otro problema y otro spike.
- **Lo que faltaba de K2** (GPU, coste, los ocho casos de lámina estable y los embalses hondos de S-7f y S-7g) se midió en la historia 059, «Medidas con K2».

## Destino
| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| D1 | Tormenta y recesión se juzgan contra la 2D de 2 m en coma flotante (usuario, 2026-12-28) | `docs/40-decisiones/adr-0001-metodo-del-agua.md`, nota del 2026-12-04 | hidrologia | hidrologia 059 | A |
| D2 | K2 sustituye a la opción A, en CPU y GPU (usuario, 2026-12-28) | `docs/40-decisiones/adr-0001-metodo-del-agua.md`, nota nueva | hidrologia | hidrologia 059 | A |
| D3 | Corregir la causa escrita («vacía depósitos, charcos y vaguadas») en lo que toca a la tormenta | `docs/40-decisiones/adr-0001-metodo-del-agua.md`, nota del 2026-12-04, punto 2 | hidrologia | hidrologia 059 | A |
| D4 | K1, K4 y K5 | — | hidrologia | — | D; motivo: K1 sube agua a la orilla, K4 frena en los recodos, K5 es inestable |

## Reproducir
Medidores desechables, fuera del repositorio (`C:\Users\Usuario\AppData\Local\Temp\r1065`): `keep/FaceMoves.rules.cs` y `keep/ValleyProbe.cs` (C1 a C4), `valle/` (banco: `tormenta-fid`, `fid`, `reparto`, `cap`; la 2D de 2 m es `--ref ref2`). La fórmula de K2 y K3, con `q` el caudal viejo de la cara de A a B, `qₐ` y `q_b` los de las caras anterior y siguiente, y `L(X)` lo que sale menos lo que entra en X por las otras dos caras:
- `empuje = ((qₐ − L(A)) + (q_b + L(B))) / 2 − q`; en K3, `L` se omite con una vecina de lámina parecida (entre la mitad y el doble);
- `empuje = 0` si la superficie de la celda de la que saca agua no pasa del lecho de la otra;
- el numerador de la cara usa `q + (1 − θ) · empuje`.
