# Revisión previa: r588-diseno-curvas (fichas 076-080)

> **Revisor**: r589-previa-diseno (Opus, solo lectura, criterio qa-tester) · **Fecha**: 2026-12-22
> **Diff**: `main...sesion/r588-diseno-curvas` (`dfebb797`, solo `production/stories/herramientas-de-trazado/`)
> **Filtro sin modelo**: no aplica (sin código); no se ha ejecutado `dotnet`.

## Premisas comprobadas contra el código (ciertas)
- `BuildRoadHandler.Apply` crea un nodo por cada extremo de pieza (`BuildRoadHandler.cs:60`, `AddNodes` `:112-131`) y dos tramos que acaban en el mismo punto comparten nodo por `RoadStop.Identity` (`RoadPlanTopology.cs:30`). El formato del comando no cambia: solo llegan más `RoadPlanSection`. Ya ocurre hoy con los lados de un clic anclado.
- Lo demás también es cierto: `FewestBranchesOfAJunction = 3` (`Geometry/CompoundJunction.cs:162`), `TerrainFollowingProfile.cs:404`, `AddJunction` `:240`, `Beside` `:485`, `PlanCrossingsWith` `:135` con los extremos descartados (`:143`), y `MoveNode` conserva las primitivas (`EditRoadHandlers.cs:117-126`). En el ensamblador solo hay dos llamadores que construyen (`PlanGhost.cs:152` y `RoadPlanController.cs:124`; `PlanMarkModel` usa `AssemblerOf`, `:300`). Existen `MinNodeSpacingMm`, `CurveLimits` y `ArcRadius.IsAtLeast`, y los tests citados en 076 y 079. El disparador de TD-155 es correcto. SimCli no construye caminos, así que el hash del día 1 no cambia.
- Recuento: 076 tiene 3 archivos más 2 condicionales (5), 077 tiene 2, 078 de 0 a 4 y 079 tiene 3. Todas ≤ 5.
- Nada contradice la regla 11 (`especificacion.md:249`), la nota de ADR-0016 del 2026-12-21 (`adr-0016…md:349-350`) ni el informe de impacto (P8, P9 y los puntos 1, 2, 5 y 9 de la revisión técnica), salvo M1 y M2.

## Riesgo de `JunctionBuilder.Build` en un nodo de dos ramas tangentes: es real, pero no el que describe la ficha
`Build` casi nunca da nulo con dos ramas opuestas; decide `IsInLine` (`JunctionBuilder.cs:271-273`, Δ ≤ ≈ 0,5-0,7 mrad con `data/`). La tangente del arco (`HeadingOf` `:733-750`, `AxisBranch.cs:19`) y el punto medio redondeado de la 077 (≈ 1 mrad) lo superan, y `AddJunction` añade una pieza **`Bend` milimétrica**. Hoy el punto tangente queda dentro de un tramo (`RoadPlanPieces.cs:333-371`); partirlo cambia eso.

## Hallazgos
### M1 · medio · `historia-078…md:14` y `:25` (CA-H078-2), `:36`
- **Defecto**: la ficha plantea el riesgo como «`Build` nulo → costura», y CA-2 no detecta lo probable: una pieza `Bend` milimétrica en el nodo de curva. Esa pieza no es `Junction`, `PlatformsOf` no la devuelve y su área cabe en «tolerancia × perímetro». Es justo lo que la nota de ADR-0016 prohíbe («no forman plataforma (D4)»).
- **Escenario**: un quiebro de 30° partido en el punto medio redondeado. Δ ≈ 1 mrad > 0,6 mrad, así que sale una plataforma `Bend` de unos mm². CA-2 pasa en verde.
- **Arreglo en la ficha**:
  - Añadir a CA-2: «en un nodo de curva no hay pieza `Bend` ni plataforma; las dos tiras comparten el corte».
  - Añadir un caso con la tangente de una rama desviada ±1 mm (frontera de `IsInLine`).
  - Reescribir el riesgo del contexto.
  - Cambiar «0 previstos» por «probable: `RoadPlanPieces.cs` (tratar el nodo de dos ramas tangentes del plano como corte compartido) o la tolerancia de `IsInLine` en `JunctionBuilder.cs`».
- **En la 077**: CA-H077-2 debería fijar cuánto pueden diferir las tangentes de las dos mitades en el punto medio, con una cota que la 078 pueda usar.

### M2 · medio · `historia-077…md:22` (regla 3) frente a `:32` (CA-H077-4) y `historia-079…md:21,27`
- **Defecto**: la regla 3 dice que un recto de menos de `s` entre dos candidatos generados quita los dos. Un recto de 0 mm también es < `s`, pero CA-H077-4 pide que «dos arcos que se tocan comparten un único nodo». El biarco de CA-H079-3 es ese mismo caso. Además, la recomendada de P2 (quitar los dos nodos) deja dos curvas en un tramo, y eso choca con el propósito de la regla 11 («para que el jugador pueda borrar o editar solo ese tramo generado») y con CA-H079-9 («cada curva se puede seleccionar y borrar sola»).
- **Escenario**: dos arcos con 1 m de recto entre ellos. Con la regla 3 quedan en un solo tramo. CA-H079-9 falla en la captura y no hay criterio que lo detecte antes.
- **Arreglo en la ficha**: decir que dos candidatos que coinciden son uno solo y que la regla 3 no se les aplica. Alinear CA-H079-9 con la opción que elija el usuario en P2.

### m1 · menor · `historia-079…md:21` (CA-H079-3)
«Si las cuerdas lo permiten» no se puede comprobar tal cual. Hay que escribir los nodos esperados del biarco para una cuerda ≥ `s` y para una < `s`, siguiendo la regla de M2.

### m2 · menor · `historia-079…md:22` (CA-H079-4)
«La misma clase por zona» no está definido. Propuesta: por vértice del eje muestreado, o por tramo del ensamblado anterior. Falta también la excepción de CA-H079-7 (`node_spacing` cerca de un nodo de la red), que cambia la clase.

### m3 · menor · `historia-077…md:12`, `:33` y `historia-078…md:13`
- `StraightStroke.Round` devuelve `FittedStroke?`, no «un `Stroke` por lado» (`StraightStroke.cs:46`).
- `StraightStrokeTests.GridStrokes…` no es un generador que se pueda reutilizar: es `private static GridStroke(Random)` (`StraightStrokeTests.cs:259`) y hay que extraerlo. Los tests no cuentan para el recuento.
- `CompoundJunction.cs` está en `src/Simulation/Geometry/`, no en `Roads/`.

## Preguntas P1-P4
- **P1, P3 y P4** bien planteadas (P1 no crea rechazos nuevos: `ToolPlan.cs:24-27`). **P2** incompleta: faltaba «un solo nodo entre las dos curvas» (M2). **Faltaba P5**: qué borra la curva de nodo único.

## Repaso de `e9f7e8d1` (2026-12-22, solo lo cambiado; fichas 076-080)
**Cerrados**: M1 (riesgo reescrito; CA-H078-2 exige que solo las dos tiras toquen el nodo, cuenta las piezas y prueba ±1 mm; CA-H077-2b da la cota; archivos «1 probable + 3 condicionales» con el fallo inicial esperado), M2 (reglas 3a-3c; CA-H077-4 con cinco casos; CA-H079-9 alineada con P2), m1 (CA-H079-3 a/b), m2 (comparación por tramo antiguo con las dos excepciones contadas) y m3.
**P1-P5 bien aplicadas**: P1 (regla 5), P2 (3b), P3 (CA-H079-7: rechazo `node_spacing`, sin unir ni quitar, frontera s−1/s), P4 (CA-H078-8: no se rehace, rechazo a los dos lados del radio mínimo) y P5 (historia 080). Las dos fichas que contradicen la regla 11 quedan fuera de `Lista` hasta el cambio en modo admin. Es correcto.

**P6a (extremo menor en X, Y)**: vale como desempate (no depende del sentido, y descarta bien el punto medio). Pero choca con 3c: si ese extremo queda a menos de `s` de un nodo de clic y el otro no, 3c quita el nodo de frontera y las dos curvas acaban en el mismo tramo. Eso rompe P2 sin necesidad. Recomiendo elegir el extremo que sobrevive a 3c y usar (X, Y) solo si empatan (ver m5). **P7 (no rechazar por distancia)**: correcta. Es lo que ya hace `DeleteSegment`, que tampoco mira la distancia (`EditRoadHandlers.cs:313-323`). Hay que avisar al usuario de una consecuencia: los dos extremos sueltos (≈ 1 m) no se pueden volver a unir con un tramo directo, porque la herramienta impide dos clics a menos de `s` (`ToolPlan.cs:24-27`). Habría que redibujar.

### M3 · medio · `historia-080…md:20-23` y CA-H080-3 (`:29`): el estado de obra de lo que se queda
- **Defecto**: «quitar la media curva y dejar el resto» es, en la red, partir el tramo y terminar una parte. `RoadNetwork.Split` (`RoadNetwork.cs:228-230`) deja las partes en el estado que tenía el tramo. El precedente `SplitSection` rechaza un tramo con la obra sin terminar con `not_editable` (D78: una orden no se parte en dos, `EditRoadHandlers.cs:243-250`). El paso 4 de la ficha («lo que está en obra se cancela con su orden») cancelaría el tramo entero, recto incluido, y eso contradice P5. CA-3 solo mira `CanEnd`, que admite tramos en obra (`:395`).
- **Escenario**: una curva de 30° recién confirmada, con sus dos tramos en obra. El tramo pasa `CanEnd`, `End` lo cancela entero (`:416`) y la red se queda sin los dos rectos. Ningún criterio lo detecta.
- **Arreglo en la ficha**: decidir y fijarlo con un CA. La recomendada es seguir D78: solo `Built`/`Cut` (y nunca la pasarela); si no, `not_editable` y nada cambia. Añadir que los rectos se quedan en su estado y que solo las medias curvas pasan a desmontadas. Cambiar el 4.º archivo por `RoadNetwork.cs` (`Split`). Avisar además de que no se reutiliza `SplitSection`: su `PartOf` cambia las primitivas por cuerdas (`:280-286`), y CA-1 pide «las mismas primitivas». Su `CanCutAt` también exige partes de al menos `s` (`:296-305`), y una media curva siempre mide menos.

### M4 · medio · `historia-080…md:19` y CA-H080-2 (`:28`): qué es «curva de nodo único» no se puede comprobar
- **Defecto**: la condición «mismo centro y radio dentro de la cota de CA-H077-2b» mezcla magnitudes. Esa cota es un desvío lateral de la tangente (1 mm a una cuerda) y no sirve como tolerancia de centro ni de radio. Además, no se dice qué pasa tras `MoveNode` (P4): las flechas se conservan y los puntos se mueven, así que las dos mitades dejan de compartir centro.
- **Escenario**: alguien mueve el nodo central de la curva de 30° (es Construible) y luego la borra. Puede salir `no_such_target` en silencio o borrarse algo que ya no es una curva, según cómo se implemente la tolerancia. Ningún criterio lo fija.
- **Arreglo en la ficha**: definir el predicado en enteros (por ejemplo, las dos primitivas finales son arcos, giran hacia el mismo lado y su unión reproduce un arco que cumple `ArcRadius.IsAtLeast` con la flecha redondeada de la 077), con un caso de frontera. Añadir a CA-2 el caso «después de `MoveNode`», con el resultado que se decida.

### m4 · menor · CA-H080-4 (`:30`) y paso 3 del diseño (`:22`)
Un tramo entre dos nodos de curva seguidos lleva **dos** medias curvas, una de cada curva, y nunca «solo media curva». Con los arcos tocándose, el primer borrado no puede dejar el tramo vacío. Hay que escribir los nodos y tramos esperados después de cada uno de los dos borrados, en los dos casos (con recto y sin recto), y decir qué nodo queda en el punto donde se tocan.

### m5 · menor · `historia-077…md` CA-H077-4 (3b seguida de 3c)
Ningún caso prueba un nodo de frontera a menos de `s` de un nodo de clic. Hace falta uno, con el resultado de la opción que el usuario elija en P6a.

## Repaso de `b3324ae3` (2026-12-22, solo lo cambiado; fichas 077-080)
**Cerrados**: M3 (D78: los dos tramos `Built`/`Cut` o `not_editable`; un solo `RoadNetwork.Split` con primitivas intactas, que deja las partes en el estado del tramo (`RoadNetwork.cs:230-252`), y la media curva a `Dismantled`, transición válida desde `Built` y `Cut` (`RoadSectionTransitions.cs:37-38`); CA-3 y CA-3b; queda descartado `SplitSectionHandler`), M4 (predicado en enteros por reconstrucción del arco, ±1 mm de rejilla; el porqué de esa constante está escrito), m4 (CA-H080-4: los dos casos, los dos órdenes, el nodo en Q) y m5 (CA-H077-4c, con la aserción que distingue P6a; he comprobado que con cuerda ≥ `s` el caso no se da: el ángulo en A1 entre el clic y B1 supera 90°, así que la distancia es mayor que `c`).
**Bien aplicadas**: P6a (3b, el extremo que sobrevive a 3c, y el desempate en (X, Y); 3c dice cuándo deshace 3b), P6b (3d; CA-H077-4b y CA-H077-8 sin excepción; CA-H078-1 Construible con `DeleteSegment` llevándose las dos; CA-H079-4 sin la excepción de cadenas; CA-H079-9 con el caso), P7 (CA-H080-5, con la consecuencia avisada) y P8 (fuera de alcance; propuesta de texto de la regla 15 para la principal).

**Recomendadas de las preguntas**:
- **P6b-detalle**: correcta. Es sobre el conjunto, no depende del sentido y deja cada grupo a `s` o más. Un matiz, sin hallazgo: la garantía «todos los nodos seguidos distan `s` o más» (CA-H077-4b y 8) entre dos grupos no está demostrada en la regla. Al quitar nodos, dos nodos que se conservan en grupos vecinos pasan a ser seguidos. Con el radio mínimo (3 m) mayor que `s` (2 m), la cuerda crece con la longitud recorrida y eso no puede pasar sin un giro de más de 180° en pocos metros. Si `s` o el radio cambian en `data/`, la defensa barata es aplicar 3d hasta que no quede ningún par seguido a menos de `s`. La propiedad de CA-H077-8 lo detectaría.
- **P9**: correcta. La alternativa rompe P2, como dice la ficha. Pero su CA no se puede pasar tal como está escrito (m6).
- **P10**: correcta. Es alcance nuevo, va en una historia posterior de Editar y no amplía la 080 (práctica 2 de épica). Cuando se decida, «Fuera de alcance» tiene que enlazar esa historia o una fila de pendiente de la épica (`spikes.md`, regla 5).

### m6 · menor · `historia-080…md` CA-H080-2b
- **Defecto**: `MoveNode` no mueve el nodo. Crea un nodo nuevo (`EditRoadHandlers.cs:78`), retira los dos tramos y añade otros nuevos con su orden de obra (`:83-87`). Después de mover, N ya no existe y los dos tramos están en obra. Por M3, `DeleteCurve` sobre el nodo nuevo da `not_editable`: no se acepta con 1 mm ni da `no_such_target` con 2 mm.
- **Escenario**: el test de CA-2b mueve N 1 mm y manda `DeleteCurve(N)`. Sale `no_such_target`, porque N quedó sin tramos vivos. Con el nodo nuevo sale `not_editable`. La aserción «se acepta» falla por un motivo que no es el de la ficha.
- **Arreglo en la ficha**: en CA-2b, usar el nodo que crea `MoveNode` y terminar la obra de los dos tramos antes de borrar (como en CA-H078-8). Fijar además el orden de validación en el Diseño. Recomiendo primero «es curva de nodo único» (`no_such_target`) y después el estado (`not_editable`). Así una curva movida y en obra da `no_such_target`, y CA-3 sigue igual.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
