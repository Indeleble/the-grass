# Historia 013b: El publicador de la red de caminos, registrado en la raíz

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-013b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: segunda mitad de la [013](historia-013-red-de-caminos-publicada.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1 y 11; `logistica/caminos` (aprobada), estados
**Requisitos**: TR-trazado-010, TR-cam-004
**ADR**: ADR-0029 (aprobado): la raíz registra los publicadores; ADR-0010 (aprobado), nota del 2026-12-02.
**Versión del ADR**: ADR-0029 2026-12-12; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-18, `main` en 10f30d6c)**: `RoadNetworkPublisher` (013a) existe en `src/Simulation/Roads/` y no está registrado. `SessionRoads.cs` existe (019a-1) y expone la red y los estados, sin publicador. Los publicadores de caminos se registran en `GameSession.cs` como el del agua (`publishers.Register(water.Ceiling)`), no en `SessionProcesses.Publishers`, que solo lista los de estados ya montados. La 019a-2 reescribe la firma de `SessionRoads.Mount` y toca `GameSession.cs`: esta historia va después de ella.

## Criterios de aceptación
- [x] CA-H013b-1: en un mundo montado por `GameSession`, un `roads.build` aceptado aparece en la publicación siguiente al paso que lo aplica, con su tramo, su tipo y su estado. (`Build_Accepted_AppearsInTheNextPublicationWithItsSectionTypeAndState`)
- [x] CA-H013b-2: un paso que no toca la red publica la misma referencia que el anterior. (`AStepThatDoesNotTouchTheNetwork_PublishesTheSameReference`)
- [x] CA-H013b-3: tras cargar una partida con caminos, la primera publicación (`StandAt`, sin ejecutar pasos) lleva la red cargada. (`ALoadedGame_IsDeliveredWithTheNetworkItWasSavedWith`)
- [x] CA-H013b-4: el hash de un día con semilla fija es el mismo que antes de registrar el publicador. (SimCli: `b8dd4e089ab7259d` a las 12:00)

## Archivos
Producción: 2.
- src/Simulation/Session/SessionRoads.cs (de montaje 019a-1: expone el publicador)
- src/Simulation/Session/GameSession.cs (registra el publicador tras `Roads`; si `SessionProcesses.Publishers` resulta el sitio natural, es ese archivo en su lugar, no los dos)
- tests/Simulation.Tests/Session/SessionRoadPublicationTests.cs (nuevo; no cuenta)

## Fuera de alcance
El tipo publicado y su publicador (013a); la pasarela (épica aplazada).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionRoadPublicationTests"` — los 3 tests fallan con `Assert.NotNull() Failure: Value is null` en `LastNetwork` (aserción «la vista recibió un `PublishedRoadNetwork`»): ninguna publicación lleva la red porque no hay publicador registrado. · **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8587 pasan, 0 fallan (los 3 de `SessionRoadPublicationTests` en verde); lentas de `Session`: 30 pasan · build sin warnings · `dotnet format --verify-no-changes` OK · `tools/comprobar-premisas.ps1`: sin hallazgos. SimCli `--seed 1 --days 1`: día 1 12:00 = `b8dd4e089ab7259d` (igual que antes); día 1 24:00 = `85298827815ebb70`. Una sola ejecución (con la máquina cargada tardó 23 min); la segunda no se hizo.
**Desviaciones**: CA-H013b-4 comprobado con una ejecución de SimCli, no dos seguidas (coste). El día 1 24:00 no tiene referencia previa en la ficha.
**Decisiones propias**: el publicador se crea en `SessionRoads` (propiedad `Publisher`) y `GameSession` lo registra tras el del agua; no se toca `SessionProcesses.Publishers`. `[PREGUNTA: aplicada la recomendada: orden de registro tras water.Ceiling]`.

## Revisión de código
Una pasada (2026-12-18), tras `comprobar-premisas` (sin hallazgos) y la batería rápida en verde. Veredicto: **aprobado**.
- Cambio de 5 líneas de producción: `SessionRoads.Publisher` (creado con la red) y `publishers.Register(Roads.Publisher)` en `GameSession`. Sin Godot, sin valores de diseño, sin estado nuevo: el hash no lo ve (confirmado con el punto del día 1 12:00).
- Los tests cubren CA-1 (fila con id, tipo y estado), CA-2 (`Assert.Same`) y CA-3 (carga + `Deliver`, sin pasos). CA-4 por SimCli.
- Sin sugerencias pendientes.

## Dependencias
- Depende de: 013a (Hecha) y montaje [019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) (CA-H013b-1 necesita un `roads.build` aceptado; la red sola la monta 019a-1). Publicar la red no necesita que el tramo llegue a `Built` (019b). No depende de caminos 018, 029a, 029b, 029d a 029g ni 010d.
- Choques: `SessionRoads.cs` y `GameSession.cs` los tocan también 019a-2, 019b, 019c-1a y 019c-1b: **en serie con todas**, después de la 019a-2 (puede ir en paralelo con la 019b solo si esta no abre `GameSession.cs`, que no debe).
- Hash: no lo cambia (un publicador no es estado); el hash vigente del día 1 12:00 en `main` es `b8dd4e089ab7259d` (la 019a-2 lo cambiará: se compara con el que deje ella). Soak: ninguno; basta el punto del día 1 12:00.
- Desbloquea: 018b-1 y, en una partida real, render 022 y 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
