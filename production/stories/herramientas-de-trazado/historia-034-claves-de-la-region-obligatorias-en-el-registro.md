# Historia 034: Las dos claves de la región, obligatorias en el registro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: XS
> **Rama**: sesion/r311-herramientas-034
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: sugerencia de la revisión de código de la 030 y parada de la 031: `TerraformingParameters.ColumnFillsDepthMax` y `ToolRegionMarginChunks` quedaron sin `required` porque `TerraformingSamples.cs`, `CaptureBuilderTests.cs` y `RoadPlanControllerTests.cs` construyen el registro a mano y no compilaban. Sin `required`, un registro hecho a mano obtiene 0 sin aviso (0 rellenos: el publicador truncaría todo; 0 de margen: región sin margen). Los datos reales ya las exigen en el esquema (1 a 64 y 1 a 8), así que solo falla en tests y herramientas que construyen el registro a mano.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), regla 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7; ADR-0007 (aprobado)
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0007 sin cambio
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-19, `main` tras 031)**: `TerraformingDefinition.cs:52` y `:55` declaran las dos propiedades `{ get; init; }` sin `required`; `TerraformingBinding.cs:30-46` las asigna; los tests que construyen el registro a mano son `TerraformingSamples.cs`, `CaptureBuilderTests.cs` y `RoadPlanControllerTests.cs` (verificar con `Grep` de `TerraformingParameters` en `tests/`; si aparece otro, se ajusta y se cuenta).

## Criterios de aceptación
- [ ] CA-H034-1: las dos propiedades son `required`: construir un `TerraformingParameters` sin ellas no compila.
- [ ] CA-H034-2: `TerraformingSamples.cs`, `CaptureBuilderTests.cs` y `RoadPlanControllerTests.cs` (y cualquier otro test que lo construya) pasan valores explícitos y toda la batería rápida sigue en verde.
- [ ] CA-H034-3: un test de `Content` comprueba que el contenido del juego base carga con las dos propiedades rellenas (ya cubierto por `ToolRegionDataTests`; solo se confirma que sigue en verde).
- [ ] CA-H034-4: el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d` (no cambia ningún valor; solo la obligatoriedad al compilar).

## Notas de implementación
- Cambio mecánico: marcar `required` y arreglar los errores de compilación de los tests. Los valores que pasen los tests son los del juego base (8 y 1), sin números nuevos de diseño: los tests citan los de `data/` leyendo el juego base cuando es sencillo, o una constante de test con comentario si no.
- Sin cambios de `data/`, esquema ni `schema_version`.
- Refactor puro: va en commit aparte del cambio de los tests si procede (regla de CLAUDE.md), pero como el cambio de `required` obliga a tocar los tests en el mismo momento, basta un commit `refactor(herramientas-034)`; el «test antes» lo cumple el commit `test(...)` que deja los tres tests pasando valores explícitos (compilan igual con y sin `required`).

## Fuera de alcance
Cambiar los valores de las claves o sus rangos; otros campos de `TerraformingParameters`.

## Archivos
Producción: 1.
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- tests/Simulation.Tests/World/Terraforming/... (`TerraformingSamples.cs`), tests/Presentation.Tests/Tools/CaptureBuilderTests.cs, tests/Presentation.Tests/Tools/RoadPlanControllerTests.cs (no cuentan; rutas exactas por `Grep`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: primero el commit `test(...)` con los tres tests pasando valores explícitos (compila y pasa antes del cambio); **Fallo inicial**: como el cambio es de compilación, el fallo esperado es el error CS9035 («required member must be set») al marcar `required` sin ajustar un test; se anota la aserción equivalente: un test de arquitectura o de reflexión (`typeof(TerraformingParameters).GetProperty("ColumnFillsDepthMax")` con `RequiredMemberAttribute`) que falla antes del cambio con `Assert.NotNull() Failure`. · **Verde final**: `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` 8604 + 1761 en verde, 0 fallos; lentas de `Content` (381) y `Session` (30) en verde; `comprobar-premisas.ps1` sin hallazgos. No se ejecuta SimCli (no cambia ningún valor; CA-H034-4 sin tocar el estado).

**Fallo inicial** (2026-12-19): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RegionKeys_AreRequiredMembers"`
```
ToolRegionDataTests.RegionKeys_AreRequiredMembers(property: "ToolRegionMarginChunks") [FAIL]
ToolRegionDataTests.RegionKeys_AreRequiredMembers(property: "ColumnFillsDepthMax") [FAIL]
Assert.NotNull() Failure: Value is null
Con error: 2, Superado: 0
```

## Criterios cumplidos
- [x] CA-H034-1 — `ToolRegionDataTests.RegionKeys_AreRequiredMembers` (y la compilación de la solución).
- [x] CA-H034-2 — `TerraformingSamples`, `CaptureBuilderTests` y `RoadPlanControllerTests` pasan 8 y 1 (comentario: valores del juego base); batería rápida en verde.
- [x] CA-H034-3 — `ToolRegionDataTests.BaseData_*` en verde.
- [x] CA-H034-4 — sin cambios de valores ni de `data/`; hash sin tocar (no se ejecuta SimCli por encargo).

## Revisión de código
Una pasada (sesión autora, filtro sin modelo pasado: premisas y batería). Cambio de dos palabras (`required`) más valores explícitos en tres tests; sin lógica nueva, sin Godot, sin números de diseño en `src/`. Los tests repiten 8 y 1 en tres sitios (duplicación aceptada: cada uno construye su registro propio y cita su origen). Sin defectos. Sugerencias pendientes: ninguna.

## Dependencias
- Depende de: 030 y 031 (Hechas o Implementadas en `main`).
- Choques: ninguno conocido; `TerraformingDefinition.cs` lo tocan también las historias de datos de `terraforming.jsonc` (en serie con ellas).
- Desbloquea: nada; deja el registro sin 0 silencioso antes de 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia el estado: basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
