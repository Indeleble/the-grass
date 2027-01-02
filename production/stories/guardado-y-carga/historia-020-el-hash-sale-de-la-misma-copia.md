# Historia 020: El hash del guardado sale de la misma copia que sus secciones

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Arreglo de**: auditoria-integral-detalle.md, AI-18
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1401-guardado-018
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), regla 9
**ADR**: ADR-0012 (aprobado), D2, D4 y D9 · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: `StateSectionSet` lleva paso, secciones y marca de terminada, pero no el hash. Quien escribe el archivo lo pide aparte con `World.ComputeHash()` (así lo hacen los tests), sobre el mundo vivo. Si entre medias corre un paso, el hash del pie no es el de las secciones y el archivo no se puede cargar.
**Ojo**: el hash no se puede sacar de los bytes exportados. Varios sistemas exportan algo distinto de lo que entra en el hash (cola de comandos, agua, terreno, obras, acopios, mods). Hay que usar `ISaveSnapshot.WriteState` de la copia.

## Criterios de aceptación
- [x] CA-H020-1: `StateSectionSet` lleva el `StateHash` de su frontera, igual al `ComputeHash()` del mundo en ese momento, en los modos `Frozen` y `Background`.
- [x] CA-H020-2: en `Background`, si el mundo avanza un paso entre la copia y la serialización, el hash sigue siendo el de la copia; un archivo escrito con él carga con estado `Loaded`.
- [x] CA-H020-3: la combinación del hash total está escrita una sola vez y la usan `StateHasher` y el guardado.
- [x] CA-H020-4: el hash de la partida no cambia (día 1 12:00 igual que `main`: `535b9d6f9013378b`, comprobado con la cadena entera en `17a36f814`).

## Archivos
Contados sobre el código (2027-01-02), 2 de producción (`src/Simulation/`):
- Saving/StateSectionSet.cs
- Saving/WorldLoader.cs (el hash es obligatorio en el constructor)
- Hashing/StateHasher.cs

Tests: `tests/Simulation.Tests/Guardado/ThreadedSaveTests.cs` y `ContinuityTests.cs`.

## Fuera de alcance
Guardar en segundo plano en el juego (vertical slice): el MVP usa `Frozen`.

## Dependencias
- Ninguna. No comparte archivos con calidad-de-codigo 027, que mueve `SaveCoordinator.cs`; sí con la 018 (`StateSectionSet.cs`): en serie.
- Desbloquea: 022.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-1: total y hash de cada sistema.
- CA-3: el resultado lo prueba CA-1; que no haya dos copias lo mira la revisión.
- Archivos: `WorldLoader.cs` construye `StateSectionSet` sin hash; si el hash es obligatorio en el constructor, es el tercer archivo.
- Tests: CA-1 en `ContinuityTests`, CA-2 en `ThreadedSaveTests`. `BackgroundSave_CopiesOnTheSimulationThreadAndSerialisesOnTheCaller` espera una sola escritura y habrá dos: se ajusta, manteniendo que ambas van en el hilo de quien llama.
- Dependencias: ninguna que la bloquee; nunca a la vez que la 018.

## Evidencias
**Fallo inicial** — `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~Guardado.ContinuityTests|FullyQualifiedName~Guardado.ThreadedSaveTests"` (4 fallan, 21 pasan):
- `Save_CarriesTheHashOfItsBoundary` (`Frozen` y `Background`): `Assert.Equal() Failure: Expected: 15853739942701688832, Actual: 0`.
- `BackgroundSave_SerialisedAfterAStep_LoadsWithTheHashOfItsCopy`: `Expected: 4451415810073679502, Actual: 0`.
- `BackgroundSave_CopiesOnTheSimulationThreadAndSerialisesOnTheCaller`: `Actual: ["copy:simulation", "write:caller"]`, falta la segunda escritura.

**Verde final** — `dotnet test tests/Simulation.Tests -m:1` filtrado a `Guardado`, `SessionLoad`, `SessionContinuity`, `Mods`, `Hashing` y `Architecture`: 1196 pasan, 0 fallan; `dotnet format --verify-no-changes` sin cambios.

**Criterios y tests**: CA-1 `Save_CarriesTheHashOfItsBoundary`; CA-2 `BackgroundSave_SerialisedAfterAStep_LoadsWithTheHashOfItsCopy`; CA-3 `StateHasher.Combine`, única.

## Revisión de código

Autorrevisión de la sesión (2027-01-02); la independiente queda pendiente. Un defecto hallado por la batería y arreglado antes del commit: en `Frozen`, calcular el hash antes de exportar contaba dos veces el fallo de un mod en `Save`; ahora se exporta primero.

Para el revisor: en `Frozen` el `Save` de un mod se llama dos veces (sección y hash), como antes cuando el hash lo pedía aparte quien escribía el archivo. Un `Save` no determinista ya impedía cargar, porque la carga compara con un `Save` nuevo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
