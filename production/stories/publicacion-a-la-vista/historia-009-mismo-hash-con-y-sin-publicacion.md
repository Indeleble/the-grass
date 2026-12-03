# Historia 009: Mismo hash con y sin publicación

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/publicacion-a-la-vista-009-mismo-hash-con-y-sin-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: criterios de ADR-0010 (validación 5); `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-13
**Requisitos**: TR-render-002
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado); ADR-0002 (D7, D11, aprobado)
**Resumen del ADR**: publicar es solo lectura; el hash es el mismo con la publicación desactivada, activada y con cualquier interés y patrón de consumo.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el hash es el mismo con y sin publicación y con cualquier `ViewInterest`; el ejecutor en línea y el de hilo dan el mismo hash.
- Prohibido: publicar cambia estado, avanza contadores, consume azar o emite.
- Límite: —

## Criterios de aceptación
- [ ] CA-PUB009-1: GIVEN la misma semilla y los mismos pasos WHEN se ejecuta sin publicación, con publicación y con `ViewInterest` aleatorio con semilla en cada paso THEN los tres hashes son iguales.
- [ ] CA-PUB009-2: GIVEN la vista toma publicaciones con un patrón aleatorio (con semilla) que fuerza fusiones THEN el hash no cambia.
- [ ] CA-PUB009-3: GIVEN el ejecutor en línea y el de hilo propio con publicación THEN el mismo hash.
- [ ] Determinismo: es el objeto de la historia.
- [ ] Rendimiento: sin impacto — solo tests.

## Notas de implementación
- Estado y publicadores falsos con contadores y azar por clave, para que una escritura indebida se note en el hash.

## Fuera de alcance
- Historia 010: costes. SimCli con publicación: historia 010.

## Archivos
- tests/Simulation.Tests/Publicacion/PublicationHashTests.cs
- tests/Simulation.Tests/Publicacion/FakePublishedState.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación. Si el test pasa a la primera, el informe muestra una versión rota a propósito que lo hace fallar.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md; épica bucle-y-hash (ejecutores y hash)
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
