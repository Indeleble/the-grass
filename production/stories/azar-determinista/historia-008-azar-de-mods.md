# Historia 008: `IModRandom` y su adaptador

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-azar-008
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»; `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: criterios de ADR-0005 y de ADR-0021 («Determinismo y mods»)
**Requisitos**: TR-mods-006 (parte de azar)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1, D7, D12; ADR-0005 (estado: aprobado)
**Resumen del ADR**: `ModApi` define `IModRandom` y `Simulation` la implementa sobre `KeyedRandom`; el anfitrión pone el prefijo `mod:<id>/` y el mod nunca ve la semilla.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0005 2026-11-30
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar de mod solo por `IModRandom`, con el prefijo `mod:<id>/` puesto por el juego; versión semántica en `ModApiInfo.Version` y lista dorada de la superficie, que se actualizan juntas; `ModApi` solo referencia la BCL, con las mismas prohibiciones numéricas y de azar que `Simulation`.
- Prohibido: exponer la semilla o tipos de `Simulation`; referenciar `Simulation` o Godot desde `ModApi`; `float` en `ModApi`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] (`ModRandomTests.Bits_…`, `Below_…`, `Chance_OfARegisteredPurpose_…`) CA-AZ008-1: GIVEN un propósito registrado por el anfitrión para el mod `a` con nombre `n` THEN `Bits`, `Below` y `Chance` dan lo mismo que `KeyedRandom` con el propósito `mod:a/n` y la misma clave e índice.
- [x] (`ModRandomTests.RegisterRollPurpose_SameNameInTwoMods_…`, `…_NameThatCouldLeaveThePrefix_…`, `RollPurposeRegistryTests.DeclareForMod_IdOrNameWithoutItsForm_…`) CA-AZ008-2: GIVEN dos mods que registran el mismo nombre THEN sus propósitos y tiradas son distintos; un nombre que intente salirse de su prefijo (con `/` o `:`) o vacío se rechaza. `[decisión del usuario, 2026-12-03: confirmada la recomendada: rechazar «/» y «:» en el nombre]`
- [x] (`ModRandomTests.RegisterRollPurpose_SameNameTwice_FailsNamingModAndPurpose`) CA-AZ008-3: GIVEN el mismo nombre registrado dos veces por un mod THEN falla nombrando el mod y el propósito.
- [x] (`ModRandomTests.ModApi_HasNoMemberThatGivesTheSeedOrTheKeyedRandom`, `Rolls_OfAPurposeNobodyRegistered_…`, `Rolls_OfThePurposeOfAnotherModOrOfTheGame_Throw`) CA-AZ008-4: GIVEN la superficie de `ModApi` THEN no hay ningún miembro que devuelva la semilla ni `KeyedRandom`, y un `ModRollPurpose` no registrado por ese mod lanza excepción.
- [x] (`ModRandomTests.Rolls_WithTheSameSeedAndAnyRegistrationOrder_AreTheSame`) Determinismo: dos ejecuciones con la misma semilla dan las mismas tiradas, con cualquier orden de registro.
- [x] (por construcción, sin medida) Rendimiento: sin impacto esperado — una indirección por tirada y una consulta al conjunto de propósitos registrados.

## Notas de implementación
- La firma sigue el esbozo de ADR-0021 «Interfaces» (`IModRandom`, `ModRollPurpose`); los nombres definitivos quedan en la lista dorada.
- `RegisterRollPurpose` se expone al mod por `IModSetup` (bucle-y-hash 023); aquí el adaptador lo ofrece al anfitrión.
- La validez solo durante una llamada y la cuenta de operaciones son del anfitrión (bucle-y-hash 023 y 025).

## Fuera de alcance
- Gancho de guardado del mod (guardado-y-carga 016, vertical slice). Cargador de mods (vertical slice).

## Archivos
Hasta 8 entre código y tests, con permiso del usuario (2026-12-05).
- src/ModApi/IModRandom.cs
- src/ModApi/ModApiInfo.cs
- src/ModApi/ModApi.csproj
- src/Simulation/Mods/ModRandom.cs
- src/Simulation/Randomness/RollPurposeRegistry.cs
- tests/Simulation.Tests/Randomness/ModRandomTests.cs
- tests/Simulation.Tests/Randomness/RollPurposeRegistryTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModRandomTests|FullyQualifiedName~RollPurposeRegistryTests|FullyQualifiedName~ModApiSurfaceTests"` → 40 fallan, 61 pasan (los que ya existían y `ModApi_HasNoMemberThatGivesTheSeedOrTheKeyedRandom`, que es estructural: afirma una ausencia y solo con las firmas ya se cumple).
```
ModRandomTests.Bits_OfARegisteredPurpose_AreThoseOfThePrefixedPurpose(a: 1, b: 2, c: 3, index: 4) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Mods.ModRandom.RegisterRollPurpose(String name)
RollPurposeRegistryTests.DeclareForMod_IdOrNameWithoutItsForm_IsRejectedNamingBoth(modId: "a.b", name: "n") [FAIL]
   Expected: typeof(System.ArgumentException)   Actual: typeof(System.NotImplementedException)
ModApiSurfaceTests.ModApi_SurfaceMatchesTheGoldenList [FAIL]
   The golden list records version 0.2.0 but ModApiInfo.Version is 0.1.0. Update its version line (ADR-0021 D6).
```
**Verde final** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests` → 1485 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios (tras el refactor).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- Versión del manifiesto puesta al día de 2026-12-03c a 2026-12-04c, con sus reglas (opción recomendada).
- 8 archivos entre código y tests y carpeta nueva `src/Simulation/Mods/`: con permiso del usuario (2026-12-05).

## Decisiones propias
- El nombre de un propósito de mod tiene la forma `<propósito>[@n]` de los del juego (`[a-z][a-z0-9_]*`, versión desde 2), más estricta que rechazar solo `/`, `:` y vacío. `[decisión del usuario, 2026-12-05: confirmada la recomendada; relajarla después no rompe mods, endurecerla sí]`
- El id del mod se valida en `RollPurposeRegistry.DeclareForMod` con la forma del manifiesto (ADR-0021 D4: `[a-z0-9_]+`).
- Los propósitos de mod se declaran en el mismo `RollPurposeRegistry` de la partida, para que el choque de hash con los del juego o de otro mod falle nombrando los dos.
- Un propósito no registrado, repetido o mal formado lanza `ArgumentException`.
- `ModRandom` (uno por mod) ofrece `RegisterRollPurpose` al anfitrión; `ModRollPurpose` va en `IModRandom.cs`.
- `ModApi` pasa a 0.2.0 (solo se añade: MENOR).

## Dependencias
- Depende de: production/stories/azar-determinista/historia-005-registro-de-propositos.md; historia-003-below-y-chance.md; production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md
- Va antes: production/stories/numeros-exactos/historia-017-version-de-modapi-vigilada.md (TD-065, triaje 2026-12-04)
- Condición previa: permiso del usuario para la carpeta nueva `src/Simulation/Mods/`.
- Desbloquea: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 6 de 6 (aplazados: ninguno; rendimiento por construcción, sin medida) · **Desviaciones**: soak aplazado hasta que exista SimCli (aceptada por el usuario); 8 archivos y carpeta `src/Simulation/Mods/` (permitido por el usuario, 2026-12-05); manifiesto puesto al día a 2026-12-04c (aceptado) · **Evidencias**: `ModRandomTests`, `RollPurposeRegistryTests`, `ModApiSurfaceTests`; tras `git merge main`, `dotnet test tests/Simulation.Tests` 1526 pasan, 0 fallan; build sin warnings y format sin cambios; test (58caa16) antes que implementación (51c1d52), refactor aparte (52260dd); sin soak
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios. La sugerencia sobre un registro de propósitos por partida queda anotada en bucle-y-hash 023; las demás, descartadas por el usuario · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Nombre de propósito de mod con la forma estricta `<propósito>[@n]` (`RollPurposeRegistry.DeclareForMod`) · se queda, 2026-12-05
- Id del mod validado con la forma del manifiesto, `[a-z0-9_]+` (`RollPurposeRegistry.DeclareForMod`) · se queda, 2026-12-05
- Los propósitos de mod se declaran en el `RollPurposeRegistry` de la partida (`ModRandom`) · se queda, 2026-12-05
- Un propósito no registrado, repetido o mal formado lanza `ArgumentException` (`ModRandom`, `RollPurposeRegistry`) · se queda, 2026-12-05
- Un `ModRandom` por mod ofrece `RegisterRollPurpose` al anfitrión; `ModRollPurpose` en `IModRandom.cs` · se queda, 2026-12-05
- `ModApi` pasa a 0.2.0 (`ModApiInfo`, `ModApi.csproj`, lista dorada) · se queda, 2026-12-05
