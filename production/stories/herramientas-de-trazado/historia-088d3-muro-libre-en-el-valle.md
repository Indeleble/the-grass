# Historia 088d3: La presa se entiende antes de confirmarla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (espera a la 088d2 y a la 097)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r776: parte 3 de 3 de la 088d)

## Contexto
Decisión del usuario (2026-12-24): «mantenga la altura inicial y siempre bajar hasta el suelo. Que sea sencillo al jugador y entender a primera vista como va a funcionar la presa». La banda en el suelo de la zanja no enseña ni la coronación ni el hueco que tapa: hace falta ver el muro en alzado.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23. **Requisitos**: TR-terra-011, TR-trazado-010.
**Ensamblados**: Presentation y Game · **APIs de Godot**: `ArrayMesh`, `MeshInstance3D`

## Criterios de aceptación
- [ ] CA-H088d3-1: una función pura (`WallProfile`, test antes que la implementación) da, a lo largo de todos los trazos, los puntos de suelo y una sola coronación = suelo de la celda del primer punto del primer trazo + altura: cota superior constante, inferior la del suelo, y ningún paño donde el suelo alcanza la coronación. Marca los paños donde coronación − suelo pasa de la altura máxima del material, que recibe como entrada (D100). El test incluye dos trazos con suelos de partida distintos y un paño que pasa del máximo. La altura del suelo entra como función; no reserva memoria por fotograma cuando nada cambia. Da tramos de `WallStation` (punto en metros, suelo, coronación), definido aquí; el muestreo de una polilínea con una coronación dada es una función pública, y `WallRibbon` recibe los tramos y su material: la [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md) reutiliza las dos cosas con los muros construidos.
- [ ] CA-H088d3-2: con Muro y antes de confirmar, se ve el muro translúcido en alzado, de la coronación recta hasta el suelo, sin huecos debajo, también con el tramo fantasma hasta el cursor. Junto al cursor, la altura.
- [ ] CA-H088d3-3: si el plano es No construible, el panel dice el motivo y el alzado sale con el color de no construible. Con `wall_too_high`, solo llevan ese color los paños que marca `WallProfile`, para que se vea cuál se pasa (D100).
- [ ] CA-H088d3-4: AvPág y RePág (las acciones `height_step_up` y `height_step_down`) suben y bajan la altura con Muro; la rueda de ancho no hace nada.
- [ ] CA-H088d3-5: con un plano de la otra clase (088d2, CA-3), el clic no añade punto.
- [ ] Captura (la revisa el usuario), semilla anotada: el alzado sobre el cauce antes de confirmar, y el agua embalsada después. Qué debe mirar: ¿se entiende sin explicación hasta dónde llegará el agua y que el muro apoya en el suelo?

## Archivos
Producción: 5 (≤ 5), contados contra `82291af3` más los que crea la 097.
- src/Presentation/Tools/WallProfile.cs (nuevo)
- src/Game/Tools/WallRibbon.cs (nuevo: la malla del alzado)
- src/Game/Tools/TerrainToolNode.cs (Muro como destino del clic, teclas, alzado y etiqueta)
- src/Game/Tools/TerrainToolSetup.cs (entrega `WallOptions`)
- src/Game/Valley/ValleyTools.cs (lo crea la 097: monta `WallOptions` con `default_wall_material` y `height_step_m`)

Si la 097 deja la composición en `ValleyView.cs`, se cambia uno por otro. Un sexto archivo: parar y consultar. Test: `WallProfileTests.cs` (nuevo).

## Aviso
Hoy **el muro construido no se dibuja**: el terreno publicado es la superficie (`TerrainPublisher.cs:82`) y el muro es una elevación aparte que solo lee la altura efectiva (el agua sí lo nota). La captura posterior a confirmar solo enseña el agua hasta que exista la [088d4b](historia-088d4b-el-muro-levantado-se-dibuja.md).

## Dependencias
- Depende de: [088d2](historia-088d2-muro-libre-en-la-herramienta.md) y **097**. En serie con 096 y 088e2 (`TerrainToolNode.cs`).
- Antes de cerrarla: terraformación 050b.
**Series por archivo (cruce r796, con las fichas sin cerrar)**: `TerrainToolNode.cs`: 055, 088e2, 089b, 092, 096, 097 y 101; `ValleyTools.cs`: 088d4b y 097; `WallRibbon.cs`: 088d4b; `ValleyView.cs` (solo si la 097 deja ahí la composición): la lista de la 088d4b.

## Evidencias
**Tipo**: Lógica (con captura) · **Exigido**: test antes que la implementación y captura revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
