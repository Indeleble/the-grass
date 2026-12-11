# Historia 009: Mismo hash con y sin publicación

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r2-publicacion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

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
- [x] CA-PUB009-1: GIVEN la misma semilla y los mismos pasos WHEN se ejecuta sin publicación, con publicación y con `ViewInterest` aleatorio con semilla en cada paso THEN los tres hashes son iguales. — `TheHashIsTheSameWithoutPublishingWithItAndWithARandomInterestOnEveryStep`
- [x] CA-PUB009-2: GIVEN la vista toma publicaciones con un patrón aleatorio (con semilla) que fuerza fusiones THEN el hash no cambia. — `TheHashDoesNotChangeWhenTheViewTakesAtRandomAndThePublicationsMerge`
- [x] CA-PUB009-3: GIVEN el ejecutor en línea y el de hilo propio con publicación THEN el mismo hash. — `TheInlineRunnerAndTheThreadedOneGiveTheSameHashWhilePublishing`
- [x] Determinismo: es el objeto de la historia. — además `APublisherThatDrawsOrCountsWouldChangeTheHash` (control: dos casos)
- [x] Rendimiento: sin impacto — solo tests.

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
**Fallo inicial** (lo rellena /dev-story): la historia solo añade tests sobre código existente, así que los 5 pasan a la primera. Roturas hechas a propósito en el publicador falso y revertidas después (`dotnet test TheGrass.sln --filter FullyQualifiedName~PublicationHashTests`):
- Publicar consume azar (`State.Draw()` en `PublishState`): `Con error: 2, Superado: 3`. Fallan CA-PUB009-1 y 2 con `Assert.Equal() Failure: Collections differ` (pos 0). CA-PUB009-3 pasa, porque los dos ejecutores escriben igual.
- Escribir solo al publicar desde un hilo distinto del que creó la partida: CA-PUB009-3 falla con `Collections differ` (pos 0).
**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln` → Simulation 5711/5711 y Presentation 641/641. Soak aplazado (no existe SimCli); la historia no cambia la simulación.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED · Archivos: PublicationHashTests, FakePublishedState
Autorrevisión de la misma sesión (sin contexto limpio). Comprobaciones OK; ADR-0010 (validación 5) COMPLIANT; arquitectura CLEAN (azar por clave con semilla fija, sin tiempo real). TDD: solo tests sobre código existente, con las roturas anotadas arriba. Sin sugerencias.

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md; épica bucle-y-hash (ejecutores y hash)
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 5 de 5 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `PublicationHashTests` (test `ea5ca3f1`, solo tests sobre código existente, con las roturas a propósito anotadas arriba); al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna

## Decisiones fuera del diseño
- Ninguna.
