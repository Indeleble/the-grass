# Historia 019c-2: El rescate de caminos en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Bloqueada (espera a 019c-1b y caminos 020, Lista). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: criterios, enlaces y 4 archivos en orden; el recuento se repasa contra lo que entregue caminos 020
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-montaje-019c-2
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8
**Requisitos**: TR-cam-009, TR-cam-011
**ADR**: ADR-0029 (aprobado), D3, D4 y D7; ADR-0002 D4, ADR-0003, ADR-0014 (aprobados)
**Resumen del ADR**: la raíz registra comandos, códecs y procesos de cada sistema; lo que aún no tiene sistema tiene un neutro anotado.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: `roads.rescue`, su handler y `ISettlerPositions` los crea caminos 020, que está `Lista` y sin implementar: el recuento de archivos se repasa contra lo que entregue.

## Criterios de aceptación
- [ ] CA-MON019c2-1: `roads.rescue` está en la lista dorada por su ID, con su fase y sus aristas, al final de la fase 2. Solo declara aristas con procesos registrados.
- [ ] CA-MON019c2-2: el comando del rescate se registra con su handler y su códec; quitar el códec hace fallar `Build` nombrando el comando.
- [ ] CA-MON019c2-3: `ISettlerPositions` tiene un neutro documentado en la propia clase (no hay a quién rescatar), sustituible desde `SessionPorts` y anotado en `AbsentSystems`; un test lo sustituye por un doble con un colono atrapado y el rescate emite su comando.

## Hash montado
Sin colonos atrapados no debe cambiar el hash por día: se compara con la línea base renovada tras la 019c-1b. Si la comparación incluye la cabecera (lista de ausentes), se renueva **con OK del usuario**.

## Notas de implementación
- Comandos, handler y proceso se añaden por `SessionRoads` y `SessionCommands`, sin tocar `GameSession.cs` ni `SessionStates.cs`.
- Si `RescueProcess` (o como lo llame caminos 020) declara aristas con procesos que no existen, se aplica lo mismo que en la 019c-1b y su archivo es el 5.º. Con más, se para y se consulta.

## Fuera de alcance
- Colonos andando. Pasarelas. Vista del rescate.

## Archivos (4 de producción)
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionCommands.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- tests/Simulation.Tests/Session/SessionRoadRescueTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019c-1b](historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md) (partida de la 019c-1; comparte `SessionRoads.cs` y `SessionPorts.cs`: en serie) y [caminos 020](../caminos/historia-020-rescate.md).
- Desbloquea: Ninguna en la ruta hacia ver un camino construido (fuera de la ruta crítica).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash por día no debe cambiar: se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
