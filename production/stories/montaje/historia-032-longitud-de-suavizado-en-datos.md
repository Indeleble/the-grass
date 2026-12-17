# Historia 032: La longitud de suavizado de los caminos, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-17)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r239-montaje-032
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 3 y «Parámetros» (`longitud_suavizado_m` = 8, rango 2–30 m)
**Requisitos**: TR-cam-008
**ADR**: ADR-0029 (aprobado), D2; ADR-0007 (aprobado)
**Resumen del ADR**: la raíz recibe el contenido ya cargado y monta `RoadPlanRules` desde sus tablas; ningún valor de diseño va en el código.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content y Simulation (`src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: `smoothing_length_m` no está en ningún archivo de `data/` (solo en `RoadElevationRules.SmoothingLengthMm` y en tests). Su vecino de la misma regla, `max_terrain_adjustment_m`, está en `data/logistics/roads/movement.jsonc` y lo carga `RoadMovementBinding` en `RoadMovementParameters` (en `Simulation` desde la 019p).

## Criterios de aceptación
- [x] CA-MON032-1: `data/logistics/roads/movement.jsonc` tiene `smoothing_length_m` = 8, obligatoria en `movement.schema.json` con mínimo 2 y máximo 30. — `BaseData_SmoothingLength_HasTheApprovedValue`, `Load_SmoothingLengthAtTheEndsOfTheRange_IsAccepted`
- [x] CA-MON032-2: un test obtiene con `SessionBase.TableOf<RoadMovementParameters>` sobre el contenido del juego base el valor 8. — `BaseData_SmoothingLength_HasTheApprovedValue`
- [x] CA-MON032-3: un archivo sin la clave, o con 1 o con 31, no pasa la carga, y el error nombra la clave. — `Load_SmoothingLengthMissingOrOutOfRange_IsRejectedNamingTheKey`
- [x] CA-MON032-4: el valor entra en `RoadMovementParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos. — `WriteCanonical_TablesThatDifferOnlyInTheSmoothingLength_HaveDifferentHashes`

## Hash montado
**Cambia `data_hash`; no cambia el hash de estado** (nadie lee el valor hasta la 019a-1). El soak solo se compara con la línea base por sus hashes de estado.

## Notas de implementación
- `RoadParametersVisibilityTests.Hash_OfTheMovedTables_IsTheOneFromBeforeTheMove` (019p) pina el hash de esta tabla y **se pondrá en rojo**: se borra aquí, como prevé el punto 1 de la revisión de la 019p.
- `[PREGUNTA: aplicada la recomendada — la clave va en movement.jsonc, junto a max_terrain_adjustment_m, que es el otro parámetro del alzado; la alternativa es junctions.jsonc, donde está junction_ramp_m]`.
- El valor sale sin cambios de la especificación aprobada: no es un ajuste de balance. El cambio de esquema se anota en el informe; si la clave obligatoria nueva pide subir `schema_version` y escribir una migración que no quepa en los archivos listados, se para y se consulta.

## Fuera de alcance
- Construir `RoadPlanRules` (019a-1). `plant_removal_h` (033). El «/ 4» del muestreo de la regla 3.

## Archivos (4 de producción)
- data/logistics/roads/movement.jsonc
- data/logistics/roads/movement.schema.json
- src/Content/RoadMovementBinding.cs
- src/Simulation/Roads/RoadParameters.cs
- tests/Simulation.Tests/Content/RoadSmoothingLengthDataTests.cs (nuevo)
- tests/Simulation.Tests/Roads/RoadParametersVisibilityTests.cs (se borra el test del hash)
- tests/Simulation.Tests/Roads/RoadPlanJunctionsTests.cs (solo un comentario, de la revisión)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga el valor, escrito antes que el cambio y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadSmoothingLengthDataTests"`, con la propiedad declarada pero sin clave, binding ni hash: 5 fallan, 2 pasan (1 y 31, que se rechazan ya porque la clave no está permitida).
- `BaseData_SmoothingLength_HasTheApprovedValue`: `Assert.Equal() Failure · Expected: 8 · Actual: 0`
- `WriteCanonical_TablesThatDifferOnlyInTheSmoothingLength_HaveDifferentHashes`: `Assert.NotEqual() Failure: Strings are equal`
- `Load_SmoothingLengthMissingOrOutOfRange_IsRejectedNamingTheKey(null)`: `Assert.IsType() Failure: Value is null · Expected: ContentLoadException`
- `Load_SmoothingLengthAtTheEndsOfTheRange_IsAccepted("2" y "30")`: `Assert.Null() Failure · movement.jsonc:1 [smoothing_length_m] key not allowed`
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9720 pasan, 0 fallan; `dotnet format TheGrass.sln --verify-no-changes` limpio.
- Lentas (`Category=Slow`): Content 371, Session 14, Roads 3 y SimCli 27, todas en verde.
- SimCli `--seed 1 --days 1`, parado tras su primer punto de control: día 1 12:00, paso 360, `total=f0111ffd7b28c296` (hash de estado sin cambios); `data_hash` nuevo `3a0357639988be26e68d959edd660d607896fa4b77296f23d42ca93e90d1fd20`. Sin soak (D18).
- Cambio de esquema: clave obligatoria nueva, sin subir `schema_version` ni migración (mismo criterio que caminos-028, `d266bb82`).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: RoadParameters.cs, RoadMovementBinding.cs, movement.jsonc, movement.schema.json
1. `RoadPlanJunctionsTests.cs:306` decía que `smoothing_length_m` no estaba en `data/` — Consecuencia: quien haga la 019a-1 leería un dato falso — Propuesta: arreglado en el commit `test(montaje-032): corrige el comentario…`

## Dependencias
- Depende de: ninguna sin hacer (019p implementada). No toca `src/Simulation/Session/` ni comparte archivos con la [033](historia-033-horas-de-retirar-planta-en-datos.md): puede ir en paralelo.
- Desbloquea: [019a-1](historia-019a-1-red-de-caminos-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decisiones propias confirmadas por el usuario: CA-3 de 019p fija las tres tablas de caminos; claves nuevas en data/ sin subir schema_version.
