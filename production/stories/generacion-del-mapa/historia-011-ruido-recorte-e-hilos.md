# Historia 011: Ruido enmascarado, recorte e independencia de hilos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-011-ruido-recorte-e-hilos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 4
**Pruebas**: `pruebas.md` de generación, CA-05g y CA-13e
**Requisitos**: TR-mapa-003, TR-mapa-007
**ADR**: ADR-0009 D4, D6, D11 (aprobado)
**Resumen del ADR**: ruido de gradiente por nodo, con máscara a 0 en piezas, terrazas y escarpes; gancho de pruebas que lo sustituye.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: mismo resultado con cualquier orden e hilos.
- Prohibido: interruptores globales de prueba.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-05g (antes del remate): con dos ruidos distintos, terrazas y escarpes salen iguales.
- [ ] CA-13e: nada libre supera `altura_max_m`, las piezas no cambian y el recorte queda anotado.
- [ ] Mismas alturas con orden por filas, inverso y barajado, y con 1, 8 y N hilos.

## Notas de implementación
- El gancho entra por el constructor (`IReliefNoise`).

## Fuera de alcance
- La parte «después del remate» de CA-05g (012).

## Archivos
- src/Simulation/MapGeneration/IReliefNoise.cs
- src/Simulation/MapGeneration/GradientNoise.cs
- src/Simulation/MapGeneration/NoiseMask.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/ReliefNoiseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ReliefNoiseTests"` — 5 de 7 fallan (`System.NotImplementedException` en `GradientNoise..ctor`; `Assert.NotEmpty` sin recortes anotados; `Assert.True` sin ruido en el terreno libre). Pasan los 2 que son invariantes sin ruido (piezas sin cambios; mismo resultado por hilos).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 010
- Desbloquea: historia 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
