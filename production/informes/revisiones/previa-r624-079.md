# Previa de `sesion/r624-079` (fichas 079 y 079b)

> Revisor: r625-previa-079 (solo lectura, sin dotnet) · Fecha: 2026-12-22 · Diff: `main` `74c2833c` … `81825cf0` (1 commit, 2 fichas)
> Filtro sin modelo: no aplica (solo documentos, sin código). Verificado contra el código de `main`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 5

## Lo que está bien
- Las cifras de 35° y 90° cuadran con `Touch` (`RoadPlanEvaluator.cs:469-476`, `4·d² ≤ (w+w')²`, frontera incluida): 2 m·sen 35° ≈ 1,147; 2,6 m ≈ 1,491 (toca); 2,7 m ≈ 1,549 (no toca); 90° a 2 m = 2 > 1,5; el límite de unos 48° es asin(1,5/2) ≈ 48,6°. CA-1 y CA-2 de la 079b son binarios en esas distancias.
- CA-7b de la 079: las líneas de `SectionEnds.cs` (`:116-158`, `:128-135`, `:142-148`, `:186-192`), `RoadPlanJunctions.AddCurveCuts` (`:235-257`), `TangentBranch` (`:262`) y `StraightStroke.IsGentleTurn` (`:103`, `internal`, accesible desde `Roads`) existen y dicen lo que la ficha afirma. Los casos (a)-(e) y 5c son comprobables.
- Regla 11: el texto propuesto para la excepción es coherente con «Esos nodos son parte del trazo que se envía» (`especificacion.md:251`) y con ADR-0016 D3: decide la herramienta y el comando lleva el resultado. La precedencia de `separacion_nodos` (CA-H079b-4) respeta la frase vigente «no se une ni se quita en silencio». Falta la excepción en la especificación: lo anotan las dos fichas y lo hace la principal (no es hallazgo).

## Hallazgos

**S1 (serio) — 079b, Archivos: el controlador no tiene la red publicada al ensamblar y faltan consumidores del ensamblador.**
`RoadPlanController.ToolOf` construye el ensamblador una sola vez solo con las reglas (`RoadPlanController.cs:124`). `Ask` ensambla (`:160`) antes de construir la captura (`CaptureOf`, `:169-174`). La red solo está dentro de `CaptureBuilder` (`_roads`, `CaptureBuilder.cs:29`, privado). La condición de parada de la propia ficha («si el controlador no tiene la red publicada a mano al ensamblar, se para») ya se cumple. Además, `Assemble` lo llaman también `PlanConfirmation.cs:87` y `:153` (orden y reapertura) y `PlanMarkModel.cs:300/309` (que construye con `PlanCut.AssemblerOf`). Si estos no funden igual, las marcas y la orden no coinciden con el fantasma (rompe CA-H079b-5). Si el lector se fija en el constructor, queda viejo en cuanto se publica una red nueva. Por eso tiene que ir en cada llamada (`Assemble(strokes, reader)`), y eso cambia la firma en los 5 sitios.
Escenario: con la ficha tal cual, la sesión para en `RoadPlanController` o funde solo en el fantasma; la marca y la orden llevan N y dan `overlap`.
Arreglo: decidir de dónde sale el lector en el controlador (exponer la red de `CaptureBuilder`, o ensamblar con la captura ya construida) y en `PlanConfirmation`. Recontar: salen 6 o más archivos, así que hay que partir la historia (p. ej., la consulta de Simulation y sus tests por un lado, y el cableado del ensamblador por otro).

**M2 (medio) — 079b, `CurveNodesBesideCrossings.cs`: la prueba de cruce no se puede usar «sin tocar el resolvedor».**
`SectionResolver.CrossingsWith` (`SectionResolver.cs:216`) y `Crossing` (`:232`) son `private static`. Una función `internal` en el archivo nuevo no puede llamarlas: o se duplican (prohibido por CLAUDE.md), o se sacan a un sitio común, y eso es otro archivo de producción que hay que contar con S1.

**M3 (medio) — CA-H079b-1: «la clase que da hoy sin la 079» no es binario y, en el lazo, contradice la decisión.**
Antes de la 079, el lazo de CU-11 tiene un anillo con un solo nodo (X) y da `min_ring` (`RoadPlanTopology.cs:194`; la propia CA-H079-7c dice «lazos que hoy dan `min_ring`»). Tomado al pie de la letra, el test esperaría `min_ring`, y la decisión del usuario es que «el plano se construye». Arreglo: escribir la clase esperada, Construible (con los demás nodos de la 079 el anillo pasa), igual que a 2,6 m.

**M4 (medio) — CA-H079-4: la excepción del test de 200 trazos está incompleta.**
`NodeSpacing` (`RoadPlanEvaluator.cs:329-343`) compara también con `_builtNewStops`, es decir, con los nodos nuevos del plano, incluidos los cruces X. Con la 079 sola, un nodo generado a menos de `s` de un cruce del plano da `node_spacing`: es el caso (b) de la 079b, y el de CA-H079b-2 a `s − 1` mm a 90°. CA-4 solo exime el nodo junto a un nodo construido y el `overlap` junto a un cruce. Escenario: un trazo generado con el inicio de un redondeo a 1,9 m de su propio cruce cambia de clase y el test falla, o se exime sin que lo diga la ficha. Arreglo: añadir «y `node_spacing` por un nodo generado a menos de `s` de un cruce, hasta la 079b», contado aparte. Conviene también un caso explícito en CA-7c.

**m5 (menor) — citas de `Touch` distintas.** La 079 (CA-7c) cita `RoadPlanEvaluator.cs:360-371` (el sitio donde se usa, `:364`) y la 079b cita `:469-476` (la definición). Unificar en `:469-476`, y nombrar `:364` y `:381` como los sitios donde se usa.

## Archivos ≤ 5
079: 4 (+1 opcional, `RoadPlanJunctions.cs`), y cuadra con el código. 079b: dice 4, pero son 6 o más (S1, M2). No está `Lista` hasta partirla.
