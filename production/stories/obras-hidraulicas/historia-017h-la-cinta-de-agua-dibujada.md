# Historia 017h: El agua de la acequia se dibuja dentro de ella

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (012b, 017e y 017g)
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
**Ensamblados**: Game (sombreadores)

### Qué hay hoy (leído en el código, `5ab0ee280`)
- La textura del agua da, por celda, nivel y profundidad. La 012b pondrá en una celda con zanja el nivel η y la profundidad η − fondo.
- **Problema:** con esa profundidad la lámina del juego creería mojados los 4 m² de la celda. En una ladera, a un lado de la acequia el terreno queda por debajo de η, y saldría agua sobre la hierba.

### Lo que se pide a la 012b
Que en una celda con zanja escriba nivel = η y profundidad = **η − cota del terreno** (negativa si el agua cabe en la acequia). Así la lámina la da por seca y vuelve a dibujar cuando la acequia rebosa, sin casos especiales. `[PREGUNTA: aplicada la recomendada; la alternativa es un tercer canal en la textura]`

## Criterios de aceptación
- [ ] Cada vértice toma el nivel de sus dos celdas de la cadena; cada píxel se descarta si el nivel no pasa de la forma tallada (`ditch_field.gdshaderinc`).
- [ ] Color y opacidad son los de la lámina del juego, con el mismo código. Tras compartirlo, el río y las zanjas de 2 m tienen 0 píxeles distintos.
- [ ] **V3**: en planta, 0 píxeles de agua fuera de la boca de la acequia, también en una ladera del 20 %.
- [ ] Una acequia seca no enseña agua, aunque pase junto a una mojada o al río.
- [ ] En la boca del río y en la de una zanja de 2 m, la cinta se retira donde ya dibuja la lámina: ni hueco ni doble transparencia. Si la acequia cae a una zanja más baja, la cinta acaba en la orilla con su nivel y la lámina de la zanja sigue con el suyo (r1137).
- [ ] **Terreno que cambia al lado** (017g): tras terraformar junto a una acequia, su cinta se rehace con el ancho y las bocas del terreno nuevo; `ValleyDitches` hoy solo la rehace cuando cambian las acequias.
- [ ] **Extremo que desagua** (046): igual, la cinta acaba en el extremo del trazo con su nivel, y ladera abajo sigue la lámina. En la captura se anota cuánta tierra sin tallar queda entre los dos `[PREGUNTA: aplicada la recomendada: no se dibuja nada nuevo hasta verlo; si se nota, historia aparte]`.
- [ ] La escena de prueba incluye una de 0,2 m (tallada bien solo tras la [045](historia-045-el-terreno-talla-acequias-estrechas.md); hasta entonces se anota, no falla).
- [ ] **Captura** (la revisa el usuario) en una escena de prueba con niveles puestos a mano: seca, a media altura y llena, con escalones de 1 a 3 cm entre celdas; no se ven cuadrados ni peldaños.
- [ ] Revisión de `godot-shaders-specialist` antes de `Implementada`.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Water/ditch_water.gdshader (nuevo)
- src/Game/Water/water_look.gdshaderinc (nuevo: color y opacidad, sacados de la lámina)
- src/Game/Water/water_surface.gdshader
- src/Game/Water/DitchWaterView.cs (nuevo)
- src/Game/Water/WaterSurfaceView.cs (comparte los uniformes de aspecto)

## Fuera de alcance
- El valle (017i). Ondas y sonido. El movimiento visible del agua que pide CA-27: tampoco lo tiene hoy la lámina.

## Dependencias
- Depende de: **012b, con el cambio pedido arriba**; 017d, 017e y 017g.
- Desbloquea: 017i.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: capturas revisadas por el usuario y revisión de sombreadores.
**Fallo inicial**: N/A (Visual).
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
