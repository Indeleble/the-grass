# Historia 101: Donde dos zanjas sin confirmar se cruzan, el plano no se ve más oscuro

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación (Game)
> **Tipo**: Visual
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r976, implementada)

## Contexto
**Origen**: la 098 dibuja una pieza por trazo sobre la línea. Hoy una celda que comparten dos trazos se dibuja una sola vez (`TrenchMarks.cs:67-73`, `claimed`); con bandas exactas, donde dos trazos se cruzan, uno pasa sobre sí mismo o el fantasma monta sobre el final del plano, las piezas se solapan y la transparencia se suma.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Plano sobre el terreno» (en caminos: transparencia constante y «un solo borde por polígono») y «Cortes y rellenos» («si se superponen patrones, gana el de la clase más grave»).
**Pruebas**: CA-97 (captura).
**Requisitos**: TR-trazado-007.
**ADR**: ADR-0017 (aprobado), D9.
**Ensamblados**: Game · **APIs de Godot**: `ShaderMaterial` y `stencil_mode` del sombreador espacial

### Qué hay hoy (leído en el código, `9c472de5`)
- (r788, contra `af97825f`) Los materiales del plano ya no están en `PlanDrawing` sino en `PlanMaterials` (`src/Game/Tools/PlanMaterials.cs:99-110`; `PlanDrawing.cs:139-146` los aplica): cada clase es un `StandardMaterial3D` translúcido (`Transparency = Alpha`, sin culling): dos triángulos sobre el mismo píxel se mezclan dos veces. En caminos no pasa porque la simulación parte el plano en piezas que no se solapan (`RoadPlanPieces`); terreno no tiene esa partición.

## Enfoque
`[PREGUNTA: aplicada la recomendada: por dibujo, no por geometría]` El relleno del plano de terreno se dibuja de modo que cada píxel se mezcla una sola vez (plantilla del material, o la técnica equivalente que proponga `godot-shaders-specialist`), con las clases en orden de gravedad para que gane la más grave. Alternativa: partir las bandas en polígonos sin solape (recorte de polígonos en Presentation o reutilizar la partición de caminos), que es más código y más frágil con bandas casi paralelas.

## Criterios de aceptación
- [x] Los rellenos del plano de terreno se dibujan con un `ShaderMaterial` con `stencil_mode read, write, compare_not_equal, 1;`, que reproduce color, trama, escala de UV (149b) y atenuado, con las clases por `render_priority` (no construible primero). Antes se comprueba en el juego que la técnica funciona; si no, la sesión para y lo dice.
- [ ] Captura (la revisa el usuario): dos zanjas que se cruzan en X, una que se cruza a sí misma, el fantasma en un quiebro cerrado y, si la 100b está integrada, una zanja ensanchada a mitad (dos trazos que comparten el punto de unión, con las piezas solapadas junto a él). Qué debe mirar: el cruce tiene el mismo tono que el resto (las líneas de borde de cada zanja sí pueden verse por dentro); si una es no construible, en el cruce se ve su rayado.
- [ ] Captura (la revisa el usuario): el contorno del plano de terreno se ve entero, sin que lo tape el relleno.
- [ ] El plano de caminos y su fantasma se ven igual que antes (captura de comparación, con el plano ya evaluado y tomada antes de cambiar nada) y `PlanDrawing` no reconstruye la malla más veces que hoy.
- [x] Revisión de `godot-shaders-specialist` antes de pasar a `Implementada` (`.claude/rules/sesiones.md`, «Sombreadores y materiales»).
- [x] Sin ventana no se puede cerrar: se anota en la ficha y queda `Implementada` con «qué debe mirar».

## Archivos
- src/Game/Tools/plan_fill.gdshader (nuevo)
- src/Game/Tools/PlanMaterials.cs
- src/Game/Tools/PlanDrawing.cs (`PlanDrawingSetup.FillsBlendOnce`)
- src/Game/Tools/TerrainToolNode.cs (lo activa para el plano y el fantasma)

## Fuera de alcance
El contorno único de la unión de zanjas: el usuario admite (2026-12-27) que se vean las líneas de borde de cada una en los cruces.

## Dependencias
Depende de: 098. La 095 (`PlanDrawing.cs`) ya está en `main`; la 096 no toca ese archivo. Si toca el nodo (`TerrainToolNode.cs`), en serie con 096, 097, 088e2 y 092: mejor tras 095-097.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo dibujo.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas revisadas por el usuario y revisión del especialista.

**Fallo inicial**: visual, sin test; el defecto está en `00-antes-zanjas.png`.

**Verde final** (r976, `b024db47b`): `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3059 + 10797 superadas, 0 fallos, 1 omitida. Sin lentas ni soak: solo dibujo en `src/Game`.

**Captura `03` aceptada por el usuario el 2026-12-27.**

**Qué debe mirar el usuario** (en `production/informes/evidencias/herramientas-de-trazado-101/`):
| Captura | Qué mirar |
|---|---|
| `03-despues-zanjas.png` | repetida tras la 101b: cruces en X, trazo que se cruza, trazo ensanchado a mitad y fantasma: un solo tono; contorno entero (las líneas de borde interiores están admitidas); el relleno llega entero, también junto a la orilla (antes faltaban trozos porque el suelo convexo lo tapaba) |
| `04-despues-fantasma-sobre-el-plano.png` | el fantasma cruza el plano sin sumar transparencia; se ve sobre lo construible |
| `05-despues-cruce-con-no-construible-forzada.png` | en el cruce gana el rayado de «no construible» |
| `08-despues-plano-pendiente-atenuado.png` | el plano pendiente sigue atenuado (también con la clase forzada) |
| `09-despues-cruce-en-x-final.png` | cruce en X con el código final |
| `01`/`06` y `02`/`07` | caminos antes y después, sin fantasma y con él: idénticas byte a byte |

- `05` y `08` se tomaron con un cambio temporal, no confirmado, que marcaba la última banda como no construible: jugando no se consiguió esa clase (río, afloramiento y zanja en cola salían construibles).
- `04`, `05` y `08` son de antes de bajar las prioridades de los rellenos (`b024db47b`), que no cambia el orden entre ellos ni respecto a los contornos.
- `PlanDrawing` no reconstruye la malla más veces que antes: `Redraw` y `AskForTheMesh` no cambian.

**Decisiones propias**
- `[PREGUNTA: aplicada la recomendada]` Orden de los rellenos: no construible, ajustado, sin clase, construible. El fantasma se ve sobre lo construible y queda debajo de lo ajustado y lo no construible (solo su contorno).
- Los rellenos van en las prioridades -10 a -7, por debajo de las marcas de edición de caminos (-6 a -3), que se ven siempre sobre un plano de terreno pendiente.

**El defecto sigue** (r970, sobre `89f7eb284`, con 097, 149 y 149b integradas): `production/informes/evidencias/herramientas-de-trazado-101/00-antes-zanjas.png` (zanjas de 8 m: cruce en X, trazo que se cruza a sí mismo y fantasma sobre el plano). El relleno solapado pasa de RGB 91,157,226 a 89,165,240, y el fantasma monta su trama sobre el plano. No hay todavía referencia de caminos: quien retome la historia la toma antes de cambiar nada, con el plano ya evaluado (sin «Calculando...»).

## Bloqueo (r970)
El criterio 1 no se cumple: `BaseMaterial3D` no permite **leer y escribir** la plantilla en el mismo material. si se piden los dos, `set_stencil_flags` de Godot 4.7 deja solo leer (`scene/resources/material.cpp:3237-3240`, rama `4.7-stable`), y las líneas 3227-3235 impiden añadir uno después del otro. Probado en el juego: con `Read | Write`, `NotEqual` y referencia 1, los píxeles de muestra son idénticos a los de «antes». El cambio se descartó.

`[PREGUNTA]` Qué técnica usar (recomendada: A):
- **A. `ShaderMaterial` para los rellenos del plano de terreno**, con `stencil_mode read, write, compare_not_equal, 1;` y las clases por `render_priority` (no construible primero). El pipeline de Forward+ admite las dos máscaras a la vez (leído en `scene_shader_forward_clustered.cpp`); **no probado**. Tiene que reproducir color, trama, escala de UV (149b) y atenuado. Producción: 3 archivos y un `.gdshader`.
- **B. Partir las bandas en polígonos sin solape** (la alternativa del «Enfoque»).
- **C. No hacerla** y aceptar el tono en los cruces.

Al elegir la opción se reescriben «APIs de Godot», el criterio 1 (que piden `StandardMaterial3D`) y «Archivos» (falta el `.gdshader`).

Cuánto se nota el defecto, para valorar C:
- En `00-antes-zanjas.png` el cruce no sale más oscuro, sino algo más claro y azul: se nota poco.
- Se notará más con el plano pendiente de otra herramienta: calculado con `drawing.jsonc:67` y `:79` (sin captura), la opacidad en el cruce pasa de 0,38 a 0,62, frente a 0,85 → 0,98 con la herramienta abierta.
- No se ha capturado el cruce con una zanja no construible, donde se mezclan los patrones y la especificación (`:607`) pide que gane la clase más grave. Con C, ese requisito queda sin cumplir.

`[PREGUNTA]` ¿Se admite el borde interior en los cruces y quiebros? El criterio de captura pide «sin borde interior», «Fuera de alcance» deja la unión de contornos para otra historia y la especificación no lo prohíbe entre dos zanjas. Decidirlo antes de repartir la historia.

**Para quien la retome:**
- Hoy el contorno del plano de terreno queda casi todo tapado por el relleno (los dos a prioridad -3): en `00-antes-zanjas.png`, la fila y=200 tiene un solo píxel de borde; con los rellenos a -4..-7 salen cuatro. Es un defecto que ya se ve hoy (lo recoge el criterio del contorno entero).
- Al dibujar los rellenos antes que los contornos se ven los **bordes interiores** en los cruces y quiebros (ver la `[PREGUNTA]`).
- El fantasma, de clase desconocida, quedaría por debajo del plano donde se solapan (solo se vería su contorno).

## Revisión de código
`godot-shaders-specialist` sobre `d4a20e22f` (solo lectura, estática más capturas): **APROBADA**, sin hallazgos serios, medios ni menores. Observaciones: las marcas de edición de caminos quedaban mezcladas entre los rellenos (cerrada en `b024db47b`) y faltaba captura del plano atenuado (`08`). Falta la revisión previa independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: se verifica con captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

**Decisión del usuario (2026-12-27):** el solape hay que arreglarlo; se aplica la opción A (sombreador para los rellenos del plano). Se admiten las líneas de borde interiores en los cruces: las dos `[PREGUNTA]` de «Bloqueo» quedan respondidas.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
