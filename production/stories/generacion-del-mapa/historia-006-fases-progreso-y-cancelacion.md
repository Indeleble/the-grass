# Historia 006: Petición, fases, progreso y cancelación

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), «Estados y transiciones»
**Pruebas**: `pruebas.md` de generación, CA-15b, CA-16, CA-18a, CA-18b, CA-18c y el caso de la semilla larga
**Requisitos**: TR-mapa-004, TR-mapa-003
**ADR**: ADR-0009 D12 e Interfaces (aprobado); ADR-0005 (aprobado)
**Resumen del ADR**: llamada síncrona sin estado compartido, con progreso por fase y cancelación sin estado parcial.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura de (semilla, tamaño, datos).
- Prohibido: `Random`, `DateTime`, estado estático.
- Límite: hueco de cancelación ≤ 500 ms.

## Criterios de aceptación
- [ ] CA-18a: las fases se recorren en orden, sin saltos. CA-18c: cancelar en Relieve da Cancelado sin datos.
- [ ] CA-18b: generar sobre un valle en Listo se rechaza.
- [ ] CA-16: 3999, 4001, 0 y 8000 m se rechazan.
- [ ] CA-15b y semilla larga: textos distintos dan semillas de 64 bits distintas; más de 64 caracteres no se recorta.

## Notas de implementación
- Las fases entran como pasos inyectados, vacíos en esta historia; cada historia siguiente aporta el suyo.
- «Asentando agua» es un paso de hidrología (historia 021).

## Fuera de alcance
- El contenido de las fases.

## Archivos
- src/Simulation/MapGeneration/MapGenerationRequest.cs
- src/Simulation/MapGeneration/MapGenerationPhase.cs
- src/Simulation/MapGeneration/IMapGenerator.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/MapGeneratorPhaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/MapGeneration/`, antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test --filter FullyQualifiedName~MapGeneratorPhaseTests` → «Con error: 17, Superado: 0, Total: 17». Cada uno falla con `System.NotImplementedException` en `MapGenerator..ctor`, por ejemplo `Run_UntilTheEnd_GoesThroughEveryPhaseInOrder`, `Run_CancelledDuringRelief_IsCancelledWithoutData` y `Generate_ASizeTheMvpDoesNotOffer_IsRejected`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 002
- Desbloquea: historias 007 a 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
