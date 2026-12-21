# Historia 072: La rampa de unión respeta la pendiente máxima del tipo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (comprobar el caso mínimo primero)
> **Capa**: Simulación + Presentación (razón nueva y su texto)
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: deuda TD-494 (caminos 010b-1), descartada de la 061 por la previa r528 (m3): necesita una razón de rechazo nueva con su texto en `data/locale/` y pasa de 5 archivos. La pendiente de la rampa de unión no se comprueba contra el máximo del tipo: en terreno muy curvo un plano construible puede tener una rampa demasiado empinada.
**Qué hace**: el evaluador rechaza el plano (razón nueva, p. ej. `ramp_slope`) si la rampa de una unión supera la pendiente máxima del tipo; el texto sale en inglés y español.
**Premisa a verificar (lección de la 060)**: un test con terreno muy curvo debe dar en `main` un plano construible con rampa que supera el máximo. Si no se da, se descarta con el motivo escrito. El máximo viene de `data/`, no del código.

## Criterios de aceptación
- [ ] CA-H072-1: terreno muy curvo con rampa de unión sobre el máximo del tipo → `NotBuildable` con la razón nueva (fallo inicial: construible).
- [ ] CA-H072-2: una rampa dentro del máximo no cambia; frontera en los dos lados.
- [ ] CA-H072-3: la razón nueva tiene clave en `ReasonKeys` y texto en `data/locale/en/tools.po` y `es/tools.po` (el test que recorre todas las razones contra `ReasonKeys` sigue en verde).
- [ ] CA-H072-4: hash del día 1 sin cambios (`b8dd4e089ab7259d` a las 12:00).

## Archivos
Producción (a recontar contra `main`, ≤ 5): `src/Simulation/Roads/RoadPlanRamps.cs`, `src/Simulation/Roads/RoadPlanReasons.cs`, `src/Simulation/Roads/RoadPlanEvaluator.cs`, `src/Presentation/Tools/PlanMarkModel.cs` (`ReasonKeys`). Datos aparte: `data/locale/en/tools.po` y `data/locale/es/tools.po`.

## Fuera de alcance
Cambiar el máximo de pendiente de cada tipo (es de `data/`, otra decisión).

## Dependencias
- Depende de: 061 integrada (mismo `RoadPlanRamps.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
