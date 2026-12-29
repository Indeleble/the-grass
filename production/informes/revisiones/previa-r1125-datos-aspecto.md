# Revisión previa: sesion/r1125-datos-aspecto (obras-hidraulicas 017b)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1126-rev-datos (independiente, solo lectura) · **Diff**: `main...24a9378ee`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El código de producción está bien. Los dos hallazgos son menores, solo de tests, y caben en la vía corta.

## Hallazgos
1. **Menor · falta el test del mod.** `tests/Simulation.Tests/Content/TerrainViewDitchTests.cs`, junto a `Load_SampleThatDoesNotDivideTheChunk_IsRejectedNamingIt`. La regla nueva de `TerrainViewRules.cs` (`CutSamples`) también juzga los mods y lee `water_core`, que con mods llega por otro camino (`WithBaseParameters`). Los tests solo prueban el archivo base.
   - Escenario: si alguien cambia ese camino, un mod con `ditch_field_cell_mm: 300` podría entrar y fallar ya en la partida, o parar la carga entera, con todos los tests en verde.
   - Hoy funciona (ver «Mods»). Arreglo: un test con `LoadWithMods` en el que el mod queda en `WithError` con la clave y la vista conserva 250.
2. **Menor · deuda solucionable: ayudas de test copiadas.** `TerrainViewDitchTests.cs` repite `View`, `Rewrite` y `AssertRejected`, iguales en `TerrainViewDugTests.cs` y `TerrainViewSunShadowTests.cs`; `Rewrite` está además en `TerrainViewFootbridgeTests.cs:73` (cuatro copias).
   - Consecuencia: cada versión nueva del esquema copia el bloque otra vez.
   - Arreglo: una ayuda común en `tests/Simulation.Tests/Content/` y un commit `refactor(...)` aparte.

## Comprobado
**Migraciones 5/6→7.** Cargados los archivos reales de `main` (versión 6) y el anterior a render 046 (versión 5) con el esquema nuevo: los dos cargan, con el mismo hash. Los valores congelados en `DitchView.AddBaseLook` coinciden con `data/` y con la tabla de la ficha. La cadena 1→7 no tiene huecos.

**Hash del contenido.** No cambia: `ba4cc911…` con los datos de la rama y con los de `main`, ambos con el código de la rama. En `data/` solo cambia `terrain_view`, que es presentación.

**Muestra que divide el trozo.**
- El lado (16 casillas × 2.000 mm) sale de `water_core`, no está escrito en la regla. El esquema exige muestra ≥ 1 y la regla solo corre con tablas válidas: no hay división por cero.
- Extenderla a `road_field_cell_mm` y `dug_field_cell_mm` es correcto: `RoadFieldTile.cs:135` y `DugField.cs:45` ya lanzaban una excepción con esos valores, pero en la partida.

**Mods** (programa temporal, fuera del repo, con la composición real de `BaseGameContent`):

| Mod | Resultado |
|---|---|
| `ditch_field_cell_mm: 125` | Entra; hash igual |
| `ditch_field_cell_mm: 300` | Fuera, con la clave en el error; la vista sigue en 250 |
| `road_field_cell_mm: 300` | Fuera, igual (antes la carga lo aceptaba) |
| Uno malo y después uno bueno | El malo fuera, el bueno se aplica |
| Cambio de `water_core` | Fuera: es un archivo de parámetros, no una tabla |

**Presupuestos de agua (TD-422).** La regla admite la igualdad y nombra archivo y clave. Un mod no puede llegar a ella, porque no cambia parámetros: protege la edición de los datos base. No exigir nada entre los subpasos de activación y el mínimo es correcto (los datos base son 8 y 2).

**Pasadas en esta revisión**, sobre `24a9378ee`:
- Rápidas de `Simulation.Tests.Content`: 1.893 de 1.893. Build de `Simulation.Tests`: 0 avisos.
- `comprobar-antes-de-revisar.ps1` limitado a `Simulation.Tests`: sin `using` sobrantes en la rama, premisas y documentos limpios. `comprobar-historia.ps1`: sin problemas.
- `comprobar-deuda.ps1`: única EXACTA, TD-422, pagada aquí. TDD: cada `test(...)` va antes de su implementación.

**No repetido**: la solución entera, las lentas y el hash con río. Constan en la ficha; no se han vuelto a medir.

## Para la principal (no bloquea la rama)
- Cerrar TD-422 en `deuda-tecnica.md`.
- `registro-de-contenido/historia-038` sigue `Lista` y pide lo mismo en CA-H038-3 y en `WaterCoreBinding.cs`. Hay que quitárselo: le queda solo TD-394. La ficha de la 017b no la cita.
- La ficha declara 6 archivos de producción (el tope de una historia es 5): los dos de más son la regla y una constante que pasa a `internal`. Lo veo justificado.

## Repaso corto de la principal (2026-12-29)
Arreglos solo de tests (`5db7681d1`, `a11e72f69`): 168 de `TerrainView*` en verde segun la sesion. APROBADA.
