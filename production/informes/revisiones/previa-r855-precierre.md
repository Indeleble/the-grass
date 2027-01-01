# Revisión previa de r855-precierre (2026-12-26, pasada completa de r857)

Diff `main...sesion/r855-precierre` (`0b69f4e6`): casillas de 033, 036, 088b3 y 119, el informe `precierre-2026-12-26.md` y tres archivos de test. Sin `dotnet`: se han leído tests, código, fichas e historial; que los tests pasan no está comprobado aquí.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Sustituye a la pasada anterior (`ee73fb02`): sus dos deudas de 088b3 están pagadas.

## Casillas marcadas
| Ficha | Marcadas | Resultado |
|---|---|---|
| 033 | CA-1, CA-3 | Los tests citados existen y comprueban el criterio; un fallo de `TooSteep` llega como no construible (`RoadPlanEvaluator.cs:235-245`). |
| 036 | CA-1, CA-2 | Correcto, en plano y en red; CA-2 es el caso `(0, 0)`. |
| 088b3 | 6 | Correctas. Las claves cubren los códigos 1-11, con `wall_too_low`; `{surface, number}` se exige en `en` y `es`; dos trazos comprueban clase, textos y metros de cada marca. |
| 119 | CA-2 a CA-5 | Correcto. En CA-4, la parte que se quita está terminada (desmantelada); lo cancelado lo cubre el caso del camino entero. |

Las desmarcadas coinciden con el informe.

## Tests cambiados
- `TerrainRejectionTextsTests.cs:80` y `TrenchMarksTests.cs:250`: aserciones nuevas sobre producción sin cambios.
- `PlanTriangulationSpeedTests.cs:189`: el mínimo de 30 ejecuciones alternadas sigue midiendo el crecimiento por vértice (un coste cuadrático también sube el mínimo), con el mismo tope de 1,5. No quedan usos de `MedianMs` ni `Runs`.

## Muestra de cinco filas LIMPIA (distintas de las de la pasada anterior)
| Fila | Tests | Test antes | Previa |
|---|---|---|---|
| montaje 042 | `AbsentPortsTests` existe (refactor, sin test nuevo); `AbsentPorts.cs` tiene 126 líneas | N/A | r838: APROBADA, 0 |
| publicación 021 | existen | `ec32c36d` antes de `b000eb3a` | r844: APROBADA, 0 |
| terraformación 047 | existen | `521d6204` antes de `0df5fa14` | r825: APROBADA, 0 |
| vegetación 027 | existen | `135a8cef` antes de `534f4c10` | r830: APROBADA, 0 |
| hidrología 050 | existen | `bbe63091` antes de `131e11f9` | r401: APROBADA, 0 |

## Apuntado y que no se puede cerrar ahora
- 119 CA-1 en terreno ondulado: historia 115 (CA-H115-8).
- 033 (excepción de TDD) y 088b3 (criterios de celdas sustituidos por la 098): decisión del usuario.
- Vegetación 029: soak de 10 días y línea base, con el OK del usuario.
