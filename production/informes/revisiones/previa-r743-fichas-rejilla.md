# Previa de `sesion/r743-fichas-rejilla` (r745, solo lectura)

Fichas 098, 099, 100, 100b y 101 (`feca643b..c45e4fcd`), contrastadas con el código de `9c472de5`, la especificación de `interfaz/herramientas-de-trazado` y las decisiones del usuario del 2026-12-24. Sin `dotnet` y sin ejecutar el juego.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7

## Medios
- **M1 (098): son 4 archivos, no 2, y no puede ir en paralelo con 094, 096 y 097.** Sin celdas, `TrenchMarks(GridShape shape)` (`TrenchMarks.cs:22`) deja de leer `shape`: solo lo usan `:58`, `:73` y `:80`. Un parámetro de constructor primario sin leer es el aviso CS9113, y `Directory.Build.props:5` convierte los avisos en errores. Al quitarlo cambia `TrenchSight.cs:40`; ahí `shape` (`:26`) también queda sin leer, y cambia `ValleyView.cs:269`. Sigue cabiendo (≤ 5), pero la ficha dice «no toca `TrenchSight.cs`» y se declara paralela a 094-097. Hay que recontar, ponerla en serie con 096 (`TrenchSight.cs`) y con 094, 097 y 091 (`ValleyView.cs`), y anotar TD-534 (EXACTA por `ValleyView.cs`; la paga render 041).
- **M2 (098): falta el trazo que se cruza a sí mismo.** CA-H098-3 solo pide varios anillos si no cabe el vértice interior de un quiebro. Un lazo, o una U con los brazos más juntos que el ancho, tiene todos sus quiebros correctos y daría un solo anillo que se cruza; `EarCutting` lo deja incompleto (`PlanPieceMesh.cs:134`) y la zanja se dibuja a medias. «Fuera de alcance» y la 101 suponen que ahí hay piezas solapadas, pero ningún criterio lo exige. Añadir el caso (lazo y U estrecha) a CA-H098-3.
- **M3 (100): no es cierto que «hasta la 100b nada cambia en pantalla» ni que «nadie lee `Size`» baste para que todo siga igual.** El corte cambia `Strokes`, y `PlanConfirmation.StrokesSeen` (`PlanConfirmation.cs:167-171`) alimenta la consulta, el comando y el dibujo. Con la 100 integrada y la 100b no, P1, P2, ensanchar, P3 ya da dos partes y dos marcas; en ladera, el segundo trazo mide su fondo desde P2 (`TerraformingPlanEvaluator.cs:210`) y se excava otra cosa; en un quiebro se pierde la cuña exterior. Todo ello con el ancho vigente también en lo ya puesto. Corregir el texto y la definición de hecho («Si cambia lo visible: N/A») y exigir que la 100 y la 100b se integren juntas o seguidas, sin capturas ni partida entre medias.
- **M4 (100): la regla del corte no vale para las áreas de la 089b.** «Fuera de alcance» dice que la cota del relleno «sigue la misma regla con el mismo `Size`». En un polígono, cambiar la cota con dos o más vértices puestos (CA-58 ajusta la cota tras el primer vértice) cortaría el área en el clic siguiente: queda un «polígono» de dos puntos, que la 089b descarta por área mínima, y otro que empieza a mitad. La regla 19 da a un área una cota única. Además, `TrenchOptions` registra su valor en el constructor sobre el `ToolPlan` que comparten todas las subherramientas: con Rellenar activo, el valor de la zanja llegaría a los polígonos. La ficha debe decir que el corte es solo del modo lineal y que un área en curso nunca se parte, y cómo se elige de qué opciones sale el valor cuando haya más de una.

## Menores
- **m1 (100): falta rehacer tras Esc.** Tras CA-H100-6, dos Esc sacan P2 de debajo del paso de opción (`PlanHistory.cs:103-104`), así que P2 se rehace con la opción ya en 4 m. Si el paso lee el valor vigente al aplicarse, (P1, P2) vuelve con 4 m y rehacer el corte no devuelve el estado de CA-H100-1. Fijar que el paso guarda su valor al crearse, con dos tests: Esc, Esc, rehacer, rehacer; y Esc, Esc, P2 nuevo (nace con 4 m).
- **m2 (098): CA-H098-3 no dice dónde se prueba.** Por el orden parece de `StrokeBandTests` (Simulation), pero `EarCutting` es `internal` de Presentation (`PlanPieceMesh.cs:320`). Separar: anillos simples en `StrokeBandTests`; «lo cubre entero» en `TrenchMarksTests`, por ejemplo con `PlanMesh.Failure` nulo.
- **m3 (101): dependencia mal puesta.** La 096 no toca `PlanDrawing.cs` (sus archivos son `TrenchSight`, `TerrainPlanController` y `TerrainToolNode`); por ese archivo solo va en serie con la 095. El orden recomendado no cambia.

## Comprobado y correcto
- **Decisión D37:** la 098 cubre plano y fantasma, y deja aparte lo excavado. La diferencia entre la banda y las celdas está declarada como `[PREGUNTA]`.
- **Decisión «solo lo nuevo»:** cumplida, también a mitad de trazo. Cortar en el clic y no al cambiar la opción evita trazos de un punto, y es un solo paso de deshacer.
- **Deshacer, rehacer y Esc** (regla 6): coherentes con `PlanHistory` salvo m1; el corte se revierte por referencia aunque haya un plano devuelto detrás.
- **Regla 19:** «relativa al terreno del primer vértice» se aplica tal cual al trazo nuevo; el escalón en ladera al cambiar solo el ancho está declarado como `[PREGUNTA]`.
- **Archivos:** 099 (5), 100 (4) y 100b (2) son correctos; comando, códec y huella no llevan ancho ni profundidad.
- **Orden:** 099 y 100 en paralelo → 100b, y antes de 089a, 089b y 088d: correcto. Las series con 096, 088e, 088d y 092 por `TerrainPlanController.cs`, también.
- **TDD:** 098, 099, 100 y 100b nombran la aserción que falla primero; la 101 es visual y pide captura y especialista.

## Para la principal
- La 089b pide dibujar el área con sus celdas (`GridResolve.ShapeCells`, línea 25), contra D37 y la 098: hay que cambiar ese criterio antes de repartirla.
- Las `[PREGUNTA]` con recomendada aplicada (098, 099, 100b y 101) son del usuario; no cuentan como hallazgo.
