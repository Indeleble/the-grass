# Historia 019p: Los parámetros de caminos, visibles para la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Refactor
> **Estimación**: S
> **Rama**: sesion/r228-montaje-019p
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 2 y 13
**Requisitos**: TR-cam-008
**ADR**: ADR-0029 (aprobado), D1 y D2; ADR-0007 (aprobado)
**Resumen del ADR**: la raíz está en `Simulation` y recibe el contenido ya cargado; lee sus tablas por el tipo del registro (`SessionBase.TableOf<T>`).
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Roads/`) y Content
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-16)**: `RoadType` está declarado en `src/Content/RoadTypeBinding.cs`, `RoadJunctionParameters` en `RoadJunctionBinding.cs` y `RoadMovementParameters` (con sus registros anidados) en `RoadMovementBinding.cs`. `Simulation` no referencia `Content`. Ningún otro archivo de `src/` ni de `tools/` los nombra, y nadie construye `RoadPlanRules` en `src/`. Es el mismo caso que ya está resuelto con `TerraformingParameters` y `HydrologyParameters`, que viven en `Simulation`.

## Criterios de aceptación
- [ ] CA-MON019p-1: `RoadType`, `RoadJunctionParameters` y `RoadMovementParameters` se declaran en `TheGrass.Simulation.Roads`; los tres `*Binding` de `Content` siguen cargándolos desde los mismos archivos de `data/`.
- [ ] CA-MON019p-2: un test de `Simulation.Tests` obtiene con `SessionBase.TableOf<T>` las tres tablas del contenido del juego base.
- [ ] CA-MON019p-3: el hash del contenido del juego base es el mismo que en `main` (test con el valor tomado antes del cambio).

## Hash montado
No lo cambia. El soak solo se compara con la línea base.

## Notas de implementación
- Es un traslado: no cambia ningún campo, validación ni valor. Si algún registro arrastra a `Simulation` un tipo que solo existe en `Content`, se para y se consulta.
- TDD: el test que falla primero es CA-MON019p-2, con la firma nueva ya declarada para que compile.

## Fuera de alcance
- Construir `RoadPlanRules` (019a). Factores de superficie (`RoadSurfaceBinding`).

## Archivos (4 de producción)
- src/Simulation/Roads/RoadParameters.cs (nuevo)
- src/Content/RoadTypeBinding.cs
- src/Content/RoadJunctionBinding.cs
- src/Content/RoadMovementBinding.cs
- tests/Simulation.Tests/Roads/RoadParametersVisibilityTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Refactor · **Exigido**: test xUnit escrito antes que el traslado y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadParametersVisibilityTests"`, con las firmas vacías en `Simulation.Roads` y los tipos todavía en `Content`. Falla la aserción `Assert.Null(exception)` de los tres tests de CA-MON019p-2; el test del hash (caracterización, CA-MON019p-3) pasa.
- `TableOf_RoadType_IsFoundInTheBaseGame` — `Assert.Null() Failure: Value is not null` · `The content has no table of 'RoadType'.`
- `TableOf_RoadJunctionParameters_IsFoundInTheBaseGame` — `Assert.Null() Failure: Value is not null` · `The content has no table of 'RoadJunctionParameters'.`
- `TableOf_RoadMovementParameters_IsFoundInTheBaseGame` — `Assert.Null() Failure: Value is not null` · `The content has no table of 'RoadMovementParameters'.`

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. No toca `src/Simulation/Session/`: puede ir en paralelo con 020a y 020b.
- Desbloquea: [019a](historia-019a-red-y-comandos-de-caminos-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
