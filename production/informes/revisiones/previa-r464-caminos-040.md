# Revisión previa: sesion/r464-caminos-040 (historia 040, el plano se dibuja con las piezas)

> **Revisor**: r473-previa-r464 (solo lectura, Opus) · **Fecha**: 2026-12-20
> **Diff**: `main...sesion/r464-caminos-040`, 7 commits (`5d010539..b685d3f3`), 5 archivos de producción + 3 de test + ficha.

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`, `src/Game/Tools`, `src/Game/Valley`: sin hallazgos.
- `validar-docs.ps1`: 1063 archivos, 0 errores, 0 avisos.
- No se ha compilado ni pasado tests (verde de la ficha: Simulation 8846, Presentation 1910).

## Lo que está bien (comprobado)
- **Triangulador** (`PlanPieceMesh.cs:206-286`): orejas en enteros `long`, sin coma flotante. En un polígono simple, aunque sea cóncavo o tenga puntos en línea, siempre hay oreja: la de una hoja del árbol dual de cualquier triangulación, que no tiene ningún vértice en su triángulo cerrado. El test cerrado (`IsInsideOrOn` con `>= 0`) es por tanto correcto y evita vértices colgados. **Termina siempre**: cada vuelta quita un vértice o sale con `at < 0`. Con piezas no simples, repetidas o degeneradas, lo que sobra no se dibuja: no se cuelga ni lanza. La propiedad calcula la malla antes de saltarse una pieza (`PlanPieceMeshTests.cs:182`), así que el 1 de cada 10 es una frontera real (son planos que la simulación rechaza), no una excusa. El coste es O(n²) en la práctica: los puntos de partición en línea se descartan en O(1) por `Cross <= 0`.
- **Partición de aristas**: la clave `(low, high, step)` se mide siempre desde el índice menor, `StepsOf` depende solo de los dos extremos y `RoundedShare` redondea en enteros con simetría. Los dos lados parten igual: el resultado es exacto y determinista. El borde se dibuja una vez por arista de `Border` (038), en cada subsegmento.
- **Clases**: una pieza toma la de `evaluation.Parts[Section]`. La sección es la del plan ensamblado, igual que en el evaluador: `Clamped` y `Normalised` conservan la correspondencia uno a uno.
- **`EmptyNetwork`**: los trazos de la herramienta no llevan anclas y `SectionsNear => []`, así que ningún camino llama a `Node`, `Section` ni `Axis`. No lanza.
- **`DrawsThePieces`**: `RoadNode` y `RoadSection` son `readonly record struct` de valores. `RoadPieces`, `RoadPiece` y `RoadPieceEdge` son inmutables. `RoadPlanPieces` es una función pura. Ninguno de los siete deja pasar estado de trabajo.
- **Game**: sin asignaciones por fotograma (`RoadToolNode` compara la referencia). La malla se reconstruye solo al cambiar la versión del plano, el resultado o el idioma. El origen es local, con un error menor de 1 mm a 8 km. Las UV van en metros del mapa. No queda ningún uso de `WidthM`. `ImmediateMesh.ClearSurfaces` libera la malla anterior.
- **TDD**: cada `test(...)` va antes de su `feat(...)` y los fallos iniciales llevan aserción. 5 archivos de producción. Clases y métodos dentro de los umbrales. No hay números de diseño nuevos: son técnicos y llevan comentario.
- **Ficha**: la captura está PENDIENTE y no se da por hecha. «Qué debe mirar» está completo, incluidas las rayas en ejes del mapa y el borde de 1 px. Las decisiones están marcadas `[PREGUNTA: aplicada la recomendada]`.

## Hallazgos

**M1 · medio · `PlanMarkModel.cs:98-108` y `:220-223`, `RoadToolNode.cs:89`: la partición corre en `_Process` sin guardia.**
`PreviewQuery.cs:79-84` captura cualquier fallo del evaluador («Any failure of an evaluator is a state of the preview, never a crash of the view»). Ahora el mismo grafo y las mismas uniones (`RoadPlanGraph`, `PlanJunctionSet`) corren de forma síncrona en el hilo principal, sin `catch`.
Escenario: un plan con el que la topología o las uniones lanzan (índice fuera de rango o colección vacía en una geometría degenerada). El evaluador lo muestra como «consulta fallida», pero `Refresh` lanza antes de guardar `_builtVersion`. Resultado: excepción en cada fotograma, el plano deja de dibujarse (ya no hay tira de respaldo) y el registro se llena.
Arreglo: guardia en `PieceCutter.CutOf` que devuelva `Cut.Empty` y lo registre una vez, con un test que inyecte un fallo. Además, una medida del coste por clic en un plan largo, porque antes esto corría en el ejecutor del preview.

**M2 · medio · `PlanMarkModel.cs:188-192` frente a `RoadPlanController.cs:114-116`: tercera copia de la configuración del ensamblador (TD-527 crece).**
El dibujo corta piezas con un `RoadPlanAssembler` propio (primer tipo, anchura mínima, `StraightStrokeLimits`). El evaluador clasifica con el del controlador.
Escenario: la 051, o quien ofrezca tipos o anchuras, cambia el del controlador. Las piezas se dibujan con otra anchura o con otros quiebros que el plan evaluado, y `Parts[Section]` colorea una geometría que no es la evaluada, sin que ningún test lo detecte.
Arreglo: una sola fábrica (por ejemplo `RoadPlanAssembler.ForFirstType(rules)`) que usen los dos. Supone tocar 6-7 archivos, así que la principal decide: permiso en esta rama, o TD-527 con `PlanMarkModel.cs` en sus archivos y una historia `Lista`, más un test de cruce que compare las dos configuraciones mientras tanto.

**m1 · menor · `PlanMarkModel.cs:213`: el orden de gravedad depende del orden del enum.**
`parts.Max` deja Desconocida como la menos grave. El encargo pide No construible > Desconocida > Ajustada > Construible; la ficha decidió lo contrario («una rama sin respuesta no rebaja la unión»). Hoy no se da el caso: con un resultado vigente hay una parte por sección.
Con la 046 llegan piezas de sección -1, que dan Desconocida. Con el orden del encargo, toda unión con un camino construido saldría Desconocida; con el actual, se ignoran. La decisión de la ficha parece la buena.
Arreglo: una función `GravityOf` explícita que excluya -1 y un test con una rama sin parte, en lugar de apoyarse en el orden del enum. La principal confirma el orden.

**m2 · menor · `PlanPieceMesh.cs:122`: `ToMesh` lanza con contornos vacíos.**
`PlanPieceMesh.Of(new([], [new(Buildable, [])], []), 1)` llega a `_vertices.Min` sobre una lista vacía y lanza `InvalidOperationException`. Es la API pública de Presentation.
Arreglo: devolver `PlanMesh.Empty` si no hay vértices, con un test.

**m3 · menor · `PlanPieceMeshTests.cs:170-195`: la propiedad solo cubre el camino sin partir.**
La propiedad (400 trazos) usa `Unsplit`, pero el valle siempre parte las aristas al lado de una celda. El redondeo de los puntos de partición en el lado interior de un quiebro cerrado (aristas a menos de 1 mm) puede dejar un anillo no simple. Si queda un resto sin dibujar, aparece un hueco: justo lo que la historia quiere eliminar.
Arreglo: repetir la propiedad con `CellMm` y `exact: false`.

**m4 · menor · `PlanDrawing.cs:128`: `AddVertex` toma la posición local como si fuera la del mundo.**
`Position` es local al padre. La altura y las UV solo son correctas mientras `RoadToolNode` y sus antecesores estén en el origen, y las etiquetas ya usan `GlobalPosition`. Si el nodo se mueve, el plano se despega del terreno.
Arreglo: usar `mesh.Origin` en milímetros/1000, o `GlobalPosition`.

**m5 · menor · `PlanDrawing.cs:83-94`: retriangula y vuelve a muestrear el relieve aunque la geometría no cambie.**
Al llegar el resultado, o al cambiar el idioma, `Redraw` llama otra vez a `PlanPieceMesh.Of` y a `HeightAt` en cada índice (unas 6 veces por vértice). Son dos reconstrucciones completas por clic.
Arreglo: guardar las orejas por versión del corte y reagrupar solo por clase. También se puede pasar a un `ArrayMesh` con índices.

**m6 · menor · triangulación de las plataformas: el relieve solo se muestrea en el borde.**
Las orejas no añaden puntos interiores: en un cruce los triángulos atraviesan toda la plaza (8-10 m) y en la tira, el ancho. En un terreno curvo (pie de ladera), el centro de la plaza queda por debajo del relieve, que solo se compensa 8 cm (`LiftOverGroundM`), o flota. `AlongAStrip_…` solo mide las tiras.
Arreglo: añadir a «Qué debe mirar» un cruce en ladera. Si se ve, una historia con puntos interiores a la distancia de una celda. Como mínimo, un test de lado máximo también en las plataformas.

## Deuda
- **TD-369 (EXACTA, `ArchitectureTests.cs`)**: disparador **cumplido**, confirmado; la rama cambia ese archivo. No se paga aquí porque exige `tests/Simulation.Tests/Architecture/`, que no está reclamado. Para la principal: pasarla a `Lista` con su historia en el turno en que integre.
- **TD-527 (CARPETA)**: ver M2.

## Para cerrar
Arreglar M1, m2, m3 y m4 en la rama, con el test antes. Para M2 y m1 decide la principal, con el motivo escrito. m5 y m6 se arreglan o se descartan con su motivo. Después, repaso de lo cambiado.

Veredicto (previa): CON DEFECTOS · 8 abiertos

## Repaso
> **Revisor**: r475-repaso-r464 (solo lectura, Opus) · **Fecha**: 2026-12-20 · Commits `bf25de7a`, `f743f71e`, `6d7e9fef`, `a3d53c87`, `78b60141` y la ficha. Sin compilar (verde de la ficha: Simulation 8846, Presentation 1914).
- **M1 cerrado en el código.** `PieceCutter.Classed` guarda `_cutVersion` también cuando falla, así que no vuelve a cortar en cada fotograma y sí lo intenta de nuevo con la siguiente versión del plano. `CutOf` pone `Failure = null` antes de cortar. El texto del fallo sigue la misma regla que `PreviewQuery.DescriptionOf`. `RoadToolNode` avisa con `PushWarning` solo cuando cambia el texto, y lo vuelve a avisar si el fallo reaparece después de un corte bueno. Las etiquetas se siguen dibujando. El fallo inicial es una aserción real (`Assert.Null` con la excepción de `FailingPieceRules`).
- **r1 · menor · `PlanMarkModelTests.cs:322-336`: el test no comprueba el «una vez por versión» ni el reintento.** La segunda lectura de `model.Pieces` vuelve por la caché de `Refresh` (`_builtVersion`) y no llega al cortador: `Assert.Equal(calls, rules.Calls)` pasaría igual si `PieceCutter` cortara cada vez. Arreglo: llamar a `model.Show(...)` con la misma versión (marca `_stale`) y comprobar que `Calls` no cambia. Después, cambiar el plano y comprobar que `Calls` sube, es decir, que no se queda roto para siempre.
- **m2 cerrado.** `ToMesh` devuelve `PlanMesh.Empty` si no hay vértices. El fallo inicial es real (`Sequence contains no elements`).
- **m3 cerrado.** La propiedad repite cada pieza con `CellMm` y `exact: false`. La ficha dice que pasó a la primera, que era un hueco de cobertura y que no lleva `Slow`: aceptado.
- **m4 cerrado.** El origen va en `GlobalPosition` y la altura y las UV se leen en `_originM + metros`, así que los padres trasladados ya no afectan. Un giro o una escala de los padres seguiría afectando a los vértices, pero no se da: `Valley.tscn` no tiene transformación, `ValleyView` añade `RoadToolNode` sin moverlo y `RoadToolNode` hace lo mismo con `PlanDrawing`. El comentario de `PlanDrawing.cs` lo dice. Se comprueba en la captura pendiente.
- **m1 cerrado.** El enum va `Unknown=0 < Buildable < Adjusted < NotBuildable`. `PartsOf` junta la sección de la unión y las de sus ramas, y `Max` ignora las ramas que dan Desconocida (sección -1 en la 046, o una parte sin respuesta). La ficha lo explica con el orden real, y `ABranchWithNoPart_DoesNotLowerTheJunction` falla si se invierte el orden. La confirmación del orden queda para la principal.
- **m5 descarte aceptado.** El motivo («por clic, nunca por fotograma») no contradice la historia de rendimiento: la ficha da los ~320 ms por clic y propone una historia `Lista` con archivos concretos.
- **m6 descarte creíble.** Añadir puntos interiores sin dejar vértices colgados exige otro algoritmo (Steiner conforme). El caso queda en «Qué debe mirar» (un cruce en ladera) para la captura.
- **M2 descarte aceptado.** Pasa a la historia 058 (TD-527), ya en `main` (`08f206f6`).

Veredicto (repaso): CON DEFECTOS · 1 abierto (r1)

## Cierre del repaso
> **Revisor**: r477-cierre-r464 (solo lectura, Opus) · **Fecha**: 2026-12-20 · Commit `4445950e` y la nota de la ficha. Sin compilar: lo he comprobado leyendo la ruta del código.
- **r1 cerrado.** `Show(null)` pone `_stale` y `Pieces` llega a `Refresh`, que llama a `PieceCutter.Classed`. Con la misma versión no se llama a `CutOf`, así que `FailingPieceRules.Calls` (sube en `MinNodeSpacingMm`, que solo se lee al cortar, en `RoadPlanPieces.Of`) no cambia. Con dos puntos nuevos cambia `plan.Version`, se vuelve a cortar y `Calls` sube.
- **Las mutaciones fallan de verdad.** Con `if (true)` se corta otra vez con la misma versión: `Calls` pasa de 1 a 2 y falla `Assert.Equal` en `PlanMarkModelTests.cs:340`. Con `if (_cutVersion == -1)`, tras el primer corte `_cutVersion` ya no vale -1, la versión nueva no se corta y falla `Assert.True` en `:347`. La ficha anota el fallo inicial por mutación y el verde final.

Veredicto: APROBADA
Hallazgos abiertos: 0
