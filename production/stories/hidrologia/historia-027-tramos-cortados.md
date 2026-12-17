# Historia 027: Tramos del cauce cortados

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/hidrologia-027-tramos-cortados
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), «Estados y transiciones» (cauce)
**Pruebas**: `pruebas.md` (en borrador), CA-20a, CA-20b, CA-20f, CA-18g
**Requisitos**: TR-agua-021
**ADR**: ADR-0001 — Método del agua (aprobado)
**Resumen del ADR**: los estados se leen de la lámina publicada, nunca del solver.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: mismos tramos que el acuífero.
- Prohibido: avisar de un corte.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-20a y CA-20b: cortado con una racha ≥ `longitud_corte_min_m` de secciones enteras sin agua; punto de corte aguas arriba.
- [ ] CA-20f: tramos fijos; una racha que cruza el límite corta los dos, con un solo punto.
- [ ] CA-18g: los datos para avisos no incluyen tramos cortados.

## Notas de implementación
- Las secciones (celdas de orilla a orilla por punto de la línea central) llegan como argumento.
- Manifiesto 2026-12-12b (ADR-0029 D3, D4): si la evaluación entra como proceso nuevo o con una arista nueva, la registra la raíz y se actualiza la lista dorada de orden.

## Fuera de alcance
- La capa de la interfaz.

## Archivos
- src/Simulation/Water/RiverReachStates.cs
- src/Simulation/Water/WaterProcesses.cs
- tests/Simulation.Tests/Water/RiverReachStatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-023-acuifero-y-descarga.md; historia-025-estados-diarios-por-celda.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
