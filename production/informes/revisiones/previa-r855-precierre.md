# Revisión previa de r855-precierre (2026-12-26)

Diff `main...sesion/r855-precierre` (`2404c289`): casillas de 033, 036, 088b3 y 119, y el informe `precierre-2026-12-26.md`. Sin `dotnet`: se han leído tests, código e historial, no se ha ejecutado nada.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

## Hallazgo
**M1 (menor). 088b3, casilla «Una `PlanMark` por trazo» marcada sin test que compruebe el «por trazo».**
- El test citado, `AMarkPerStroke_CarriesItsClassItsMetresAndTheKeysOfItsReasons` (`tests/Presentation.Tests/Tools/TrenchMarksTests.cs:238-247`), usa un solo trazo y hace `Assert.Single` sobre las marcas.
- Los tests de dos trazos (`:206-223`) solo miran `Pieces`, nunca `Marks`.
- Escenario: si `TrenchMarks.Build` (`src/Presentation/Tools/TrenchMarks.cs:62-75`) emitiera una sola marca, o diera a todas la clase y los textos de la primera parte, el test citado seguiría en verde. El código de hoy es correcto.
- Arreglo en la rama: en `TheClassOfAPiece_IsThatOfItsStrokeAndAWarningDoesNotChangeIt`, comprobar también las dos `Marks` (clase y textos de cada una) y citarlo en la ficha. La otra salida es desmarcar la casilla y decir por qué.

## Casillas comprobadas
| Ficha | Marcadas | Resultado |
|---|---|---|
| 033 | CA-1, CA-3 | Los tests existen y comprueban el criterio. |
| 036 | CA-1, CA-2 | Correcto. El radio solo decide si hay giro suave (`RoadPlanJunctions.cs:305-313`), que es lo que mira `IsCurveNode`, en plano y en red. CA-2 se apoya en el caso `(0, 0)` y en la batería anterior. |
| 088b3 | 6 | Cinco correctas; la de las marcas, M1. El parámetro de «sin excavar» está en los dos `.po`. |
| 119 | CA-2 a CA-5 | Correcto: tres partes, dos huellas (llano y ondulado), hash sin cambios al rechazar. |

Las casillas sin marcar (033 CA-2, 088b3 las tres de celdas, 119 CA-1) coinciden con lo que explica el informe.

## Muestra de cinco filas LIMPIA
| Historia | Comprobado | Resultado |
|---|---|---|
| hidrología 057 | Tests `BytesOfFrames_*` en `StepClockTests.cs`; test antes (`4ae458b5` antes de `0b2bcfd2`); previa r845 APROBADA, 0 | Correcta |
| terraformación 050c | Tests `Finished_*`, `WallPlan_*`, `WorkOrdersSavingTests`; test antes (`93620241`, `cbde2240`); previa r834 APROBADA, 0 | Correcta |
| herramientas 104 | Tests `Confirm_*`; test antes (`e8fe44f9`, `e64dc0ae`); previa r774 APROBADA, 0 | Correcta |
| vegetación 040 | Tests citados (muestra); test antes (`1a817360`, `593abfdf`); previa r822 APROBADA, 0 | Correcta |
| montaje 041 | `SessionWorldSystems` y `SubstratesOf` en un sitio; `ProcessOrderGoldenTests` existe; previa r838 APROBADA, 0 | Correcta |

Las cinco tienen `## Revisión de código`. El recuento del informe (28 filas, 24 LIMPIA y 4 NO) cuadra.

## Deuda solucionable pendiente
M1. No hay nada más apuntado por esta revisión.
