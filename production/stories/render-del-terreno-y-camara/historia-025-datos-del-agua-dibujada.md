# Historia 025: Datos del agua dibujada

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r194-datos-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: parámetros de la superficie del agua que dibuja la 026. Va aparte, como la 015b del terreno, para no pasar de 6 archivos.
**Condición previa: permiso del usuario** para la carpeta nueva `data/game/water_view/`.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 6, Estados («Con agua»: lámina ≥ `profundidad_visible_min_m`) y Requisitos visuales («Borde del agua»)
**Pruebas**: criterios de aceptación de esta ficha
**Requisitos**: TR-agua-006
**ADR**: ADR-0007 (aprobado), punto 11; ADR-0029 (aprobado), D1; ADR-0010 (aprobado), D9
**Resumen del ADR**: los datos de presentación se cargan con la lista única del juego base y no entran en el hash.
**Versión del ADR**: ADR-0007 y ADR-0029, las vigentes con sus notas
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema e IDs en inglés.
- Prohibido: parámetros de presentación en el código; un parámetro con dos dueños.
- Límite: ninguno.

**Comprobado en el código (2026-12-15)**: la profundidad mínima visible ya existe: `visible_min_depth_m` = 0,05 en `data/water/hydrology/hydrology.jsonc` (rango 0,01–0,2), tipada en `HydrologyParameters.Surface.VisibleMinDepthM`. `Game` no puede nombrar ese tipo (`ArchitectureTests`, `MountsTheGame`), así que el valor le llega por `BaseGameContent`, como el paso del mundo en `BaseGameContent.Time`.

## Criterios de aceptación
- [x] CA-H025-1: `data/game/water_view/water_view.jsonc` carga y da, tipados: color somero y color hondo, profundidad a la que el color es el hondo, opacidad somera y opacidad honda, y profundidad del fundido de la orilla.
- [x] CA-H025-2: `BaseGameContent.WaterView(loaded)` devuelve esos datos **y** la profundidad mínima visible leída de hidrología; cambiarla en `hydrology.jsonc` cambia lo que recibe la vista, y no hay otra copia en `data/`. **Sustituido por hidrología 059 (2026-12-28):** la vista dibuja desde `drawn_min_depth_m` de `water_view`, que no sigue a hidrología (CA-H059-7).
- [x] CA-H025-3: GIVEN un color mal escrito, una opacidad fuera de 0–1, una profundidad de fundido ≤ 0 o una profundidad del color hondo ≤ 0,2 m THEN la carga falla nombrando el campo.
- [x] CA-H025-4: la tabla se registra con `TableBinding.Presentation` y el hash de `data/` no cambia.

## Notas de implementación
- Campos y valores de partida, provisionales hasta ver las capturas de la 026:

| Campo | Valor | Qué es |
|---|---|---|
| `shallow_colour` | `#6f9aa0` | Color con poca agua |
| `deep_colour` | `#12333d` | Color a partir de `deep_colour_depth_m` |
| `deep_colour_depth_m` | 1,5 | Profundidad del color hondo |
| `shallow_opacity` | 0,45 | Opacidad con poca agua |
| `deep_opacity` | 0,9 | Opacidad del agua honda |
| `edge_fade_depth_m` | 0,05 | Lámina por encima del mínimo visible en la que la orilla pasa de transparente a su opacidad |

- `[PREGUNTA: aplicada la recomendada: aspecto del MVP con color y transparencia por profundidad y orilla suave; sin olas, reflejos ni flujo, que van en una pasada de arte posterior]`
- `[PREGUNTA: aplicada la recomendada: la profundidad mínima visible sale de data/, la de hidrología, sin repetirla en water_view]`
- El límite de 0,2 m de `deep_colour_depth_m` es el máximo de `visible_min_depth_m`: basta el esquema, sin validación cruzada.
- Registro, tipo y tests como en la 015b (`TerrainViewBinding`). La lista de archivos de datos que comprueba `WorldTimeDataTests` gana los dos nuevos.

## Fuera de alcance
- Usar los datos (026); parámetros de olas, reflejo, flujo, turbidez y noche.

## Archivos
- data/game/water_view/water_view.jsonc (nuevo)
- data/game/water_view/water_view.schema.json (nuevo)
- src/Content/WaterViewBinding.cs (nuevo)
- src/Content/BaseGameContent.cs
- Test: tests/Simulation.Tests/Content/WaterViewDataTests.cs (nuevo)

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los datos reales, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WaterViewDataTests"`, con solo firmas: fallan los casos de `WaterViewDataTests`, todos por la firma vacía:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.WaterViewBinding.get_Table() in ...\src\Content\WaterViewBinding.cs:line 31
   at ...WaterViewDataTests.LoaderOf(String field, String written)
```
**Verde final** (lo rellena /dev-story), 2026-12-16, sobre `43010337`:
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `WaterViewDataTests`: 24 de 24 (CA-1 `BaseData_WaterView_HasTheStartingValues`; CA-2 `WaterView_VisibleMinDepth_IsTheOneOfHydrology` y `BaseData_VisibleMinDepth_IsWrittenOnlyInHydrology`; CA-3 `Load_InvalidField_IsRejectedNamingIt` y `Load_FieldAtItsLimit_IsAccepted`; CA-4 `BaseData_WaterView_IsPresentationData` y `WaterView_OtherValues_LeaveTheHashOfTheContentAsItWas`).
- Rápidas (`Category!=Slow`): 9438 pasan, **1 falla**: `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes`, `game/water_view/water_view.jsonc [$] no loader reads this file` (ver Desviaciones).
- Lentas: `Content` 371/371, `Session` 14/14, `SimCli` 27/27 (42 min; una primera ejecución la paró el límite de tiempo de la herramienta, sin resultado).

## Desviaciones
- `WorldTimeDataTests.cs:73` repite la lista de tablas del juego base. Las notas de la ficha piden añadirle lo nuevo, pero el archivo no está en `## Archivos` ni en los reclamos de la sesión, y el encargo manda parar en ese caso. No se ha tocado. Cambio propuesto, sin probar: añadir `WaterViewBinding.Table,` detrás de `TerrainViewBinding.Table,` en esa línea.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: CHANGES REQUIRED (solo el punto 1) · Archivos: `data/game/water_view/*`, `WaterViewBinding.cs`, `BaseGameContent.cs`, `WaterViewDataTests.cs`
1. `WorldTimeDataTests.cs:73` no registra `WaterViewBinding.Table` — Consecuencia: un test rápido en rojo en esta rama — Propuesta: lo aplica la principal (fuera de los reclamos de la sesión).
2. `WorldTimeDataTests.cs:73-75` mantiene a mano una copia de la lista de `BaseGameContent` — Consecuencia: cada archivo nuevo de `data/` rompe un test de `Time` y obliga a salir de las rutas de la historia — Propuesta: deuda (disparador: la próxima historia que añada un archivo a `data/`).
3. El mínimo de `deep_colour_depth_m` (> 0,2) depende del máximo de `visible_min_depth_m` en otro esquema, sin validación cruzada (así lo pide la ficha) — Consecuencia: si se sube ese máximo, se podría cargar un color hondo por debajo de la lámina visible — Propuesta: deuda (disparador: cambio del rango de `visible_min_depth_m`).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-015b-datos-del-terreno-dibujado.md y production/stories/hidrologia/historia-011-datos-de-hidrologia.md (implementadas)
- Comparte `BaseGameContent.cs` con cualquier otra historia de datos: en serie.
- Desbloquea: historia 026 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: datos de presentación, fuera del hash)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A hasta la 026)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
