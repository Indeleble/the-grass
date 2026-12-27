# Revisión previa: `sesion/r962-089b1` (historia 089b1)

Revisor: r963, solo lectura, 2026-12-27. Diff `main...sesion/r962-089b1`, punta `28d76b83c`. Sin compilar ni pasar tests: build, formato y baterías son los que declara la ficha. Los escenarios salen de seguir el código a mano, no de ejecutarlo.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0 (aparte de los tres hallazgos, que se arreglan en la rama)

## Hallazgos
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
- El arreglo del 1 es lógica nueva: vía normal, en `r962-089b1`, dentro de sus archivos ya reclamados. La 089b2 espera a que esta rama esté limpia e integrada.
