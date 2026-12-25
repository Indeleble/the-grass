# Historia 030: Medir el coste de las uniones (solape y muestreo de arcos)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Lista (2026-12-25)
> **Capa**: Base
> **Tipo**: Integración (medición; sin cambio de comportamiento)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r804: TD-214 y TD-244, de la previa r805 de herramientas 098)

## Contexto
**Deuda**: TD-214 (el límite de ángulo muestrea los arcos sin necesitarlo) y TD-244 (la comprobación de solape de `JunctionOverlap` compara todas las aristas entre sí en cada unión, sin medir en el fantasma). El disparador de TD-244, la herramienta de caminos, ya se cumple.
**Requisitos**: presupuesto del fantasma (2 ms) de la especificación `interfaz/herramientas-de-trazado`.
**ADR**: ADR-0016 (aprobado), D4.
**Ensamblados**: tests de Simulation; si la medida pide arreglo, otra historia.

## Criterios de aceptación
- [ ] Un test lento (`[Trait("Category", "Slow")]`) o `/perf-profile` mide, con semilla fija, el tiempo de `JunctionOverlap.IsPartition` y del muestreo de arcos al construir las uniones que evalúa un fantasma: casos de 2, 4 y el máximo de ramas, rectas y curvas.
- [ ] La medida se toma con la máquina en reposo y queda en `## Evidencias` (media y peor caso), comparada con los 2 ms del fantasma.
- [ ] Veredicto escrito para TD-214 y para TD-244: se cierra con el motivo o se escribe la historia de arreglo (≤ 5 archivos).

## Archivos
Producción: 0. Tests: `tests/Simulation.Tests/Geometry/JunctionCostTests.cs`.

## Fuera de alcance
- Cambiar el algoritmo de solape o el muestreo.
- Las tablas de la épica y del registro de deuda: las actualiza la principal.

## Dependencias
En serie con `r691-079b` si sigue sin integrar (cambia la construcción de uniones que se mide).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
