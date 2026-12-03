# Historia 020: Velocidad real e indicador

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-020-velocidad-real
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11; caso 7
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-21, CA-21b, CA-21c, CA-21d
**Requisitos**: TR-tiempo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8
**Resumen del ADR**: la velocidad real es del planificador de presentación; no se guarda ni cambia el estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: reloj inyectado; umbrales de `data/`.
- Prohibido: `DateTime`, `Stopwatch`; meterla en la simulación.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-21 (indicador): con el coste inflado, la velocidad real publicada es 25 ± 1 a 50x y se muestra.
- [ ] CA-21b: histéresis de los umbrales y como mucho dos cambios de texto por segundo.
- [ ] CA-21c: a 1x sin sobrecarga vale 1 ± 0,02 con ventanas de 1, 3 y 10 s, también al cambiar de franja.
- [ ] CA-21d: la ventana empieza de cero al cambiar el estado efectivo y no con una acción anulada.

## Notas de implementación
- Se mide en tiempo de mundo continuo, nunca contando pasos enteros; nunca supera la efectiva.

## Fuera de alcance
- El indicador en pantalla (interfaz).

## Archivos
- src/Presentation/Time/RealSpeedMeter.cs
- src/Presentation/Time/StepPlanner.cs
- tests/Presentation.Tests/Time/RealSpeedMeterTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-017-reloj-de-pasos-y-tope.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
