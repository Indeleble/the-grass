# Historia 095: Con la herramienta de terreno, el plano de caminos se ve tenue y «pendiente»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la 094)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r741, de la previa r740)

## Contexto
**Origen**: previa r740 de la 088c (captura 4 y M1, «Fuera de esta rama»). Parte 1 de 2: el plano de caminos; la zanja es la 096.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 7: «El de la herramienta activa se ve como plano; el de las otras herramientas, tenue y con la marca "pendiente", y no se puede tocar hasta volver a ellas»; requisitos visuales, «Plano sin confirmar».
**Pruebas**: CA-03d y CA-03e (la parte de caminos).
**Requisitos**: TR-trazado-007 (dibujo del plano), TR-trazado-008 (lógica de presentación probada sin Godot), TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6; ADR-0017 (aprobado), dibujo sobre el terreno; ADR-0027 (aprobado), textos.
**Ensamblados**: Presentation, Game y `data/locale` · **APIs de Godot**: `StandardMaterial3D`, `Label3D`

### Qué hay hoy (leído en el código, `61e283c5`)
- `PlanDrawing` dibuja cada clase con su color y su trama (`PlanDrawing.cs:43-46`, `:75-90`) y solo atenúa el borde del fantasma (`:34`, `:170`). No sabe de planos pendientes.
- No existe la clave de la marca en el mundo (la del selector es `tools.selector.pending_plan`).
- Que el clic con Terreno no cambie el plano de caminos ya está hecho (088c, `RoadToolInput`).

## Criterios de aceptación
- [ ] CA-H095-1: con la herramienta de terreno activa y un plano de caminos con contenido, el modelo dice que el plano está pendiente y la primera marca del plano lleva como único texto la clave `tools.mark.pending_plan` y las demás marcas no llevan ningún texto; las piezas conservan su clase. Test antes que el cambio (aserción que falla: las marcas llevan las claves de clase). `[PREGUNTA: aplicada la recomendada: el plano pendiente no muestra clase ni motivos en texto, solo «pendiente»; la clase se sigue viendo por color y trama]`
- [ ] CA-H095-2: con Caminos activa no está pendiente y las marcas son las de hoy; al alternar Caminos, Terreno y Caminos las marcas son iguales a las del principio y la versión del plano no cambia (CA-03).
- [ ] CA-H095-3: sin contenido no hay marca. Sin herramienta abierta no se da nada (094).
- [ ] CA-H095-4: `tools.mark.pending_plan` existe en `en` y `es` («pending», «pendiente») y las pruebas de textos siguen en verde.
- [ ] Captura (la revisa el usuario): el plano de caminos pendiente se distingue del activo también en escala de grises (menos opaco, con su marca), y la trama de cada clase se reconoce. **Qué debe mirar**: que no se confunde con el fantasma ni desaparece sobre el terreno.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/PlanMarkModel.cs (estado pendiente y sus textos)
- src/Game/Tools/PlanDrawing.cs (dibujar tenue: un parámetro de `Redraw`; la atenuación es un valor técnico del greybox junto a `GhostBorderAlpha`, `[PREGUNTA: aplicada la recomendada: en código hasta que el dibujo lea los datos de presentación, ADR-0017 D9]`)
- src/Game/Tools/RoadToolNode.cs (pasa el estado al dibujo y redibuja al cambiar)
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests: el de `PlanMarkModel` en `tests/Presentation.Tests/Tools/`.

## Notas
- `PlanDrawing` reutiliza la malla mientras las piezas sean las mismas (`PlanDrawing.cs:130`): el paso entre activo y pendiente tiene que cambiar también los materiales aunque la geometría no cambie.
- `PlanMarkModel.cs` tiene ya 323 líneas (umbral orientativo: 300) y esta historia (como la 094) le añade código. Tope: 350; si lo pasaría, se extrae antes la clase anidada `PieceCutter` a `PieceCutter.cs` en un commit `refactor(...)` (cuenta como un archivo más: con la extracción serían 6, así que se hace en la 094 o en un `refactor` previo aparte).
- `PlanDrawing.cs` pasa ya de 300 líneas (325): si el cambio lo lleva más allá de unas 350, se anota en la revisión.

## Fuera de alcance
La zanja pendiente (096). La marca «en cola» (018b-2b-3). El diálogo de guardar o salir.

## Dependencias
Depende de: 094. En serie con 096 (`PlanDrawing.cs`) y 018b-2b-3 (`RoadToolNode.cs`, `tools.po`). Desbloquea: 096.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar (TD-519 en `src/Game/Tools/`).

## Qué cambia en el hash, la huella y el soak
Nada en el estado. Como cambia `data/locale`, la sesión pasa las lentas de `Content`, `Session` y `SimCli` (`sesiones.md`).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
