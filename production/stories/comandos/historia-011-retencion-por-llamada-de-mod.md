# Historia 011: Los comandos de una llamada a un mod se retienen hasta que termina bien

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-comandos-011
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 21
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e (con un mod falso)
**Requisitos**: TR-mods-005 (parte: descartar los pendientes; límites y reintentos, ADR-0021 D8)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D10
**Resumen del ADR**: los comandos de una llamada a un mod se retienen y solo pasan a la cola si la llamada termina bien; si falla o excede su tiempo, se descartan.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: origen mod, emisor = ID del mod; un mod envía datos, no escribe estado.
- Obligatorio: una llamada que falla (excepción o presupuesto de operaciones, aunque el mod capture la excepción) descarta sus comandos (A-0021 D8).
- Prohibido: depender del orden de carga de los mods; registrar comandos de mods.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-C011-1: GIVEN una llamada falsa que emite dos comandos y termina bien THEN los dos entran en la cola del paso siguiente, con origen mod y su emisor.
- [ ] CA-C011-2: GIVEN una llamada que emite y lanza una excepción, o que el llamante marca como excedida, THEN ninguno entra, el estado no cambia y los comandos de otros mods del mismo paso se aplican.
- [ ] CA-C011-3: GIVEN una llamada descartada THEN no consume secuencia: la siguiente emisión del mod sigue en la cuenta anterior; abrir una llamada con otra abierta del mismo mod → `InvalidOperationException`. (confirmado por el usuario, 2026-12-05: lo descartado no consume secuencia)
- [ ] Determinismo: una excepción determinista de un mod da la misma cola en dos ejecuciones.

## Notas de implementación
- ADR-0021 D8 (aprobado): lo que descarta es una excepción o el presupuesto de operaciones agotado, no el tiempo, y no hay suspensión. El presupuesto es de bucle-y-hash 025 (vertical slice): aquí el llamante solo decide confirmar o descartar.

## Fuera de alcance
- Historia 015: la fachada pública en `ModApi`.

## Archivos
- src/Simulation/Commands/ModCommandScope.cs
- src/Simulation/Commands/CommandSink.cs
- tests/Simulation.Tests/Commands/ModCommandScopeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Commands/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~ModCommandScopeTests`
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Commands.ModCommandScope.Open(CommandQueue queue, CommandTypeRegistry types, String modId)
Con error! - Con error: 11, Superado: 0, Omitido: 0, Total: 11 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/comandos/historia-003-cola-y-emisores.md
- Desbloquea: historia 015 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
