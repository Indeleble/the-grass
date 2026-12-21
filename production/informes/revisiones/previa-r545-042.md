# Revisión previa: sesion/r545-042 (herramientas-de-trazado 042)

> **Revisor**: sesión r548-previa-042 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r545-042` (4 commits, `5a6d2d07..efb04b46`; repaso de `f3d47cc4..1671768b`)

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Rama sesion/r545-042`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r545-042`: 0 EXACTA; 19 CARPETA de `src/Content`. Ninguna con el disparador cumplido por esta rama (TD-386 trata de parámetros sueltos; `drawing` es una tabla de presentación, como `camera`).
- Batería: no se ha ejecutado (sesión de solo lectura). Cuento con el verde final que anota la ficha. El último registro de `production/informes/baterias/` es del 2026-12-19, anterior a la rama.

## Comprobado sin defecto
- **TDD**: `5a6d2d07` (test) va antes de `1b774c77` (implementación). En el commit de test, las firmas compilan (`NotImplementedException`, validador vacío, esquema sin rangos), y el fallo inicial anotado es por aserción (`Assert.Throws` con un tipo inesperado, `Assert.Contains`).
- **CA ↔ test**: CA-H042-1, 2 y 3 tienen cada uno el suyo, y los nombres coinciden con los de la ficha.
- **Ocho parámetros**: valores y rangos iguales a los de `especificacion.md:565-580`. Nombres iguales al glosario (`glosario-de-identificadores.md:303-304,338-339,386-389`), con la unidad en el sufijo. Id `default`, igual que `camera` y `controls`.
- **Fuera de rango**: los 14 casos rechazan con un solo error que nombra el parámetro. `Assert.Single` confirma que el validador cruzado no se suma: `ValidationPipeline.cs:146` solo corre los validadores cuyas tablas han pasado el esquema.
- **Validador cruzado** (`DrawingToolBinding.cs:65-84`): compara `max_snap_distance_m` con `min_node_spacing_m` como decimales exactos. Rechaza solo `<`, así que la igualdad se admite, como el «≥» de `especificacion.md:570`. El mensaje nombra los dos parámetros con sus valores, y el test comprueba los dos nombres. No hay combinación imposible: `min_node_spacing_m` va de 0,5 a 10 (`limits.schema.json:11`) y el imán de 2 a 20.
- **Sin lógica en datos**: solo valores con comentarios. **Fuera del hash**: `TableBinding.Presentation`. El test `StaysOutOfTheHashOfTheContent` comprueba que no está en `Content.Tables` y sí en `Presentation`. La ficha anota el hash del día 1 sin cambio (`b8dd4e089ab7259d`, el de la norma); no lo he vuelto a ejecutar.
- **`double` leído vía `decimal`**: igual que `CameraBinding.cs:87` (`edge_margin_px` también es `double`). La especificación no exige enteros, así que es coherente.
- **Tabla `drawing`**: el glosario no registra nombres de tabla (tampoco `camera` ni `controls`), así que no falta ninguna fila.
- **Carpeta `data/game/tools/`**: el permiso D-2 se concedió el 2026-12-19 (`analisis-caminos-2026-12-19.md:55`).
- **`WorldTimeDataTests.cs`**: el cambio está justificado. Es el único test que carga la `data/` real con una lista propia (Grep de `new ContentLoader(` en `tests/` y `src/`). `DataFolderTests.cs:99` usa `BaseGameContent.Load`. Sin la tabla, `drawing.jsonc` sería un archivo que nadie lee y la carga fallaría. Añadir la tabla basta. El validador añadido sobra para lo que el test comprueba, pero no estorba. La ficha anota el archivo como reclamado aparte. No hay otros tests con la lista copiada.

## Hallazgos

| # | Gravedad | Archivo:línea | Hallazgo y escenario | Estado |
|---|----------|---------------|----------------------|--------|
| 1 | menor | `tests/Simulation.Tests/Content/DrawingToolDataTests.cs:69-83` | En `Load_ValueAtTheEndOfItsRange_Loads` falta el extremo inferior de `max_snap_distance_m` (`"2"`). Se pedía probar ambos lados de cada frontera y es el único extremo de los catorce sin su caso de carga. Escenario: si el esquema dijera `"exclusiveMinimum": 2`, o `"minimum": 2.5`, todos los tests seguirían en verde, y un `limits` con `min_node_spacing_m` = 2 (el valor base) dejaría de poder emparejarse con un imán de 2 m. Arreglo: añadir `[InlineData("max_snap_distance_m", "2")]`. Con el `minNodeSpacingM` = 2 por defecto de `Write`, carga. | Cerrado (`f3d47cc4`) |

## Deuda propuesta por la sesión (`WorldTimeDataTests.cs:73-75`)
**Es real y ya se está desviando.** La lista de tablas copia a mano la de `BaseGameContent.cs:116-131`, y la de validadores (`:74`) ya no coincide con `BaseGameContent.cs:151-160`: le faltan `ResourceCrossValidator`, `RoadTypeValidator`, `RoadSurfaceValidator` y `SubstrateHydraulicsBinding.Validator`. Ha roto un test rápido en al menos cinco historias (015, 025, 042, hidrología 011, rejilla 002…) y obliga a reclamar un archivo fuera de la ficha. No está en `deuda-tecnica.md`. La regla 4 de deuda no admite `tests/` como archivo vigilado. Propuesta para la principal: anotarla como EXACTA en `src/Content/BaseGameContent.cs`, donde se arreglaría exponiendo las listas, `internal` o con un `Load` que acepte el validador extra del test. Otra opción es escribirla directamente como historia S de 1 archivo de producción.

## Repaso de los arreglos (`f3d47cc4..1671768b`, 2026-12-21)
Solo lo cambiado. No he ejecutado dotnet: cuento con lo que anota la sesión.
- **Hallazgo 1, cerrado** (`f3d47cc4`, solo test): `[InlineData("max_snap_distance_m", "2")]` entra en la teoría de extremos que cargan. Con eso están los catorce extremos. El commit anota que el caso falla con `minimum` 2,5. Que vaya sin implementación es correcto: el esquema ya admitía 2.
- **Deuda de la lista copiada, pagada** (`1671768b`, `refactor`, aparte del test). `WorldTimeDataTests.cs:70-75` ya no tiene lista propia: usa `BaseGameContent.Tables()`, `Parameters()` y `[new RunsAfterStepRules(), .. Validators()]`. Desaparecen los `using` de Lifecycle y Needs y vuelven los cuatro validadores que faltaban. `RunsAfterStepRules` sigue el primero, como antes. No hace falta anotarla en `deuda-tecnica.md`.
- **Cambio de visibilidad: aceptable.**
  - La API pública de `TheGrass.Content` crece en tres métodos estáticos. Cada llamada construye una lista nueva de bindings que ya eran públicos (`SubstrateBinding.Table`, `RoadTypeValidator`…), así que no da ninguna capacidad nueva. Quien llame no puede alterar la carga del juego.
  - Mods: no les afecta. Solo referencian `TheGrass.ModApi` (CLAUDE.md) y `Content` no es ModApi.
  - Test de arquitectura: no le afecta. `ArchitectureTests.cs` vigila las referencias de Godot y Simulation, las esperas de Game y los espacios del estado de trabajo, no la superficie de `Content`. `Game` ya llamaba a `BaseGameContent`.
  - Analizadores: no veo CA1024, porque los métodos no empiezan por `Get`. La sesión anota que el build sale sin warnings.
  - `internal` con `InternalsVisibleTo` sería más estrecho, pero `Content` no tiene ninguno hoy. Abrirlo para un solo test añade una puerta de ensamblado completo, y la deuda TD-010 y la historia de hidrología 044 muestran que esas puertas ya se dispersan. Hacerlo público cuesta poco y no introduce riesgo, así que me parece razonable que la sesión lo descartara.
- **Otras listas copiadas (Grep `SpeciesBinding.Table,` y `DrawingToolBinding.Table` en `tests/`)**: no queda ninguna de la `data/` real. `MapGenerationDataTests.cs:443`, `MapGenerationRulesTests.cs:272` y `SpeciesDataTests.cs:256` cargan subconjuntos mínimos a propósito sobre una carpeta temporal. `DrawingToolDataTests.cs:147` carga solo su tabla. No son copias.

Veredicto: APROBADA
Hallazgos abiertos: 0
