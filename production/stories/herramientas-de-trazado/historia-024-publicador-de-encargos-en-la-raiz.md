# Historia 024: El publicador de encargos, muros y acopios, registrado en la raíz

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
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
Producción: 3.
- src/Simulation/Session/GameSession.cs (una línea: pasa `Terraforming` a `Publishers`)
- src/Simulation/Session/SessionTerraforming.cs (de montaje 020b: expone el publicador)
- src/Simulation/Session/SessionProcesses.cs (existe: lo añade a la lista)
- tests/Simulation.Tests/Session/SessionEarthworksPublicationTests.cs (nuevo; no cuenta)

## Fuera de alcance
El tipo publicado y su publicador (023).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionEarthworksPublicationTests"`: los 3 tests fallan por aserción, sin publicador registrado: `AConfirmedOrder_IsInThePublicationOfTheStepThatAppliesIt` y `ALoadedGame_IsDeliveredWithItsOrdersBeforeAnyStep` y `AStepThatTouchesNoEarthworks_PublishesTheSameReferenceAsTheBefore` → `Assert.Equal() Failure: Values differ — Expected: 1 / Actual: 0` (ninguna publicación lleva `PublishedEarthworks`). · **Verde final**: rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8587 Simulation en verde, 0 fallos; lentas `Category=Slow&FullyQualifiedName~Session`: 30 en verde; `SessionEarthworksPublicationTests` 3/3; build sin warnings; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos. `ProcessOrderGoldenTests` no cambia (el registro ordena los publicadores por id). **Hash** (SimCli `--seed 1 --days 1 --hash-each-step`, **una** ejecución, 53 min con la máquina cargada): día 1 24:00 `85298827815ebb70`, igual que el medido en montaje 019b y generación 021b; no cambia. El día 1 12:00 no se leyó (solo se guardaron las últimas líneas) y la segunda ejecución no se repitió por su coste `[PREGUNTA: aplicada la recomendada — la principal repite el 12:00 al integrar]`.

Criterios: [x] CA-H024-1 `AConfirmedOrder_IsInThePublicationOfTheStepThatAppliesIt` · [x] CA-H024-2 `AStepThatTouchesNoEarthworks_PublishesTheSameReferenceAsTheBefore` · [x] CA-H024-3 `ALoadedGame_IsDeliveredWithItsOrdersBeforeAnyStep` · [x] CA-H024-4 hash del día 1 24:00 sin cambio (ver arriba).

**Decisiones propias**: (1) `SessionProcesses.Publishers` recibe `SessionTerraforming` y mete su publicador en la lista que reordena `IRegistrationOrder`; por eso se toca **una línea de `GameSession.cs`** (la llamada), reclamada porque nadie la tenía; la 013b (r291) la tocará también y habrá que fusionar a mano esa llamada. (2) Los almacenes (`storages`) del publicador van vacíos hasta que exista su dueño (el puerto es `AbsentStoragePort`). (3) Una orden terminada ya no se publica (`IsPublished`), así que los tests de «publicada» usan una orden aún viva.

## Dependencias
- Depende de: 023 y montaje [020b](../montaje/historia-020b-terraformacion-montada.md).
- En serie con 013b y 021a por `SessionProcesses.cs`.
- Desbloquea: 015b-3 (en partida real) y 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SessionTerraforming.cs, SessionProcesses.cs, GameSession.cs, SessionEarthworksPublicationTests.cs
Automáticas: build sin warnings, format limpio, rápidas y lentas de `Session` en verde, premisas sin hallazgos. ADR-0029/0010: COMPLIANT (la raíz registra el publicador; nada de él entra en hash ni guardado). Arquitectura: CLEAN. TDD: `test` 94e257d1 antes de `feat` 50a85eaf.
1. `SessionProcesses.Publishers` pasa a 6 parámetros (ya tenía 5, por encima de los 4 orientativos) — Consecuencia: la 013b añadirá otro y la firma crecerá; las dos sesiones tocan la misma llamada de `GameSession.cs` y habrá que fusionarla a mano — Propuesta: deuda (disparador: la 013b; agrupar `states`, `terraforming` y `roads` en un solo parámetro de montaje al integrarla).

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
