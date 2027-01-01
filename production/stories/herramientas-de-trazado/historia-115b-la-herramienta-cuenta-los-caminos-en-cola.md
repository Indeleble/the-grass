# Historia 115b: La herramienta de caminos cuenta los planos en cola

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (115a)
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partición de la [115](historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md) (2027-01-01)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 8; `partida/tiempo` (aprobada), regla 8 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D7 y D8
> **Cambia la simulación**: no
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Ver la 115. Con los lectores de la [115a](historia-115a-los-lectores-cuentan-los-caminos-en-cola.md), la herramienta consulta y revalida contando los planos en cola.

## Criterios de aceptación
Tests antes que la implementación. El texto completo está en la 115.
- [ ] CA-H115-1: en pausa, A y B que se cruzan se aplican los dos al reanudar, en el mismo paso. (Hoy B vuelve con `ResultChanged`.)
- [ ] CA-H115-4: retirar A con B en cola; B conserva su sitio, se rechaza sin cambiar el estado y su plano vuelve. Si no toca A, se aplica.
- [ ] CA-H115-5: el plano en curso se vuelve a consultar cuando cambia `QueuedVersion`.
- [ ] CA-H115-6: el trabajo añadido va en el hilo de la consulta; los trozos de los planos en cola entran en la región declarada.
- [ ] CA-H115-7: F3 de `tests/visual/flujos-mcp.md` jugado con el MCP: los dos caminos se construyen. Captura para el usuario.

## Archivos (3 de producción)
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/PlanConfirmation.cs
- src/Presentation/Tools/PlanQuery.cs

## Dependencias
- Depende de: 115a. La render 023c y la 116 están hechas.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
