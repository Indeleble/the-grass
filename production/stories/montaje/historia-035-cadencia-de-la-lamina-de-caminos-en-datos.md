# Historia 035: La cadencia de lectura de la lámina de los caminos, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r275-montaje-035
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: salida de la 019c-1b (partida de la 019c-1): `SiteWaterProcess` recibe `cadenceSteps` y ningún dato lo da.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 y «Parámetros» (`cadencia_lamina_caminos_pasos` = 15 provisional, rango 5–60, `data/agua/` según la especificación; en el repo la carpeta es `data/water/`); CA-97 de `pruebas.md`
**Requisitos**: TR-cam-003
**ADR**: ADR-0029 (aprobado), D2; ADR-0010 (aprobado), P8; ADR-0007 (aprobado)
**Resumen del ADR**: la raíz monta cada sistema desde las tablas del contenido ya cargado; ningún valor de diseño va en el código.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content y Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en 10f30d6c)**: la clave no está en `data/` ni en `src/` (solo se cita en el comentario de `SiteWaterProcess.cs`, que la recibe por constructor). Los parámetros de desplazamiento de caminos ya tienen binding y esquema propios (034 como modelo).

## Criterios de aceptación
- [x] CA-MON035-1 (`BaseData_SiteWaterCadence_HasTheProvisionalValue`, `Load_..._IsAccepted`): `data/logistics/roads/movement.jsonc` tiene `site_water_cadence_steps` = 15, obligatoria en `movement.schema.json` con mínimo 5 y máximo 60.
- [x] CA-MON035-2 (`BaseData_SiteWaterCadence_HasTheProvisionalValue`): un test lee con `SessionBase.TableOf<RoadMovementParameters>` sobre el contenido del juego base el valor 15.
- [x] CA-MON035-3 (`Load_SiteWaterCadenceMissingOrOutOfRange_IsRejectedNamingTheKey`): un archivo sin la clave, o con 4 o con 61, no pasa la carga, y el error nombra la clave.
- [x] CA-MON035-4 (`WriteCanonical_..._HaveDifferentHashes`): el valor entra en `RoadMovementParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos.

## Hash montado
**Cambia `data_hash`; no cambia el hash de estado** (nadie lo lee hasta 019c-1b). Hash de estado de referencia, día 1 12:00 en `main`: `b8dd4e089ab7259d` (la 019a-2 lo cambiará). Soak: solo se compara.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — la clave va en movement.jsonc de caminos, con el resto de la regla 8 y el patrón de 032, 033 y 034 (sin subir schema_version), y no en data/water/, porque su único lector es caminos y los cuatro archivos ya están preparados. La especificación dice data/agua/ (dueño hidrología): si el usuario prefiere ese dueño, son otros archivos y se recuenta]`.
- En serie con cualquier otra historia de datos de `movement.jsonc`: ninguna abierta hoy.

## Fuera de alcance
- Usar el valor (019c-1b).

## Archivos (4 de producción)
- data/logistics/roads/movement.jsonc
- data/logistics/roads/movement.schema.json
- src/Content/RoadMovementBinding.cs
- src/Simulation/Roads/RoadParameters.cs
- tests/Simulation.Tests/Content/RoadSiteWaterCadenceDataTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga el valor, escrito antes que el cambio y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadSiteWaterCadenceDataTests"` — 5 fallan, 2 pasan. `BaseData_SiteWaterCadence_HasTheProvisionalValue`: `Assert.Equal() Failure: Expected: 15 / Actual: 0`; `WriteCanonical_..._HaveDifferentHashes`: `Assert.NotEqual() Failure: Strings are equal`; `Load_..._IsAccepted("5"/"60")`: `key not allowed` (el esquema aún no la admite); `Load_...MissingOrOutOfRange(null)`: `Assert.IsType() Failure: Value is null` (no se rechaza la clave ausente).
**Verde final**: `dotnet build TheGrass.sln` sin warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio; rápidas (`--filter "Category!=Slow"`) 8533 + 1615, 0 fallan; lentas 0 fallan en Content (371), Session (30) y SimCli (27). Los 7 tests de la historia en verde.
- SimCli `--seed 1 --days 1`, dos ejecuciones iguales (salvo el tiempo): día 1 12:00, paso 360, `total=b8dd4e089ab7259d` (hash de estado sin cambios); `data_hash` nuevo `a5dba1e1cc076b715463beea8997de5cda29b337a17c0b485ce325a4ce43cc4e`. Sin soak (hash de estado igual).
- Cambio de esquema: `site_water_cadence_steps`, clave obligatoria nueva (entero 5–60), sin subir `schema_version` ni migración (mismo patrón que 032, 033 y 034; confirmado por el usuario el 2026-12-17).
- Decisiones propias: la clave vive en `movement.jsonc` (decisión ya aplicada en la ficha); se lee con `Section.Count` (el esquema garantiza entero y rango), sin ampliar `QuantityConverter`; `x-class: natural` (cuenta de pasos, no tiempo en `_s/_h/_day`).

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED · Archivos: `movement.jsonc`, `movement.schema.json`, `RoadMovementBinding.cs`, `RoadParameters.cs`, `RoadSiteWaterCadenceDataTests.cs`
Sin cambios obligatorios. Premisas sin hallazgos; build, formato, rápidas y lentas de lo tocado en verde; commit `test` antes del `feat`; valor y rango iguales a los de la especificación. Sugerencia menor (no aplicada): `Section.Count` castea sin comprobar; es seguro porque el esquema valida el entero y el rango antes del binding, igual que `GameDays`.

## Dependencias
- Depende de: nada pendiente (034 Hecha).
- Desbloquea: [019c-1b](historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS; 019a-2: Cut->Built y BeingReplaced/Dismantling->Replacing aplicados como recomendada
