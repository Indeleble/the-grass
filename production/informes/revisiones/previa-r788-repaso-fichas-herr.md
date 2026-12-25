# Previa r788: repaso de fichas de herramientas (r790)

Alcance: `main...sesion/r788-repaso-fichas-herr` (`522ce40e`, 13 fichas), leído contra `main` `af97825f`. Solo lectura, sin `dotnet` ni subagentes; no hay código que filtrar.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 0

## Hallazgos

**H1 (medio) · 084, CA-H084-1 y segunda `[PREGUNTA]`: el arreglo deja de cubrir a la herramienta cuando entre la 079.**
La 079 hace pasar `RoadPlanAssembler` por `StrokeNodes.Split` (ficha 079:38). En el caso de la 084, el clic de 1° cae donde empieza el arco: no cuenta como clic (`StrokeNodes.cs:50` exige dos rectas), pero el arranque del arco sí es nodo generado (`:74-76`). El trazo se corta en la unión recta-arco, `KinkReasonsOf` (por tramo) ya no la ve y, con un giro suave, pasa como nodo de curva (078). CA-H084-1 prueba el trazo sin partir y seguiría en verde.
Arreglo: añadir a la 084 el caso partido por `StrokeNodes.Split` (contando `StrokeNodes.cs` o el evaluador, y sus reclamos) o dejar ese criterio escrito en la 079, con el orden entre las dos.

**H2 (menor) · 084 frente a 068b, CA-H068b-4.** Si de dos quiebros juntos uno no saca arco y «queda como se dibujó» (especificación, pregunta 24), el otro arco puede llegar a ese vértice sin tangencia; la comprobación nueva de CA-H084-2 lo rechazaría. La 068b va detrás y no lo dice. Arreglo: una línea en CA-H068b-4 para que exima esa unión.

**H3 (menor) · 091, dependencias.** El criterio del área a 0,1 m sale de la 091 «a la 089a», pero la 089a no lo recoge: solo queda como «Para la principal». Nadie reclama la 089a. Arreglo: escribirlo ya en sus criterios (o en la misma integración).

**H4 (menor) · 101, «Dependencias».** La frase quedó rota al quitar «En serie con la 095»: «la 096 no toca ese archivo y, si toca el nodo, con 096, 097, 088e2 y 092». Arreglo: «… ya está en `main`. Si toca el nodo, en serie con 096, 097, 088e2 y 092».

## Comprobado y correcto
- 068: sin depender de r691. Con dos quiebros, `DropOverlapping` quita los arcos y `KinkReasonsOf` rechaza (`min_radius` o ángulo); 1 archivo.
- 068b: 5 archivos, sin reclamos ajenos; `r778` reclama `RoadPlanJunctions` y `RoadPlanTopology`.
- 084: `StraightStroke.cs:185-186` y `RoadPlanLimits.cs:68-71` son como dice; 2 archivos.
- 091: 4 archivos; `ValleyView.cs:167,175`, `ToolPlan.cs:178-184`; el área lanza `NotSupportedException` (`TerraformingPlanEvaluator.cs:181-184`).
- 106: líneas de `Shared` y de `ValleyView` correctas; 4 archivos; `r774` reclama los dos controladores.
- 055, 098, 099, 100, 100b, 101, 108: líneas y reclamos muestreados, sin diferencias. 096: solo reclamos.
- Sin contradicción con documentos aprobados.
