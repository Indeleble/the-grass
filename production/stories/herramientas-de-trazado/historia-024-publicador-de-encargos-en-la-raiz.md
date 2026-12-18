# Historia 024: El publicador de encargos, muros y acopios, registrado en la raíz

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-herramientas-024
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: informe de preparación del 2026-12-17; es para la [023](historia-023-ordenes-muros-y-acopios-publicados.md) lo que la 013b es para la 013a.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0029 (aprobado): la raíz registra los publicadores; ADR-0010 (aprobado), nota del 2026-12-02.
**Versión del ADR**: ADR-0029 2026-12-12; ADR-0010 2026-12-01
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H024-1: en un mundo montado por `GameSession`, un encargo confirmado aparece en la publicación siguiente al paso que lo aplica.
- [ ] CA-H024-2: un paso que no toca encargos, muros ni acopios publica la misma referencia que el anterior.
- [ ] CA-H024-3: tras cargar una partida con encargos, la primera publicación (`StandAt`, sin ejecutar pasos) los lleva.
- [ ] CA-H024-4: el hash de un día con semilla fija es el mismo que antes de registrar el publicador.

## Archivos
Producción: 2.
- src/Simulation/Session/SessionTerraforming.cs (de montaje 020b: expone el publicador)
- src/Simulation/Session/SessionProcesses.cs (existe: lo añade a la lista)
- tests/Simulation.Tests/Session/SessionEarthworksPublicationTests.cs (nuevo; no cuenta)

## Fuera de alcance
El tipo publicado y su publicador (023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionEarthworksPublicationTests"`: los 3 tests fallan por aserción, sin publicador registrado: `AConfirmedOrder_IsInThePublicationOfTheStepThatAppliesIt` y `ALoadedGame_IsDeliveredWithItsOrdersBeforeAnyStep` y `AStepThatTouchesNoEarthworks_PublishesTheSameReferenceAsTheBefore` → `Assert.Equal() Failure: Values differ — Expected: 1 / Actual: 0` (ninguna publicación lleva `PublishedEarthworks`). · **Verde final**: —

## Dependencias
- Depende de: 023 y montaje [020b](../montaje/historia-020b-terraformacion-montada.md).
- En serie con 013b y 021a por `SessionProcesses.cs`.
- Desbloquea: 015b-3 (en partida real) y 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
