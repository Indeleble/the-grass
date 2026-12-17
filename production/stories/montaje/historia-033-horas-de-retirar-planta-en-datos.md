# Historia 033: Las horas de retirar una planta, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r245-montaje-033
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), regla 13 y «Parámetros» (`horas_retirar_planta` = 1, rango 0,1–8 h)
**Requisitos**: TR-terra-002, TR-cam-008
**ADR**: ADR-0029 (aprobado), D2; ADR-0007 (aprobado)
**Resumen del ADR**: la raíz monta cada sistema desde las tablas del contenido ya cargado; ningún valor de diseño va en el código.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Content y Simulation (`src/Simulation/World/Terraforming/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: `plant_removal_h` no está en `data/`; `RoadWorkRates.PlantRemovalWork` y `SegmentWork.Of` lo reciben como argumento. **El dueño es terraformación**: lo definen su especificación aprobada y la de recolección («No es de recolección: lo define terraformación y se comparte»). El comentario de `data/world/terraforming/terraforming.jsonc:3-4` y la ficha terraformación 001 dicen que es de recolección: están desfasados.

## Criterios de aceptación
- [ ] CA-MON033-1: `data/world/terraforming/terraforming.jsonc` tiene `plant_removal_h` = 1, obligatoria en `terraforming.schema.json` con mínimo 0,1, máximo 8 y `x-flow: false`; el comentario de cabecera deja de atribuírsela a recolección.
- [ ] CA-MON033-2: un test obtiene con `SessionBase.TableOf<TerraformingParameters>` sobre el contenido del juego base `PlantRemoval` = 1 h (3 600 000 ms).
- [ ] CA-MON033-3: un archivo sin la clave, o con 0 o con 9, no pasa la carga, y el error nombra la clave.
- [ ] CA-MON033-4: el valor entra en `TerraformingParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos.

## Hash montado
**Cambia `data_hash`; no cambia el hash de estado** (nadie lee el valor hasta la 019b). El soak solo se compara con la línea base por sus hashes de estado.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — la clave va en la tabla de terraformación, su dueña según las dos especificaciones aprobadas; caminos, minería y recolección la leerán de ahí sin duplicarla]`.
- El valor sale sin cambios de la especificación aprobada: no es un ajuste de balance. El cambio de esquema se anota en el informe; si la clave obligatoria nueva pide subir `schema_version` y escribir una migración que no quepa en los archivos listados, se para y se consulta.

## Fuera de alcance
- Usar el valor en la obra de caminos (019b) o en los tramos de terraformación. `smoothing_length_m` (032). Retirar plantas de verdad.

## Archivos (4 de producción)
- data/world/terraforming/terraforming.jsonc
- data/world/terraforming/terraforming.schema.json
- src/Content/TerraformingBinding.cs
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- tests/Simulation.Tests/Content/PlantRemovalDataTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga el valor, escrito antes que el cambio y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo la firma `PlantRemoval` sin `required`, sin binding ni datos.
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PlantRemovalDataTests"` → 5 fallan, 2 pasan:
- `BaseData_PlantRemoval_HasTheApprovedValue`: `Assert.Equal() Failure: Expected: Duration { Milliseconds = 3600000 } Actual: Duration { Milliseconds = 0 }`
- `Load_PlantRemovalMissingOrOutOfRange_IsRejectedNamingTheKey(null)`: `Assert.Contains() Failure: Filter not matched in collection: []`
- `Load_PlantRemovalAtTheEndsOfTheRange_IsAccepted("0.1")` y `("8")`: `Assert.Empty() Failure: [plant_removal_h] key not allowed`
- `WriteCanonical_TablesThatDifferOnlyInThePlantRemoval_HaveDifferentHashes`: `Assert.NotEqual() Failure: Strings are equal`
- Pasan ya los casos `0` y `9`: antes del cambio la clave se rechaza entera.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. No toca `src/Simulation/Session/` ni comparte archivos con la [032](historia-032-longitud-de-suavizado-en-datos.md) ni con terraformación 040: puede ir en paralelo.
- Desbloquea: [019b](historia-019b-obra-de-caminos-hasta-construido.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
