# Revisión previa de r855-precierre (2026-12-26, pasada de r857)

Diff `main...sesion/r855-precierre` (`ee73fb02`): casillas de 033, 036, 088b3 y 119, y el informe `precierre-2026-12-26.md`. Sin `dotnet`: se han leído tests, código, fichas e historial; no se ha ejecutado nada.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 2

Las casillas y el informe son correctos. **La rama no se puede integrar todavía** por las dos deudas de abajo.

## Casillas marcadas
| Ficha | Marcadas | Resultado |
|---|---|---|
| 033 | CA-1, CA-3 | Los tests existen y comprueban el criterio; un fallo de `TooSteep` llega como no construible (`RoadPlanEvaluator.cs:235-245`). |
| 036 | CA-1, CA-2 | Correcto, en plano y en red (`RoadPlanJunctions.cs:305-309`). CA-2: caso `(0, 0)`. |
| 088b3 | 4 | Correctas. Las claves incluyen `wall_too_low` y `wall_too_high` (por reflexión sobre `WorkOrderRejections`). |
| 119 | CA-2 a CA-5 | Correcto. En CA-4, la parte que se quita es desmantelada, no cancelada. |

Las desmarcadas coinciden con el informe. M1 y M2 de las pasadas anteriores quedan cerrados como hallazgos: ninguna casilla afirma ya lo que su test no prueba.

## Muestra de cinco filas LIMPIA
Publicación 019, terraformación 050c, vegetación 040, herramientas 104 e hidrología 057: los tests citados existen, el commit `test` va antes que la implementación y la previa (r844, r834, r822, r774, r845) dice APROBADA con 0. **Correctas las cinco.**

## Deuda solucionable pendiente (088b3)
Las encontraron las revisiones anteriores; desmarcar la casilla lo deja escrito, pero no añade la prueba. La regla «Antes de integrar, todo lo solucionable» las cuenta aunque sean menores y el código de hoy sea correcto.
1. **Textos:** `TerrainRejectionTextsTests.cs:80` no exige el parámetro. Añadir `Assert.Contains("{surface, number}", text)`.
2. **Una marca por trazo:** `TrenchMarksTests.cs:238` usa un solo trazo. Añadir un test con dos trazos que mire la clase y los textos de cada `Mark`.

Las dos caben en esta rama (dos archivos de test), con `dotnet`; después se vuelven a marcar las dos casillas. La pasada anterior daba por buena la salida de desmarcar; esta no, para la deuda. Si la principal prefiere integrar solo las fichas, necesita el sí del usuario (`-SinRevision`).

## Apuntado y que no se puede cerrar ahora
- 119 CA-1 en terreno ondulado: historia 115 (CA-H115-8).
- 033 (excepción de TDD) y 088b3 (criterios de celdas sustituidos por la 098): decisión del usuario.
- Vegetación 029: soak de 10 días y línea base, con el OK del usuario.
