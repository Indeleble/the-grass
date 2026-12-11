# Historia 013: Entrada y salida por los bordes

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-013-entrada-y-salida
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), reglas 2 y 13
**Pruebas**: `pruebas.md` (en borrador), CA-16b, CA-16c, CA-02b (superficie)
**Requisitos**: TR-agua-001
**ADR**: ADR-0001 — Método del agua (aprobado), D4
**Resumen del ADR**: balance exacto en enteros; las entradas de cada paso llegan en orden estable.
**Versión del ADR**: 2026-11-29
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo que entra y lo que sale se cuenta en enteros.
- Prohibido: que salga agua por una celda que no es de salida.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] El volumen de F1 de cada paso se reparte a partes iguales entre las celdas de entrada, con el resto guardado.
- [ ] CA-16c: una entrada tapada por un muro o un relleno recibe el mismo volumen, sobre su superficie.
- [ ] CA-16b: por las celdas de salida el agua sale sin remansarse; la celda de borde de ladera no suelta nada.
- [ ] El resumen lleva lo que entró y lo que salió, y el balance cierra exacto.

## Notas de implementación
- Las celdas de entrada y salida llegan como argumento (las dará el mapa estático de generación).
- La condición de borde de salida se toma del prototipo (gradiente normal); si no la tiene, se consulta.

## Fuera de alcance
- El mapa estático (generación 015).

## Archivos
- src/Simulation/Water/RiverBoundary.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterStepInput.cs
- tests/Simulation.Tests/Water/RiverBoundaryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-004-gemela-nucleo-de-superficie.md; historia-007-cotas-editadas-y-obstaculos.md; historia-012-caudal-de-entrada-y-pico.md
- Desbloquea: historia 028 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
