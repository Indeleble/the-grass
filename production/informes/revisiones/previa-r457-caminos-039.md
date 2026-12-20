# Revisión previa: sesion/r457-caminos-039 (historia 039, quiebros redondeados con el radio mínimo)

> **Revisor**: r458-previa-r457 (solo lectura) · **Fecha**: 2026-12-20 · **Diff**: `main...sesion/r457-caminos-039` (10 commits, `8aafda50..403f6460`)

## Filtro sin modelo
- `comprobar-premisas.ps1` en `src/Simulation/Geometry`, `src/Simulation/Roads` y `src/Presentation/Tools`: sin hallazgos.
- `validar-docs.ps1`: 1063 archivos, 0 errores, 0 avisos.
- Batería: no se ha repetido. Vale el verde de la ficha (Simulation 8836, Presentation 1884).
- Una sola comprobación ejecutada (permitida por el prompt): una sonda C# contra el `TheGrass.Simulation.dll` ya compilado de la rama. Llama a `StraightStroke.Round` y a `StraightStroke.Classify` sobre el trazo (0;0) → (20 000;0) → 20 m más allá con desvíos de 1,0° a 3,0°. Resultado en el hallazgo S1.

## Hallazgos

**S1 (serio) — Un quiebro de desvío pequeño se «redondea» con flecha 0, y el evaluador rechaza ese mismo resultado con `min_radius`.** `src/Simulation/Geometry/StraightStroke.cs:103` acepta cualquier `Fillet.Round`. Pero `ArcFromTangent.Sagitta` trunca hacia cero (`ArcFromTangent.cs:190`) y `Biarc.Arc` divide a la mitad (`Biarc.cs:124-125`), así que con una flecha real menor de 0,5 mm la «curva» sale con flecha 0. Esa parte se marca `IsAdjusted`. El clic sale del eje y quedan dos vértices nuevos, S y E, a unos 50 mm del quiebro, cada uno con la mitad del desvío. `RoadPlanLimits.KinkReasonsOf` (`RoadPlanLimits.cs:68`) ve allí tres rectas seguidas, y S queda a unos 4·flecha de la cuerda: más de 1 mm, así que es `Kink` y da **No construible `min_radius`**.
- Medido con la sonda, radio 3 m, tolerancia 1 mm, tramos de 20 m: con 1,5°, 1,6° y 1,7° las flechas salen `[0,0,0]` y queda 1 quiebro para el evaluador. Con 1,0-1,4° el resultado es alineado y no se rechaza; desde 1,8° la flecha sale 1 y el resultado es correcto.
- Entrada concreta: `(0;0) → (20 000;0) → (39 993;524)`, 1,5°.
- Por qué es serio: un clic a mano en una carretera «recta» se aparta unos 26-30 cm cada 20 m, y eso basta para caer en esa franja. La herramienta dice «ajustada» y el evaluador «curva demasiado cerrada». La regla 2 y CA-H039-1/3 dicen que la herramienta la abre, y el evaluador solo rechaza lo que la herramienta no pudo redondear.
- Arreglo sugerido, en `StraightStroke.cs`, sin números nuevos: no aceptar un arco de flecha 0 cuyos vértices nuevos no sean `Aligned` con `Classify`, y seguir agrandando el radio (o probar con el siguiente). La alternativa es tratar ese quiebro como alineado y dejar el clic.
- Test antes: la entrada de 1,5° (o un barrido de 1,0° a 3,0° con paso de 0,1°). Aserción: `RoadPlanLimits` no da `min_radius` sobre `Round(puntos)`, y ninguna parte marcada como ajustada tiene flecha 0.

**M1 (medio) — El test de propiedad no es vacuo, pero no puede ver S1.** `tests/Simulation.Tests/Geometry/StraightStrokeTests.cs:159-237`.
- Sí genera casos degenerados: vuelta exacta, colineales hacia delante, tramos de 1 a 4 mm y dos giros de 135° cuyos alcances (2 × 7,2 m) no caben en una diagonal de 14,1 m. Sus aserciones pueden fallar: un lanzamiento o un hash I7 distinto.
- Pero la rejilla de 10 m solo produce desvíos múltiplos de 45° más los desvíos minúsculos de los empujones de 3 mm. Nunca cae en la franja de 1 a 3°.
- Y nunca evalúa el trazo redondeado: falta la propiedad que une las dos mitades de la historia, «`RoadPlanLimits.ReasonsOf(Round(p))` solo da `min_radius` o `junction_angle` en los quiebros que `Round` dejó sin redondear». Tampoco comprueba que los extremos no se mueven.
- Arreglo: añadir esa propiedad, con desvíos aleatorios de grano fino (por ejemplo, el punto final girado de 0 a 180° con paso de 0,1°) además de la rejilla.

**m1 (menor) — Un punto alineado justo antes de un quiebro le quita el sitio al arco.** `StraightStroke.cs:103` y `Biarc.cs:45`: el sitio es solo el tramo hasta el clic vecino, aunque ese clic esté alineado.
- Escenario: `(0;0) → (17 500;0)` (alineado) `→ (20 000;0) → (20 000;20 000)`. El tramo de 2,5 m es menor que el alcance de 3 m del giro de 90°, así que el quiebro queda sin redondear y sale `min_radius`.
- Lo permite la herramienta: la separación mínima entre clics es de 2 m, y el alcance es de 3 m a 90° y de 5,2 m a 120°.
- Cumple la letra de CA-H039-3 («tramos más cortos que el alcance»), pero no el espíritu de la regla 2: en la recta hay sitio.
- Opciones: que el sitio cruce los vértices `Aligned` (el arco se traga el clic alineado, que está a menos de la tolerancia de la recta), o descartarlo con el motivo escrito («cada clic es un nodo»).

**m2 (menor) — El test de CA-8 no fija el motivo del rechazo.** `tests/Simulation.Tests/Roads/RoadPlanLimitsTests.cs:196` acepta `overlap` o `min_radius` en cualquier fila. Hoy el motivo es `overlap` (está en la ficha); si cambiara en silencio, el test no lo vería. Basta con exigir `overlap` en las filas rechazadas.

**m3 (menor) — `StraightStroke.Classify` tiene 5 parámetros** (`StraightStroke.cs:51`). El umbral de `.claude/rules/codigo.md` es 4, y la excepción no está justificada en la revisión de la ficha. Hay que justificarla en «Revisión de código» o agrupar `widthMm` con los límites.

## Comprobado sin hallazgo
- **(1) Redondeo:**
  - Los extremos no se mueven: `Distinct` conserva el primero y el último, y `Built` empieza en `points[0]`. Un arco que llega al extremo empieza en él.
  - Todo se decide con enteros (`Int128` y `UInt256`); los flotantes solo están en los tests.
  - Si el arco no cabe, el quiebro se queda como polilínea y se rechaza.
  - `DropOverlapping` quita los dos arcos que se pisan. Si hay tres quiebros seguidos, el resultado depende del orden, pero siempre queda alguno sin arco y se rechaza, así que la clase es coherente.
  - Puntos repetidos: se descartan.
- **(2) Orden:** primero el ángulo (`Classify` → `JunctionLimits.CheckAngles`, la misma función de las uniones, con su apertura por la tolerancia), después el sitio. 180° exactos y la vuelta corta dan `TooSharp`; 0° hacia delante, `Aligned`. Hay tests en el límite (150° y 160° admitidos; 155° y 170° no).
- **(3) Evaluador:** una recta seguida de otra recta sin arco da `min_radius` (parte `i`) o `junction_angle` (`i`, `i+1`).
- **(4) Decisiones aplicadas:**
  - Dos quiebros juntos: ninguno se redondea y se rechazan con `min_radius`. Se acepta en el umbral (0) y se rechaza 1 mm por debajo.
  - CA-8, quiebro pegado a una unión: se cumple en espíritu. Se rechaza y no se absorbe en la unión, sin números nuevos. El umbral es corte + alcance + 1 mm (se acepta) frente a corte + alcance (se rechaza), probado a 90° y 45°, con 1 mm y 2 m por debajo.
  - «Ajustada» vía `AdjustedParts`: aceptable, porque mostrarla es de la 041.
- **(6) Proceso:**
  - TDD: cada `test(...)` va antes de su `feat(...)`. Lo que no tiene fallo inicial (CA-8 y la propiedad) está declarado en la ficha.
  - 5 archivos de producción, como permite la ficha.
  - Sin números de diseño: el radio sale de `Types[TypeId]`.
  - El hash de la partida no cambia (día 1 12:00 `b8dd4e089ab7259d`).

## Observaciones para la principal (no cuentan como hallazgos)
- **I6:** `pruebas.md:293` no fija ninguna tolerancia; dice «radio ≥ mínimo, un quiebro se redondea con ese radio». El «± tolerancia» viene de la redacción de CA-H039-1. No hace falta tocar `pruebas.md`: basta con corregir CA-H039-1 en la ficha, con la medida que usa el test (flecha a ≤ 1 mm de la del radio mínimo, y radio ≥ mínimo). La medida es correcta.
- **`StraightStrokeLimits` repetido** (`RoadPlanController.cs:114` y `RoadPlanLimits.cs:35-39`): es aceptable en esta rama, porque unificarlo exige un sexto archivo (`RoadPlan.cs`). Se propone una deuda EXACTA en esos dos archivos, con este disparador: que la 051 toque el controlador. El riesgo es que la herramienta redondee con unos límites y el evaluador mida con otros.
- `[PREGUNTA]` **Quiebro sobre un nodo existente:** un vértice interior que cae justo en un nodo de la red (por ejemplo, en una orden de un mod) se redondea y sale del nodo, o se rechaza con `min_radius` si no cabe; en `main` era una unión. La herramienta no tiene imán, así que hoy solo pasa en las órdenes. Coincide con la decisión de CA-8 (quiebro a distancia 0 de una unión), pero conviene confirmarlo.
- Fuera de alcance, ya existía antes de la rama: el evaluador no mira los quiebros entre una recta y un arco, ni entre dos arcos, que no son tangentes. Solo pueden llegar en las órdenes de mods.

## Repaso (r461-repaso-r457, 2026-12-20)
Solo los arreglos: `e685e108`, `f0db76a8` (tests), `dcff9f9e` (S1), `b0bdcbf7` (m3) y `2b8d2f79` (ficha). No he compilado ni pasado tests: vale el verde de la ficha (Simulation 8843, Presentation 1884). Fallo inicial anotado con su aserción.
- **S1, cerrado.** `IsGentle` (`StraightStroke.cs:101-122`): flecha `R(1 − cos θ/2) < t` ⇔ `cos θ > k/R²`, con `k = 2(R − t)² − R²`. Comparado al cuadrado en `UInt256` y sin desbordar (coordenadas `int`, `R` de `data/`); `k ≤ 0` da Gentle si el giro es menor de 90°. La fórmula es correcta. El esquema exige `t ≥ 1 mm` (`junctions.schema.json:21`), así que todo Kink tiene una flecha real ≥ 1 mm y su arco ya no sale con flecha 0. La entrada `(0;0)→(20000;0)→(39993;524)` está probada, y el barrido de 1,0° a 3,0° pasa por la frontera de 3 m (2,96°): 2,9° es Gentle y 3,0° se redondea. No hay un test que fije la frontera al milímetro (`<` frente a `≤`), pero no hace falta: en la igualdad la flecha es justo t, y cualquiera de las dos respuestas está dentro de la tolerancia. El evaluador usa el mismo `Classify` (`RoadPlanLimits.cs:80`), así que la herramienta y el evaluador no pueden discrepar sobre un vértice.
- **`RoundWhatTheArcsBend`, correcto.** Solo rellena vértices que estaban sin arco, así que el bucle termina. Cada arco nuevo se calcula contra el fin y el principio de los arcos vecinos, de modo que no puede pisarlos y no hace falta repetir `DropOverlapping`. Si no cabe, el clic se queda y el evaluador lo rechaza. No deja huecos.
- **m2, m3 y el descarte de m1: cerrados.** El test de CA-8 exige `overlap`; `Classify(StraightCorner, …)` tiene 3 parámetros; el motivo de descartar m1 está escrito y se apoya en la decisión del usuario sobre CA-H039-8. **Quiebro sobre un nodo:** el test lo rechaza con arco y sin arco. No fija el motivo, pero para una decisión de regresión basta.
- **M1, en parte.** La propiedad `Random(457)` sí genera la franja: la mitad de los giros caen en ±5° al centésimo, con radios de 3 a 15 m (la frontera Gentle va de 1,3° a 3°). Además falló antes del arreglo (R 15000). Pero queda m4.

**m4 (menor) — La aserción de la propiedad no es «si y solo si» por vértice.** `RoadPlanLimitsTests.cs:220-226`:
- Compara dos booleanos de todo el trazo (`unrounded > 0 == blocking > 0`). Un rechazo de más en un vértice queda tapado si otro vértice del mismo trazo rechaza con razón.
- `unrounded` clasifica cada vértice contra sus clics vecinos, y el evaluador lo hace contra los extremos de los arcos (lo que corrige `RoundWhatTheArcsBend`).
- Arreglo: comparar cuentas (`unrounded == blocking`: cada vértice sin arco da un único motivo) y clasificar contra los vecinos construidos, es decir, contra los puntos del trazo redondeado.

**m5 (menor) — Gentle mira solo el ángulo y no el sitio, así que los desvíos se acumulan.** `StraightStroke.cs:101`:
- Un vértice es Gentle aunque sus tramos sean más cortos que el alcance `R·tan(θ/2)` de su arco, y entonces ya no está a menos de t de una curva de radio R.
- Herramienta: un punto Gentle a `d` menos del alcance del fin de un arco vecino. Por ejemplo, un quiebro de 90° con 3,05 m de tramo deja `d` = 50 mm y un 2,9° detrás. Se construye un giro de 2,9° concentrado en 50 mm. Calculo a mano (sin sondear) que el desvío frente a la curva de radio R es del orden de `R·θ²`, unos pocos milímetros, por encima de t.
- Orden de un mod: una cadena de tramos de 100 mm que giran 2,9° cada uno da una curva de unos 2 m de radio con R = 3 m. Cada vértice sale Gentle (está a 2,5 mm de la cuerda, así que no es Aligned) y el trazo se construye. Antes del arreglo salía `min_radius`.
- Con Aligned ya pasaba lo mismo con tramos más cortos (unos 63 mm para ese radio), y eso existía antes de la rama. Gentle lo extiende.
- Opciones: (a) que Gentle exija tramos ≥ el alcance, con enteros, como hace `Fillet`; si no cabe, es Kink y se rechaza como en CA-8. (b) Descartarlo con el motivo escrito («≤ unos mm; los mods ya pueden por Aligned») y anotar una deuda EXACTA en `StraightStroke.cs`.

Observación (no es hallazgo): la ficha dice que la regla es «coherente con la 038, `Turns` tampoco ve un quiebro». No es exacto. Con tramos de 20 m, `RoadPlanPieces.Turns` (`RoadPlanPieces.cs:293-310`) sí ve un vértice Gentle como codo (`off` ≈ 262 mm), y le pone su pieza de codo. Ese comportamiento es el correcto, porque rellena la esquina de la polilínea; lo que conviene corregir es la frase de la ficha.

Veredicto (repaso): CON DEFECTOS, 2 abiertos (m4, m5).

## Segundo repaso (r461-repaso-r457, 2026-12-20)
Solo `32389877` (tests), `b2032ad3` (m5) y `f92f412c` (ficha). Sin compilar ni tests: vale el verde de la ficha (Simulation 8846, Presentation 1884; Roads+Geometry 1509).
- **m5, cerrado.** `LeavesRoomForItsArc` (`StraightStroke.cs:128-137`): tan(θ/2) = |a×b| / (|a||b| + a·b), así que `2R·|a×b| ≤ min(|a|,|b|)·(|a||b| + a·b)` es «cada tramo ≥ 2·R·tan(θ/2)». Es correcto. `Int128` sin desbordes (`LengthSquared` es `UInt128`; igual que `Fillet.Round`). Las raíces truncan, así que el error siempre cae del lado de Kink, nunca acepta de más. Frontera exacta: |b| = 25 010 sale exacto y la condición queda en `tramo ≥ 120`, así que 120 se acepta y 119 se rechaza con `min_radius`.
- **El doble está justificado y no es un número de diseño:** giros iguales θ cada L forman una curva de radio ≈ L/θ, y ≥ R exige L ≥ Rθ ≈ 2·R·tan(θ/2). Además cada tramo se reparte entre sus dos vértices sin mirar al vecino, lo que mantiene `Classify` local y compartido con el evaluador. Con el alcance solo, la cadena del test (200 mm, 1°, R = 15 m: alcance 131 mm) pasaría. El comentario explica el porqué. Coste conservador junto a un extremo: aceptado y escrito en la ficha.
- **Punto suave pegado al fin de un arco con d > 0:** `RoundWhatTheArcsBend` lo mide contra el inicio del arco, sale Kink sin `Fillet` (`FilletOf` excluye los giros suaves) y el evaluador, con el mismo `Classify` sobre los puntos construidos, da `min_radius`. Correcto. **Pero falla con d = 0, ver m6.**
- **m4, cerrado.** Compara cuentas por vértice contra los vecinos construidos. Mutación «`LeavesRoomForItsArc` siempre true»: la propiedad **no** falla, porque las dos cuentas usan el mismo `Classify` sobre los mismos puntos. La regla la cazan los dos tests de m5 (119 y cadena). Lo que la propiedad sí caza es que `Round` deje un vértice recta-recta que no sea un clic, o un clic sin arco no contado: la regresión de S1. Para eso basta; no es un hallazgo.
- **Ficha, `Turns`:** la frase corregida es exacta. **Deuda propuesta** (fórmula del alcance repetida en `StraightStroke.cs` y `Biarc.cs:40-44`): de acuerdo. Sería EXACTA en esos dos archivos, con el disparador «la próxima historia que toque `Biarc.cs`». La anota la principal; no es un hallazgo de la rama.

**m6 (menor) — Un clic suave justo en el inicio del arco vecino se acepta sin sitio.** `StraightStroke.cs:185` salta el vértice si `built.After == built.At`, y `RoadPlanLimits.cs:75` salta los vértices recta-arco. Escenario: un quiebro de 90° cuyo `Fillet` sale con alcance r\* con tramos largos, y un clic suave (1° a R = 3 m) puesto a exactamente r\* del quiebro. `room` solo pone el tope, así que sale el mismo arco, que empieza en el clic. El giro de 1° queda concentrado en la unión recta-arco y el trazo es Construible. A 1 mm más (d = 1) se rechaza con `min_radius`: la regla no es monótona. Con la herramienta es improbable, porque hace falta acertar al milímetro; con una orden de un mod es trivial. Opciones: (a) en `Round`, si el inicio o el fin de un arco cae en un clic no `Aligned`, quitar ese arco: el quiebro queda como se dibujó y se rechaza. (b) Descartarlo con el motivo escrito; es el hueco recta-arco del evaluador, ya anotado arriba como previo.

Veredicto (segundo repaso): CON DEFECTOS, 1 abierto (m6).

## Cierre del repaso (r466-cierre-r457, 2026-12-20)
- **m6, descartado por la principal.** Motivo: el hueco entre recta y arco del evaluador (`StraightStroke.cs:185`, `RoadPlanLimits.cs:75`) es anterior a la rama 039 (ya anotado como previo en las observaciones de la primera revisión). Solo se alcanza acertando al milímetro con la herramienta, o con órdenes de mod, que ya podían llegar a él antes.
- Queda como **TD-529** en `production/informes/deuda-tecnica.md` de `main`, con esos dos archivos exactos y su disparador: la 051, o cualquier historia que toque `StraightStroke.cs`, o la primera orden de mod que trace rectas con arcos. Lo he comprobado con Grep.
- Es coherente con lo revisado: la 039 no ensancha el camino de los mods. Por la herramienta solo añade el caso d = 0, que exige acertar al milímetro. Sin compilar.

Veredicto: APROBADA
Hallazgos abiertos: 0
