# Historia 021: Deuda del volcado de la superficie de `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-numeros-021
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: criterios de ADR-0021 D6
**Requisitos**: TR-mods-006
**ADR**: ADR-0021 — ModApi y mods (estado: aprobado), D6
**Resumen del ADR**: la superficie pública de `ModApi` está en una lista dorada y cada cambio sube la versión.
**Versión del ADR**: 2026-12-03
**Ensamblado**: tests (y la versión de `ModApi` si cambia el volcado)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda diferencia de contrato se ve en el volcado.
- Prohibido: cambiar la superficie pública de `ModApi`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-067: el volcado distingue la nulabilidad, los tipos anidados `protected`, `readonly` en miembros de un struct mutable y `ref readonly`, `required`, `[Obsolete]`, `static abstract` frente a `static virtual` y un valor por defecto `""` frente a `null`. — `Describe_MarksNullable*`, `Describe_TellsNullableGenericConstraintsApart`, `Describe_ListsProtectedNestedTypesOfOpenTypes`, `Describe_MarksReadOnlyMembersOfMutableStructs`, `Describe_TellsRef*`, `Describe_MarksRequiredMembersAndTheConstructorsThatSetThem`, `Describe_MarksObsoleteTypesAndMembers`, `Describe_TellsStaticAbstractFromStaticVirtual`, `Describe_QuotesTextDefaultsApartFromNull`. Límite: no se ve la nulabilidad dentro de la lista de bases ni de las restricciones de tipo.
- [x] TD-068: se anotan los valores de las constantes públicas salvo una lista cerrada (`DetMath.Version`, `ModApiInfo.Version`). — `Describe_ListsTheValuesOfVisibleConstants`, `Describe_VersionConstantsOfModApi_AreListedWithoutValue`
- [x] TD-070: tienen test las ramas del volcado: restricciones `class`, `new()`, de tipo y de varianza, indexadores, `ref struct`, interfaces, eventos y campos `protected`. — `Describe_ListsReferenceConstructorAndTypeConstraints`, `Describe_ListsVarianceWithoutConstraints`, `Describe_ListsIndexersWithTheirParameters`, `Describe_ListsRefStructs`, `Describe_ListsInterfacesWithTheirBaseInterfacesAndEvents`, `Describe_ListsProtectedFieldsAndEventsOfOpenTypes`

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04; adelantada el 2026-12-05 sin esperar a `IMod` (decisión del usuario: centrarse en la deuda). Se prueba con tipos de ejemplo en los tests.
- Si cambian líneas de la lista dorada solo por el formato del volcado, se sube PARCHE y se anota.
- Si `ModApiSurface.cs` crece, separar la lista dorada en otro archivo, en un commit de refactor.

## Fuera de alcance
- TD-105 (comparar la versión con el historial de git).

## Archivos
- tests/Simulation.Tests/Arquitectura/ModApiSurface.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceTests.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceGolden.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt
- src/ModApi/ModApi.csproj
- src/ModApi/ModApiInfo.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModApiSurfaceTests" --logger "console;verbosity=minimal"` → `Con error: 14, Superado: 27, Total: 41`

| Test | El volcado actual dice |
|---|---|
| `Describe_ListsOnlyVisibleMembersWithTheirSignatures` | `event System.EventHandler Changed` (sin `?`) |
| `Describe_ListsGenericConstraintsVarianceAndNullDefaults` | `Name(System.String label = default)` no encontrado con `?` |
| `Describe_MarksNullableReferencesWhereverTheyAppear` | `event System.EventHandler`1[System.String] Raised` |
| `Describe_MarksNullableReferencesStoredAsTheContextOfTheType` | `System.String First(System.String left…` |
| `Describe_TellsNullableGenericConstraintsApart` | `TMaybe Take(TStrict strict, …` |
| `Describe_ListsProtectedNestedTypesOfOpenTypes` | solo las 2 líneas del tipo exterior |
| `Describe_MarksReadOnlyMembersOfMutableStructs` | `method System.Int32 Peek()` |
| `Describe_TellsRefFromRefReadOnly` | `Read(in System.Int32 source)` |
| `Describe_TellsRefFieldsApart` | línea `field ref …` no encontrada |
| `Describe_MarksRequiredMembersAndTheConstructorsThatSetThem` | `constructor (System.Int32 size)` |
| `Describe_MarksObsoleteTypesAndMembers` | `constructor (System.Int32 size)` sin marca |
| `Describe_TellsStaticAbstractFromStaticVirtual` | `method static System.Int32 Needed()` |
| `Describe_QuotesTextDefaultsApartFromNull` | `System.String empty = default` |
| `Describe_ListsTheValuesOfVisibleConstants` | `field const System.Boolean Enabled` sin valor |

Los tests de TD-070 (restricciones, varianza, indexadores, `ref struct`, interfaces, eventos y campos `protected`) pasan desde el principio: la deuda es de cobertura de ramas que ya existían. `Describe_VersionConstantsOfModApi_AreListedWithoutValue` también pasa de entrada: protege la lista cerrada.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → `Con error: 0, Superado: 1763, Total: 1763`. `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios.

**Versión de `ModApi`**: 0.2.0 → 0.2.1 (PARCHE, ADR-0021 D6). La superficie no cambia; la única línea dorada distinta es por el formato: `RationalAccumulator property System.Int64 Remainder { get; }` → `{ readonly get; }` (el compilador marca así el `get` automático de un struct mutable). La versión de ensamblado sigue en 0.2.0.0.

**Soak**: no aplica (no cambia la simulación).

**Revisión** (2026-12-05, sin subagentes, misma sesión): APPROVED WITH SUGGESTIONS. Corregido en ella: los caracteres de control se escribían crudos (`test` y `fix` propios).

## Decisiones propias
- Marcas del volcado: `?`, `class?`, `notnull`, `ref`/`ref readonly`, `readonly`, `required`, `sets-required`, `obsolete`/`obsolete-error` (el mensaje no se anota), `static abstract`/`static virtual`.
- El `[Obsolete]` que pone el compilador (constructores con `required`, `ref struct`) se ignora, reconocido por su mensaje.
- Texto y `char` van entre comillas y escapados; `null` y `default` siguen escribiéndose `default`.
- Se anotan también las constantes `protected` visibles y las `const decimal`.
- La lista cerrada sin valor está en `ModApiSurface.UnrecordedValues`.
- La lista dorada pasó a `ModApiSurfaceGolden` (`AssertMatches`, `Find`); los nombres de tipo y los parámetros genéricos, a `SurfaceTypeName` dentro de `ModApiSurface.cs`.
- `ModApiSurface` (unas 330 líneas) y la clase de tests pasan del umbral orientativo de 300: un método por clase de miembro, y separar los fixtures habría pedido un séptimo archivo.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-017-version-de-modapi-vigilada.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: sin bloqueos; avisos: cerrada sin /story-readiness (aceptado); sugerencias de la revisión 1 a 3 (nulabilidad en bases y restricciones de tipo, atributos de análisis de nulos, `this` de extensión) quedan para que la sesión principal las anote como una deuda; la 4, descartada. ModApi 0.2.0 → 0.2.1 aceptado · **Evidencias**: `dotnet build` sin warnings, `dotnet test tests/Simulation.Tests` 1763/1763, `dotnet format --verify-no-changes` sin cambios; test (`de66eb7`) antes que implementación (`d5f698c`), refactor aparte (`8907d53`); soak no aplica; sin capturas
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios (sesión de desarrollo) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Marcas del volcado `?`, `class?`, `notnull`, `ref`/`ref readonly`, `readonly`, `required`, `sets-required`, `obsolete`/`obsolete-error` sin el mensaje, `static abstract`/`static virtual` (`ModApiSurface.cs`) · se queda, 2026-12-05
- El `[Obsolete]` que pone el compilador se ignora, reconocido por su mensaje (`ModApiSurface.cs`) · se queda, 2026-12-05
- Texto y `char` entre comillas y escapados; `null` y `default` se escriben `default` (`ModApiSurface.cs`) · se queda, 2026-12-05
- Se anotan también las constantes `protected` visibles y las `const decimal` (`ModApiSurface.cs`) · se queda, 2026-12-05
- Lista cerrada de constantes sin valor en `ModApiSurface.UnrecordedValues` · se queda, 2026-12-05
- Lista dorada en `ModApiSurfaceGolden`; nombres de tipo y parámetros genéricos en `SurfaceTypeName` · se queda, 2026-12-05
- `ModApiSurface` y su clase de tests pasan del umbral orientativo de 300 líneas · se queda, 2026-12-05
