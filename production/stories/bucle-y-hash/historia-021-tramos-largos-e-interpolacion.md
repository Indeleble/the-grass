# Historia 021: Tramos largos, modo adaptativo y fracción de interpolación

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-021-tramos-largos-e-interpolacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 7 y 11 y «Estados» (tramos largos); `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 21
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-53, CA-55; criterio 10 de ADR-0002
**Requisitos**: TR-tiempo-011, TR-tiempo-016 (mecanismo), TR-tiempo-010
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D9
**Resumen del ADR**: la vista mezcla k − 1 y k con la fracción (t − s_k) / d_k; a velocidades < 1x y en el modo adaptativo la pausa actúa en el fotograma y el cambio de velocidad reescala la fracción restante.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: el planificador pausa y reescala el tramo en curso; interpolación en funciones puras.
- Prohibido: interpolar a través de una fusión o un salto; escribir en la simulación.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-B021-1: a 0,1x y en modo adaptativo, pausar congela la fracción en el fotograma de la acción y al reanudar el tramo sigue desde ahí (criterio 10 de ADR-0002).
- [ ] CA-B021-2: cambiar de velocidad (también entrar o salir del modo adaptativo) reescala la fracción restante con la d nueva; los pasos ejecutados son los mismos.
- [ ] CA-B021-3: el modo adaptativo (entrada «el colono anda», inyectada) cambia solo los pasos por segundo real con `n_adaptativo` de datos y vuelve a la velocidad elegida.
- [ ] CA-53: la fase horaria publicada no salta al cambiar de velocidad y no cambia en pausa; la fracción siempre está en [0, 1].

## Notas de implementación
- La señal «anda» y la mezcla de publicaciones son de cámara y de publicacion-a-la-vista; aquí solo la fracción y el ritmo.

## Fuera de alcance
- Ruta de cada colono en la publicación.

## Archivos
- src/Presentation/Time/StepClock.cs
- src/Presentation/Time/AdaptiveMode.cs
- src/Presentation/Time/InterpolationFraction.cs
- tests/Presentation.Tests/Time/LongStretchTests.cs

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
