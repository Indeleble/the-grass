# Revisión previa: `sesion/r962-089b1` (historia 089b1)

Revisor: r963, solo lectura, 2026-12-27. Diff `main...sesion/r962-089b1`, punta `28d76b83c`. Sin compilar ni pasar tests: build, formato y baterías son los que declara la ficha. Los escenarios salen de seguir el código a mano, no de ejecutarlo.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Segundo repaso (r968, 2026-12-27)
Solo lectura, `3fab585b7..c5517d5e5` (`8f5c4bcd5` test, `c5517d5e5` arreglo). Sin compilar: con los binarios Debug ya compilados en `r962-089b1` he pasado los tests de relleno, zanja y plano, 89 de 89. La batería y el formato son los que declara la ficha.
- **4, cerrado.** La cota ya no se guarda: `PlanHistory.WorkOutLevels` la recalcula con los pasos que siguen hechos. Los escenarios a y b dan lo pedido, también al rehacer, y tienen test.
- **`ToolPlan.ChangeLevel`**: el cambio queda ligado al paso que puso la cota; sin ese paso no hace nada, y rehacerlo devuelve la cota ya cambiada (`TakeBack`). Sin cota en vigor no crea paso. `FillOptions` solo lo llama con un plano de relleno.
- **Descartar un área** deja la misma cota que «volver»: la de lo que queda sin ella (`Settled`), o ninguna si el plano se vacía. Con test bajo un área devuelta.
- **Coste**: una pasada por los pasos hechos en cada clic, deshacer o rehacer, no por fotograma; leer la cota no recalcula. Sin importancia con cientos de pasos.
- **Zanja y caminos no cambian**: sus pasos no llevan cota, y `Adjust`, el corte y el tamaño no se tocan. Los tests de zanja y de plano no cambian.
- **Test de combinaciones**: recorre las secuencias de hasta 7 acciones en 3 s; no necesita la etiqueta de lenta. Solo usa relleno; la zanja bajo un área devuelta tiene test propio.
- **Descartado**: (i) con una zanja en curso, si vuelven dos rellenos y se quita la zanja, manda la cota del primero, igual que al volver los dos a un plano vacío; (ii) un área reabierta que se encoge hasta descartarse, con otra devuelta encima, deja la cota que había antes de reabrirla. Las dos salen de leer el código, son coherentes al deshacer y hoy no se alcanzan en el juego.

## Repaso de los arreglos (r966, 2026-12-27)
Solo lectura, `28d76b83c..3fab585b7` (`806370eb9` test, `3fab585b7` arreglo). Sin compilar, sin pasar tests ni scripts: los resultados son los que declara la ficha y los escenarios salen de leer el código.
- **1, cerrado.** `Return` sobre un plano vacío pone la cota de su última área, y deshacer y rehacer la llevan. La variante del vértice quitado por debajo también da la cota de A. Los dos escenarios tienen test. Queda el caso 4.
- **2, cerrado.** Un cambio de cota solo actúa sobre el paso que puso la cota en vigor (`_origin`): deshacerlo tras «volver» ya no da el salto. Con test, también al rehacer.
- **3, cerrado.** Hay test de deshacer y rehacer una reapertura y del corte de una zanja.

4. **Menor, cerrado en el segundo repaso. Tras quitar el primer vértice por debajo de un plano que volvió, deshacer esa vuelta deja su cota en vigor** (`FillOptions.cs`, `Becoming` con `LevelLeftInPlan`; `ToolPlan.Return`, que no lleva opción si hay contenido). Lo introduce el arreglo del 1: «volver» pone la cota del área devuelta, pero ningún paso la quita cuando esa área se va.
   - **Escenario a**: C, a 70 m, tiene solo su primer vértice; vuelven A (120 m) y después B (90 m), en dos `Return`. «Volver» quita el vértice y la cota pasa a 90. Deshacer quita B: queda solo A, pero la cota sigue en 90 y la siguiente área nace a 90 m, no a 120 (CA-H089b1-5).
   - **Escenario b**: un área de un vértice a 90 m se termina y se descarta por pequeña; se pone el primer vértice de otra, a 70 m; vuelve A (120 m); «volver» y deshacer dos veces. El área descartada reaparece a 120 m, no a 90. Antes del arreglo daba 90.
   - **Alcance**: aún no se da en el juego, porque nadie crea `FillOptions`; sí al montarla, solo con teclas y planos rechazados.
   - **Arreglo**: al deshacer un `Return`, la cota en vigor tiene que ser la de lo que queda en el plano (a) o la que había antes del vértice quitado (b); rehacerlo tiene que devolver la del área que vuelve. No basta con recuperar la cota al deshacer `StrokeFinished`: no cubre (a) ni el rehacer.
   - **Test antes**: los dos escenarios, comprobando `Level` y la cota del área siguiente o recuperada, y rehaciendo hasta el final.

## Hallazgos de la primera revisión (cerrados)
1. **Medio. Un relleno que vuelve no pone su cota en vigor** (`src/Presentation/Tools/ToolPlan.cs:149`, `Return`; `PlanHistory.cs`, `PlanReturned`).
   - **Qué pasa**: `Reopen` pone en vigor la cota del área, pero `Return` solo añade los trazos. `FillOptions.Level` sigue dando la última cota usada, aunque sea de un plano que ya no está.
   - **Escenario**: en pausa, se confirma el área A a 120 m y después la B a 90 m. Al reanudar, la simulación rechaza A y aplica B. A vuelve a un plano vacío: `Level` da 90 m con un plano que solo tiene un área a 120 m, y la siguiente área nace a 90 m, porque `FirstPoint` no lee el suelo si hay contenido.
   - **Contradice** CA-H089b1-5 y la decisión del usuario del 2026-12-27 («la siguiente empieza a la de la anterior»). La 089b2 (CA-6) solo pide que cada trazo conserve su cota, así que no lo recogería.
   - **Variante**: A vuelve mientras C, a 70 m, tiene solo su primer vértice. «Volver» quita ese vértice por debajo de `PlanReturned` y la cota pasa a la anterior a C (90 m), no a la de A.
   - **Arreglo**: si el plano está vacío, que `Return` lleve una `PlanOption` con `LevelOf` de la última área devuelta, dentro del mismo paso: deshacer la quita y rehacer la devuelve. Si hay un área en curso, su cota no cambia. Cubrir también la variante.
   - **Test antes**: los dos escenarios, comprobando `Level` y la cota del área siguiente, con deshacer y rehacer. El de CA-1 usa `Return`, pero solo mira la cota del trazo.
2. **Menor. Tras «volver» sobre un área reabierta, deshacer un paso de cota da un salto** (`FillOptions.cs`, `Change` y `Becoming`).
   - **Escenario**: área A terminada a 120 m y cota en vigor de 130 m. Se reabre A (120), se sube (120,25) y se pulsa «volver»: A se cierra y la cota vuelve a 130. Deshacer quita entonces la subida, que guarda valores absolutos, y deja la cota en 120: 10 m de salto por un paso de 0,25 m.
   - **Alcance**: hoy no se alcanza en el juego. Solo reabre trazos `RoadToolInput.Place`, que necesita `resolvePoint`, y la herramienta de terreno no lo pasa. El camino existe en el plano y lo añade esta rama.
   - **Arreglo**: que quitar la reapertura no deje detrás pasos de cota que dependían de ella, o que al deshacerlos la cota en vigor no cambie. Con test.
3. **Menor. Dos comportamientos nuevos sin test** (`tests/Presentation.Tests/Tools/FillOptionsTests.cs`).
   - Deshacer y rehacer una reapertura: `AReopenedArea_KeepsItsLevel` acaba al reabrir. Si `StrokeReopened.Revert` no llamara a `Option?.Revert()`, ningún test fallaría.
   - El corte de una zanja (`StrokeCut`) conserva `SubTool.Excavate` en los dos trozos, también al deshacer y rehacer. El código lo hace bien, pero ningún test lo afirma.

## Deshacer y rehacer: comprobado y correcto (al leer)
- **Primer vértice**: deshacerlo quita la cota; rehacerlo devuelve la que tenía, aunque el suelo haya cambiado.
- **«Volver» con una subida posterior**: vértice a 120, subir a 120,25, volver y rehacer da 120,25. También cuadra si se deshace la subida entre medias.
- **Terminar un área**: su cota queda fija; deshacer la recupera, también si se descartó por pequeña.
- **M8**: la zanja deshecha vuelve como zanja con Rellenar elegido, porque cada paso guarda su subherramienta y su tamaño. Un clic de relleno borra lo rehacible.
- **Clic de otra clase**: se rechaza antes de crear el paso; ni la versión ni el historial cambian.

## La zanja no cambia: comprobado y correcto (al leer)
- `StepTo` toma el tamaño y corta igual que antes; el primer punto sigue sin tamaño, y una línea se conserva desde dos puntos.
- En el juego nadie crea `FillOptions`. Sin ella, la subherramienta activa es la primera registrada, Excavar, y el rechazo nuevo no salta nunca.
- Las teclas de ancho y profundidad solo se paran con un plano de otra clase; con el plano vacío actúan como antes.
- En `ToolPlanTests.StrokeSizes.cs` solo cambia la línea de preparación; `TrenchOptionsTests.cs` no se toca.
- **Caminos**: sin reglas, `SubTool` y `Active` son nulos, así que nada se rechaza, se mide ni se corta.

## Resto
- **Área mínima**: usa `SimplePieces.AreaSquareMm`. El esquema exige `min_area_m2` ≥ 1, así que no hace falta contar vértices aparte.
- **Commits**: test con firmas sin comportamiento, implementación, limpieza y ficha, en ese orden; el fallo inicial es de aserción. Cinco archivos de producción.
- **Scripts**: `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, sin deuda abierta en lo que toca. No he pasado `comprobar-premisas.ps1`.

## Descartado
- Tras «volver» hasta vaciar el plano queda por deshacer la subida de cota, y pulsar deshacer no muestra nada. El historial ya funcionaba así con el ancho de la zanja, y no cambia lo que se dibuja después.
- Un plano que vuelve puede mezclar zanja y relleno. Lo recoge la 089b2 (CA-H089b2-7) y hoy no se alcanza.

## Para la principal
- La rama se puede integrar, después de la de este informe. La 089b2 espera a que esté integrada.
