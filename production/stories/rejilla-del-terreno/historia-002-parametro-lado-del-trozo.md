# Historia 002: Parámetro del lado del trozo

> **Épica**: rejilla-del-terreno (`production/epics/rejilla-del-terreno.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/cadena-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: no tiene propia; `docs/40-decisiones/adr-0008-rejilla-del-terreno.md`, D5 y D12
**Pruebas**: criterios de validación de ADR-0008
**Requisitos**: TR-mapa-001 (el texto está en `docs/20-arquitectura/requisitos-tecnicos.md` y se lee al revisar)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado); ADR-0008; ADR-0026 (nombres en inglés)
**Resumen del ADR**: el lado del trozo es común al terreno y al agua y se lee de los datos del agua; los datos van en JSONC con esquema.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: trozo común de 16 × 16.
- Prohibido: identificadores en español en `data/` o `src/`.
- Límite: sin impacto.

## Criterios de aceptación
- [x] GIVEN `data/water/core/core.jsonc` con `chunk_side_cells` = 16 WHEN se carga el contenido THEN el parámetro tipado vale 16 y el archivo cumple su esquema. — `BaseData_ChunkSide_IsSixteenCells`, `Load_ChunkSideOfSixteen_IsAccepted`, `DataFolderTests`
- [x] GIVEN `chunk_side_cells` distinto de 16, ausente o no entero WHEN se carga THEN la carga falla con un error que nombra el archivo y el campo. — `Load_ChunkSideOtherThanSixteen_IsRejectedByName`, `Load_WithoutChunkSide_IsRejectedByName`
- [x] El parámetro entra en la forma canónica del hash de datos. — `ContentHash_AnotherChunkSide_Differs`
- [x] Rendimiento: sin impacto esperado — se lee una vez. — sin medición

## Notas de implementación
- **Decisión del usuario (2026-12-10):** el lado del trozo es un parámetro de `data/`, no una constante; la carga valida que valga 16.
- Decidido (2026-12-10): ruta `data/water/core/core.jsonc` y clave `chunk_side_cells`: el ADR dice `data/agua/` y `lado_trozo_celdas`, y ADR-0026 los pasa a inglés; el nombre del archivo no estaba fijado.
- Seguir el patrón de `src/Content/RoadJunctionBinding.cs`. Aquí solo entra este parámetro; los demás del agua los añaden sus historias.

## Fuera de alcance
- Los demás parámetros del agua (`agua-nucleo.md`).

## Archivos
- data/water/core/core.jsonc
- data/water/core/core.schema.json
- src/Content/WaterCoreBinding.cs
- tests/Simulation.Tests/Content/WaterCoreDataTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs (lista de parámetros del juego base)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs (lista de parámetros)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde, y el del parámetro escrito antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~WaterCoreDataTests|FullyQualifiedName~DataFolderTests.DataFolder_LoadedWithItsBindings|FullyQualifiedName~Binding_Names_AreTheEnglishOnes"`, con el esqueleto vacío: 16 fallan, 1 pasa (`TextBinding_Names_AreTheEnglishOnes`, ajeno, que casa con el filtro).
- `WaterCoreDataTests.Load_*`, `BaseData_ChunkSide_IsSixteenCells`, `ContentHash_AnotherChunkSide_Differs`, `DataFolder_LoadedWithItsBindings_HasNoErrors`, `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes`: `System.NotImplementedException`.
- `WaterCoreDataTests.Binding_Names_AreTheEnglishOnes`: `Assert.Equal() Failure: Strings differ`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: 4757 (Simulation) + 605 (Presentation) pasan, 0 fallan. `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.

## Decisiones propias
- Decidido (2026-12-10): nombre de los parámetros en el `ContentSet`: `water_core`; dueño en el esquema (`x-owner`): `water`.
- Decidido (2026-12-10): el valor 16 se fija con `const` en `core.schema.json`, no en C#.
- Decidido (2026-12-10): `16.0` se acepta como 16, igual que en los demás enteros de `data/`.

## Desviaciones
- /soak-test aplazado: no existe SimCli. El hash de datos cambia al entrar el archivo nuevo.
- /story-readiness no se ejecutó antes de implementar.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED · Autorrevisión en la sesión que implementó, sin subagentes ni contexto limpio.
Archivos: `WaterCoreBinding.cs`, `core.jsonc`, `core.schema.json`, `WaterCoreDataTests.cs`. ADR-0007, 0008 D5/D12 y 0026: cumple. Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: Ninguna
- Desbloquea: historia 003

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 · **Veredicto**: COMPLETE WITH NOTES · **Evidencias**: `dotnet test TheGrass.sln` 4792 (Simulation) + 605 (Presentation), 0 fallan; `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio; test `2ae50c45` antes que feat `bda1af5e`.
**Desviaciones** (aceptadas por el usuario, 2026-12-10):
- Sin `/revisar-codigo` independiente: solo la autorrevisión, sin contexto limpio (APPROVED).
- /soak-test aplazado: no existe SimCli.
- `/story-readiness` no se ejecutó.

**Deuda**: TD-327 (quien cargue el contenido en `Game` o SimCli debe incluir `WaterCoreBinding.Parameters`).
**Revisión**: /revisar-codigo no ejecutada (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias» y la ruta y clave de las notas de implementación · se quedan, decidido (2026-12-10)
