# Historia 046: El corte en roca cuesta como roca

> **Épica**: terraformacion · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-461
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 7 y F3 · **ADR**: ADR-0008, ADR-0009, ADR-0016 (aprobados), D8 de este último
> **Cambia la simulación**: sí; el hash solo cambia en las partidas con encargos que corten roca (la línea base del soak no tiene ninguno).

## Defecto comprobado en el código
- `World/Terraforming/WorkOrderValidation.cs:373-380` (`Definition`) declara todo corte como `SoilCut` («Every cut counts as earth»).
- `SegmentWork.RockCut` no se asigna nunca y `RockWork.Of` no tiene ningún llamador de producción.

## Criterios de aceptación
- [ ] CA-H046-1: un encargo que corta 1 m³ de roca masiva con `p` = 0,5 pide 25,2 h (factor 12, incremento 0,1, excavación 2 h/m³; ejemplo de F3). Hoy falla: pide las horas de tierra (`WorkOrderValidation.cs:373-380`).
- [ ] CA-H046-2: un corte que atraviesa tierra sobre roca reparte el volumen en tierra y roca, recorriendo la columna como `ApplySegmentHandler.TakeRockFromOutcrops`. Hoy falla: la parte de roca es 0.
- [ ] CA-H046-3: la profundidad de referencia es la base del afloramiento (`LiveOutcrops.BaseOf`) si la celda lo es; si no, la superficie inicial (`TerrainGrid.ReferenceSurface`, `TerrainGrid.cs:75`). Hoy falla: no se calcula.
- [ ] CA-H046-4: la vista previa y la confirmación dan el mismo trabajo y la misma `WorkOrderFingerprint` (que incluye `Work`, `WorkOrderFingerprint.cs:29`). Debe seguir en verde tras el cambio.
- [ ] CA-H046-5: la demolición de muros (`WallDemolition`, que usa `SegmentsOf`) sigue en verde.

## [PREGUNTA: aplicada la recomendada]
La profundidad de referencia entra por un puerto declarado junto a `WorkOrderValidation`, no ampliando `ITerrainReader`; lo implementan la captura y la partida.

## Puntos de la tanda que NO se sostienen (se quitan)
- **TD-457**: `SegmentOrder.Of` (`SegmentOrder.cs:27-41`) no tiene ningún llamador de producción (solo `EmptyingTests` y `SegmentPlanTests`); el ejecutor de validación emite todos los tramos pendientes. No es observable: lo paga la [049](historia-049-muro-sin-piedra-no-frena-los-cortes.md).
- **TD-482**: la cara de cada celda sale de la orientación (`Walls.cs:361`), que es correcto para muros en las 8 direcciones; lo oblicuo se evita al trazar. Es criterio de la herramienta de muros, [088d](../herramientas-de-trazado/historia-088d-muro-libre-para-embalsar.md).
- **TD-503**: el material de un muro demolido no se mueve: es una reserva que se libera en el sitio (`ApplySegmentHandler.Free` → `CommittedEarth.Return` → `Unreserve`), así que no crea un acopio nuevo.

## Archivos (5 de lógica)
`World/Terraforming/WorkOrderValidation.cs`, `Preview/CaptureEarthworksReader.cs`, `Preview/CaptureReaders.cs`, `Session/SessionRoads.cs` (donde se crean los lectores de captura, hacia la línea 84), `Session/SessionTerraforming.cs` (donde se crea la validación, hacia la línea 73); rutas bajo `src/Simulation/`. Además, sin contar como archivo de lógica, se corrige siempre el comentario de `World/Terraforming/WorkOrderFingerprint.cs:47` («counts every cut as earth»), que pasa a ser falso.

## Dependencias
Ninguna sin integrar para los tres primeros archivos; `SessionRoads.cs` no lo reclama r323 (reclama `SessionRoadGround`, `SessionPorts`, `AbsentPorts`, `GameSession`). Antes de la historia de obras.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
