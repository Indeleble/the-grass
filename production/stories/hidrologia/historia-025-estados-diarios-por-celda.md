# Historia 025: Estados diarios por celda

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-025-estados-diarios
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), «Estados y transiciones»
**Pruebas**: `pruebas.md` (en borrador), CA-08c, CA-08d, CA-20d, CA-20e, CA-34
**Requisitos**: TR-agua-021
**ADR**: ADR-0002 — Bucle y determinismo (aprobado), D5; ADR-0001 D5
**Resumen del ADR**: los estados del día d se evalúan como paso diario diferido en el paso R del día d + 1, con la foto del último paso de d.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paso diario diferido declarado.
- Prohibido: evaluar con el agua que deja el paso diario.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-08c: 0,049, 0,05 y 0,051 m dan Seco o Húmedo, Con agua y Con agua.
- [ ] CA-08d y CA-34: se evalúa con la foto y la fecha del anuncio del día d, R pasos después.
- [ ] CA-20d y CA-20e: contador de días sin lámina y franja de 10 días de juego con factor 1 y 6,0875.

## Notas de implementación
- Un estado por celda: primero que se cumple de Inundado (historia 026), Con agua, Húmedo, Seco. La humedad llega como argumento mientras no haya foto de H.

## Fuera de alcance
- 026: Inundado. 027: tramos cortados.

## Archivos
- src/Simulation/Water/CellWaterStates.cs
- src/Simulation/Water/WaterProcesses.cs
- tests/Simulation.Tests/Water/CellWaterStatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-011-datos-de-hidrologia.md; historia-015-procesos-del-paso-y-hash.md; production/stories/bucle-y-hash/historia-009-pasos-diarios-y-diferidos.md
- Desbloquea: historias 026 y 027 de esta épica; production/stories/recursos-y-materiales/historia-014-montones-bajo-agua.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
