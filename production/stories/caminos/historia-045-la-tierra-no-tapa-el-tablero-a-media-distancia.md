# Historia 045: La tierra no tapa el tablero de la pasarela a media distancia

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: capturas 2027-01-01
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4 y D5; ADR-0017 (aprobado)
> **Cambia la simulación**: no
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
En llano, a media distancia, la tierra tapa una esquina del tablero; de cerca no (`production/informes/evidencias/caminos-043/07-DEFECTO-llano-esquina-tapada-a-media-distancia.png`).

**También de cerca** (capturas 2027-01-01, tras el arreglo del escalón): la tierra y el borde del camino tapan una esquina del tablero en la segunda pasarela en ladera y en llano (`11-d`, `11-e`, `11-f`); la esquina tapada cambia al mover la cámara. En ladera queda además un escalón de unos centímetros en el extremo alto de la primera pasarela (`11-a`, sin medir). CA-H045-1 mide también esos casos: la causa del detalle por distancia puede no explicar el de cerca.

**Causa probable, sin comprobar:** el suelo se dibuja con menos detalle según la distancia. `src/Game/Terrain/terrain_surface.gdshader` (función `vertex`, `_mesh_size` = 48) funde cada nivel con el siguiente, que toma un vértice de cada dos, y `Terrain3DView` no fija `mesh_size`. La malla gruesa puede pasar por encima de la rampa que apoya el extremo (historia 042b), que solo está garantizada contra el relieve fino. El cambio de nivel empieza a unos 100 m: si el defecto se ve bastante más cerca, la causa es otra.

## Criterios de aceptación
- [ ] CA-H045-1: se reproduce en el juego y se anota la distancia de la cámara a la esquina a la que empieza a taparse, y el nivel de detalle que se dibuja allí. Si la causa no es el nivel de detalle, la sesión para y lo dice.
- [ ] CA-H045-2: test escrito antes. Con una pasarela en llano a 0,5 m y a 1 m sobre su rampa, y el extremo en centro, lado y esquina de celda, la altura del suelo **tal como se dibuja** a la distancia medida no pasa de la cara superior del tablero en sus cuatro esquinas.
- [ ] CA-H045-3: si el arreglo sube el detalle del suelo, se mide el coste del terreno antes y después; se mantiene en 2,5 ms de GPU y dentro de `frame_time_p99_max_ms`.
- [ ] CA-H045-4: captura a esa distancia y de cerca, revisada por el usuario.

## Fuera de alcance
El escalón en ladera (lo lleva otra sesión). No cambia la cota del tablero ni de la rampa.

## Archivos (hasta 4 de producción, según la causa)
- `src/Game/Terrain/Terrain3DView.cs` (fijar el tamaño de la malla)
- `data/game/terrain_view/terrain_view.jsonc` y `terrain_view.schema.json`
- `src/Content/TerrainViewBinding.cs`

Si hace falta tocar el sombreador, lo revisa `godot-shaders-specialist`. Si salen más de 5, se para y se consulta.

## Dependencias
- 042b (Implementada). En serie con lo que toque `Terrain3DView.cs` o `data/game/terrain_view/`.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
