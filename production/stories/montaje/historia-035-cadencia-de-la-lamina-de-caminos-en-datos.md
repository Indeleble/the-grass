# Historia 035: La cadencia de lectura de la lámina de los caminos, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Lista (/story-readiness del 2026-12-18 contra `main` en 10f30d6c)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-montaje-035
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
- [ ] CA-MON035-1: `data/logistics/roads/movement.jsonc` tiene `site_water_cadence_steps` = 15, obligatoria en `movement.schema.json` con mínimo 5 y máximo 60.
- [ ] CA-MON035-2: un test lee con `SessionBase.TableOf<RoadMovementParameters>` sobre el contenido del juego base el valor 15.
- [ ] CA-MON035-3: un archivo sin la clave, o con 4 o con 61, no pasa la carga, y el error nombra la clave.
- [ ] CA-MON035-4: el valor entra en `RoadMovementParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos.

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
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: nada pendiente (034 Hecha).
- Desbloquea: [019c-1b](historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
