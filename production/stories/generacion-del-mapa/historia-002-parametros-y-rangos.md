# Historia 002: Parámetros de generación y sus rangos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/cadena-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), «Parámetros»
**Pruebas**: `pruebas.md` de generación, CA-21
**Requisitos**: TR-mapa-006, TR-mapa-008
**ADR**: ADR-0009 D14 (aprobado); ADR-0007 (aprobado)
**Resumen del ADR**: los parámetros de diseño van con los nombres de la especificación y los técnicos de forma (`tec_*`) en un bloque aparte, en datos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Content y Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: balance en `data/`, con unidad en el nombre y en inglés.
- Prohibido: valores de diseño en el código.
- Límite: sin impacto.

## Criterios de aceptación
- [x] CA-21: cada parámetro de la tabla, fuera de su rango seguro, se rechaza nombrándolo. — `Load_ParameterOutsideItsSafeRange_IsRejectedByName`, `Load_ParameterAtItsLimits_IsAccepted` (los `tec_*`, solo signo y tipo)
- [x] Los valores propuestos de la tabla cargan como registro tipado, incluido el bloque técnico. — `BaseData_MapGeneration_HasTheProposedValues`, `BaseData_TechnicalShape_HasTheValuesOfTheAdr`
- [x] El registro entra en la forma canónica del hash de datos. — `ContentHash_AnyChangedValue_Differs` (los 72 valores, uno a uno)

## Notas de implementación
- Archivo `data/world/map_generation/map_generation.jsonc`; claves en inglés según ADR-0026.
- No se duplican los parámetros de otros dueños (`espesor_capa_m`, los de caminos, `dias_max_asentamiento`).

## Fuera de alcance
- Historia 003: restricciones entre parámetros.

## Archivos
- data/world/map_generation/map_generation.jsonc
- data/world/map_generation/map_generation.schema.json
- src/Content/MapGenerationBinding.cs
- src/Simulation/MapGeneration/MapGenerationData.cs
- tests/Simulation.Tests/Content/MapGenerationDataTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs (lista de bindings)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs (lista de bindings)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~MapGenerationDataTests"` → `Con error: 339, Superado: 1, Total: 340`. El que pasa es `Binding_Names_AreTheEnglishOnes` (los nombres son constantes de la firma). Motivo de los demás, p. ej.:
```
MapGenerationDataTests.BaseData_TechnicalShape_HasTheValuesOfTheAdr
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Content.MapGenerationBinding.get_Parameters()
MapGenerationDataTests.ContentHash_TheSameValues_IsTheSame
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.MapGeneration.MapGenerationData.WriteCanonical(ContentHashWriter writer)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 605 y Simulation 5132 pasan, 0 fallan; build sin warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio.

## Desviaciones
- Sin `/soak-test`: no hay SimCli todavía. El conjunto de datos crece, así que su hash cambia.
- `refactor`: no hizo falta.

## Decisiones propias
- Claves en inglés derivadas con ADR-0026 (faltan en el glosario); las de ancho y fondo de cauce y rambla son las del glosario.
- Los `tec_*` van en el bloque `technical_shape`, con signo y tipo como única validación (el ADR no da rangos). Decidido (2026-12-10).
- `map_size_m` solo admite 4000 en el MVP. Decidido (2026-12-10).
- `water_thread_reading_distance_m` (de render) va en el mismo registro que el resto de la tabla. Decidido (2026-12-10).
- `max_nopal_patch_plants_world`: extremo inferior 841 (el del mínimo); «no menor que el mínimo» queda para V23 (historia 003). Decidido (2026-12-10).
- Las tres cuentas de plantas son de clase `world` (sufijo `_world`); los volúmenes de roca, madera y leña se guardan como `Volume` (cm³).

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión, sin contexto limpio) · Archivos: `map_generation.jsonc` y su esquema, `MapGenerationBinding.cs`, `MapGenerationData.cs`, `MapGenerationDataTests.cs`
Build, format y tests OK · ADR-0007, ADR-0009 D14 y ADR-0026: cumplidos · Simulation sin Godot · TDD: `bbba900a` (test) antes de `62c9c2c8` (feat) · Godot: N/A.
1. Las pruebas de «valor en el límite» cambian un solo parámetro; con las restricciones de F4 algunos límites fallarán (p. ej. `channel_width_m` = 1 incumple V14) — Consecuencia: la historia 003 verá en rojo esos casos — Propuesta: arreglar en la 003 (disparador: al conectar sus validadores).
2. Sin comprobar: mínimo ≤ máximo de longitud de onda y de omega (`tec_*`), y `tec_target_scarp_slope_deg` entre `min_scarp_slope_deg` y `max_natural_slope_deg` (D4); no están en F4 ni en la lista de D14 — Consecuencia: unos datos de mod cruzados llegarían al generador — Propuesta: arreglar en la 003.
3. En C#, `MaxStartPlants`, `MinNopalPatchPlants` y `MaxNopalPatchPlants` no llevan `World` en el nombre (solo lo dice el comentario del registro) — Consecuencia: un consumidor podría aplicar k otra vez — Propuesta: descartar.

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 003, 006 y siguientes

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado (no ejecutado: solo autorrevisión sin contexto limpio; ver Notas de cierre).

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: sin soak (no existe SimCli); sin `/revisar-codigo` independiente · **Evidencias**: `MapGenerationDataTests`; `dotnet test TheGrass.sln` con 5267 de Simulation y 627 de Presentation en verde; build sin warnings y format limpio
**Revisión**: autorrevisión de la misma sesión, APPROVED WITH SUGGESTIONS (sugerencias 1 y 2 anotadas en la historia 003; la 3 se descarta) · **Captura revisada por**: N/A
**Cierre**: autorizado por el usuario el 2026-12-10.

## Decisiones fuera del diseño
- Signo y tipo como única validación de los `tec_*` (`map_generation.schema.json`) · se queda, 2026-12-10
- `map_size_m` solo admite 4000 (`map_generation.schema.json`) · se queda, 2026-12-10
- La distancia de lectura del hilo de agua va con los parámetros de generación (`map_generation.jsonc`) · se queda, 2026-12-10
- `max_nopal_patch_plants_world` mínimo 841; la relación con el mínimo, en la 003 · se queda, 2026-12-10
