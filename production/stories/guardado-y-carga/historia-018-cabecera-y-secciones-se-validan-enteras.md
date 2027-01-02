# Historia 018: La cabecera y las secciones se validan enteras

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Implementada
> **Rama**: sesion/r1401-guardado-018
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), validación al cargar
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`; criterios de ADR-0012 (validación)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3 (cabecera), D13 y D14 (rechazos)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Origen**: deudas TD-372, TD-373 y TD-403 (triaje `production/informes/deuda/triage-2026-12-20.md`, bloque H-GUARDADO). Comprobadas contra `main` el 2026-12-21 (r534):
- TD-372: `SaveHeaderCodec.Write` (`SaveHeaderCodec.cs:43-58`) escribe cualquier `ChunkSideCells`; solo `ReadBody` (`:173-176`) exige 16. Se escribiría un guardado que no se puede cargar.
- TD-373: `ReadBody` (`:144-176`) no valida rangos: paso negativo, lado de mapa ≤ 0 o `WorldStepSeconds` ≤ 0 entran hasta la carga.
- TD-403: `StateSectionSet.Restore` (`StateSectionSet.cs:70`) llama a `ImportState` sin comprobar que consuma la sección entera; `CanonicalReader` no expone lo que queda (`BytesLeft` es privado, `CanonicalReader.cs:13`).
**Hoy nadie escribe ni carga a disco en producción** (eso llega con la 015, `Lista`): los tres defectos se alcanzan por la API pública del códec y de la carga, y la 015 los deja al alcance del jugador. Por eso esta historia va **antes o junto a la 015**, no detrás.
**Qué hace**: el códec no escribe una cabecera que él mismo rechazaría, la lectura rechaza valores fuera de rango como «dañado» y una sección con bytes de más se rechaza nombrando su sistema.

## Criterios de aceptación
- [x] CA-H018-1 (TD-372): `SaveHeaderCodec.Write` con `ChunkSideCells` ≠ 16, `Step` < 0, `MapSideCells` ≤ 0 o `WorldStepSeconds` ≤ 0 lanza `ArgumentException` con el campo en el mensaje y no escribe nada en el flujo; un caso por campo, cuatro en total (fallo inicial: escribe el marco y la aserción `Assert.Throws<ArgumentException>` falla).
- [x] CA-H018-2 (TD-373): `ReadHeader` de una cabecera con hash correcto y `Step` < 0, `MapSideCells` ≤ 0 o `WorldStepSeconds` ≤ 0 lanza `InvalidDataException` con el campo en el mensaje; un caso por campo (fallo inicial: devuelve la cabecera). La cabecera mala de estos casos se escribe a mano en el test, porque `Write` ya la rechaza (CA-H018-1).
- [x] CA-H018-3 (TD-403): `Restore` de una sección con un byte de más tras lo que lee `ImportState` lanza `InvalidDataException` que nombra el sistema, y la carga acaba `Damaged` con `Section` = ese sistema (fallo inicial: carga y solo falla el hash, o carga).
- [x] CA-H018-4: todas las pruebas de ida y vuelta existentes (`SavableStateContractTests`, `ContinuityTests`, `SaveFileLayoutTests`) siguen en verde: ningún `ImportState` actual deja bytes sin leer. Si alguno los deja, se corrige en esta historia y se anota.
- [x] CA-H018-5: hash del día 1 sin cambios: `535b9d6f9013378b` a las 12:00, igual que `main` (ver «Revisión de criterios»), comprobado con la cadena entera en `17a36f814`.

## Archivos
Producción (contados contra `main` el 2026-12-21, 3 de 5):
- `src/Simulation/Saving/SaveHeaderCodec.cs` (CA-1, CA-2)
- `src/Simulation/Saving/StateSectionSet.cs` (CA-3)
- `src/Simulation/Hashing/CanonicalReader.cs` (propiedad interna «al final», CA-3)

Tests: `tests/Simulation.Tests/Guardado/SaveHeaderTests.cs`, `tests/Simulation.Tests/Guardado/CorruptionTests.cs`, `tests/Simulation.Tests/Guardado/CanonicalReaderTests.cs`.

## Fuera de alcance
- TD-370 (ya resuelta: `WorldLoader.cs:49-54` devuelve `MissingContent` si hay ausentes aunque un `ImportState` lance).
- TD-440 (versión del generador y hash del valle al cargar): la cabecera aún no la rellena nadie en producción; va con la 015 o detrás de ella (ver informe r534).

## Dependencias
- Depende de: nada sin integrar. No choca con reclamos vigentes (r323 y r531 no tocan `Saving/` ni `Hashing/`).
- Orden con la 015: antes o en la misma tanda; la 015 no toca estos tres archivos.

## Evidencias
**Fallo inicial** — `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~Guardado.SaveHeaderTests|FullyQualifiedName~Guardado.CorruptionTests|FullyQualifiedName~SessionLoadModsTests"` (11 fallan, 55 pasan):
- `Write_RejectsAFieldOutOfRangeAndWritesNothing` (4 casos): `Assert.Throws() Failure: No exception was thrown. Expected: typeof(System.ArgumentException)`.
- `ReadHeader_RejectsAFieldOutOfRange` (`Step`, `MapSideCells`, `WorldStepSeconds`): no se lanza `InvalidDataException`.
- `SectionWithAByteTooMany_IsRejectedByName` (4 casos): `Expected: Damaged, Actual: Loaded`.

**Referencia de `main`** (`05ec03379`, SimCli semilla 1, 1 día, con río): 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`.

**Verde final** — `f2caf2f64`: `dotnet test tests/Simulation.Tests -m:1` filtrado a `Guardado`, `SessionLoad`, `SessionContinuity`, `ModSaveHook`, `Commands` y `Architecture`: 1339 pasan, 0 fallan; `dotnet format --verify-no-changes` sin cambios.

**Criterios y tests**: CA-1 `Write_RejectsAFieldOutOfRangeAndWritesNothing`; CA-2 `ReadHeader_RejectsAFieldOutOfRange`; CA-3 `SectionWithAByteTooMany_IsRejectedByName`; CA-4 los de ida y vuelta existentes, sin cambios en ningún `ImportState`.

**Arreglos de la revisión previa (r1403)** — fallo inicial, 7 casos: `Write` y `ReadHeader` no rechazaban `WaterDelaySteps` ni `SubstepsPerNaturalDay` a 0 (`No exception was thrown`), la cabecera con un byte de más se aceptaba y un retardo de 1440 o 5000 hacía saltar la carga (`ArgumentOutOfRangeException`). Verde: rápidas de la solución (4292 y 12909, 0 fallos) y SimCli semilla 1, 1 día, con río, igual que la referencia. El tercer hallazgo es de tests: su caso sobre `GameSession` es cobertura y pasó desde el principio.

## Revisión de código

Autorrevisión de la sesión (2027-01-02, commit `f2caf2f64`); la independiente queda pendiente. Sin defectos: la regla de rangos es una sola (`RangeError`) para escribir y leer; la comprobación va antes de serializar; `ReadBody` conserva sus 34 líneas (línea base de tamaños sin tocar); los tres archivos de producción son los de la ficha.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-5: el hash del día 1 a las 12:00 es el mismo que da `main` al empezar la rama (se anotan los dos); no vale un hash escrito en la ficha.
- CA-4: si con eso se pasa de 5 archivos de producción, se para y se consulta.
- Tests: `SaveHeaderTests.ReadHeader_RejectsAnotherChunkSide` y el caso `(32, 8)` de `Session/SessionLoadModsTests.Load_OfASaveOfAnotherMapOrChunkSide_IsRefusedWithThatReason` escriben con `Write` un lado que CA-1 prohíbe: pasan a cabecera escrita a mano, sin perder el caso.
- La 015 está bloqueada, no `Lista`. TD-440 va en la 022 y la 023. Desbloquea la 021; en serie con la 020 (`StateSectionSet.cs`).
