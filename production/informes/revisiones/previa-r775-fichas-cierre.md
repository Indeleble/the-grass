# Revisión previa: r775, fichas de cierre (r780, 2026-12-25)

Alcance: `main...sesion/r775-fichas-cierre` (`cfcc760d`, `b38e8d95`; 8 documentos). Solo lectura, sin `dotnet`: lo comprobado es contra el código de `82291af3` y los informes, no ejecutando tests.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

## Comprobado sin defectos
- **`hallazgos-abiertos.md`:** ningún hallazgo que la rama da por cerrado sigue abierto en lo mirado.
  - r295 n.º 14: la guarda está en cámara, tiempo, imán y confirmar; el terreno también, por `TerrainToolNode.cs:205` (teclas y rueda). Faltan las capturas, como dice la fila.
  - 039 (S1, M1, m2-m5): `StraightStroke.cs:62-77`, `:129-138` y `RoadPlanLimitsTests.cs:203`, `:285`, `:300`, `:383`.
  - 040, 057 y 059: `PieceCutter.cs:32-35`, `PlanPieceMesh.cs:231`, `PlanDrawing.cs:134`, `RoadPlanRamps.cs:241-248`, `RoadPlanEvaluator.cs:167`, `:298`. Los descartes (039 m1, 040 m6) tienen el motivo en su previa.
- **030, «Verde final»:** coincide con `baterias/2026-12-25-bateria.md` (`f39cc591`, PASS, 2421/2421 y 10275/10276, 0 con error); `587d61db` es antecesor de ese commit.
- **042:** 4 archivos más 1 condicional. `WaterCeilingMirror.cs:39`, `SessionWater.cs:40-62`, `GameSession.cs:126` y el reclamo de r323 son ciertos.
- **108:** 3 archivos; las dos listas duplicadas y el único llamante de `TryStepBack` son ciertos.
- **109:** 0 archivos de producción; el sitio `(3200, 800)` y la nota de `tests/visual/README.md:22` son ciertos.
- **056 y 076:** las clases y métodos citados existen donde se dice.

## Hallazgos
1. **menor · `historia-109-el-arnes-visual-mira-la-ladera-y-las-clases.md:14`.** Dice que `esperado/*.json` «solo afirma `pieces` y `cut_failed`». `discard.json` y `too_short.json` ya afirman `parts: []`. Escenario: la sesión de la 109 parte de que `parts` no se ha comparado nunca. Arreglo: «ninguno afirma clases ni motivos (`discard` y `too_short` solo `parts` vacío)».
2. **menor · `historia-108-una-sola-lista-de-subherramientas.md`, «Archivos» y CA-H108-3.** La lista de tests a tocar omite las llamadas `TryStepBack(undoesPoints: true)` de `ToolPlanTests.cs:135`, `:157`, `:214` y `PlanArcsAndAnchorsTests.cs:120`, `:315`, que dejan de compilar al quitar el parámetro. No cambia el recuento (son tests). Arreglo: nombrarlos.
3. **menor · `historia-056-calculo-incremental-de-las-piezas.md`, «Dependencias».** Está `Lista` con `RoadPlanTopology.cs` entre sus 5 archivos, hoy reclamado por r778 (074). Escenario: se reparte la 056 y choca con el reclamo, o usa líneas (`:118-151`) ya movidas. Arreglo: anotar «después de integrar la 074; recontar entonces».
4. **menor · `historia-042-el-cursor-coge-la-superficie-del-agua.md`, «Contexto».** No cita la [hidrología 038](../../stories/hidrologia/historia-038-lamina-y-estados-publicados.md) (`Lista`, «lámina publicada», CA-18d publica la cota de la superficie de cada paso). Escenario: las dos publican la superficie del agua por caminos distintos o chocan en `WaterPublication`. Arreglo: decir en la 042 qué relación tienen (cuál va antes o qué reutiliza).

## Nota para la principal
La ruta de este informe no estaba reclamada; la reclamó la propia sesión r780.
