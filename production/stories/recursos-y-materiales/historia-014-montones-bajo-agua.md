# Historia 014: Montones bajo agua y recogibilidad con histéresis

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Bloqueada — el agua (épica de Núcleo sin crear) para leer la lámina de una celda
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/recursos-y-materiales-014-montones-bajo-agua
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 9 y Casos límite (montones con agua)
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-21, CA-21c
**Requisitos**: TR-recur-001
**ADR**: ADR-0002 (D5, aprobado); ADR-0010 (D10); ADR-0001 (aprobado)
**Resumen del ADR**: los procesos leen la lámina publicada a la simulación con su retardo, nunca el solver directamente.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: valores de `data/` (`profundidad_visible_min_m`, `histeresis_bajo_agua_m`).
- Prohibido: el montón cambia el agua o el agua lo mueve (MVP).
- Límite: —

## Criterios de aceptación
- [ ] CA-21: secuencia de láminas 0; mín + hist; mín + hist/2; mín − ε; mín + hist/2 desde seco: recogible sí, no, no, sí, sí; a mín exacto sigue no; dejar algo en un montón no recogible se rechaza.
- [ ] CA-21c: 100 días bajo agua: sigue igual y F4 cuadra.
- [ ] Determinismo: el estado «bajo agua» entra en hash y guardado.
- [ ] Rendimiento: solo celdas con montón.

## Notas de implementación
- En los tests, lámina inyectada.

## Fuera de alcance
- Arrastre por el agua.

## Archivos
- src/Simulation/Resources/PileWaterState.cs
- src/Simulation/Resources/LoosePiles.cs
- tests/Simulation.Tests/Recursos/SubmergedPileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: épica del agua; production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md
- Desbloquea: transporte

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
