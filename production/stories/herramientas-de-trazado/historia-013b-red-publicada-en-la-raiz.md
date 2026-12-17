# Historia 013b: El publicador de la red de caminos, registrado en la raíz

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (espera a 013a y a montaje 019a-2)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-013b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: segunda mitad de la [013](historia-013-red-de-caminos-publicada.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 1 y 11; `logistica/caminos` (aprobada), estados
**Requisitos**: TR-trazado-010, TR-cam-004
**ADR**: ADR-0029 (aprobado): la raíz registra los publicadores; ADR-0010 (aprobado), nota del 2026-12-02.
**Versión del ADR**: ADR-0029 2026-12-12; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (2026-12-16)**: los publicadores de la partida se listan en `SessionProcesses.Publishers` (`src/Simulation/Session/SessionProcesses.cs`); `SessionRoads.cs` no existe todavía, lo crea montaje 019.

## Criterios de aceptación
- [ ] CA-H013b-1: en un mundo montado por `GameSession`, un `roads.build` aceptado aparece en la publicación siguiente al paso que lo aplica, con su tramo, su tipo y su estado.
- [ ] CA-H013b-2: un paso que no toca la red publica la misma referencia que el anterior.
- [ ] CA-H013b-3: tras cargar una partida con caminos, la primera publicación (`StandAt`, sin ejecutar pasos) lleva la red cargada.
- [ ] CA-H013b-4: el hash de un día con semilla fija es el mismo que antes de registrar el publicador.

## Archivos
Producción: 2.
- src/Simulation/Session/SessionRoads.cs (de montaje 019: expone el publicador)
- src/Simulation/Session/SessionProcesses.cs (existe: lo añade a la lista de publicadores)
- tests/Simulation.Tests/Session/SessionRoadPublicationTests.cs (nuevo; no cuenta)

## Fuera de alcance
El tipo publicado y su publicador (013a); la pasarela (épica aplazada).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: 013a y montaje [019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) (CA-H013b-1 necesita un `roads.build` aceptado; la red sola la monta 019a-1). Publicar la red no necesita que el tramo llegue a `Built` (019b). No depende de caminos 018, 029a, 029b, 029d a 029g ni 010d.
- Desbloquea: 018b-1 y, en una partida real, render 022 y 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
