# Revisión previa de `sesion/r856-fichas` (r858, 2026-12-26; pasada completa tras `21300c11`)

Solo lectura, sin `dotnet`. `git diff main...sesion/r856-fichas`, contrastado con el código de `42b37fe0`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos anteriores: cerrados
- 1 (medio): la 038 deja fuera las dos formas `factor * Sin / Cos` y la de `Content` pasa a la 038b.
- 2 (menor): la 106 dice qué parte de TD-368 cubre y qué queda abierto.
- 3 (menor): la fila P63-1 apunta ya a herramientas 106, `Abierto (Lista)` (`21300c11`).

## Fichas (archivos y criterios)
Caben en 5 archivos y sus criterios son comprobables:
- comandos 021 (1; `CanonicalWriter.Reset` ya existe), rejilla 014 (2 o 3), generación 038 (4) y 038b (2).
- herramientas 075 (4), 083 (4 como máximo), 085 (3), 106 (4), 117 (2).

Las filas de la épica de herramientas quedan apuntadas en `hallazgos-abiertos.md` hasta que `r847` la libere.

## Muestra de hallazgos cerrados: todos con prueba en el repositorio
| Cierre | Comprobado |
|---|---|
| r295 6, 7, 8 y 10 | render 032, 033 y 034 `Hecha` |
| r295 13; r363 6 y 10 | render 036 `Implementada`, CA-H036-1, 2, R1 y R2 marcados |
| r294 2 (réplica) | CA-H018b1-5 marcado; test en `RoadToolFeedTests.cs:69` |
| r294 7 | `RoadNetworkPublisher.cs:42-46` |
| r322 16 | `RegionMirror.cs:97-110` |
| 104 (acopios en la zanja) | `TerrainPlanController.cs:392-397` |
| r730 (recoger antes de declarar; talud) | `RoadToolFeed.cs:104-112`; `RoadPlanController.cs:81` |
| Conversión a `PlanSummary`; subherramientas | `RoadToolFeed.cs:187`; `ToolPanel.cs:193` |
| r357 m1; P72-1; r363 7 | TD-466, 468, 477, 480, 496, 519 y 530 `Cerrada` |
| r436 m1 | `docs/40-decisiones/adr-0027-traduccion.md:128` |
| H5, H6 y H7 | las cuatro épicas existen |
