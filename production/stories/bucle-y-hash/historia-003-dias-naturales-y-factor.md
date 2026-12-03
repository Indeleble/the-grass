# Historia 003: Días naturales y factor de calendario exactos

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/bucle-y-hash-003-dias-naturales-y-factor
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 3 a 5 y F2
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-06, CA-09, CA-46, CA-48
**Requisitos**: TR-tiempo-002, TR-tiempo-005 (parte: los días naturales de cada anuncio)
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D1; ADR-0004 D3
**Resumen del ADR**: el contador de días naturales y `factor_calendario` son `Ratio` exactos derivados del contador de pasos.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: factores no enteros como `Ratio`; ninguna división pierde el resto.
- Prohibido: acumular días naturales en `double`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-06: `factor_calendario` con `dias_por_estacion` = 15, 10 y 90 es 6,0875, 9,13125 y 1,0145833 (± 1e-6), obtenido de un `Ratio` exacto (1461/240, …).
- [ ] CA-09: 0, 60 y 6.000 días desde las 00:00 dan 0; 365,25 y 36.525; de una vez o año a año, diferencia 0.
- [ ] CA-46 (valores): con `hora_inicio_h` = 6 y 9, el contador vale 4,565625 y 3,8046875 al cerrar el día 1, y 363,728125 y 362,9671875 al empezar el año 2.
- [ ] CA-48: 60 días con 15 y 360 con 90 suben exactamente 1 año natural. Desbordamiento: 6.000.000 de días dan 36.525.000 (CA-39) sin error.

## Notas de implementación
- La utilidad de días naturales es una función pura del contador y del calendario; no hay acumulado guardado.
- Un contador negativo → `ArgumentOutOfRangeException`.

## Fuera de alcance
- Acumulador racional (numeros-exactos 003); pasos diarios (historia 009).

## Archivos
- src/Simulation/Time/Calendar.cs
- src/Simulation/Time/NaturalDays.cs
- tests/Simulation.Tests/Time/NaturalDaysTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-002-reloj-y-calendario.md
- Desbloquea: historias 007 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
