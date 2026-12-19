# Historia 041: La parte ajustada se ve con su forma original y su motivo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 039 y 040)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`. Con la 039 la herramienta abre los quiebros al radio mínimo; la regla pide que «lo muestra», y hoy el ajuste del trazo no llega a la vista: el evaluador no sabe qué arcos puso la herramienta (`PlanMarkModel.MarkOf`, `src/Presentation/Tools/PlanMarkModel.cs:117-137`, solo usa las clases de la evaluación).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 «Ajustada: se dibuja sobre la forma original del jugador, que queda como silueta discontinua, con una etiqueta que dice qué se ha ajustado y por qué» y Requisitos visuales «Validez sin depender del color»; `logistica/caminos` (aprobada), regla 2 «Radio mínimo» («la herramienta la abre hasta ese radio y lo muestra»).
**ADR**: ADR-0016 (aprobado) D3 (la parte queda marcada «ajustado»); ADR-0027 (aprobado): textos en `data/locale`.
**Ensamblado**: Presentation y Game · **APIs de Godot**: `ImmediateMesh` (líneas)

## Criterios de aceptación
- [ ] CA-H041-1: una parte que la 039 marca como ajustada sale en `PlanMarkModel` con clase «Ajustada» (o la más grave si la evaluación da otra peor: regla 3) y con el motivo `tools.reason.rounded_corner`, aunque la evaluación la dé construible. Test antes que la implementación.
- [ ] CA-H041-2: la marca lleva la polilínea original del jugador (los clics), y `PlanDrawing` la dibuja como silueta discontinua sobre la pieza ajustada.
- [ ] CA-H041-3: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen `tools.reason.rounded_corner` («Corner opened to the minimum radius» / «Esquina abierta al radio mínimo»); el validador de idiomas sigue en verde.
- [ ] CA-H041-4 (captura, la revisa el usuario): un trazo con un quiebro de 90° y otro de 45°, con la semilla anotada.

**Qué debe mirar el usuario en la captura**: que se entiende sin color que la esquina se ha cambiado (silueta discontinua de la esquina que dibujó, curva encima) y que la etiqueta dice por qué.

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Presentation/Tools/PlanMarkModel.cs (clase y motivo del ajuste; polilínea original)
- src/Game/Tools/PlanDrawing.cs (silueta discontinua)
- data/locale/en/tools.po
- data/locale/es/tools.po

## Dependencias
- Depende de: 039 y 040. En serie por `data/locale/*/tools.po` con 017b, 018a-2, 018b-2, 020, 021b-2 y 044.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
