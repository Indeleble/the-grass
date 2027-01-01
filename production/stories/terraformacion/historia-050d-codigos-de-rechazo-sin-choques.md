# Historia 050d: Los códigos de rechazo de terraformación, sin choques

> **Épica**: terraformacion · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: XS
> **Rama**: `sesion/r806-terraformacion-050`
> **Origen**: hallazgos 1 y 2 de la previa r807 de la 050
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 8 y 9 · **ADR**: ADR-0016 (aprobado)

## Problema
La consulta de extracción responde con motivos de `ExtractionRejections` y de `WorkOrderRejections`, que compartían los códigos 11 (ya en `main`) y 12. Los tests de textos no avisaban de un motivo nuevo sin texto.

## Criterios de aceptación
- [x] CA-H050d-1: dos motivos que se pueden leer juntos no comparten código; una familia nueva queda incluida sin tocar el test. Un motivo de extracción no tiene id de encargo. — `ReasonsReadTogether_HaveDifferentCodes`, `AFamilyThatAnswersAlone_DoesNotRepeatACode`, `AReasonOfExtraction_HasNoIdOfAWorkOrder`.
- [x] CA-H050d-2: cada motivo de `WorkOrderRejections` tiene texto propio, salvo `malformed_order`, que da el general. — `EveryReasonOfTheOrder_HasAnId`, `EveryId_HasADifferentKeyThatIsNotTheGeneralOne`, `AMalformedOrder_HasTheGeneralText`.

## Archivos
Producción: 2.
- `src/Simulation/World/Terraforming/ExtractCell.cs` (códigos 201 a 203)
- `src/Presentation/Tools/TerrainRejectionTexts.cs` (solo el comentario)

## Guardado y hash
`terraforming.extract_cell` solo lo emite el sistema y el registro guardado es el de las órdenes del jugador: ningún guardado lleva los códigos 11 a 13 de extracción. Los de `WorkOrderRejections`, que sí se guardan, no cambian.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~TerrainRejectionCodesTests"`:
```
ReasonsReadTogether_HaveDifferentCodes: Assert.Empty() Failure
  Collection: ["11: ExtractionRejections.UnderWater, WorkOrderReje"..., "12: ExtractionRejections.NoDepth, WorkOrderRejecti"...]
AReasonOfExtraction_HasNoIdOfAWorkOrder: 11 -> Actual: "wall_too_low"; 12 -> Actual: "malformed_order"
```
Los de textos (CA-H050d-2) pasan desde que se escriben: fijan lo que ya había, para que un motivo nuevo sin texto falle.

**Verde final**: rápidas de la solución (`dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`), 12.039 pasan (2.452 de presentación y 9.587 de simulación), 0 fallan, 1 omitido. Lentas de `World.Terraforming`: 1 pasa. `dotnet format` (`whitespace` y `style`) limpio en lo tocado. SimCli `--seed 1`, día 1 12:00: `85950f9b58720786`, sin cambios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- Se renumera la extracción y no `wall_too_low`: su código sí puede estar guardado.
- Cancelar, segmento y acopios responden solo a sus órdenes y siguen numerando desde 1 (los de acopios se guardan); el test los nombra como excepción.

## Revisión de código
Autorrevisión (2026-12-25): los códigos de extracción solo se usan por nombre (`CellExtractionQuery`, `ExtractCellHandler`) y ningún test ni texto los fijaba por número. Falta el repaso del revisor.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
