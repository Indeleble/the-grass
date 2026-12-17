# Historia 034: El radio de rescate de los caminos, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r248-montaje-034
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 y «Parámetros» (`radio_rescate_max_m` = 20, rango 5–100 m)
**Requisitos**: TR-cam-003
**ADR**: ADR-0029 (aprobado), D2; ADR-0007 (aprobado)
**Resumen del ADR**: la raíz monta cada sistema desde las tablas del contenido ya cargado; ningún valor de diseño va en el código.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content y Simulation (`src/Simulation/Roads/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 58697189)**: el radio no está en `data/` ni en `src/`. Los parámetros de desplazamiento de la regla 8 están en `data/logistics/roads/movement.jsonc` y los carga `RoadMovementBinding` en `RoadMovementParameters` (`RoadParameters.cs`), los mismos cuatro archivos que toca la [032](historia-032-longitud-de-suavizado-en-datos.md).

## Criterios de aceptación
- [ ] CA-MON034-1: `data/logistics/roads/movement.jsonc` tiene `rescue_max_radius_m` = 20, obligatoria en `movement.schema.json` con mínimo 5 y máximo 100.
- [ ] CA-MON034-2: un test obtiene con `SessionBase.TableOf<RoadMovementParameters>` sobre el contenido del juego base el valor 20.
- [ ] CA-MON034-3: un archivo sin la clave, o con 4 o con 101, no pasa la carga, y el error nombra la clave.
- [ ] CA-MON034-4: el valor entra en `RoadMovementParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos.

## Hash montado
**Cambia `data_hash`; no cambia el hash de estado** (nadie lee el valor hasta caminos 020 y montaje 019c-2). El soak solo se compara con la línea base por sus hashes de estado.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — historia de datos aparte de caminos 020, como la 032 y la 033, porque clave, esquema y binding llevaban la 020 de 4 a 8 archivos de producción]`.
- `[PREGUNTA: aplicada la recomendada — la clave se llama rescue_max_radius_m (inglés, ADR-0026; la especificación la cita como radio_rescate_max_m) y va en movement.jsonc, con el resto de la regla 8]`.
- El valor sale sin cambios de la especificación aprobada: no es un ajuste de balance. El cambio de esquema se anota en el informe; si la clave obligatoria nueva pide subir `schema_version` y escribir una migración que no quepa en los archivos listados, se para y se consulta.

## Fuera de alcance
- Usar el valor en el rescate (caminos 020) o montarlo (019c-2).

## Archivos (4 de producción)
- data/logistics/roads/movement.jsonc
- data/logistics/roads/movement.schema.json
- src/Content/RoadMovementBinding.cs
- src/Simulation/Roads/RoadParameters.cs
- tests/Simulation.Tests/Content/RoadRescueRadiusDataTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga el valor, escrito antes que el cambio y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadRescueRadiusDataTests"`, con solo la firma `RescueMaxRadiusM` (sin binding, sin clave, sin hash): 5 fallan, 2 pasan.
- `BaseData_RescueMaxRadius_HasTheApprovedValue`: `Assert.Equal() Failure: Expected: 20, Actual: 0`
- `Load_..._MissingOrOutOfRange_...(null)`: `Assert.IsType() Failure: Value is null, Expected: typeof(ContentLoadException)`
- `Load_..._AtTheEndsOfTheRange_IsAccepted("5")` y `("100")`: `Assert.Null() Failure: [rescue_max_radius_m] key not allowed`
- `WriteCanonical_TablesThatDifferOnlyInTheRescueMaxRadius_HaveDifferentHashes`: `Assert.NotEqual() Failure: Strings are equal`
- Pasan ya `("4")` y `("101")`, porque el esquema anterior rechaza la clave entera; con la clave admitida quedan sostenidos por `minimum` y `maximum`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [032](historia-032-longitud-de-suavizado-en-datos.md) (toca los mismos cuatro archivos). En serie con la 032 y la [033](historia-033-horas-de-retirar-planta-en-datos.md): después de ellas, no a la vez.
- Desbloquea: [caminos 020](../caminos/historia-020-rescate.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
