# Previa r788: repaso de fichas de herramientas (r790)

Alcance: `main...sesion/r788-repaso-fichas-herr` (`522ce40e` y los arreglos `41c0e425`, 14 fichas). Solo lectura, sin `dotnet` ni subagentes; no hay código que filtrar.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos de la primera pasada, todos cerrados en `41c0e425`
- **H1 (medio), 084 con la 079:** cerrado. CA-H084-2b cubre el trazo partido por `StrokeNodes.Split`; el corte en el arranque del arco es como dice (`StrokeNodes.cs:50`, `:71-79`). Producción 3 (`RoadPlanLimits`, `RoadPlanEvaluator.cs:204`, `StraightStroke.IsAligned`) y espera a la 079b, que reclama el evaluador (`r691-079b`). No depende de la 079, que no toca esos archivos.
- **H2 (menor), 068b frente a 084:** cerrado. CA-H068b-4 exime esa unión, dentro de un tramo o entre dos.
- **H3 (menor), 091 y 089a:** cerrado. El criterio del área a 0,1 m está en la 089a, reclamada por r788; la 091 lo cita.
- **H4 (menor), 101:** cerrado. La frase de dependencias está bien.

## Comprobado y correcto
- 084: `StraightStroke.cs:185-186` y `RoadPlanLimits.cs:68-71` son como dice.
- 068: sin depender de r691. Con dos quiebros, `DropOverlapping` quita los arcos y `KinkReasonsOf` rechaza; 1 archivo.
- 068b: 5 archivos, sin reclamos ajenos; `r778` reclama `RoadPlanJunctions` y `RoadPlanTopology`.
- 091: 4 archivos; `ValleyView.cs:167,175`, `ToolPlan.cs:178-184`; el área lanza `NotSupportedException` (`TerraformingPlanEvaluator.cs:181-184`).
- 106: líneas de `Shared` y de `ValleyView` correctas; 4 archivos; `r774` reclama los dos controladores.
- 055, 098, 099, 100, 100b, 101, 108: líneas y reclamos muestreados, sin diferencias. 096: solo reclamos.
- Sin contradicción con documentos aprobados.

## Para la principal al integrar (índice, fuera de la rama)
- `production/epics/herramientas-de-trazado.md:116`: la dependencia de la 084 dice `078`; ahora es la 079b (la columna es suya).
