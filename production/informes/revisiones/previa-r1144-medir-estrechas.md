# Revisión previa: sesion/r1144-medir-estrechas (obras-hidraulicas 034, medir acequias de 0,2 a 1 m)

> **Fecha**: 2026-12-30 · **Revisor**: sesión r1146-rev-estrechas (solo lectura, Opus) · **Diff**: `main...sesion/r1144-medir-estrechas` (`80478f8ff`..`317325be8`; solo tests y ficha)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-30, `151c6d193` y `ea5f062bb`): el hallazgo 7 está cerrado. El montaje pone la zanja en un paso 0 sin agua y mide el Courant desde el primer paso; test antes (falló con 1,08), lista de casos conocidos, `Skip` y ficha corregidos. Solo tests y ficha.

*(Estado tras el repaso r1148. La primera ronda, desde «En corto», cerró con 6 abiertos y se conserva tal cual.)*

## Repaso r1148 (2026-12-30, `bf2d0fd92..ebec38183`)
Los 6 hallazgos están corregidos. Queda uno nuevo, menor: el Courant del primer paso no se mide.

**Comprobado**: rama recompilada en Release, 69 casos `ChannelNarrow*`: 64 pasan, 5 saltados, 0 fallan. Premisas, historia, documentos y deuda, sin hallazgos. Aparte, una sonda temporal con el montaje nuevo: Courant por cara en los primeros 60 s, y los 120 casos con la fórmula de paredes de la 036.

| # | Estado | Prueba |
|---|---|---|
| 1 Aporte de golpe | Corregido | Se reparte en cada subpaso y el balance sigue exacto. El golpe queda anotado aparte |
| 2 Caudal | Corregido | Media de todos los subpasos de la ventana |
| 3 Altura | Corregido | Cada celda sobre el fondo de su zanja; `ChannelNarrowDitchTests`, con su fallo inicial |
| 4 Desbordes | Corregido | `AssertDischarge` exige 0 L fuera; los 6 que rebosan están en su lista |
| 5 `[PREGUNTA]` de 0,3 m | Corregido | Reescrita con las medidas nuevas; la recomendación se sostiene |
| 6 Listas viejas | Corregido | `TheKnownFailures_StillFail`; lo vi caer con un binario que aún llevaba una rotura |

**7. [MENOR] El Courant no se mira en el primer paso, y la ficha dice que sí** (`ChannelNarrowDitch.cs`, `Start`: avanza sin `Watch`).
- En esos 2 s pasan de 1 otros **12 casos** que no están en la lista: son 44 de 120, no 32. El máximo es 2,87 (1 × 1 a 0,02, 45°, 80 %), no 1,23, y en 2 casos llega a la segunda cara.
- No cambia la conclusión: es el mismo llenado en seco, va a la 037 y después del paso 5 no queda ninguno.
- **Arreglo**: medir también el primer paso y corregir la lista, el `Skip` y la ficha (criterio, tabla y «Decisiones propias»). Ojo: antes del primer `Advance` la zanja aún no existe en `Ditches`; si se lee ahí la altura, sale toda la hondura como agua.

**Diferencias con la primera ronda**
- **Courant, 32 casos y no 0**: el error era de mi texto. El 0 con aporte repartido valía solo en régimen; mis propias medidas ya daban 5 de 6 casos por encima de 1 en la primera cara, al empezar. Los 32 salen iguales en la sonda.
- **Altura, 89 casos y no 0**: no se contradicen. Mi 0 de 60 era con paredes y el doble de subpasos; la rama mide sin paredes. Con paredes y los subpasos de hoy, **0 de 90 fallan por debajo de 0,02** en altura, temblor y caudal, y 20 de 30 a 0,02. La 036 puede cumplir su criterio.

**Para la principal**
- 036: con paredes dejan de temblar **los dos** casos, también 1 × 1 a 0,003, que la ficha y la 050 dan a la 050. El de 0,2 × 0,2 llana asienta su caudal.
- 036: 0,2 × 0,2 a 0,003, 45° y 80 % pasa de Courant 1 por milésimas tras los 10 primeros segundos; `TheCourantNumber_OnceTheHeadIsWet_IsUnderOne` caerá ahí.
- 037: cita 32 casos y 1,23; son 44 y 2,87.

**Sin comprobar**: los 120 casos con ×4 subpasos (repetidos solo los 8 que anota el test) y la llegada con paredes en este montaje.

---

**En corto**: casi todo el temblor, el +47 % de caudal y los 61 casos de Courant salen del montaje. Es del agua el freno a pendiente 0,02: llega tarde, sube el nivel y desborda. Antes de la 036 no hace falta una historia del agua, sino corregir el montaje en esta rama. La historia del freno va justo después de la 036.

## Filtro sin modelo
`comprobar-premisas`, `comprobar-historia`, `validar-docs` y `comprobar-deuda`: sin hallazgos. `comprobar-antes-de-revisar`, sin pasar (escribe en el worktree). Los 49 casos de la rama, con sus binarios Release: 44 pasan, 5 saltados, 0 fallan. No he vuelto a compilar la rama.

## Cómo se ha comprobado
Un programa temporal fuera del repo, con el montaje de la rama y una copia del solver. Repite sus cifras (5 casos con temblor, 61 con Courant > 1) y cambia una cosa cada vez. «Como en el juego»: paso de 60 s, resumen de 8 pasos atrás, 36 subpasos como mínimo (río de unos 5 cm) y aporte repartido en cada subpaso, como entrará por una boca. «Con paredes» lleva la fórmula de la 036. Duración: 1,5 h con pendiente y 2,5 h en llano (6 h la de 0,2 × 0,2).

## ¿Del agua o del montaje?
| Fallo de la ficha | Origen | Prueba |
|---|---|---|
| Temblor, 5 casos | **Montaje** en 4: el aporte de golpe | Mismo paso de 2 s con aporte repartido: 1 × 1 llana pasa de 133 a 0,7 mm; 0,2 × 1 llana, de 106 a 2,8. Como en el juego solo queda 0,2 × 0,2 llana a 45° y 5 %: 3,0 mm (límite 2). Con paredes, ninguno de los 120 |
| Las 30 llanas con 60 s | **Montaje**: el mismo golpe, 30 veces mayor | Con 60 s y aporte repartido tiembla 1 de 30 |
| Caudal +47 %, −35 %, +19 % | **Montaje**: se lee solo al final de cada paso, al compás del golpe | Con la media de todos los subpasos, los tres quedan a ≤ 0,2 % |
| Caudal −15 % y −9 % a 0,02 | **Agua** | El tope sube el nivel y el agua desborda. Como en el juego son 6 casos, hasta −18 %, y siguen con paredes |
| Courant > 1, 61 casos | **Montaje** | El máximo está siempre en la primera cara y en los 6 primeros segundos: el primer golpe sobre la zanja seca, con 2 subpasos. En régimen, 0 casos lejos de los extremos; con aporte repartido, 0 en toda la acequia |
| Llegada tarde a 0,02 | **Agua**: tope de un cuarto | Con aporte repartido y sin retardo, 28 de 30 a 0,02 llegan tarde; con paredes, 24 de 30 |

**Por qué frena**: los subpasos se calculan para que la onda cruce 0,68 de la cara (0,85 × 0,8), y el tope deja salir un cuarto de la celda. El agua no pasa de 0,25 / 0,68 = 0,37 veces la velocidad de la onda, y a 0,02 necesita más. El paso de 2 s no lo causa: la duración del subpaso es parecida con 60 s.

## Hallazgos
1. **[SERIO] El aporte de golpe fabrica el temblor, y la ficha se lo atribuye al agua.**
   - `ChannelNarrowDitch.cs`, `Input` y `Step`. La lectura de la tabla «con 4 veces más subpasos» («empeora», «subir subpasos solo no arregla el 80 %») mezcla el golpe con la falta de paredes. Con el golpe, 2 casos siguen temblando aun con paredes y ×4: la 036 no podría quitar esos `Skip`.
   - **Arreglo**: repartir el aporte en cada subpaso (se puede sin tocar `src/`: `Solver.Current.SetWater` antes de `Advance(1)`, contándolo en el balance) y rehacer tablas, listas y textos de los `Skip`. El golpe queda como caso anotado.
2. **[MEDIO] El caudal de régimen se lee una vez por paso** (`ChannelNarrowDitch.cs`, `Step`, tras `WaitSummary`). De ahí el +47 %. **Arreglo**: media de todos los subpasos de la ventana.
3. **[MEDIO] La altura medida sale baja en pendiente × largo / 2** (`ChannelNarrowDitch.cs`, `Level`): 20 mm a 0,02 y 0°.
   - Resta el fondo de la cara a la media de dos celdas, cuando el fondo de cada celda ya es el de su cara más baja. Así, 0,2 × 0,2 a 0,02 y 5 % da 2 mm frente a 23 de la curva.
   - Con paredes y el doble de subpasos fallan 16 de 60 (0,003 y 0,02); corregido el sesgo, **0 de 60**. Sin corregirlo, la 036 no puede cumplir su criterio.
   - **Arreglo**: agua sobre el fondo de la zanja de la celda, con su test.
4. **[MEDIO] Casos en verde que desbordan.** `AssertDischarge` (`ChannelNarrowTests.cs`) no mira `OutsideLitres`: 0,5 × 0,5 a 0,02, 45° y 80 % echa 77 m³ al campo y pasa (−4,3 %); 0,5 × 0,3 a 0°, 35 m³ (−3,9 %). Como en el juego pierden el 8 y el 11 %. **Arreglo**: afirmar que nada queda fuera y pasar los que fallen a su lista.
5. **[MEDIO] La `[PREGUNTA]` del mínimo de 0,3 m se apoya en cifras del montaje** (ficha 034). La recomendación (no subirlo) se sostiene: lo único propio de 0,2 m es el temblor de 3,0 mm, que desaparece con paredes, y el freno a 0,02 afecta a todos los anchos. **Arreglo**: reescribirla con las medidas nuevas.
6. **[MENOR] Nada avisa si un caso saltado deja de fallar** (`ChannelNarrowFailures.cs`). Los `Skip` no se ejecutan, así que las listas pueden quedarse viejas. **Arreglo**: un test que corra las listas y exija que cada caso siga fallando.

## ¿Ocultan algo los casos saltados?
Las listas coinciden con lo medido y los motivos están escritos. Lo que se pierde está fuera de ellas: los desbordes del hallazgo 4. Dentro, `Arrival` es un defecto real; `Courant` y 4 de los 5 de `Tremor`, no. En `Discharge`, 3 de los 6 son de lectura.

## Qué historia hace falta
1. **Antes de la 036**: ninguna del agua. Solo los hallazgos 1 a 4 en esta rama, porque la 036 hereda estos tests.
2. **Historia nueva, justo después de la 036: «El tope de un cuarto frena la acequia en pendiente»**. No antes: sin paredes, con ×4 subpasos tiemblan 12 de los 60 casos con pendiente ≥ 0,003.

   | Con paredes, sin retardo, 60 casos (0,003 y 0,02) | Llegada tarde | Caudal > 5 % | Altura > 10 %, sin el sesgo | Temblor |
   |---|---|---|---|---|
   | Subpasos de hoy | 24 | 6 | 27 | 0 |
   | El doble | 1 | 0 | 0 | 0 |

   - El doble de subpasos lo paga todo el mapa: 1 m de agua pasaría de unos 197 a 394 por paso `[cálculo]`. Tiene que medir ese coste en la GPU y buscar algo más barato.
   - Subir el tope a la mitad sin más no vale: en 23 de 90 casos alguna celda queda en negativo.
3. **La 036 pide la altura «con todas las pendientes»**: a 0,02 no se cumple solo con las paredes (27 de 30 fallan). Hay que mover ese tramo a la historia nueva.

## Para la principal (fuera de esta rama)
- Crear la historia nueva y cambiar el criterio de altura de la 036.
- **OH12 (llenado en seco con retardo de 8 pasos)**: ADR-0020 lo acepta porque «con río no ocurre», pero con un río de 5 cm sí ocurre. En los 9 primeros minutos el Courant llega a 10 en la cabecera, y 1 × 1 llana a 45° y 80 % deja 18,8 m³ fuera (0,7 sin retardo). Aquí el aporte es forzado y una boca real daría menos: medirlo en la 037.
- Las fichas 031, 036 y 037 citan `BackwaterCurve` o `DitchSizeTests`; en la rama se llaman `ChannelNarrowBackwater` y `ChannelNarrowTests`.

**Sin comprobar**: la GPU (espera a la 012a), la boca real (037) y pendientes entre 0,003 y 0,02.
