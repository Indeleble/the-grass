# Historia 017j: De lejos, la acequia no sale a rayas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (017i)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores)

### Qué se sabe
- En el prototipo, a partir de unos 60 m las acequias salen a trazos, porque son más estrechas que un píxel. Se probó a repartir el color según la parte de píxel que ocupan y **no bastó**.
- El usuario no ha contestado si molesta: `[PREGUNTA: aplicada la recomendada: sí, se corrige, en historia aparte y al final, para que se pueda quitar sin tocar lo demás]`.
- Los caminos ya resuelven algo parecido: `paint_road` reparte el color según el píxel **medido a través del borde** y atenúa el camino cuando el píxel es más ancho que el margen.

## Criterios de aceptación
- [ ] (revisión de la 017e) Los rayos que agotan sus pasos en el labio de las zanjas excavadas no dejan motas (defecto anterior a las acequias).
- [ ] A 60, 100 y 150 m, con cámara alta y baja, las acequias de 0,2, 0,5 y 1 m (la de 0,2 baja antes de un píxel: también a 25 m) se ven continuas o se atenúan de forma pareja. Comprobable: en la captura, a lo largo del eje, ningún tramo de color de terreno mayor de 2 píxeles entre dos de acequia.
- [ ] Con la cámara en movimiento no parpadean (vídeo corto).
- [ ] Al acercarse no se ve el cambio entre pintada y tallada.
- [ ] A 10 y 40 m, 0 píxeles distintos de la 017i.
- [ ] Terreno ≤ 2,5 ms de GPU en las vistas de la 017a.
- [ ] Un día como mucho: si no se consigue, se entrega la comparación y decide el usuario.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 3 (≤ 5).
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/ditch_field.gdshaderinc
- src/Game/Water/ditch_water.gdshader

## Fuera de alcance
- Un nivel de detalle propio para la acequia.

## Dependencias
- Depende de: 017i, para juzgarlo en el valle.
- Desbloquea: nada.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: capturas y vídeo revisados por el usuario, medida y revisión de sombreadores.
**Fallo inicial**: N/A (Visual).
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
