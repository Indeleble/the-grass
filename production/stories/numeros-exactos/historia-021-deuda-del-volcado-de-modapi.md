# Historia 021: Deuda del volcado de la superficie de `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: En curso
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
- [ ] TD-067: el volcado distingue la nulabilidad, los tipos anidados `protected`, `readonly` en miembros de un struct mutable y `ref readonly`, `required`, `[Obsolete]`, `static abstract` frente a `static virtual` y un valor por defecto `""` frente a `null`.
- [ ] TD-068: se anotan los valores de las constantes públicas salvo una lista cerrada (`DetMath.Version`, `ModApiInfo.Version`).
- [ ] TD-070: tienen test las ramas del volcado: restricciones `class`, `new()`, de tipo y de varianza, indexadores, `ref struct`, interfaces, eventos y campos `protected`.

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

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-017-version-de-modapi-vigilada.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
