# Historia 011: Ruido enmascarado, recorte e independencia de hilos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r2-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- [x] CA-05g (antes del remate): con dos ruidos distintos, terrazas y escarpes salen iguales. (`ReliefNoiseTests.TerracesAndScarps_AreTheSameWithTwoNoises`)
- [x] CA-13e: nada libre supera `altura_max_m`, las piezas no cambian y el recorte queda anotado. (`FreeGroundOverTheMaximum_IsClippedAndLogged`, `ExactForms_AreNotTouchedByTheNoise`)
- [x] Mismas alturas con orden por filas, inverso y barajado, y con 1, 8 y N hilos. (`Chunks_AreTheSameInAnyOrder`, `ReliefStep_GivesTheSameWithAnyNumberOfThreads`)

## Notas de implementación
- El gancho entra por el constructor (`IReliefNoise`).

## Fuera de alcance
- La parte «después del remate» de CA-05g (012).

## Archivos
- src/Simulation/MapGeneration/GradientNoise.cs (con `IReliefNoise`, para no pasar de 6)
- src/Simulation/MapGeneration/NoiseMask.cs
- src/Simulation/MapGeneration/ChunkRelief.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- src/Simulation/MapGeneration/ValleyProfile.cs (distancia a las bandas exactas)
- src/Simulation/MapGeneration/MapSkeleton.cs (propósito de azar `mapgen.noise`; 6 de 6)
- tests/Simulation.Tests/MapGeneration/ReliefNoiseTests.cs
- tests/Simulation.Tests/MapGeneration/ValleyProfileTests.cs (constructor de `ReliefStep`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ReliefNoiseTests"` — 5 de 7 fallan (`System.NotImplementedException` en `GradientNoise..ctor`; `Assert.NotEmpty` sin recortes anotados; `Assert.True` sin ruido en el terreno libre). Pasan los 2 que son invariantes sin ruido (piezas sin cambios; mismo resultado por hilos).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation 641/641; Simulation 5719/5719 (las pruebas de rendimiento, omitidas por defecto). `dotnet format --verify-no-changes` sin cambios. Soak aplazado (sin SimCli).

**Tiempo del relieve en Release** (esqueleto + relieve con ruido, 4 km; portátil de desarrollo, test temporal no versionado, 2026-12-11): todos los hilos 0,55 s la primera vez y 0,20–0,23 s después; 8 hilos 0,38 s; 1 hilo 1,61 s. Presupuesto de generación y remate: 5 s (ADR-0009 D13). Los 14 s vistos antes eran en Debug.

## Decisiones propias
1. `[PREGUNTA: aplicada la recomendada]` Amplitudes, escala y octavas del ruido (las de SP-1b: llanura 0,25 m, ladera 3 m, meseta 15 m, detalle 0,08 m; 512 m, 5 octavas, 8 m) quedan como constantes en `GradientNoise` y `NoiseMask`. ADR-0009 D14 las quiere en `data/`; `data/` y `src/Content` están fuera del reclamo de esta sesión.
2. `[PREGUNTA: aplicada la recomendada]` La máscara vale 0 también en el lecho seco, los meandros y las ramblas (además de piezas, terrazas y escarpes), para que conserven su forma exacta (CA-04c, CA-07c).
3. `[PREGUNTA: aplicada la recomendada]` La amplitud crece de 3 m al pie de la ladera a 15 m en la meseta; el detalle fino solo va en laderas y mesetas.
4. `IReliefNoise.Sample` devuelve dos componentes (grueso y fino) en vez del `double` del borrador de interfaz del ADR-0009.
5. El relieve corre en paralelo con `Environment.ProcessorCount` hilos; el registro de correcciones se ordena por celda.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: GradientNoise, NoiseMask, ChunkRelief, MapGenerator, ValleyProfile, MapSkeleton
1. Constantes de forma del ruido en el código (decisión 1) — Consecuencia: no se ajustan desde `data/` ni por mods, y no entran en el hash del conjunto de datos — Propuesta: deuda (disparador: historia 012 o la primera que toque `data/world/map_generation`).
2. En la franja de rampa junto a una rambla en ladera, el ruido puede dejar el terreno más bajo que el borde de la rambla — Consecuencia: depresiones junto a ramblas hasta el remate — Propuesta: comprobar en la 012 (drenaje).
3. `ChunkRelief.Compute` pasa de 30 líneas — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: historia 010
- Desbloquea: historia 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (no existe SimCli); las constantes del ruido están en el código y ADR-0009 D14 las quiere en `data/` (TD-398); el tiempo en Release se midió con un test temporal no versionado · **Evidencias**: `ReliefNoiseTests`; test `fa1c4a42` antes que feat `4dace2c8`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-398, TD-399 (la sugerencia 3 se descarta); resuelta TD-353

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]` donde la llevan: pendientes de que el usuario las confirme; no bloquean.
