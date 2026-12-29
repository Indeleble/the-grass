# Historia 017e: El terreno talla la acequia por píxel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (017a y 017d)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Game (sombreadores) y Presentation (formas de prueba)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `dug_paint` baja por el rayo hasta el fondo, con avances de hasta 1 m: saltaría una acequia. `dug_floor` ya toma el más bajo entre lo tallado y el suelo.

## Criterios de aceptación
- [ ] El suelo que ve el rayo es el más bajo entre zanja, acequia y terreno. Junto a una acequia, el avance y los pasos son los de la 017b; donde no hay tesela de acequia, son los de hoy.
- [ ] Sin teselas de acequia, 0 píxeles distintos en las vistas de `DugTrial`.
- [ ] `DugTrial` enseña los casos del prototipo sobre Terrain3D: 0,5 y 1 m a 0°, 20° y 45°; arcos de 2, 5 y 20 m; T, Y y cruce; en ladera y sobre relieve irregular; y la boca en una zanja de 2 m.
- [ ] Con fondo magenta (`--dug-gaps`), 0 píxeles sin dibujar. Un objeto dentro de la acequia se ve bien tapado, y la sombra del sol cae sobre el talud y el fondo.
- [ ] **GPU** con el medidor de la 017a: terreno ≤ 2 ms en la peor vista, también con acequias cada 4 m a pantalla llena. Si no cabe, se para y se informa.
- [ ] **Captura** (la revisa el usuario), a 10 y 40 m, con cámara alta y baja: bordes sin dientes; 0,5 y 1 m se distinguen a 40 m; uniones sin huecos.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 4 (≤ 5).
- src/Game/Terrain/ditch_field.gdshaderinc (nuevo)
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Trial/DugTrial.cs
- src/Presentation/View/DugTrialShapes.cs

## Fuera de alcance
- El valle (017f), el agua (017h) y las rayas de lejos (017j).

## Dependencias
- Depende de: 017a (con su objetivo cumplido) y 017d.
- Desbloquea: 017f, 017h y 017j.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: capturas revisadas por el usuario, medida de GPU y revisión de sombreadores.
**Fallo inicial**: N/A (Visual).
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
