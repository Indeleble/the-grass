# Historia 104: Las horas de preparar acopios no frenan la confirmación de una zanja

> **Épica**: herramientas-de-trazado
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Origen**: hallazgo 1 de la previa de la 093b (`production/informes/revisiones/previa-r738-terreno-093b.md`)
> **Especificación**: `interfaz/herramientas-de-trazado`, regla 4 (las existencias y el sitio en acopios no frenan la confirmación)
> **ADR**: ADR-0016

## Decisión del usuario (2026-12-24)
Las horas de preparar acopios salen de la comparación al confirmar («Sacarlas»). Pueden variar respecto a lo visto sin pedir otra confirmación.

## Criterios de aceptación
- [ ] CA-H104-1: si entre la vista y la confirmación cambia solo el sitio libre en los acopios (y con él las horas de prepararlos), la zanja se confirma.
- [ ] CA-H104-2: si cambia el resto del trabajo, la huella o los volúmenes, se sigue pidiendo otra confirmación.
- [ ] CA-H104-3: el trabajo que se enseña al jugador sigue incluyendo la preparación.

## Archivos
Producción: ≤ 3 (`src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs` y el punto de `src/Presentation/Tools/` que compara los costes). Recontar contra `main`.

## Dependencias
093b (integrada). Después de la cadena r747, que reclama los tests de `Presentation.Tests/Tools`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
