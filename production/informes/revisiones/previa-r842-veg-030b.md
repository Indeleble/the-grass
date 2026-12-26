# Revisión previa de `sesion/r842-veg-030b` (vegetación 030b, datos)

Revisado `main...sesion/r842-veg-030b` (`0b136c7e`), 2026-12-26. Sesión `r843-previa-r842`, solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

## Filtro sin modelo
- `comprobar-premisas -Ruta src/Content`: sin hallazgos.
- `comprobar-historia` (030b): sin problemas. Test (`8d5f8747`) antes que implementación (`2799f9cc`).
- `comprobar-deuda` (4 archivos de producción): 0 EXACTAS y 17 CARPETA; ningún disparador lo cumple esta rama (los objetos nuevos del esquema van cerrados, TD-524).
- Batería: no se repite; vale la de la ficha sobre `2799f9cc` (después solo cambia la ficha).

## Hallazgos

### H1 · medio · el test de migración ata los valores congelados a `data/`
`tests/Simulation.Tests/Content/TerrainViewDataTests.cs:435-442` (`Load_EarlierVersion_IsMigratedWithTheGrassOfTheBaseGame`) compara lo migrado con lo que hoy hay en `data/`.
Escenario: la 032b ajusta `grass_green_colour` o la curva, o la 031 la cuota (la ficha dice que son provisionales). El test falla en sus dos casos aunque la migración esté bien, y la salida fácil es cambiar los valores congelados de `TerrainViewBinding.cs:139-147`, contra lo que dice su propio comentario (`:84-85`, `:136`).
Arreglo: aseverar literales, como `Load_VersionOne_IsMigratedWithTheNewRoadValuesOfTheBaseGame` (`:214-228`). Los valores de hoy ya los fija `BaseData_TerrainView_HasTheLookOfTheGrass`.

### H2 · menor · `RoadColour` escribe ahora colores de la hierba
`TerrainViewDataTests.cs:490` y `:502-503`. El nombre dice «color de camino» y sirve a cualquier campo de color. Renombrar (p. ej. `ColourField`; `Colours` ya está cogido).

### H3 · menor · documentación y cabecera atrasadas en archivos tocados
- `src/Content/TerrainViewBinding.cs:12-27`: el XML de `TerrainView` no tiene `<param>` de `RegionsPerFrameMax`, `UploadsPerFrameMax`, `RoadBuiltColour`, `RoadEdgeWidthMm` ni `RoadTilesPerFrameMax`. Viene de antes; entra por «Antes de integrar, todo lo solucionable».
- `production/stories/vegetacion/historia-030b-aspecto-de-la-hierba-en-datos.md:10`: «Última actualización: 2026-12-24», con evidencias del 2026-12-26.

## Comprobado sin hallazgos
- **Migración de esquema:** 2 → 3 registrada y encadenada 1 → 2 → 3; `SchemaMigrations` sube la cabecera. Solo migra el archivo base (`ContentLoader.ReadData`), así que no añade campos a los parches de mods ni pisa lo que componen. Los valores congelados coinciden hoy con `data/`.
- **Validación de la curva:** colores, rangos [0, 1], `minItems: 2`, objetos cerrados y campos obligatorios en el esquema; h estrictamente creciente en `TerrainViewRules.UnorderedCurve`, con archivo y puntero al punto. Iguales y descendentes cubiertos por test; el índice es correcto.
- **Hash del contenido:** la tabla sigue siendo `TableBinding.Presentation`; `Load_GrassChangedInData_DoesNotChangeTheHashOfTheContent` cambia cuota y curva y compara el hash. Sin cambios en `src/Simulation`: sin soak.
- **`using` sin uso:** revisados en los tres `.cs` de la rama (`TerrainViewBinding.cs`, `TerrainViewRules.cs`, `TerrainViewDataTests.cs`); todos se usan.
- **Alcance:** 4 archivos de producción (límite 5); valores de diseño en `data/` salvo los congelados de la migración, justificados en comentario.
- **No es hallazgo:** los 20 parámetros posicionales de `TerrainView` (registro de datos; la rama agrupa lo suyo en `GrassView`).

## Deuda solucionable pendiente
H1, H2 y H3: las tres se arreglan en la rama. Nada queda apuntado para más adelante.

## Para el usuario (no bloquea)
La ficha aplica como recomendadas colores, curva, cuota y que la curva no tenga que empezar en h = 0 ni acabar en h = 1. Si se queda así, la 031/032b, que consume la curva, tiene que decir qué hace fuera de sus extremos.
