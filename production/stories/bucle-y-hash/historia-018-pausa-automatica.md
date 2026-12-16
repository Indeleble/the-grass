# Historia 018: Pausa automática y enfriamiento

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-16, CA-18, CA-18b (y CA-18b2, CA-18c, CA-18c2), CA-19b
**Requisitos**: TR-tiempo-006, TR-tiempo-015
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8; ADR-0022 — Avisos (estado: aprobado)
**Resumen del ADR**: el ejecutor se detiene siempre tras un paso con aviso crítico nuevo; el planificador decide con la opción y el enfriamiento, datos de presentación.
**Versión del ADR**: ADR-0002 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (Presentation)**:
- Obligatorio: la decisión de pausa es de presentación.
- Prohibido: guardar el enfriamiento; decidir si un aviso es nuevo (eso es de avisos).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-16 y CA-18: pausa al terminar el paso del aviso sin ejecutar el resto del lote; un aviso que sigue activo no vuelve a pausar.
- [ ] CA-18b, CA-18b2 y CA-18c: enfriamiento por clave de identidad, en días de juego y desde la última pausa, con sus fronteras.
- [ ] CA-18c2: una escalada a crítico cuenta como aparición; otra clave pausa siempre.
- [ ] CA-19b: si en el mismo paso llega Pausar, queda En pausa y no se abre el enfriamiento.

## Notas de implementación
- Los avisos son un doble que entrega la clave de identidad. `enfriamiento_pausa_auto_dias` llega de los datos (historia 015); 0 = sin enfriamiento.

## Fuera de alcance
- Historia 019: guarda. La marca «no ha pausado» en pantalla y el historial: épica de avisos.

## Archivos
- src/Presentation/Time/AutoPause.cs
- src/Presentation/Time/StepPlanner.cs
- tests/Presentation.Tests/Time/AutoPauseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `--filter "FullyQualifiedName~AutoPauseTests"` → 15 de 15 con error (`NotImplementedException` en `AutoPause`).
**Verde final** (lo rellena /dev-story): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 200 correctas.

Criterios: CA-16, CA-18, CA-18b, -18b2, -18c, -18c2 y CA-19b con `AutoPauseTests`. La marca en pantalla y el historial son de avisos.

Decisiones propias:
- El enfriamiento se mide en pasos desde el paso de la pausa (`días × 86.400 / world_step_s`).
- La fuente de avisos es la interfaz `ICriticalAlertSource` (claves de identidad por paso), declarada en `Presentation`; la implementará quien conecte los avisos.
- Un aviso crítico que no va a pausar (opción desactivada o en enfriamiento) no detiene la autorización de pasos.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `src/Presentation/Time/{AutoPause,StepClock}.cs`
1. Con el ejecutor en hilo propio, este se detiene tras cualquier aviso nuevo aunque no vaya a pausar; sigue cuando el reloj recoge el resultado. — Consecuencia: como mucho un fotograma de retraso en ese paso. — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-017-reloj-de-pasos-y-tope.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
