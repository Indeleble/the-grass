# Historia 045a: Datos del dibujo de las acequias estrechas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Implementada
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1303-045a
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (creada al partir la 045)

## Contexto
**Origen**: partición de la [045](historia-045-el-terreno-talla-acequias-estrechas.md), tras el [prototipo](../../../prototypes/ancho-minimo-acequia/INFORME.md) (filas AM5 y AM7 del «Destino»).
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros».
**ADR**: ADR-0017 (aprobado), D5 y nota del 2027-01-01.
**Ensamblados**: Content · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] La vista del terreno carga la fracción del ancho del pie del talud (0,3) y la fracción del ancho que puede avanzar el rayo (0,25), con su esquema. Test antes (aserción que falla: el parámetro no existe). `BaseData_TerrainView_HasTheLookOfAnIrrigationDitch`, `Load_DitchWidthFractionsChangedInData_AreWhatTheViewReads`, `Load_DitchValueThatIsMissing_IsRejectedNamingIt`.
- [x] Valores fuera de (0; 1] se rechazan al arrancar con el diagnóstico de siempre. `Load_DitchValueOutOfRange_IsRejectedNamingIt`, `Load_DitchValueAtTheBoundOfItsRange_IsAccepted`.
- [x] Los parámetros actuales siguen como están: los retira la 045, que es quien deja de usarlos. El dibujo del juego no cambia (nada lee aún las dos fracciones).

## Archivos
Producción: 4 (≤ 5).
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/DitchView.cs
- src/Content/TerrainViewBinding.cs (migración del esquema 7 a 8)
Tests: `tests/Simulation.Tests/Content/TerrainViewDitchTests.cs`; ajustados `TerrainViewDugTests.cs`, `TerrainViewFootbridgeTests.cs` (número de versión) y `tests/Presentation.Tests/Terrain/TerrainBuildSourceTests.cs` (constructor; reclamado en la sesión).

## Fuera de alcance
- El sombreador y la textura (045).

## Qué cambia en el hash, la huella y el soak
Nada: datos de presentación (`data/game/terrain_view/**`).

## Dependencias
- Depende de: 043.
- Desbloquea: 045.

## Evidencias
**Tipo**: Datos.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~Content.TerrainView"`: 15 fallan, 163 pasan):
- `TerrainViewDitchTests.BaseData_TerrainView_HasTheLookOfAnIrrigationDitch`: `Assert.Equal() Failure: Values differ` · Expected `ToeInsetWidthFraction = 0,3, RayAdvanceWidthFraction = 0,25` · Actual `ToeInsetWidthFraction = 0, RayAdvanceWidthFraction = 0`.
- `TerrainViewDitchTests.Load_DitchValueThatIsMissing_IsRejectedNamingIt(name: "ditch_toe_inset_width_fraction")`: `Assert.Throws() Failure: No exception was thrown`.
- `TerrainViewDugTests` y `TerrainViewFootbridgeTests` (migración) fallaban porque la versión 8 del esquema aún no existía.
**Verde final**:
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 4141 pasan; Simulation 12390 pasan, 1 omitido; 0 fallan.
- `dotnet test tests/Simulation.Tests -c Release -m:1 --filter "Category=Slow&FullyQualifiedName~Content"`: 382 pasan, 0 fallan.
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores · `dotnet format --verify-no-changes`: limpio.

**Cambio de esquema**: `terrain_view` pasa de la versión 7 a la 8, con migración que escribe 0,3 y 0,25.
**Decisiones propias**: claves `ditch_toe_inset_width_fraction` y `ditch_ray_advance_width_fraction`; rango (0; 1] en el esquema.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Pendiente de la principal.
