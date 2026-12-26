# Historia 050: Limpieza de hidrología: guardado corrupto y reservas por paso

> **Épica**: hidrología · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m1 y la parte barata de m2 de `2026-12-19-hidrologia-revision-independiente.md` (r354), agrupados por su recomendación.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0001, ADR-0029

## Criterios de aceptación
- [x] CA-H050-1 (m1): al cargar, el resto por cara se valida (|r| < 2^30) (`WaterSaving.cs:150`, `WaterState.LoadFrom`); una sección corrupta da «guardado dañado» y no `OverflowException` tardío en `FaceCarry`. Test con sección corrupta, antes.
- [x] CA-H050-2 (m2, parte barata): `WaterChunkSummarizer` reutiliza el arreglo `ChunkWater[ChunkCount]` en vez de clonarlo cada paso (`:61`) y no crea un cierre por trozo activo (`:73`); las llegadas (`ArrivalsByCell`, `WaterSources.cs:120-135`) se calculan una sola vez por paso. Test de reservas por paso (patrón del proyecto) y resultado idéntico.
- [x] CA-H050-4 (menor previo de la revisión r376, 2026-12-19): si dos peticiones de la misma clave suman más que el máximo de un entero, el cierre de `WaterRequests` lanza un error de desbordamiento antes de vaciar sus listas, así que el paso falla en cada paso siguiente; y si ocurre en los depósitos, cada reintento vuelve a descontar las devoluciones del libro. Test primero: el desbordamiento rechaza la petición (o satura con diagnóstico) sin tumbar el paso ni tocar el libro. Probablemente son 1-2 archivos de `WaterProcesses.cs`; si con esto la 050 pasa de 5 archivos de producción, partir.
- [x] CA-H050-3: el hash no cambia (el estado no cambia, solo el coste). Por construcción (ver Decisiones); la medida con SimCli la hace la principal.

## Archivos
Recuento contra `main` antes de empezar: 5 de producción, sin partir: `WaterSaving.cs`, `WaterState.cs` (CA-1), `WaterChunkSummarizer.cs`, `WaterSources.cs` (CA-2), `WaterProcesses.cs` (CA-4). Para no tocar `CpuWaterSolver.cs` (6.º, sin reclamar), «una sola vez por paso» se cumple quitando el agrupado de `Apply`, no pasando las llegadas del chequeo a `Apply`.
Tests: `WaterSavingTests.cs`, `WaterPublicAccessTests.cs`, `WaterRequestOverflowTests.cs` (nuevo), `WaterStepAllocationTests.cs` (nuevo).

## Fuera de alcance (descartado o movido, ver el informe r354)
m3 → criterio de 032b; m4 → criterio de 036; m5 → criterio de 032a; m6 descartado con motivo; el resto de m2 (LINQ con lluvia, arreglo del río) solo si `/perf-profile` a 4 km lo señala.

## Dependencias
Depende de: 005, 030, 031, 007, 008 (hechas). Después de la 048 (mismo `WaterSaving.cs`). Registro: `hallazgos-abiertos.md` (r354).

## Decisiones propias
- CA-1: `WaterState.SetRemainder` sigue sin comprobar (lo escribe el solver en cada subpaso y `FaceCarry` ya deja |r| < 2³⁰); la carga usa `LoadRemainder`, que rechaza, y `WaterSaving` lo envuelve en `Accepted` para dar `InvalidDataException` «cannot load a remainder of …». `LoadFrom` (público, lo usa la GPU al devolver su estado) rechaza también con `ArgumentOutOfRangeException` sin cambiar nada.
- CA-4: dentro de una clave se suma de menor a mayor (`ThenBy(units)`), así que la que no cabe, y se deja fuera, es la mayor, llegue cuando llegue. Traslados: a `RejectedTransfers` con `water.transfer_units_overflow` (en orden canónico junto a los de la 049). Retiradas, depósitos y devoluciones: nuevo contador `WaterRequests.OverflowedRequests` (ni se guarda ni se hashea, como `RejectedTransfers`). `[PREGUNTA: aplicada la recomendada: rechazar la culpable, no saturar; contador en vez de una lista con id para lo que no es traslado]`
- CA-4, libro: una devolución que no cabe junto a los depósitos de su celda se deja fuera **antes** de que el libro la conceda; el cierre vacía sus listas en un `finally`, así que nunca se repite.
- CA-4, hash: `WriteState` fusiona igual que el cierre y no escribe la culpable; una carga reproduce el mismo cierre.
- CA-3: sin desbordes, ordenar también por unidades dentro de una clave no cambia ninguna suma (las claves de fusión abarcan todos los campos salvo las unidades), y sumar las llegadas lista a lista en vez de por celda da la misma agua (suma entera, sin desborde posible tras `ThrowIfAnyCellWouldOverflow`). El resumen reutilizado se copia en `WaterChunkSummary`. Nada nuevo en el hash.

## Evidencias

**Fallo inicial**
- CA-H050-1 (bbe63091), `--filter "FullyQualifiedName~WaterSavingTests|FullyQualifiedName~WaterPublicAccessTests" -m:1`: 6/33 con error, `Assert.Throws() Failure: No exception was thrown` en `SectionWithARemainderOfAWholeUnitOrMore_Fails` y `LoadingARemainderOfAWholeUnitOrMore_IsRejected` (2³⁰, −2³⁰, `int.MinValue`).
- CA-H050-4 (86d62f4f, con las firmas `UnitsOverflow` y `OverflowedRequests` vacías), `--filter "FullyQualifiedName~WaterRequestOverflowTests" -m:1`: 8/8 con error, `Assert.Null() Failure … Actual: System.OverflowException: Arithmetic operation resulted in an overflow.` (paso, cierre y hash).
- CA-H050-2 (2aa4a949), `--filter "FullyQualifiedName~WaterStepAllocationTests" -m:1`: 2/4 con error: `SummarizingTheActiveChunks_AllocatesNothing_OnceWarm` `Expected: 0 Actual: 2328`; `ApplyingTheSources_AllocatesTheSame_WhateverTheArrivals` `Expected: 808 Actual: 525168`. Los dos de resultado idéntico pasan antes y después.

**Verde final** (9c91107a)
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Water" -m:1`: 589/589.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 8735/8735, Presentation 1872/1872.
- Lentas: `Category=Slow&FullyQualifiedName~Water` 38/38; `Category=Slow&FullyQualifiedName~Session` 30/30.
- `dotnet format --verify-no-changes`: sin cambios. Build sin warnings.
- `tools/comprobar-premisas.ps1` sobre `src/Simulation/Water` y `tests/Simulation.Tests/Water`: sin hallazgos.
- Hallazgo 1 de la previa (c7f78bc1, solo tests): casos que se aceptan (±(2³⁰−1)) en `LoadFrom` y en la carga, y estado de destino intacto tras el fallo. Mutación rápida en `WaterState.cs:130`: `>=` por `>` → 2 con error (los de 2³⁰ se rechazan); `>= RemainderScale - 1` → 2 con error (los nuevos de 2³⁰−1). Revertida. Water 589 + 4 nuevos pasan.
- Hash con SimCli: no medido en la sesión (lo mide la principal).

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `WaterSaving.cs`, `WaterState.cs`, `WaterChunkSummarizer.cs`, `WaterSources.cs`, `WaterProcesses.cs` (autorrevisión tras el filtro sin modelo; falta la independiente previa)
1. `LoadFrom` ahora rechaza restos ≥ 2³⁰ que pudiera devolver la GPU — Consecuencia: si el sombreador rompiera el invariante, la carga del estado de la GPU fallaría en vez de seguir con un resto inválido; es lo deseado, pero se notaría como error del puente — Propuesta: nada; el sombreador hace el mismo acarreo que `FaceCarry`.
2. La devolución se compara con lo pedido, no con lo que el libro concedería — Consecuencia: una devolución que cabría recortada por el saldo se deja fuera entera; solo con cantidades absurdas — Propuesta: nada.
3. `Close` crea unos cuantos cierres (contador y lista) por paso — Consecuencia: basura pequeña una vez por paso, no por celda — Propuesta: solo si un perfil lo señala.
4. `Merged` ordena ahora también por unidades — Consecuencia: ninguna en el resultado; coste de un `ThenBy` por cierre — Propuesta: nada.
5. Nadie lee `OverflowedRequests` ni `RejectedTransfers` todavía — Consecuencia: el diagnóstico solo se ve en tests — Propuesta: volcarlos a SimCli en la historia que monte acequias o riego (ya anotado en la 049).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Lo decide y mide la principal; el hash no debería cambiar.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración. (Autorrevisión hecha; falta la independiente.)

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
