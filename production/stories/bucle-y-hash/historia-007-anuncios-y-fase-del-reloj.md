# Historia 007: Anuncios de calendario y fase del reloj y del clima

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/bucle-y-hash-007-anuncios-y-fase-del-reloj
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23, CA-23c, CA-23i, CA-46 (primer anuncio)
**Requisitos**: TR-tiempo-012
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D2
**Resumen del ADR**: el paso que termina a las 24:00 anuncia día, estación y año en la fase 3; el reloj avanza en la fase 5, donde clima cambia.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fases fijas; clima es lo único que cambia en la fase 5.
- Prohibido: partir un paso.
- Límite: cierre del día ≤ 50 ms de simulación (con los sistemas reales).

## Criterios de aceptación
- [ ] CA-23: al cerrar los días 5 y 15 de primavera y 15 de invierno se anuncia solo día; día y estación; día, estación y año, en ese orden y una vez.
- [ ] CA-23c: contenido de los anuncios al cerrar el año 3 y fecha antes y después de la fase 5.
- [ ] CA-23i: un doble de clima en la fase 5 cambia solo en el paso que cierra el día; las fases 1 a 4 leen el tiempo del día que se cierra y la 6 el del siguiente.
- [ ] CA-46 (anuncio): con `hora_inicio_h` = 6 y 9 el primer cambio de día llega tras 1.080 y 900 pasos con la fecha cerrada año 1, primavera, día 1.

## Notas de implementación
- `DayAnnouncement` lleva la fecha completa del día que se cierra y los días naturales sumados como `Ratio`; los de estación y año, la saliente y la entrante.
- `default(DayAnnouncement)` no se publica nunca: en pasos sin cierre el contexto lleva `null`.

## Fuera de alcance
- Historia 009: pasos diarios. El asentamiento (CA-03, CA-04b) es de estado-de-la-partida.

## Archivos
- src/Simulation/Loop/DayAnnouncement.cs
- src/Simulation/Loop/SimulationStep.cs
- src/Simulation/Loop/IClockAndClimatePhase.cs
- tests/Simulation.Tests/Loop/AnnouncementTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-003-dias-naturales-y-factor.md; historia-006-fases-del-paso.md
- Desbloquea: historias 008 y 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
