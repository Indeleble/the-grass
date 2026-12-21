# Previa r516-065a: las tiras que pasan junto a sí mismas se parten

> **Revisor**: sesión r520-previa-065a (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r516-065a` (3 commits, `8bd8a618..e6a450b8`) · **Historia**: 065a

## Paso 1: filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r516-065a`: sin hallazgos.
- Batería: no se pasa aquí (memoria). Vale la rápida de la sesión sobre `e90f79b2` (Simulation 8913, Presentation 2028, lentas de Roads/Content/Session/SimCli 441, en verde) anotada en la ficha.
- `tools/comprobar-deuda.ps1 -Rama sesion/r516-065a`: la única EXACTA es TD-493 (`RoadPlanEvaluator.cs`, «Espera»). Su disparador (pantalla de coste) no se cumple. Las 11 CARPETA de `src/Simulation/Roads` no tienen disparador en este cambio.

## Paso 2: lo comprobado
- **TDD**: `8bd8a618 test(...)` (tests y solo la constante `SelfOverlap` como firma) va antes que `e90f79b2 feat(...)`. El fallo inicial de la ficha son aserciones (aristas que se cruzan, `Assert.Contains` sin el elemento, `tools.reason.unknown`), no errores de compilación.
- **Cada CA tiene su test**: CA-1 `StripPassingBesideItself_HasSimpleContours` (premisa de una tira sin `Bend` más `AssertNoEdgesMeet` con la exención de las partes de la misma tira); CA-2, los tres tests de la teoría y `RoadToolInputReasonTextsTests`; CA-3 `PlanMarkModelTests` y el `EveryReasonCodeOfTheEvaluator_HasItsOwnKey` existente; CA-4 es una comprobación; CA-5 es el SimCli. Las aserciones son reales. El cruce `isCut ⇔ self_overlap` y los desvíos de 30/45/90/135° impiden los falsos positivos.
- **Prueba compartida**: el evaluador (`RoadPlanEvaluator.cs:296-299`) y el corte (`RoadPlanPieces.cs:297-314`) llaman los dos a `AxisSelfOverlap.Find`.
- **Corte**: termina siempre. `Between` da un vértice estrictamente interior a la parte (par no contiguo: `v+1` o `v-1`, dentro de `[1, n-2]`), así que cada inserción acorta una parte y mantiene el orden de `at`. Además, `bends` sigue alineado con `null`, como ya hacía el corte del anillo.
- **Completitud**: la distancia mínima entre dos cuerdas que no se cortan se da en un vértice de una de ellas, así que la prueba de vértice contra cuerda no deja huecos. El umbral `d ≤ ancho` es el de `Touch`.
- **m3 de la ficha** (caminos construidos): `OfNetwork` solo se llama desde tests (`StraightStrokeTests.cs:219`, `RoadPlanPiecesTests.cs`), no desde producción. No hay regresión visible. Se descarta.
- **m2** (O(n²)): el coste es del mismo orden que `Touch` entre piezas (O(n·m) por pareja), y `Find` hace raíces solo dentro del ancho. Con arcos de 3 m, n es pequeño. Se descarta como hallazgo: medirlo entra en la deuda de rendimiento de la vista previa si llega a notarse.
- **CA-H065a-4**: el hallazgo está bien descrito. La diagonal `(3072,-4000)→(51569,24000)` va a 30,0° y corta el lazo en x≈10000 (y=0) y en x≈44641 (y=20000). Entre los dos cortes, el tramo del lazo y el de la diagonal forman un anillo de dos nodos: `min_ring` viene de `_graph.Ring`, de antes, y la 067 dibuja esas piezas fuera de toda unión. No es un defecto de esta rama: el test asegura que no aparece `self_overlap`. Que no haya plataformas ahí es una propuesta para la principal, que debe registrarla en `hallazgos-abiertos.md` o en una historia.
- **Hash**: las piezas del plano no entran en el hash y las nuevas operaciones son deterministas (dobles con `DetMath.Sqrt`, sin colecciones sin orden). Matiz en el hallazgo 1.

## Hallazgos

**H1 · menor · ficha (Contexto, Archivos, Decisiones y CA-5)**: la ficha describe mal lo implementado en tres puntos.
- (a) «El plano no entra en el hash» no basta. El evaluador decide si se aceptan las órdenes de la simulación (`BuildRoadHandler.cs:34-43`, `EditRoadHandlers.cs:53-63`). Una orden `BuildRoad` de un camino que pasa junto a sí mismo con los extremos lejos (sin `node_spacing`) se aceptaba y ahora se rechaza con `NotBuildable`, así que cambia el estado de una partida que la emita. El hash del día 1 no cambia solo porque la semilla 1 no emite esa orden, como confirma el SimCli.
- (b) «Archivos» y el `[PREGUNTA]` de Contexto siguen diciendo «`PlanOverlaps` con la misma prueba `Touch`». Lo implementado es `PieceReasons` → `SelfOverlap` con `AxisSelfOverlap`.
- (c) «No pueden divergir» se queda corto. El evaluador mira la pieza entera, sin anillo; el corte mira cada parte después de los `Bend` y también parte caminos existentes que el evaluador no evalúa. Un solape que salte un `Bend` da `self_overlap` sin corte, lo cual es correcto pero no cumple `isCut ⇔ self_overlap`.
- **Arreglo**: corregir las tres frases de la ficha.

**H2 · menor · `tests/Simulation.Tests/Roads/RoadPlanSelfOverlapTests.cs:33`**: falta el caso que más cambia el comportamiento. Las dos entradas de `Overlapping` ya se rechazan por `node_spacing`, porque vuelven junto a su inicio. No hay ninguna en la que `self_overlap` sea la única razón ni en la que la vuelta caiga en mitad del trazo.
- Escenario: la «P» `(0,-20000)→(0,20000)→(15000,20000)→(15000,5000)→(1500,5000)`, con el final a 1500 mm del centro del primer tramo y los extremos a 25 m.
- **Arreglo**: añadirla a `Overlapping` y comprobar que el plano es `NotBuildable` solo con `self_overlap` (más `off_map` no, porque ya se desplaza). Es una guarda y puede pasar a la primera.

**H3 · menor · `src/Simulation/Roads/RoadPlanPieces.cs:482-560`** (m1 de la ficha): `AxisSelfOverlap` es la prueba que comparten evaluador y corte, pero vive al final de `RoadPlanPieces.cs`, que pasa de 456 a 560 líneas. El evaluador depende así de un archivo de piezas que, según la propia ficha, «no llama».
- **Arreglo**: moverla a `src/Simulation/Roads/AxisSelfOverlap.cs` en un commit `refactor(...)` aparte, sin cambiar comportamiento. Son 5 archivos de producción, dentro del tope. Hay que reclamar la ruta nueva.

## Para el arreglo
Los tres caben en la rama: un test (H2), un `refactor` (H3) y la ficha (H1). Después hay que repasar solo lo cambiado.

## Repaso de los arreglos (2026-12-21, `e6a450b8..5d33e35f`)
Solo lo cambiado; sin dotnet (vale el verde final de la ficha sobre `e69b13af`: rápidas 8917 + 2028, SimCli `b8dd4e089ab7259d`).
- **H2 cerrado** (`15843c56`, `test(...)`): la «P» del escenario entra en `Overlapping` y `StripComingBackBesideTheMiddleOfItself_IsRejectedOnlyAsOverlappingItself` exige `Assert.Equal([SelfOverlap], …)`, es decir, que sea la única razón. Los extremos quedan a unos 25 m, sin `node_spacing`, y el final está a 1500 mm del centro del primer tramo.
- **H3 cerrado** (`e69b13af`, `refactor(...)` aparte, solo dos archivos): las 80 líneas quitadas de `RoadPlanPieces.cs` son idénticas al cuerpo de `AxisSelfOverlap.cs`. La única diferencia es la cabecera de `using` y `namespace`. No cambia el comportamiento. `RoadPlanPieces.cs` queda en 480 líneas.
- **H1 cerrado** (`5d33e35f`):
  - (a) CA-H065a-5 y la revisión explican que el evaluador decide qué órdenes acepta la simulación.
  - (b) El `[PREGUNTA]` de Contexto y «Archivos» citan `PieceReasons` y `AxisSelfOverlap`. Las líneas `:296-299` y `:297-314` siguen siendo válidas tras el refactor.
  - (c) Las decisiones acotan el cruce a las tiras sin `Bend` ni anillo.
  - No queda ninguna frase desfasada: lo comprobé con un Grep de `PlanOverlaps|Touch|divergir|hash`.
- Sin hallazgos nuevos. La frase de la ficha «falta el repaso del revisor» queda superada por este repaso. Puede actualizarla la principal al integrar.

Veredicto: APROBADA
Hallazgos abiertos: 0
