# Historia 104: Las horas de preparar acopios no frenan la confirmación de una zanja

> **Épica**: herramientas-de-trazado
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Origen**: hallazgo 1 de la previa de la 093b (`production/informes/revisiones/previa-r738-terreno-093b.md`)
> **Especificación**: `interfaz/herramientas-de-trazado`, regla 4 (las existencias y el sitio en acopios no frenan la confirmación)
> **ADR**: ADR-0016

## Decisión del usuario (2026-12-24)
Las horas de preparar acopios salen de la comparación al confirmar («Sacarlas»). Pueden variar respecto a lo visto sin pedir otra confirmación.

## Criterios de aceptación
- [x] CA-H104-1: si entre la vista y la confirmación cambia solo el sitio libre en los acopios (y con él las horas de prepararlos), la zanja se confirma.
- [x] CA-H104-2: si cambia el resto del trabajo, la huella o los volúmenes, se sigue pidiendo otra confirmación.
- [x] CA-H104-3: el trabajo que se enseña al jugador sigue incluyendo la preparación.

## Qué hay hoy
`WorkOrderFingerprint` **ya** excluye la preparación de acopios (`WorkOrderFingerprint.cs:29`); quien frena es `TerrainConfirmation.Settle`, que compara `Fingerprint()`, con el total de trabajo (preparación incluida). Con la 105 compara además `OrderFingerprint`, que cubre trabajo, huella, volúmenes y muros: aquí se dejan de comparar los totales de coste y quedan las partes (clase y códigos) y la huella de la orden. La simulación no cambia.

## Archivos
Producción: 1 (`src/Presentation/Tools/TerrainPlanController.cs`). Tests: `TerrainPlanControllerTests.cs`.

## Dependencias
093b (integrada) y 105. En serie con la 096 (mismo archivo).

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~TerrainPlanControllerTests"`: 3 fallan, 18 pasan; los dos tests de CA-H104-2 ya pasaban y quedan de guarda):
```
Confirm_WhenOnlyThePreparationOfStockpilesChanged_Sends(seenHours: 0, nowHours: 8)   Assert.Single() Failure: The collection was empty
Confirm_WhenOnlyThePreparationOfStockpilesChanged_Sends(seenHours: 8, nowHours: 16)  Assert.Single() Failure: The collection was empty
Confirm_WhenOnlyThePreparationOfStockpilesChanged_Sends(seenHours: 8, nowHours: 0)   Assert.Single() Failure: The collection was empty
```
**Verde final**: `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 2417 pasan, Simulation 9473 pasan y 1 omitido, 0 fallan; `dotnet build` sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos.

Tests por criterio: CA-H104-1 y 3 `Confirm_WhenOnlyThePreparationOfStockpilesChanged_Sends`; CA-H104-2 `Confirm_WhenTheRestOfTheWorkChanged_SendsNothing`, `Confirm_WhenOnlyAVolumeChanged_SendsNothing` y, para la huella, `Confirm_WhenOnlyTheOrderChanged_SendsNothing_AndSaysSo` (105).

**Decisiones propias**: ninguna aparte de la del usuario. Si solo cambia la orden (no una parte), el aviso de diferencia no señala ningún punto, como antes con una diferencia solo de coste.

## Revisión de código
Fecha: 2026-12-25 · Veredicto: APPROVED · Archivos: TerrainPlanController
Sin cambios obligatorios ni sugerencias.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobadas por el usuario el 2026-12-26; bateria completa 2026-12-26-bateria-b (PASS).
