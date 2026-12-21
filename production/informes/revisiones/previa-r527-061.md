# Revisión previa: sesión r527 (historia 061)

> **Revisor**: r528-previa-061 (solo lectura) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r527-061` (4 commits, `b89c4faa..794448ea`; repaso de `50482ab9..bb0287f7`) · **Historia**: `production/stories/herramientas-de-trazado/historia-061-detalles-del-plano-tras-la-057.md`

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r527-061`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r527-061`: EXACTA TD-478, TD-493 y TD-494; nueve CARPETA. Ninguna CARPETA se ve afectada por lo cambiado.
- Batería: el último registro de `production/informes/baterias/` es del 2026-12-19, anterior a la rama. Cuenta la batería rápida de la sesión (Verde final de la ficha). Este revisor no ha ejecutado `dotnet`.

## Lo comprobado y correcto
- TDD: `test(...)` `b89c4faa` (solo tests y ficha) va antes que `feat(...)` `34bae59d` (solo los 3 archivos de producción). El commit de test compila contra `main`, porque solo usa tipos que ya existían. El Fallo inicial de CA-H061-1 (a), CA-H061-1 (b) y CA-H061-2 anota la aserción que falla.
- `RoadPlanRamps.SpanOf` (`RoadPlanRamps.cs:84-92`): toda `RampedPiece` sale de `PlanEdge.Axis` = `RoadPlanGraph.Piece`, que es un trozo de `Topology[section].Axis` (`RoadPlanTopology.cs:499-505`). `LevelAt` pasa ese mismo array (`RoadPlanEvaluator.cs:215-219`), y `RampsOf` no tiene otro llamador, así que `Overlaps` no lanza en ningún caso real. `AxisWalk.LengthOf` (`RoadPlanJunctions.cs:43-55`) hace la misma suma en doble y el mismo `GeoRound` que `ClosestOn` (`AxisQueries.cs:61-84`). Donde el eje no vuelve sobre sí mismo, `From`/`To` no cambian.
- `IsBuiltNew`/`_builtNewStops` (`RoadPlanEvaluator.cs:162`, `:272`, `:311`): `BuiltStops` no cambia de lógica, solo de visibilidad. El filtro solo puede quitar motivos `node_spacing`, nunca añadirlos, y lo que quita son paradas en las que `BuildRoadHandler` no pone nodo. No hay regresión en las uniones existentes.
- Premisa CA-H061-2: es cierta. En un solo trazo, Q (`OnSection` de S a 1,5 m de P) cae en `IsTheEnd` (`RoadPlanTopology.cs:177-182`), así que el caso solo existe con dos tramos.
- Premisa CA-H061-3 y CA-H061-5 (ya pasaban): también son ciertas.
- Hallazgo nuevo de la rama en arco: es real y está bien descrito. `BranchesAt` pasa `span[1]` como `JunctionBranch.End` (`RoadPlanJunctions.cs:258-262`). `JunctionBuilder` muestrea la rama de `node` a `End` (`JunctionBuilder.cs:458`) y da `OverlapReason` cuando el núcleo no cabe (`:52`, `:78`). Para 2 m de flecha sobre 10 m, la primera cuerda mide unos 0,69 m (arco de 11,04 m en 16 cuerdas), y sobre 40 m, unos 2,5 m. TD-478 **no** debe cerrarse como «no se da»: su consecuencia cambia, no desaparece.
- TD-493 con el disparador cumplido: es correcto. `ToolPanel.cs:70` muestra `road_work` (desde 017b, `9100b2af`, 2026-12-19), que es el coste que el evaluador suma por tramo (`RoadPlanEvaluator.cs:51`).

## Hallazgos

**M1 (medio): el test de CA-H061-3 pasa aunque la dirección cambie.** `RoadPlanJunctionsTests.cs:220-221`.
- Lo que hace: compara `Cause` y `Pieces` de la unión del plano con una `Merge` hecha a mano con la primera cuerda.
- El problema: en el caso elegido las dos uniones dan `overlap` y `Pieces == null`, así que se compara `null` con `null`.
- Escenario: un cambio que pase la flecha a `JunctionBranch`, o que use el final del arco en `BranchesAt`, sigue dando `overlap` con una rama de 0,69 m y el test sigue en verde. No guarda lo que el CA dice guardar.
- Arreglo:
  - un caso de T en arco **construible**, por ejemplo con flecha pequeña sobre una cuerda larga, de modo que la primera cuerda sea mayor que el núcleo, con una guarda `Assert.NotNull(junction.Pieces)`;
  - y, aparte, un test que fije el hallazgo nuevo: 2 m sobre 10 m da `Cause.Reason == JunctionLimits.OverlapReason` y la misma T recta es construible.

**m1 (menor): el plano de CA-H061-1 (b) no es construible, y la ficha no lo dice.** `BuildRoadTests.cs:333`; ficha `:54`.
- Por qué: E es el último vértice y cae sobre la cuerda 0 (C→A), que no es vecina suya, a distancia 0. `AxisSelfOverlap.Find` (`AxisSelfOverlap.cs:21-35`) da (3, 0), y `SelfOverlap` (`RoadPlanEvaluator.cs:296-299`) marca la pieza `NotBuildable: self_overlap` (CA-H065a-2).
- Consecuencia: el test de punta a punta prueba la superficie de un plano rechazado. El caso real en que el arreglo importa es un tramo con un nodo nuevo que el eje recorre dos veces (un anillo de 3 o más nodos que vuelve a E). Hoy ningún test lo cubre.
- Arreglo: anotarlo en Premisas («se da en `Over`; el plano del test (b) lo rechaza `self_overlap`»), como pedía el propio CA. Mejor aún, cambiar el test (b) a un plano construible con nodo doble en E.

**m2 (menor): la ficha dice mal por qué no cambia el hash.** Ficha `:38`, `:72`, `:101`.
- Lo que dice: «el evaluador / el plano no entra en el hash».
- Lo que pasa: el evaluador decide si se acepta `BuildRoad` (`BuildRoadHandler.cs:35-43`), y sus superficies dan los objetivos de los encargos (`:178`). Los dos cambios de la rama pueden cambiar órdenes aceptadas (`node_spacing` quitado) y alturas encargadas (rampa en E).
- Por qué no cambia el hash: porque la partida base no da órdenes de camino, no porque el evaluador quede fuera.
- Arreglo: corregir la redacción. El soak no hace falta, según la regla «un soak por tanda… solo si toca el hash o la composición de la partida».

**m3 (menor): el `[PREGUNTA]` de TD-494 choca con la regla 2 de «Deuda técnica».** Ficha `:82`.
- La regla dice que una EXACTA S que no cabe en el presupuesto «se convierte en historia `Lista` en el mismo turno, no se deja en Espera».
- La ficha aplica «sigue en espera» como recomendada sin citar la regla.
- El motivo de no pagarla aquí sí es válido: pide un código de motivo nuevo, `data/locale/` en/es y una marca en Presentation, más de lo que cabe.
- Arreglo: reescribir el `[PREGUNTA]` para que diga el choque y deje la decisión a la principal: historia `Lista` o seguir en Espera, porque el disparador no se ha cumplido.

## Repaso tras los arreglos (2026-12-21, `50482ab9..bb0287f7`)
Solo tests y ficha; la producción sigue siendo la de `34bae59d`. Este revisor no ha ejecutado `dotnet`: cuenta el verde de la ficha (Simulation `Superado: 8926`, 2 más que antes).
- **M1, cerrado.** `ArcBranchAtATee_IsCheckedAndDrawnAlongItsFirstChord` usa ahora una T construible (flecha de 0,1 m sobre 40 m desde `Centre` (100;100)), con las guardas `junction.Pieces` y `towardsTheEnd.Pieces` no nulos y plataformas distintas para la primera cuerda y el final del arco. Si `BranchesAt` pasara el final del arco, `junction` daría la plataforma de `towardsTheEnd`, que es distinta, y el test fallaría. `ArcBranchAtATee_WhoseFirstChordIsShorterThanTheCore_Overlaps` fija aparte el caso de 2 m sobre 10 m: `OverlapReason` sin `Pieces`, y recta es construible.
- **m1, cerrado.** `Preview_OfAGradeCrossingItselfAtANewNode_…` es construible y lo dice (`IsConfirmable`). Geometría comprobada: semicírculo de r = 20 m sobre la cuerda de 40 m y cuarto de círculo con flecha de 5 858 mm sobre 28,28 m (20·(1 − cos 45°)). R1 y R2 cortan el lazo en (120;100) y (120;140), y el último tramo (80;120)→(80;60) cruza el primero en E (80;100) en perpendicular, así que no hay solape. `secondPassMm` = eje sin su último punto + 20 m, que es E en la segunda pasada. El filtro de celdas usa `ClosestOn`, que para las celdas de la bajada hacia E elige la segunda pasada. El fallo contra `main` (`2026667` frente a `2025566`, por `ClosestOn` en la primera pasada) es creíble. Se comprobó poniendo el archivo de `main` en su sitio un momento, y la ficha lo anota con honestidad como un test añadido tras el arreglo. Las Premisas dicen ya que el plano del test (b) lo rechaza `self_overlap`.
- **m2, cerrado.** CA-H061-4, el Verde final y la Definición de hecho dan el motivo correcto: la partida base no da órdenes de camino. El evaluador sí decide las órdenes y las alturas.
- **m3, cerrado (descartado con motivo).** TD-494 no cabe en el presupuesto de la rama (motivo nuevo, `data/locale/` en/es y marca en Presentation). La ficha cita la regla 2 y deja a la principal la tarea de convertirla en historia `Lista` al integrar.
- Sin hallazgos nuevos.

## Para la principal (fuera de la rama)
- TD-478: pasarla de «Lista (historia 061)» a la consecuencia nueva: la T con una rama en arco cuya primera cuerda es menor que el núcleo se rechaza por `overlap`, y recta es construible. Historia M (salida por la tangente) en el mismo turno de integrar.
- TD-493: pasar a `Lista` con su historia (M); su disparador se ha cumplido.
- TD-494: convertirla en historia `Lista` (m3).

Veredicto: APROBADA
Hallazgos abiertos: 0
