# Historia 001: Catálogo de sustratos

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/cadena-generacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` (aprobado), regla 6
**Pruebas**: `docs/10-sistemas/mundo/generacion-del-mapa/pruebas.md`, casos CA-11k y CA-11m
**Requisitos**: TR-mapa-006
**ADR**: ADR-0007 — Datos y convenciones (aprobado); ADR-0021 (aprobado)
**Resumen del ADR**: el contenido va en JSONC con esquema e IDs de texto estables, y los mods lo amplían.
**Versión del ADR**: la de su «Última verificación»
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: contenido en `data/` con esquema, en inglés.
- Prohibido: decidir «roca» por el nombre del sustrato.
- Límite: como mucho 256 sustratos, mods incluidos.

## Criterios de aceptación
- [x] CA-11m: cada sustrato declara `type` (`soil` o `rock`) y las cinco propiedades hidráulicas; si falta una, se rechaza nombrando el sustrato y la propiedad. — `Load_SubstrateWithoutAProperty_IsRejectedNamingBoth`, `Load_PropertyOutsideItsSafeRange_IsRejectedNamingBoth`
- [x] CA-11k: un `granito` de tipo roca se trata como roca y una `marga` de tipo tierra como tierra; un sustrato sin tipo se rechaza. — `Load_SubstrateOfAnyName_IsRockOnlyByItsType`, `LoadWithMods_ASubstrateOfAMod_JoinsTheCatalogue`
- [x] Los cinco del proyecto (roca, grava, arena, limo, arcilla) cargan con sus IDs en inglés. — `BaseData_Substrate_HasTheApprovedValues`, `BaseData_Catalogue_HasTheFiveSubstratesOfTheProject`
- [x] Con 257 sustratos la carga falla. — `Load_OneSubstrateOverTheLimit_Fails`; si los pone un mod, se queda fuera el mod: `LoadWithMods_AModThatGoesOverTheLimit_IsLeftOut`

## Notas de implementación
- Decidido (2026-12-10): ruta `data/world/substrates/substrates.jsonc`. Los valores hidráulicos salen de las especificaciones de suelo e hidrología; lo que no tenga valor allí se pregunta, no se inventa.

## Fuera de alcance
- Usar las propiedades hidráulicas (suelo e hidrología).

## Archivos
- data/world/substrates/substrates.jsonc
- data/world/substrates/substrates.schema.json
- src/Content/SubstrateBinding.cs
- src/Simulation/MapGeneration/Substrate.cs
- tests/Simulation.Tests/Content/SubstrateDataTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs (lista de bindings)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs (lista de bindings)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~SubstrateDataTests"` → `Con error: 50, Superado: 1, Total: 51`. El que pasa es `Binding_Names_AreTheEnglishOnes` (constantes de la firma). Motivo:
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Content.SubstrateBinding.get_Table()
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 605 y Simulation 5183 pasan, 0 fallan; build sin warnings; `dotnet format TheGrass.sln --verify-no-changes` limpio.

## Desviaciones
- Sin `/soak-test`: no hay SimCli todavía. El conjunto de datos crece, así que su hash cambia.
- `refactor`: no hizo falta.

## Decisiones propias
- Valores y rangos de las cinco propiedades: los de `mundo/suelo`, «Parámetros».
- Nombres: `infiltration_k_mm_per_day`, `retention_mm_per_m`, `percolation_k_mm_per_day`, `lateral_k_mm_per_day`, `field_capacity_pct` (faltan en el glosario); IDs `rock`, `gravel`, `sand`, `silt`, `clay`.
- Dueño de la tabla (`x-owner`): `soil`, la tabla del sistema de suelo. Decidido (2026-12-10).
- Las propiedades se guardan como `Ratio` exacta (los flujos, en mm por día natural).
- No se añade `angulo_talud_max_grados` por sustrato: la historia pide `type` y las cinco hidráulicas. Decidido (2026-12-10): será un campo de cada sustrato de este catálogo y lo añade la historia 003.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión, sin contexto limpio) · Archivos: `substrates.jsonc` y su esquema, `SubstrateBinding.cs`, `Substrate.cs`, `SubstrateDataTests.cs`
Build, format y tests OK · ADR-0007 y ADR-0021: cumplidos (contenido por datos, ampliable por mods, tope de 256 con mods) · Simulation sin Godot · TDD: test antes que feat · Godot: N/A.
1. V6 (historia 003) compara con el menor ángulo de talud de los sustratos de tierra, que el catálogo no tiene; la 003 prevé un `terraforming.jsonc` — Consecuencia: la 003 no puede validar V6 sin decidir dónde vive el ángulo por sustrato — Propuesta: arreglar en la 003 (disparador: antes de lanzarla).
2. `Substrate` está en `Simulation.MapGeneration` (ruta de la historia), pero lo leerán suelo y agua — Consecuencia: dependencias de esos sistemas hacia generación — Propuesta: deuda (disparador: primer consumidor fuera de generación).

## Dependencias
- Depende de: Ninguna
- Desbloquea: historias 003 y 014

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado (no ejecutado: solo autorrevisión sin contexto limpio; ver Notas de cierre).

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 (aplazados: ninguno) · **Desviaciones**: sin soak (no existe SimCli); sin `/revisar-codigo` independiente · **Evidencias**: `SubstrateDataTests`; `dotnet test TheGrass.sln` con 5267 de Simulation y 627 de Presentation en verde; build sin warnings y format limpio
**Revisión**: autorrevisión de la misma sesión, APPROVED WITH SUGGESTIONS (sugerencia 1, decidida y anotada en la historia 003; sugerencia 2, deuda TD-340) · **Captura revisada por**: N/A
**Cierre**: autorizado por el usuario el 2026-12-10.

## Decisiones fuera del diseño
- Ruta `data/world/substrates/substrates.jsonc` y tabla del sistema de suelo (`x-owner: soil`) · se queda, 2026-12-10
- El ángulo de talud máximo irá en este catálogo, no en una tabla de terraformación (historia 003) · decidido, 2026-12-10
