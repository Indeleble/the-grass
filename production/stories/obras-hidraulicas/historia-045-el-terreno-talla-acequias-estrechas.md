# Historia 045: El terreno talla acequias de 0,2 a 1 m (tarjeta y sombreador)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Partida (2027-01-01) en [045b](historia-045b-las-teselas-del-campo-nuevo-van-a-la-tarjeta.md), [045c](historia-045c-el-agua-pregunta-a-la-acequia-sin-saber-su-forma.md), [045d](historia-045d-el-terreno-talla-con-el-campo-nuevo.md) y [045e](historia-045e-retirar-el-campo-antiguo-de-la-acequia.md): salían más de 5 archivos. No se ejecuta; sus criterios se reparten entre las cuatro
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: creada)

## Contexto
**Origen**: la otra mitad de la [043](historia-043-campo-de-la-acequia-con-eje-y-ancho.md): subir el campo nuevo y leerlo en el sombreador. Ficha escrita suponiendo la opción A de la [042](historia-042-prototipo-del-dibujo-de-02-m.md); si gana otra, se rehace.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5 y notas del 2026-12-28 y del 2026-12-29.
**Ensamblados**: Content y Game (sombreadores) · **APIs de Godot**: `Texture2DArray`, sombreador espacial

### Qué hay hoy (leído en el código)
- `DugTileTextures` sube dos números de 32 bits por muestra, con el mismo formato para zanjas y acequias.
- `terrain_view.jsonc` fija el pie del talud (`ditch_toe_inset_mm` 150), la pendiente (`ditch_bank_slope_ratio` 2) y el avance del rayo (`ditch_ray_advance_max_mm` 100), iguales para cualquier ancho.

## Criterios de aceptación
- [ ] Las acequias usan cuatro canales de 16 bits; la memoria por tesela no sube. Las zanjas de 2 m siguen con su formato: 0 píxeles distintos en ellas.
- [ ] El pie del talud es mín(`ditch_toe_inset_mm`, `ditch_toe_inset_width_fraction` × ancho) y cada paso del rayo avanza como mucho `ditch_ray_advance_width_fraction` × ancho (datos cargados por la 045a). Se retiran `ditch_bank_slope_ratio` y `ditch_ray_advance_max_mm`, lo que exige `TerrainViewBinding.cs` (migración): recontar archivos antes de pasar la ficha a Lista.
- [ ] **Capturas** (las revisa el usuario) a 10 y 40 m, con cámara alta y baja: 0,2, 0,3, 0,5 y 1 m, en recta, a 45°, en arco, en T y en la boca de una zanja. Qué debe mirar: que ninguna se corte, bordes lisos y anchos distinguibles.
- [ ] De 0,5 y 1 m, nada peor que en la 017e.
- [ ] Terreno ≤ 2,5 ms de GPU en las vistas de la 017a.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Terrain/DugTileTextures.cs
- src/Game/Terrain/ditch_field.gdshaderinc
- data/game/terrain_view/terrain_view.jsonc
- data/game/terrain_view/terrain_view.schema.json
- src/Content/DitchView.cs
Si al empezar hacen falta también `terrain_surface.gdshader` o `TerrainViewBinding.cs`, son más de 5: los datos (`terrain_view.jsonc`, su esquema, `DitchView.cs` y `TerrainViewBinding.cs`) salen antes a una historia 045a.
Tests: `tests/Simulation.Tests/Content/TerrainViewDitchTests.cs`.

**Tras el prototipo (PROCEED, 2027-01-01):** manda «A con dirección». El talud va de la solera al terreno y sustituye a `ditch_bank_slope_ratio` (AM4); el avance del rayo es un cuarto del ancho (AM5); donde no hay acequias va un recorrido aparte en `terrain_surface.gdshader` (AM7), así que pasa de 5 archivos y los datos salen antes a la 045a, que la principal escribe al pasar la 043 a `Lista`. La GPU se repite en reposo y en el valle (AM8).

**De la 043 (previa r1301):** la 043 dejó el campo nuevo al lado del antiguo (`DitchAxisField`, `DitchAxisShape`, `DitchAxisTile`); el sombreador lo lee como `tests/Presentation.Tests/View/DitchAxisReading.cs`.
- [ ] El campo antiguo de la acequia se retira: el juego usa solo el nuevo, sin código duplicado.
- [ ] La fracción 0,3 del pie del talud sale de `data/`.
- [ ] Rehacer una tesela ≤ 2 ms, medido en reposo.
- [ ] (Especialista de Godot, M3) El terreno libera las capas de caminos, hierba, zanjas y acequias al salir del árbol.

## Fuera de alcance
- De lejos (017j). El agua (017g a 017i).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Dependencias
- Depende de: 043.
- Desbloquea: ver bien en el valle las acequias de menos de 0,5 m (017i).
- En serie con: 017h y 017j (`ditch_field.gdshaderinc`).

## Evidencias
**Tipo**: Visual · **Exigido**: capturas revisadas por el usuario, medida y revisión de sombreadores.
**Fallo inicial**: N/A (Visual), salvo el test de carga.
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
