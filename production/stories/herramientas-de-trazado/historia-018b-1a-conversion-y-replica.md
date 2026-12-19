# Historia 018b-1a: Conversión del resultado de la consulta y réplica sin copias dobles

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (corte de la 018b-1 decidido el 2026-12-19 tras el recuento real de la sesión r342: 8 archivos, más de 5)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 4 · **ADR**: ADR-0011, ADR-0016 (aprobados)
> **Origen**: nota de la 017b (conversión `PreviewResult → PlanSummary`), hallazgo 16 de la revisión r322 (copias dobles del trozo) y riesgo 7 del especialista (firma por referencia). Recuento con archivo:línea en la ficha 018b-1.

## Criterios de aceptación
- [ ] CA-H018b1a-1: `PlanSummary` y `CostLine` pasan de `Game` (`ToolPanel.cs`) a `src/Presentation/Tools/PlanSummary.cs`, con la conversión `PreviewResult → PlanSummary` (éxito, consulta fallida, costes por línea); `Game` solo importa el tipo movido.
- [ ] CA-H018b1a-2 (hallazgo 16): `RegionMirror.IsTooDeep` y `Take` copian el trozo una sola vez y `CaptureBuilder.Build` no reserva con `Where/ToArray` en cada llamada: test de asignaciones de `Build` (bytes acotados) y «demasiado profundo» evaluado una vez por trozo; el resultado de `Build` es idéntico al anterior.
- [ ] CA-H018b1a-3 (riesgo 7): test en `tests/Simulation.Tests` que fija que `RoadNetworkPublisher` y `EarthworksPublisher` devuelven el mismo objeto mientras no cambia nada, así que la firma por referencia no cambia en cada paso.
- [ ] CA-H018b1a-4: `ArchitectureTests` y `NoLiteralsInCodeTests` en verde; `ToolPanel` y las capturas de la 017b siguen mostrando lo mismo.

## Archivos
Producción: 4 (recontados contra `main` el 2026-12-19, sesión r342).
- src/Game/Tools/ToolPanel.cs (quita los dos tipos)
- src/Presentation/Tools/PlanSummary.cs (nuevo: tipos y conversión)
- src/Presentation/Tools/RegionMirror.cs
- src/Presentation/Tools/CaptureBuilder.cs
- Tests (no cuentan): tests/Presentation.Tests/Tools/*, tests/Simulation.Tests/Publication/SignatureStability*

## Fuera de alcance
La sesión en el valle (018b-1b), confirmar (018b-2).

## Evidencias
**Exigido**: test xUnit antes que la implementación (Lógica). Fallo inicial con aserción (firmas que compilan primero; para CA-2 y CA-3, que ya pueden pasar, obtenerlo mutando la producción y anotando la mutación).

## Dependencias
- Depende de: 017b, 031, 035 (en main). Desbloquea: 018b-1b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo tests de Simulation)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
