# Historia 005: Fase, progreso y fallo de la creación

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/estado-de-la-partida-005-fallo-y-progreso-de-la-creacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-12 (revisión r53)

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), regla 4, caso 4
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-06 (parte de rechazo), CA-08; ADR-0024 «Criterios de validación» 3
**Requisitos**: TR-partida-002, TR-partida-001
**ADR**: ADR-0024 — Secuencia de creación de la partida (estado: aprobado), D4, D5; ADR-0010 (D11, aprobado)
**Resumen del ADR**: el resultado es creada, fallida (fase, código estable de motivo y detalle) o abortada; fase y avance (hecho, total) se publican por el canal del estado.
**Versión del ADR**: ADR-0024 2026-12-03; ADR-0010 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo intercambios seguros; todo o nada.
- Prohibido: dejar una partida a medias; reintentar o cambiar la semilla.
- Límite: —

## Criterios de aceptación
- [ ] CA-08: GIVEN un fallo forzado en cada fase, una excepción de un paso o un comando rechazado THEN el estado vuelve a Sin partida con el error publicado (fase, código y detalle) y no queda nada a medias.
- [ ] CA-06 (mecanismo): datos inválidos: la creación no empieza y el error nombra el parámetro.
- [ ] CA-EST005-3: cada fase se publica con su ID estable y su avance (hecho, total; en la publicación, `Progress` como fracción), que dentro de una fase nunca retrocede.
- [ ] CA-EST005-4: GIVEN la señal de aborto activada THEN se mira entre pasos y el resultado es abortada, sin mundo.
- [ ] CA-EST005-5 (concretado r53): GIVEN una partida anterior THEN el orquestador llama a la acción de descarte que recibe antes del primer paso (también si la creación falla después) y no entrega dos mundos. Quien guarda la partida en curso (`Game`, montaje 013; SimCli, 010b) suelta la suya en esa acción. `[PREGUNTA: aplicada la recomendada: el descarte llega como acción inyectada; el orquestador no conoce al dueño de la partida en curso]`

## Comprobado en el código (r53, 2026-12-12)
- `GameStatePublication` ya tiene `CreationPhase`, `Progress` (`Ratio` de 0 a 1) y un solo `Error` (texto). `GameStatePublisher.Publish` solo recibe estado y resumen. Para publicar fase, avance y error hay que ampliar el publicador; el error de ADR-0024 D4 (fase, código y detalle) no cabe en un solo texto. `[PREGUNTA: aplicada la recomendada: se añaden a la publicación el código estable del motivo y el detalle (diagnóstico, sin texto del jugador, ADR-0027); `CreationPhase` dice la fase del fallo]`
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- El mundo se construye aparte y solo se entrega si termina bien. No hay cancelación del jugador.

## Fuera de alcance
- Barra, textos y confirmación de la partida anterior: Presentación.

## Archivos
- src/Simulation/GameStatus/CreationOrchestrator.cs
- src/Simulation/GameStatus/CreationContext.cs
- src/Simulation/GameStatus/CreationResult.cs
- src/Simulation/GameStatus/GameStatePublisher.cs (r53)
- src/Simulation/Publication/GameStatePublication.cs (r53)
- tests/Simulation.Tests/Partida/CreationFailureTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-004-orquestador-de-la-creacion.md; historia-003-publicacion-del-estado.md
- Desbloquea: pantalla de creación; montaje 010b y 013 (descarte y error publicado)
- Nota (r53): manifiesto 2026-12-03c, anterior a ADR-0029; `/story-readiness` antes de empezar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
