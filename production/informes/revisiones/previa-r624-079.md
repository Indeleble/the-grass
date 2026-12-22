# Previa de `sesion/r624-079` (fichas 079 y 079b)

> Revisor: r625-previa-079 (solo lectura, sin dotnet) · Fecha: 2026-12-22 · Diff: `main` `74c2833c` … `2653a4ab` (3 commits, 2 fichas)
> Filtro sin modelo: no aplica (solo documentos, sin código). Verificado contra el código de `main`, con criterio de qa-tester en la 079b (núcleo).
> Repaso 2: la rama pasó a «la alternativa simple» (decisión del usuario): una sola 079b en Simulation y ajustes en la 079.
> Repaso 3: solo `ed90a87a` (M1, M2, m3, m4). Todo cerrado; ver «Repaso 3» al final.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Hallazgos de la primera pasada
- S1 y M2 quedan sin objeto: la 079b ya no toca el ensamblador ni `SectionResolver`. La 079 dice «El ensamblador no cambia por este criterio».
- M3 cerrado: CA-H079b-1 espera **Construible**, sin `overlap`, `node_spacing` ni `min_ring`.
- M4 cerrado: CA-H079-4 cuenta aparte el `node_spacing` junto a un cruce (`NodeSpacing`, `:329-343`, `_builtNewStops`), y CA-7c lo prueba a `s − 1` mm.
- m5 cerrado: las dos fichas citan `Touch` en `:469-476`, y sus usos en `:364` y `:381`.

## Lo que está bien (079b)
- Todas las citas cuadran con `main`: `Overlaps` `:356-368` (filtro `Shares` en `:363`), `PlanOverlaps` `:371-384` (`:378`), `IsJoinedByACurveNode` `:417-422`, `Shares` `:461-466`, `Touch` `:469-476`. `IsCurveNode` existe (`RoadPlanJunctions.cs:157`) y `ClosestOn` devuelve `AxisPoint.Position` (`AxisQueries.cs:16`).
- La exención no abre solapes que hoy no estén abiertos. Antes de la 079, el tramo entero X…N…F compartía X con B y no se comparaba con `Touch` en ningún punto. La 079b solo exime el contacto en N, y P sigue exento como hoy. Por eso es más estricta que el estado anterior: la curva que vuelve hacia B (CA-4) sí se detecta.
- Los criterios son binarios: dan la clase y, donde importa, el motivo. Las distancias (2 m·sen 35° ≈ 1,15; 2,6 m ≈ 1,49; 2,7 m ≈ 1,55) cuadran con `4·d² ≤ (w+w')²`, frontera incluida. Los casos en contra (CA-4, 5 y 6) prueban cada una de las tres condiciones por separado. CA-7 (orden invertido) cubre «en cualquiera de los dos órdenes».
- Archivos: 2 de producción (`RoadPlanEvaluator.cs`, con 481 líneas, y `CurveNodeContact.cs`, nuevo), ≤ 5. `_pieces` y `IndexOfPiece` ya dan los vecinos que pide la condición 1.

## Hallazgos

**M1 (medio) — 079b, condición 2: no cubre el cruce con un nodo de curva en las dos ramas.**
Si B también se redondea cerca de X, su pieza B′ empieza en su propio nodo N′, no en X. Entonces la condición 2 falla en los dos órdenes, porque X no es extremo de B′ ni de A, y el contacto entre A y B′ cerca de X da `overlap`. Antes de la 079 los dos tramos compartían X y no se comparaban. Es el mismo artefacto del cruce que la decisión del usuario exime, y es fácil que aparezca en el lazo de CU-11, donde las dos ramas son del mismo trazo redondeado.
- Con tierra (1,5 m, `s` = 2 m) lo tapa `node_spacing`. A 35°, si A toca B′, entonces |N N′| ≤ ≈ 1,51 m < `s`. Aun así, `overlap` se añade a los motivos.
- Con anchos mayores, que el esquema admite hasta 6 m (`types.schema.json:24-25`), sale `overlap` solo. Escenario: dos caminos de 4 m que se cruzan a 90°, con N y N′ a 2,5 m de X. |N N′| ≈ 3,54 m ≥ `s`, y d ≈ 3,54 ≤ 4 → `overlap`, sin `node_spacing`.

Arreglo: hacer la condición 2 simétrica: «X es extremo de B, o B está unida por un nodo de curva N′ a una pieza P′ cuyo otro extremo es X». Eximir entonces el contacto en N y en N′, y añadir un criterio a favor (dos ramas redondeadas, ancho mayor que el de tierra: Construible) y otro en contra. La otra salida es dejarlo fuera de alcance, con su consecuencia escrita y una fila en la deuda.

**M2 (medio) — 079, CA-H079-4: falta un tercer cambio de clase, y contradice «Ninguno pasa a `overlap`».**
La 079b-4 da `overlap`, a propósito, a un redondeo que sale de N y vuelve hacia B dentro de su ancho. Antes de la 079 ese plano era Construible, porque el tramo único compartía X con B. Escenario: entre los 200 trazos generados, uno cruza otro trazo y gira hacia él a 1 m de su eje justo después del nodo. El tramo antiguo era Construible y los nuevos dan `overlap`, así que el test falla o lo exime sin que la ficha lo diga.
Arreglo: añadir en CA-4 una tercera excepción, contada aparte: «`overlap` real que antes ocultaba compartir el cruce (CA-H079b-4)». Matizar también la frase «Ninguno pasa a `overlap`»: el que pasa es el solape real.

**m3 (menor) — 079b: la regla exime también la T, no solo el cruce.**
La condición 2 se cumple cuando X es el **inicio** del trazo sobre B: un trazo que nace en B y se redondea a 2 m. Es coherente con lo que había antes de la 079, pero ningún criterio lo dice ni lo prueba. Arreglo: escribirlo en «Regla» y añadir un caso a CA-1 o a CA-3, con la T a 35° y N a 2 m: Construible.

**m4 (menor) — 079b, condición 3: con qué se compara.**
`ClosestOn(A, v).Position == N` debería compararse con el vértice extremo de la pieza A (`Piece(...).Span[0]` o `[^1]`), que es lo que devuelve `ClosestOn` cuando el punto cae en el extremo. No con la posición del `RoadStop`. Arreglo: escribirlo así, para que la igualdad exacta no dependa de cómo se normaliza el nodo.

## Cambios de la 079 (además de M2)
CA-7b ya define «nodo del plano» y tiene los casos (a)-(e) y 5c. CA-7c espera Construible a 35° y `node_spacing` a `s − 1` mm. La dependencia de la 079b y la captura del lazo a 90° y a 35° son coherentes con la 079b. Archivos: 4 (+1 opcional, `RoadPlanJunctions.cs`), ≤ 5.

## Repaso 3 (`ed90a87a`)
- **M1 cerrado.** La condición 2 es ahora simétrica en el plano (N′ unida a P′ con extremo X), y la 3 exime también el contacto en N′. CA-1b (4 m, que es el `max_width_m` de tierra, `types.jsonc:14`, a 90°, N y N′ a 2,5 m) da Construible. Comprobado: P contra B′ y P′ contra A tocan solo en N′ y en N, que quedan eximidos por la condición simple, y P con P′ comparten X. CA-4b da los dos casos en contra, y CA-7 cubre el orden invertido del caso simétrico. El caso con la red queda fuera de alcance, con su consecuencia, `[PREGUNTA]` y deuda propuesta con archivos exactos. La razón es válida: `IsCurveNode` solo mira `_curveCuts` del plano (`RoadPlanJunctions.cs:157-158`). **La principal anota esa deuda al integrar.**
- **M2 cerrado.** CA-H079-4 cuenta una tercera excepción, el `overlap` real que antes ocultaba compartir el cruce (CA-H079b-4 y 4b). Cuenta en ella también el caso construido fuera de alcance, y la frase «ninguno pasa a `overlap`» ya está matizada.
- **m3 cerrado.** «Regla» nombra la T, y CA-1 la prueba a 35° con N a 2 m: Construible.
- **m4 cerrado.** La condición 3 compara con `Span[0]`/`Span[^1]` de la pieza, no con el `RoadStop`.
