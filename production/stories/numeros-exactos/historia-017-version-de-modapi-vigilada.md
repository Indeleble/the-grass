# Historia 017: La superficie de `ModApi` obliga a subir la versión

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-numeros-017
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: criterios de ADR-0021 D6
**Requisitos**: TR-determinismo-004 (tipos numéricos públicos)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1, D6
**Resumen del ADR**: `ModApi` es la superficie pública con versión; una lista dorada la vigila.
**Versión del ADR**: 2026-12-03
**Ensamblado**: ModApi, tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo cambio de superficie sube la versión.
- Prohibido: que `ModApi` referencie `Simulation` o Godot.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N017-1 (TD-065): GIVEN una lista dorada que guarda la versión WHEN cambian líneas de la superficie sin cambiar `ModApiInfo.Version` THEN el test falla y lo dice. — `AssertMatches_SurfaceChangedWithTheSameVersion_FailsSayingSo`, `ModApi_SurfaceMatchesTheGoldenList`
- [x] CA-N017-2 (TD-066): la versión de `ModApi.csproj` tiene un solo origen, o un test compara `Version` y `AssemblyVersion` con `ModApiInfo.Version`. — `PackageVersion_IsTheApiVersion`, `AssemblyVersion_IsMajorMinorOfTheApiVersion`
- [x] CA-N017-3 (TD-069): el test encuentra la lista dorada con compilación de rutas deterministas. — `FindGoldenList_FromTheTestOutput_FindsTheFileInTheSourceTree` y la ejecución con `ContinuousIntegrationBuild=true`
- [x] TD-071: `GenericParameter` por debajo de 30 líneas y sin ternarios anidados (refactor en commit aparte). — commit `refactor(numeros-exactos-017)`, `Describe_ListsGenericConstraintsVarianceAndNullDefaults`

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04 (`production/informes/deuda-tecnica.md`).

## Fuera de alcance
- TD-067, TD-068 y TD-070: esperan a `IMod`, `IModSaveHook` o constantes de contrato.

## Archivos
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceTests.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurface.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModApiSurfaceTests" --logger "console;verbosity=minimal"` (solo firmas): 14 fallan, 6 pasan, 20 en total.
- `AssertMatches_*` (CA-N017-1), p. ej. `AssertMatches_SurfaceChangedWithTheSameVersion_FailsSayingSo`: `Expected: typeof(Xunit.Sdk.XunitException) Actual: typeof(System.NotImplementedException)`.
- `FindGoldenList_*` y `ModApi_SurfaceMatchesTheGoldenList` (CA-N017-3): `System.NotImplementedException ... at ModApiSurface.FindGoldenList`.

CA-N017-3, defecto reproducido con el código anterior (`dotnet test ... -p:ContinuousIntegrationBuild=true`): `ModApi_SurfaceMatchesTheGoldenList` → `DirectoryNotFoundException : Could not find a part of the path 'C:\_\tests\Simulation.Tests\Arquitectura\modapi-superficie.txt'`.

CA-N017-2: `PackageVersion_IsTheApiVersion` pasa desde el principio porque las versiones ya coinciden; se comprobó que falla poniendo temporalmente `<Version>0.2.0</Version>` en `ModApi.csproj`: `Expected: "0.1.0" Actual: "0.2.0"` (cambio revertido, sin commit).
**Verde final** (lo rellena /dev-story):

- `dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"`: 1395 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios.
- `dotnet test ... -p:ContinuousIntegrationBuild=true --filter "FullyQualifiedName~ModApiSurfaceTests"`: 21 pasan, 0 fallan (repetido tras la revisión).

**Desviaciones y decisiones**:
- `/story-readiness` no se ejecutó antes de empezar.
- Sin soak: la historia no cambia la simulación.
- Sin subagentes (`sesiones.md`, ahorro de tokens): implementó la propia sesión.
- CA-N017-2: se eligió la segunda opción del criterio (un test) y `ModApi.csproj` no cambia. Decisión del usuario, 2026-12-05: se queda.
- La lista dorada guarda la versión en una primera línea `# version X.Y.Z`. Decisión del usuario, 2026-12-05: se queda.
- La lista se busca subiendo desde la carpeta de salida de los tests, sin tocar el `.csproj` de tests. Decisión del usuario, 2026-12-05: se queda.
- Antes del refactor de TD-071 se añadió un test de caracterización (restricciones genéricas, varianza y valor nulo por defecto), en commit propio. Decisión del usuario, 2026-12-05: se queda.
- `/revisar-codigo` (en la sesión de desarrollo): APPROVED WITH SUGGESTIONS, sin cambios obligatorios.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md
- Desbloquea: production/stories/azar-determinista/historia-008-azar-de-mods.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no aplica: la simulación no cambia.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — no aplica: nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: `/story-readiness` no se ejecutó antes de empezar; `ModApi.csproj` no figura en «Archivos» (no cambia) y el campo «Rama» es el de la sesión: aceptado por el usuario · **Evidencias**: `dotnet build` sin warnings, 1395 tests en verde, `dotnet format --verify-no-changes` sin cambios, 21 tests de `ModApiSurfaceTests` en verde con `ContinuousIntegrationBuild=true`; soak no aplica; sin captura
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Deuda**: TD-065, TD-066, TD-069 y TD-071 cerradas; nueva TD-105. Las demás sugerencias de la revisión se descartan (decisión del usuario).

## Decisiones fuera del diseño
- La versión del paquete se vigila con un test, sin generarla desde un solo origen (`ModApiSurfaceTests.cs`) · se queda, 2026-12-05
- La lista dorada guarda la versión como primera línea `# version X.Y.Z` (`modapi-superficie.txt`) · se queda, 2026-12-05
- La lista dorada se busca subiendo desde la carpeta de salida de los tests (`ModApiSurface.cs`) · se queda, 2026-12-05
- Test de caracterización en commit propio antes del refactor de TD-071 (`ModApiSurfaceTests.cs`) · se queda, 2026-12-05
