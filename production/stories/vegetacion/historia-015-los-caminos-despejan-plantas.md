# Historia 015: Un camino despeja las plantas de su huella

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a terraformación 024 (dónde cae lo que da una planta)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-015-los-caminos-despejan-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 21
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-21
**Requisitos**: TR-terra-006
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos.
**Versión del ADR**: 0029 = 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `IRoadPlants.RemoveUnder` retira las plantas de la superficie del tramo y devuelve cuántas; lo que dan va al mismo destino que en terraformación 024.
- [ ] Con un tramo sin plantas devuelve 0 y el hash no cambia.
- [ ] `AbsentRoadPlants` deja de usarse en la raíz y `vegetation` sale de los sistemas ausentes si no le queda otro neutro.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/RoadPlantClearing.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionPorts.cs
- Test: tests/Simulation.Tests/Vegetation/RoadPlantClearingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 014; terraformación 024.
- Desbloquea: ninguna.
- Conflictos: `SessionPorts.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
