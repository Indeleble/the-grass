# Historia 089b: Rellenar un área en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: En curso
> **Capa**: Presentación (Game)
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: sesion/r992-089b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r952: rehecha contra `5ef472044` y partida en 089b0, 089b1, 089b2, 089b3 y esta)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (rellenar por área, después de la zanja). Las partes sin motor van en [089b0](historia-089b0-un-area-cruzada-se-parte-en-piezas-simples.md), [089b1](historia-089b1-cada-trazo-de-terreno-sabe-con-que-se-dibujo.md), [089b2](historia-089b2-el-relleno-se-evalua-y-se-confirma.md) y [089b3](historia-089b3-el-area-a-rellenar-se-dibuja.md); aquí solo se conectan.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 17, 18 y 19. **Pruebas**: CA-58 y CA-97 (captura).
**Requisitos**: TR-trazado-010. **ADR** (aprobados): ADR-0016, D6 y D7; ADR-0011; ADR-0029 (composición).
**Ensamblado**: Game · **APIs de Godot**: las que ya usa el nodo

### Qué hay hoy (`5ef472044`; la 097 mueve parte: recontar líneas al empezar)
- El clic e Intro solo valen con Excavar: `new DrawingTarget(ToolKind.Terrain, [SubTool.Excavate])` (`TerrainToolNode.cs:80-81`).
- Las teclas y la etiqueta junto al cursor dependen de `Excavates` (`TerrainToolNode.cs:238,311`), y `Adjust` (`:245`) solo mueve la zanja.
- El perfil `terrain_fill` ya admite las teclas de herramientas (`controls.jsonc:58`), y el botón «Rellenar» ya existe (`ToolPanel.cs:71`).
- `TerrainTool` se crea en `ValleyView.cs:202` y las opciones de la zanja en `TrenchOptionsOf` (`:312-318`); la 097 los lleva a `ValleyTools.cs`. La altura del suelo la da `TerrainHeightSampler.HeightAt`.
- El faldón del borde ya sigue al terreno (TD-534, cerrada por render 041).

## Criterios de aceptación
- [ ] CA-H089b-1: con Rellenar, el clic coloca vértices, el doble clic cierra el área e Intro y el botón confirman. Con Excavar, nada cambia.
- [ ] CA-H089b-2: RePág sube la cota y AvPág la baja a pasos de 0,25 m; la rueda y las teclas de ancho no hacen nada con Rellenar. Con un diálogo abierto o un campo de texto activo, ninguna actúa.
- [ ] CA-H089b-3: el montaje da a `FillOptions` el paso, el área mínima y el ancho mínimo de trazo de `data/` y la altura del suelo, y `TerrainTool.Fill` queda siempre puesto. Sin números de diseño en el código.
- [ ] CA-H089b-4: el nodo no decide reglas (lo hacen 089b1 y 089b2), no reserva memoria por fotograma si nada cambia, y ningún archivo tocado pasa de 300 líneas, salvo `ValleyView.cs` si ya las pasaba.
- [ ] CA-H089b-5 (jugado con el MCP, semilla anotada): un relleno en la orilla, confirmado, sube el terreno; una zanja pendiente se confirma con el botón estando en Rellenar; con ella pendiente, el clic de Rellenar no coloca nada.
- [ ] Capturas (las revisa el usuario): área a medias con el cursor, área cruzada con hueco, y relleno antes y después de confirmar. **Qué debe mirar**: que el área siga la forma dibujada sin casillas, que se lea la cota, y que el relleno llegue a ella. El color de la tierra puede no ser el de alrededor: sale con el primer sustrato del mapa que no es roca (`SessionTerraforming.cs:193-197`, `[PREGUNTA]` de terraformación); no es un defecto de esta herramienta.

## Archivos
Producción: 3 (≤ 5); 4 si la 097 deja la creación de `TerrainTool` en `ValleyView.cs`.
- src/Game/Tools/TerrainToolNode.cs (Rellenar como destino del clic; teclas y etiqueta)
- src/Game/Tools/TerrainToolSetup.cs (entrega `FillOptions`)
- src/Game/Valley/ValleyTools.cs (lo crea la 097: monta `FillOptions`)

Tests: ninguno nuevo (no hay `Game.Tests`): la lógica se prueba en las fichas anteriores.

## Fuera de alcance
- Escribir la cota (N), el cuentagotas (P), la diferencia mínima y máxima con el terreno, rectángulo, borde con muro, nivelar y excavar por área `[PREGUNTA: aplicada la recomendada: fuera de H3]`.
- El mensaje del clic ignorado: [092](historia-092-mensaje-del-clic-ignorado-en-terreno.md).

## Pendientes de la ficha anterior
M4, M5 y M6: 089b1 (CA-4) y 089b3 (CA-2). **M8**: 089b1 (CA-3). **M9** y **M10**: 089b2 (CA-5 a CA-7). D37: 089b3 (CA-1).

## Deuda
`comprobar-deuda.ps1` (r952): ninguna EXACTA ni CARPETA en estos archivos; se repite al empezar, por `ValleyTools.cs`.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: **097** (en desarrollo; parte `TerrainToolNode.cs` y `ValleyView.cs`) y 089b3. 089a, 088a, 088c, 098, 099, 100 y 100b, integradas.
- En serie con: 088d3 y 092 (`TerrainToolNode.cs`).

## Evidencias
**Tipo**: Visual · **Exigido**: partida jugada con el MCP y capturas revisadas por el usuario; las rápidas en verde.
**Fallo inicial**: la conexión no tiene test (no hay `Game.Tests`), pero las teclas y el texto junto al cursor van a Presentation y sí. `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainToolKeysTests|FullyQualifiedName~AreaSightTests"`: 11 fallan, 15 pasan; `Assert.Equal(listens, _keys.Listens)` cae con `NotImplementedException` en `get_Listens`, y `Assert.Equal("120,75 m", filling)` en `TrenchSight.CursorText`.
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (obligatoria)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.

**Añadido por la previa r960-149b:** captura, que revisa el usuario, de un área de relleno de 40 m a 20, 150 y 1000 m: el rayado del relleno se sigue leyendo (CA-H149b-2, que no se podía tomar antes de poder rellenar).

**Añadido por la previa r977-089b3:** con un relleno pendiente y Excavar elegido no se escriben ancho ni profundidad junto al cursor (`TerrainToolNode.FollowCursor`); y al jugar, mirar si parpadea el relevo entre el fantasma y las piezas.
