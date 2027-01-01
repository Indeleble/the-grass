# Historia 058a: No se traza una acequia sobre un acopio

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), arreglo de la revisión de módulo
> **Arreglo de**: modulo-obras-hidraulicas-2027-01-01.md, M4 (medio)
> **Estado**: Bloqueada (nota en la regla 3 de obras hidráulicas, pendiente de aprobación)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
La otra mitad de la [058](historia-058-no-hay-acopio-sobre-una-acequia.md), decidida por el usuario el 2027-01-01.
**Especificación**: `agua/obras-hidraulicas`, regla 3.
**ADR**: ADR-0020 (aprobado).
**Ensamblados**: Simulation

## Criterios de aceptación
- [ ] Un trazo que pasa por una celda con acopio no es construible, y la vista previa dice por qué. Test antes.
- [ ] El comando lo rechaza igual que la vista previa.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/HydraulicWorks/DitchFaceUse.cs
- src/Simulation/Preview/DitchPlanEvaluator.cs
- data/locale/en/ (texto del motivo)
- data/locale/es/ (texto del motivo)

## Qué cambia en el hash, la huella y el soak
Puede cambiar el hash: hash con río; soak si cambia.

## Dependencias
- Depende de: 057 (comparte `DitchPlanEvaluator.cs`).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
