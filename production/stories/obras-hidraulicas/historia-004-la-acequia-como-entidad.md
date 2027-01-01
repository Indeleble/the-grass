# Historia 004: La acequia como entidad: trazo, tipo, pendiente, hash, guardado y cadena reconstruida

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH2 y OH9
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1109-acequia-entidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1109)

## Contexto
**Origen**: ADR-0020 D2: la acequia guarda su **trazo canónico**, el tipo, la pendiente y las soleras fijadas; la cadena de caras **se deriva** y se comprueba al cargar contra la tabla de caras de la rejilla. Es el estado que la vista leerá para dibujar la zanja siguiendo la curva (013).
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 1 (acequia), «Estados y transiciones» (en el MVP sin colonos, nace Operativa), caso límite 13.
**Pruebas**: CA-24 (la parte de la acequia; aperturas y tramos a medias, fuera), CA-42 (un solo trazo).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 y pautas («reconstruido = incremental»); ADR-0006 (aprobado), tabla de entidades; ADR-0012 (aprobado), guardado por secciones; ADR-0002 (aprobado), hash; ADR-0016 (aprobado), D3 (trazo canónico).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- El trazo canónico es `Stroke` (`src/Simulation/Geometry/Stroke.cs:13`), el mismo de los caminos; su codificación para comandos está en `src/Simulation/Roads/BuildRoadCodecs.cs`.
- La red de caminos es el modelo de un registro con hash y guardado propios (`RoadNetwork.cs`, `RoadNetwork.Saving.cs`).
- `GridResolve.ResolveChannel` da la cadena; `ITerrainReader.TryGetChannel` lee la fila de cada cara.

## Criterios de aceptación
- [x] `Ditches`: registro de acequias por id estable creciente, cada una con trazo canónico, tipo (ordinal de la tabla de 001), pendiente (`Ratio`) y lista de soleras fijadas (vacía en el MVP y no exigida: campo barato previsto para después de lo jugable mínimo, sin consumidor hoy), y estado `Operational` `[PREGUNTA: aplicada la recomendada: sin estado «En obra» en el MVP (obra al instante); el campo existe para cuando lleguen los colonos]`. Se escribe solo desde el manejador de la 005. Test antes (aserción que falla: tras añadir una acequia, `Count` es 0). — `Add_*`, `DitchOf_*`
- [x] Hash: el registro entra en el hash con su orden canónico (por id); dos registros con las mismas acequias añadidas en otro orden de llegada dentro del mismo paso dan el mismo hash. — `Hash_*`
- [x] Guardado: sección propia (`ditches` `[PREGUNTA: aplicada la recomendada: nombre de sección en inglés; lo añade la principal al glosario]`); ida y vuelta con el mismo hash (CA-24, parte de la acequia). — `RoundTrip_GivesTheSameHash`, `Load_ADitchWithAFixedBed_KeepsIt`, `Load_AnotherOrderOfTheTypes_KeepsTheTypeByItsName`
- [x] Al cargar, cada acequia vuelve a resolver su cadena con `GridResolve.ResolveChannel` y se compara con la tabla de caras: cada cara de la cadena tiene fila con el largo `L_k`, todas con el mismo ancho, y no es de otra acequia `[PREGUNTA: aplicada la recomendada: el ancho guardado no se compara con el del tipo de hoy; si los datos cambian, lo excavado conserva su ancho (ADR-0012 D12)]`; la cadena no está vacía y las soleras fijadas caen en ella y en su orden; si no, la carga falla como guardado corrupto con un diagnóstico en inglés que nombra la acequia y la cara. Test «reconstruido = incremental»: la cadena tras cargar es la misma que dio el manejador. — `Load_RebuildsTheChainTheHandlerGave`, `Load_AFace*`, `Load_ATypeWithAnotherWidthToday_KeepsTheDitch`, `Load_TwoDitchesOnTheSameFace_FailsNamingDitchAndFace`, `Load_AStrokeThatLeavesNoCell_FailsNamingTheDitch`, `Load_FixedBedsOutOfTheChainOrOfOrder_FailsNamingTheDitch`, `Load_AnArcBeyondEveryPosition_FailsNamingTheDitch`, `Load_AWrongSlopeOrState_FailsNamingTheDitch`
- [x] Lector para los demás (`IDitchReader`: acequias por id, su trazo y su tipo) sin dar acceso de escritura. — `IDitchReader` solo tiene lecturas; `Ditches.Add` es `internal`

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/Ditches.cs (nuevo: registro, hash y lector)
- src/Simulation/HydraulicWorks/Ditches.Saving.cs (nuevo: sección y comprobación al cargar)
- src/Simulation/HydraulicWorks/IDitchReader.cs (nuevo: lector, `DitchId`, `Ditch`, `DitchState`)
- src/Simulation/Geometry/StrokeState.cs (nuevo: forma guardada de un trazo, antes privada de `RoadNetwork`)
- src/Simulation/Roads/RoadNetwork.Saving.cs (usa `StrokeState`; mismos bytes)
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchesTests.cs` (nuevo). El montaje en la partida es de la 006.

## Fuera de alcance
- Demoler (CA-35) y estados de obra con colonos.
- Compuertas, conductos y su sitio en el guardado.

## Deuda
- `comprobar-deuda.ps1` en la fase 2 (archivos nuevos).

## Qué cambia en el hash, la huella y el soak
El hash de la partida cambia solo con acequias, y no se monta hasta la 006. Sin soak aquí.

## Dependencias
- Depende de: 001.
- Desbloquea: 005, 013.
- En paralelo con: 002, 003.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchesTests" -m:1`, con firmas vacías: 13 de 13 con error.

```
Add_OneDitch_CountsIt: Assert.Equal() Failure: Expected: 1, Actual: 0
Hash_SameDitchesSentInAnotherOrderWithinAStep_IsTheSame: Expected: 2, Actual: 0
Add_AChainWithAFault_ThrowsAndAddsNothing: Assert.Throws() Failure: No exception was thrown (ArgumentException)
RoundTrip_GivesTheSameHash, Load_*, Hash_ChangesWithADitch: System.NotImplementedException
```
Segunda vuelta (guardados corruptos, commit `test` propio), con aserción: `Load_AWrongSlopeOrState_…(long.MinValue, -1, 0)` da `OverflowException` y `Load_AnArcBeyondEveryPosition_…` da `ArgumentOutOfRangeException` en vez de `InvalidDataException`.
**Verde final** (lo rellena /dev-story): 2026-12-29. `DitchesTests` 19 de 19. Rápidas de `TheGrass.sln`: 3677 + 11398 pasan, 0 fallan, 1 omitido; build sin warnings; formato sin cambios. Lentas en Release: `Roads` 30 y `Geometry` 44, 0 fallan (pasadas tras el refactor del trazo y antes de la segunda vuelta, que solo toca `Ditches.Saving.cs` y `Ditches.cs`). SimCli `--seed 1 --days 1` con río: 12:00 `b51f042d117a7f13` (referencia), 24:00 `6afe0a3b8f8d1725`.
Tras los arreglos de la revisión (`97920206c`, 2026-12-29): `HydraulicWorks` 54 de 54 (`DitchesTests` 31). Rápidas de `TheGrass.sln`: 3677 + 11410 pasan, 0 fallan, 1 omitido; formato sin cambios en lo tocado. SimCli `--seed 1 --days 1` con río: los mismos dos hashes. `HydraulicWorks` no tiene lentas.
**Desviaciones**: 5 archivos en vez de 3, para no duplicar la forma guardada del trazo (commit `refactor` aparte). `Add` tiene 5 parámetros (umbral orientativo: 4): son los campos de la ficha y la cadena.
**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada: el orden de llegada dentro del paso lo quita la cola de comandos (CommandKey), no el registro]`. El hash va por id y los ids se dan al aplicar; el test manda dos trazos de dos mods en los dos órdenes. Dos órdenes del mismo jugador en otro orden sí dan ids distintos.
- La coherencia con la tabla de caras se comprueba en `RebuildDerived`, cuando la rejilla ya está importada. Mira el largo, que el ancho sea uno solo y que la cara no sea de otra acequia; no la solera.
- `Add` recibe la cadena ya resuelta por el manejador y no excava ni mira la rejilla: es tarea de la 005.
- Las soleras fijadas usan `PinnedBed` (cara y cota), el tipo de la 003, y ya se guardan.
- El tipo se guarda por su id de texto; `SystemId` es `ditches`.

## Revisión de código
Revisión independiente `r1111-revision-entidad` (`previa-r1109-acequia-entidad.md`, 2026-12-29): CON DEFECTOS. Arreglados aquí, pendientes del repaso del revisor:
- Hallazgo 1 (medio; el ancho nuevo de un tipo impedía cargar): se exige un solo ancho por acequia, no el del tipo. Fallo inicial: `InvalidDataException … a canal of 50 cm and 2000 mm instead of 60 cm`.
- Hallazgos 2, 3 y 4 (cara compartida, acequia sin caras, soleras fuera de la cadena o de su orden): la carga falla nombrando la acequia (y la cara, en el 2); `Add` lanza `ArgumentException` en el 3 y el 4. Fallo inicial: `Assert.Throws() Failure: No exception was thrown` en los once casos.
- Hallazgo 5: esta sección. Hallazgo 6: `SessionLoad.cs` añadido a la 006, y el rechazo del trazo que no cruza ninguna cara, a la 005.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Con la 006.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
