# Revisión previa: r811-fichas-juego (`main...sesion/r811-fichas-juego`, `825e3e26`)

> **Fecha**: 2026-12-25 · **Sesión**: r812 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 3.ª (repaso de los tres criterios)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
- Sin cambios en `src/`: `comprobar-premisas` no aplica. `comprobar-historia -Rama`: 7 historias, sin problemas. `main` sigue en `80d341ae` (la base de los recuentos) y `git merge-tree` no da conflictos.
- `comprobar-deuda` (2.ª pasada; las listas de archivos no han cambiado): EXACTAS TD-495, 497, 502, 508 y 533, citadas en las fichas con destino.

## Hallazgos de la 2.ª pasada
- **M1 cerrado (114).** CA-H114-9 compara la cota de cada celda de la plataforma con la del plano, en su centro, que es lo que hace `JunctionPlatform.Lay`. La regla de las notas cabe en los 5 archivos: `BuildRoadHandler` ya recorre `RoadPlanChecks.PiecesOf`, y cada pieza lleva `Surface.Platforms`.
- **m1 cerrado (119).** CA-H119-4 y la `[PREGUNTA]` rechazan el ancla cuando ninguna parte viva contiene el punto.
- **m2 cerrado (120).** CA-H120-4 admite un solo resultado.

## Hallazgos de la 1.ª pasada
Los siete cerrados (ver la 2.ª pasada en el historial de este archivo).

## Comprobado sin hallazgos
- **J2 contra el código**: huella (`BuildRoadHandler.Validate`), D78 (`CutsOfUnfinishedRoads`) y ancla (`AnchorsStand`) son como dicen las fichas. 114 + 115 cubren F3; 119, el caso con imán.
- **F3**: dos caminos casi perpendiculares al ancho mínimo (1,5 m). CA-H115-7 lo juega con el MCP.
- **Archivos**: 114, 5; 115, 5 (previsión); 116, 2; 117, 2; 118, 2 (previsión); 119, 2; 120, por contar (Bloqueada).
- **Dependencias**: 118 → 114 y 014b-4; 120 → 114; 115 → 114, 119 y 023c. Sin ciclos.

## Nota para `/dev-story` de la 114
- `TryGetFootprint.TargetLevels` trae también las celdas de talud del encargo viejo, no solo la franja. Al repartirlo entre las partes conviene pedir la franja de cada parte (como `RoadFootprints.PlannedLevel`) y dejar que los taludes se recalculen. No he podido construir un fallo sin ejecutar.

## Apuntado: necesita decisión del usuario
- **Las celdas del nodo son un círculo de 2 m** (`MaxRoadWidthMm / 2`). Con cruces anchos u oblicuos sobre un camino sin empezar, las franjas o los taludes se pisan fuera de él (dos de 4 m a 90°: esquinas a 2,8 m), y B se rechaza con `earthworks_rejected`, como admite CA-H114-6. Caminos, regla 6, dice que las celdas compartidas «en un nodo» no son solape, sin fijar hasta dónde llega el nodo. Estimado por geometría, sin ejecutar.
- **Destino**: preguntar al usuario (ampliar las celdas del nodo a las de la unión, o dejarlo así). Se hace visible en CA-H115-7 y en CA-H114-6.

## Para la principal
- El reclamo de `r691-079b` sobre `RoadPlanEvaluator.cs` se puede ceder a la 114.
- Al integrar: filas 114 a 120 en la épica, J2 y J5 en `hallazgos-abiertos.md`, TD-508 a «Lista (historia 120)» en `deuda-tecnica.md` y `epics/caminos.md`, que dice que levantar la D78 no tiene historia.
