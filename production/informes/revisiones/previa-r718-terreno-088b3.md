# Previa de r718-terreno-088b3 (historia 088b3)

Revisión de solo lectura de `git diff main...sesion/r718-terreno-088b3` (8 archivos: 2 `.po`, `TerrainRejectionTexts.cs`, `TrenchMarks.cs`, sus tests, `ArchitectureTests.cs` y la ficha). Sin `dotnet`: se da por buena la batería que cita la ficha.

Filtro sin modelo: `tools/comprobar-premisas.ps1` → sin hallazgos (sin Godot en Simulation, sin DateTime ni Random).

## Lo comprobado
- Las 13 claves de `TerrainRejectionTexts` existen en `en` y `es` y son literales. Los ids cubren los 10 códigos de la orden, los 2 del evaluador y `wall_too_low`.
- `CellOutline.Walk` gira hacia el interior en los cruces por esquina, así que cada isla conserva su anillo. Los agujeros salen con área ≤ 0 y se descartan, como dice la `[PREGUNTA: aplicada la recomendada]`. `PieceSetBuilder.BorderOf` descarta correctamente las aristas compartidas.
- `claimed.Add` deduplica las celdas entre trazos de forma determinista (orden de trazo). No hay números de diseño: solo `CellSizeMm`, que es una constante de la malla.
- `ArchitectureTests.cs`: solo se añade `CellIndex` a las permitidas, y es un índice plano. Es aceptable. La deuda TD-368 está anotada en la ficha.

## Hallazgos
1. **Menor** — `TrenchMarks.cs:~96`: `reason.Code` pasa a `TerrainRejectionTexts.Of(...)`, pero los parámetros de `PlanReason` se descartan. Para `segment_not_excavated`, el `.po` espera `{surface, number}`, que `TextKey` sin argumentos no puede rellenar.
   - Escenario: un tramo sin excavar, con `PlanReason(SegmentNotExcavated, surfaceM2)`. Si el renderizado deja el marcador sin sustituir, el jugador lee «Tramo sin excavar ({surface, number} m²)».
   - Arreglo, en la rama: pasar los parámetros al texto, o quitar el `{surface}` del `.po` hasta que 088c lo cablee. Si los motivos de los caminos con parámetros ya tienen este mismo límite, anotarlo y descartarlo con el motivo escrito.
   - No he podido confirmar si el renderizado de `TextKey` admite argumentos (sin ejecutar). Se deja como menor, a verificar por el autor.
2. **Menor** — `TrenchMarks.cs:~34`: `last.Plan.Equals(plan)` depende de la igualdad de `TerraformingPlan`. Con `ImmutableArray`, esa igualdad es por referencia del array, así que el caché solo acierta si se reutiliza el mismo plan. No hay error, pero la promesa «no pide el mesh otra vez» se cumple solo con la misma instancia. Conviene dejar un test o un comentario que lo diga.

Sin hallazgos serios ni medios. Los dos menores se corrigen o se descartan con el motivo escrito en la rama antes de integrar (regla 2 de «Revisión independiente antes de integrar»).

## Repaso
Solo cambió la ficha (e3db068a). Hallazgo 1 descartado con motivo válido: `TextKey` sin argumentos por diseño, el `.po` lo exige un test y la 088c pasa `PlanReason.Parameters`. Hallazgo 2 descartado: `TerraformingPlan.Equals` (`World/Terraforming/TerraformingPlan.cs:49-57`) compara trazos por elemento y `WhileNothingChanges_ThePiecesAreTheSameInstance` lo cubre.

Veredicto: APROBADA
Hallazgos abiertos: 0
