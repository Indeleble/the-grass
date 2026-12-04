# Historia 011: Test de superficie de `ModApi`

> **Épica**: numeros-exactos (`production/epics/numeros-exactos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-numeros-011
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), regla 17
**Pruebas**: criterios de ADR-0021 («Criterios de validación» 6, parte de superficie)
**Requisitos**: TR-determinismo-003, TR-determinismo-004 (su parte para mods)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1, D6, D12; ADR-0004 (estado: aprobado)
**Resumen del ADR**: los tipos numéricos ya nacen en `TheGrass.ModApi.Numerics`; `ModApi` lleva versión semántica (`ModApiInfo.Version`, `0.x` hasta el cargador) y su superficie pública se compara con una lista dorada.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0004 2026-11-30
**Ensamblado**: ModApi
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo BCL, contratos con versión; todo cambio de la superficie actualiza la lista dorada y la versión.
- Prohibido: referenciar Godot, `Simulation`, `Content`, `Presentation` ni `Game`; duplicar los tipos numéricos en `Simulation`; `float`; JsonSchema.Net u otro paquete externo.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-N011-1: GIVEN el ensamblado `TheGrass.ModApi` WHEN se enumeran sus tipos y miembros públicos en orden ordinal THEN coinciden línea a línea con la lista dorada del repositorio. — `ModApi_SurfaceMatchesTheGoldenList`, `Describe_*`
- [x] CA-N011-2: GIVEN una superficie de prueba con un miembro añadido, quitado o con la firma cambiada WHEN se compara THEN el test falla y nombra el tipo y el miembro. — `AssertMatches_AddedMember_…`, `_RemovedMember_…`, `_ChangedSignature_…`
- [x] CA-N011-3: GIVEN `ModApiInfo.Version` THEN es `MAYOR.MENOR.PARCHE` con MAYOR = 0, y la versión del ensamblado es `MAYOR.MENOR.0.0`. — `Version_IsSemanticWithMajorZero`, `AssemblyVersion_IsMajorMinorOfTheApiVersion`
- [x] CA-N011-4 (sugerencia de `/revisar-codigo` de la historia 013, 2026-12-04): GIVEN el ensamblado `TheGrass.ModApi` WHEN se leen sus referencias THEN no referencia `TheGrass.Simulation`, `TheGrass.Content`, `TheGrass.Presentation` ni `TheGrass.Game` (ADR-0021, pautas). — ya cubierto: `ReferenciasProhibidasTests.Ensamblado_NoReferenciaNadaProhibido` y `ReferenciaVetada_SeDetecta`
- [x] Determinismo: el volcado de la superficie no depende del orden de la reflexión. — `Describe_DoesNotDependOnTheOrderOfTheTypes`
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- La lista dorada nace con los tipos numéricos ya creados (historias 013, 002, 012, 014, 003, 007 a 009); la 014 añade `IComparable<T>` en las cuatro magnitudes y en `Ratio`, y los operadores `< > <= >=` de `Ratio`.
- Desde esta historia, toda historia que cambie la superficie de `ModApi` actualiza `modapi-superficie.txt` y la versión según D6.
- `DetMath.Version` no es la versión de `ModApi`.

## Fuera de alcance
- Compatibilidad F1 y `1.0.0` (cargador, vertical slice: registro-de-contenido 014 y 015).

## Archivos
- src/ModApi/ModApiInfo.cs
- src/ModApi/ModApi.csproj (versión del ensamblado)
- tests/Simulation.Tests/Arquitectura/ModApiSurface.cs
- tests/Simulation.Tests/Arquitectura/ModApiSurfaceTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ModApiSurfaceTests" --logger "console;verbosity=minimal"` (solo firmas: `ModApiSurface` sin cuerpo y `ModApiInfo.Version = ""`)
```
Con error: 11, Superado: 0, Total: 11
ModApi_SurfaceMatchesTheGoldenList, Describe_* (3), AssertMatches_* (5):
   System.NotImplementedException : The method or operation is not implemented.
Version_IsSemanticWithMajorZero:
   Assert.Matches() Failure: Pattern not found in value — Value: ""
AssemblyVersion_IsMajorMinorOfTheApiVersion:
   ModApiInfo.Version does not parse.
```
CA-N011-4 no tiene fallo inicial: `ReferenciasProhibidasTests` ya prohíbe en `ModApi` los cuatro ensamblados (filas `ReferenciaVetada_SeDetecta` y `Ensamblado_NoReferenciaNadaProhibido`), así que no se ha tocado.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=minimal"` → 1154 superados, 0 fallan · `dotnet build` 0 advertencias · `dotnet format TheGrass.sln --verify-no-changes` sin cambios.
Soak: no cambia la simulación (solo la versión de `ModApi` y tests).

**Desviaciones**:
- Implementado por la propia sesión, sin `godot-csharp-specialist` (regla de ahorro de `sesiones.md`).
- `/story-readiness` no se ejecutó.
- Manifiesto: la historia se escribió con 2026-12-03c; actualizada a 2026-12-04c (reglas de la capa).
- `ReferenciasProhibidasTests.cs` no se toca (CA-N011-4 ya cubierto); `ModApiSurface.cs` se añade a «Archivos».

**Decisiones propias** (en `ModApiSurface.cs` salvo indicación):
- La lista incluye los miembros `protected` de tipos no sellados; no incluye los tipos anidados `protected`.
- De las constantes se anota la firma, no el valor (así `DetMath.Version` no obliga a tocar la lista); de los miembros de enum, sí el valor.
- Los nombres de parámetro, los valores por defecto, `params`/`ref`/`in`/`out`, `init` y las restricciones genéricas cuentan como firma; la nulabilidad de referencias no se anota.
- La lista dorada se lee del árbol de fuentes con `[CallerFilePath]` y no se regenera sola: el fallo lista las líneas `-` y `+`.
- `ModApi.csproj` repite la versión (`Version` y `AssemblyVersion` literales); un test compara la del ensamblado.
- La versión queda en `0.1.0`: la lista dorada nace con ella.

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-009-distribuciones.md; historia-003-acumulador-racional.md; historia-002-cantidades-por-magnitud.md
- Desbloquea: production/stories/azar-determinista/historia-008-azar-de-mods.md; production/stories/comandos/historia-015-comandos-en-modapi.md; production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: no cambia la simulación
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: nada visible
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: aceptadas por el usuario: CA-N011-4 ya cubierto por tests anteriores (sin fallo inicial, `ReferenciasProhibidasTests.cs` sin tocar) y `ModApiSurface.cs` añadido a «Archivos»; implementado sin `godot-csharp-specialist`; sin `/story-readiness`. Avisos anotados como deuda (TD-065 a TD-071) · **Evidencias**: `ModApiSurfaceTests`, `ReferenciasProhibidasTests`; tras `git merge main`, 1249/1249 tests, `dotnet build` con 0 advertencias y `dotnet format --verify-no-changes` sin cambios; soak N/A (sin cambios de la rama en `src/Simulation` ni `data/`)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- La lista incluye los miembros `protected` de tipos no sellados, no los tipos anidados `protected` (`ModApiSurface.cs`) · se queda, 2026-12-04 (recomendada)
- De las constantes se anota la firma, no el valor; de los miembros de enum, también el valor (`ModApiSurface.cs`) · se queda, 2026-12-04 (recomendada)
- Cuentan como firma los nombres de parámetro, los valores por defecto, `params`/`ref`/`in`/`out`, `init` y las restricciones genéricas; la nulabilidad de referencias no (`ModApiSurface.cs`) · se queda, 2026-12-04 (recomendada)
- La lista dorada se lee del árbol de fuentes con `[CallerFilePath]` y no se regenera sola (`ModApiSurfaceTests.cs`) · se queda, 2026-12-04 (recomendada)
- `ModApi.csproj` repite la versión en literales y un test compara la del ensamblado (`ModApi.csproj`) · se queda, 2026-12-04 (recomendada)
- La versión queda en `0.1.0` (`ModApiInfo.cs`) · se queda, 2026-12-04 (recomendada)
