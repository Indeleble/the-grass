# Historia 028: Nivel de crecida ordinaria

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-028-nivel-de-crecida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 14 y F6
**Pruebas**: `pruebas.md` (en borrador), CA-18a, CA-18f (CA-18c es de integración con generación)
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12; ADR-0009 D13
**Resumen del ADR**: se calcula una vez, al terminar el asentamiento, sobre una copia; cómo llegar al régimen estacionario en los 60 s es del ADR.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sobre una copia del estado.
- Prohibido: guardarlo, meterlo en el hash o mostrarlo.
- Límite: dentro del presupuesto de generación.

## Criterios de aceptación
- [ ] CA-18a: cada celda del mapa estático del agua tiene el nivel estacionario con el caudal de un día de pico de año normal, sin tormentas; el estado asentado no cambia.
- [ ] CA-18f: sustituir el nivel por otro valor no cambia el guardado ni el hash.
- [ ] Devuelve el nivel de la celda de cauce más cercana al punto de inicio, para la garantía de generación.

## Notas de implementación
- `[confirmada por el usuario, 2026-12-16]` El régimen estacionario se calcula con el mismo método no explícito de la historia 009 y el caudal de pico.
- Comprobado en el código (2026-12-16): `ChannelSteadyDepth.Metres` devuelve hoy **una sola profundidad para todo el río** (trata el cauce entero como un tramo: anchura media y pendiente media) y `WaterSettlingStart` la usa como punto de partida. CA-18a pide nivel **por celda**: esa profundidad no vale como resultado, solo como estado inicial de la iteración, y el test usa un cauce con dos anchuras o dos pendientes en el que el nivel difiera entre tramos.

## Fuera de alcance
- La comprobación sobre semillas (CA-18c, con generación).

## Archivos
- src/Simulation/Water/OrdinaryFloodLevel.cs
- src/Simulation/Water/ChannelSteadyDepth.cs
- tests/Simulation.Tests/Water/OrdinaryFloodLevelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-009-asentamiento-no-explicito.md; historia-010-bucle-de-asentamiento.md; historia-012-caudal-de-entrada-y-pico.md; historia-013-entrada-y-salida-por-los-bordes.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
