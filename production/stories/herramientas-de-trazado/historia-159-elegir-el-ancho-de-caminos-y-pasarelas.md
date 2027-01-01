# Historia 159: Elegir el ancho de caminos y pasarelas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la 158)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: usuario, 2026-12-28. Hoy se traza siempre con el ancho mínimo del tipo (`PlanCut.AssemblerOf`).
> **Especificación**: `logistica/caminos` (aprobada) · **ADR**: ADR-0016 (aprobado)

## Criterios de aceptación
- [ ] Caminos y pasarelas ofrecen el ancho en el panel y con las teclas de ancho, entre el mínimo y el máximo de su tipo en `data/`.
- [ ] Cambiarlo solo afecta a lo que se dibuja después (como en la zanja, herramientas 100). Deshacer y rehacer conservan el ancho de cada trazo. Test antes.
- [ ] La vista previa, la confirmación y las piezas usan el ancho de cada trazo.
- [ ] Captura (la revisa el usuario).

## Archivos
Se cuentan contra el código al desbloquearla.

## Dependencias
158. Comparte `RoadPlanAssembler.cs` con 156.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
