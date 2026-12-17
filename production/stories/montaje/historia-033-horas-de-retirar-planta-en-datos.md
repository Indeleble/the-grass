# Historia 033: Las horas de retirar una planta, en `data/`

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-17)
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
- [x] CA-MON033-1: `data/world/terraforming/terraforming.jsonc` tiene `plant_removal_h` = 1, obligatoria en `terraforming.schema.json` con mínimo 0,1, máximo 8 y `x-flow: false`; el comentario de cabecera deja de atribuírsela a recolección. — `BaseData_PlantRemoval_HasTheApprovedValue`, `Load_PlantRemovalAtTheEndsOfTheRange_IsAccepted`
- [x] CA-MON033-2: un test obtiene con `SessionBase.TableOf<TerraformingParameters>` sobre el contenido del juego base `PlantRemoval` = 1 h (3 600 000 ms). — `BaseData_PlantRemoval_HasTheApprovedValue`
- [x] CA-MON033-3: un archivo sin la clave, o con 0 o con 9, no pasa la carga, y el error nombra la clave. — `Load_PlantRemovalMissingOrOutOfRange_IsRejectedNamingTheKey`
- [x] CA-MON033-4: el valor entra en `TerraformingParameters.WriteCanonical`: dos tablas iguales salvo él dan hashes de contenido distintos. — `WriteCanonical_TablesThatDifferOnlyInThePlantRemoval_HaveDifferentHashes`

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
- `dotnet build TheGrass.sln` sin warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio; `tools/comprobar-premisas.ps1` sin hallazgos.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9742 pasan, 0 fallan.
- Lentas (`Category=Slow`): Content 371, Session 14 y SimCli 27, todas en verde.
- SimCli `--seed 1 --days 1`, parado tras su primer punto de control: día 1 12:00, paso 360, `total=f0111ffd7b28c296` (hash de estado sin cambios); `data_hash` nuevo `f136a1d87c021dab93e6acbf2506f4f41859a60ae7b4ce5f3458f76386ae7bd6`. Sin soak (D18).
- Cambio de esquema: clave obligatoria nueva, sin subir `schema_version` ni migración (mismo criterio que montaje 032).

## Archivos reales
- Producción (4): los listados arriba.
- Tests: `PlantRemovalDataTests.cs` (nuevo) y `TerraformingSamples.cs` (la propiedad `required` obliga a darle valor).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED · Archivos: terraforming.jsonc, terraforming.schema.json, TerraformingBinding.cs, TerraformingDefinition.cs
Sin hallazgos. Commits: test `c8f535fa` → feat `54d24a05`.

## Dependencias
- Depende de: ninguna sin hacer. No toca `src/Simulation/Session/` ni comparte archivos con la [032](historia-032-longitud-de-suavizado-en-datos.md) ni con terraformación 040: puede ir en paralelo.
- Desbloquea: [019b](historia-019b-obra-de-caminos-hasta-construido.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No debe cambiar el hash de estado: solo se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-17 (cierre en lote) · **Evidencias**: 2026-12-17-bateria-b.md (commit 847f69fc), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-17 (bateria-b PASS). Decisiones propias confirmadas por el usuario: CA-3 de 019p fija las tres tablas de caminos; claves nuevas en data/ sin subir schema_version.
