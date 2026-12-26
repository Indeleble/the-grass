# Historia 095: Con la herramienta de terreno, el plano de caminos se ve tenue y «pendiente»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r747-errores-herramientas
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
- src/Game/Tools/PlanDrawing.cs (dibujar tenue: un parámetro de `Redraw`; la atenuación es `pending_opacity_factor` de `data/game/tools/drawing.jsonc` desde la 107 y no toca los textos)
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
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelPendingTests" -m:1`, con `IsPending` sin usar en las marcas:
```
WithTheTerrainTool_OnlyTheFirstMarkHasAText_AndItSaysPending [FAIL]  Expected: [tools.mark.pending_plan]  Actual: [tools.status.calculating]
WhilePending_ThereIsNoGhost [FAIL]  Assert.Null() Failure: Value is not null
TheMarkOfPending_HasItsTextInEachLanguage(en) [FAIL]  Expected: "pending"  Actual: null
Con error: 6, Superado: 2, Total: 8
```
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2403 y Simulation 9314 pasan (1 omitido), 0 fallan. `tests/Presentation.Tests` entero: 2416 pasan. Lentas de `Content`, `Session` y `SimCli`: 438 pasan, 0 fallan.

**Cobertura**: CA-H095-1 a 4: `PlanMarkModelPendingTests`. Dibujo tenue (`PlanDrawing`, `RoadToolNode`): sin test, lo cubre la captura.

**Decisiones aplicadas**: `[PREGUNTA]` de CA-H095-1 (solo «pendiente», sin clase ni motivos); la atenuación es un factor 0,45 sobre el alfa de piezas y bordes (no de los textos, para que «pendiente» se lea), hoy en `data/` como `pending_opacity_factor`; con el plano pendiente no hay fantasma.

**Captura pendiente (usuario; sesión sin MCP de Godot)**: plano de caminos con Terreno activa, en color y en escala de grises: menos opaco que activo, con «pendiente», trama de cada clase reconocible, sin confundirse con el fantasma ni perderse sobre el terreno.

**Deuda**: TD-519 (valores de diseño del dibujo en código) y el tamaño de `PlanMarkModel.cs` se pagan en la [107](historia-107-el-aspecto-del-plano-sale-de-data.md); la atenuación 0,45 es ahora `pending_opacity_factor`.

## Revisión de código
Fecha: 2026-12-24 · Veredicto: APPROVED · Archivos: PlanMarkModel.cs, PlanDrawing.cs, RoadToolNode.cs, tools.po (en, es)
Sin cambios obligatorios. `PlanMarkModel.cs` (334 líneas) y `PlanDrawing.cs` (346) pasan del orientativo de 300, dentro del tope de 350 de la ficha. Test antes que implementación; premisas sin hallazgos. Autorrevisión: falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
