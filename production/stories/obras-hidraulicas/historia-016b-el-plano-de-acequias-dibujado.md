# Historia 016b: El plano de acequias dice qué se puede excavar y por qué no

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 29 y 32
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Visual (con lógica en Presentation)
> **Estimación**: M
> **Rama**: sesion/r1278-016b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada al partir la 016)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). La 016a dibuja una franja neutra; aquí lleva su clase y sus motivos.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27, 29 y 32; base (aprobada), reglas 3, 4, 7 y 8 y «Requisitos visuales y sonoros» (sin rejilla, D37).
**Pruebas**: CE-07 (la vista va a la diferencia), CE-09 y CE-97 (la banda, no la escalera).
**Requisitos**: TR-trazado-009 y TR-trazado-010.
**ADR**: ADR-0016, ADR-0017 y ADR-0027, aprobados.
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de `PlanDrawing`, `TrenchOverlay` y `QueuedPlanMarks`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `TrenchSight` y `TrenchMarks` son el modelo, pero están atados a los tipos y textos del terreno.
- `DitchPlanController.Detail` da una entrada por acequia, no por trazo: `Stroke` ya viene recortado en la orilla y con los arcos abiertos, y `Source` dice de qué trazo dibujado sale.
- `ProblemView` y `QueuedPlanMarks` sirven sin cambios. `ProblemView` se puede llamar desde el nodo: no hace falta `ValleyView`.

## Criterios de aceptación
- [ ] Test antes (aserción que falla: la marca de un trazo no construible sale sin clase): una marca por acequia de la respuesta, con su clase y el texto de cada motivo (`DitchRejectionTexts`). Un trazo que cruza una zanja da dos marcas con un hueco entre ellas.
- [ ] Mientras se calcula, se ven los trazos dibujados sin clase y con «calculando»; una respuesta de otra versión no se usa. Sin cambios no se vuelve a pedir la malla.
- [ ] La franja tiene el ancho de cada acequia y va por el trazo, no por las celdas.
- [ ] Junto al cursor, ancho, hondo y pendiente («0,5 × 0,5 m · 0 %»), y la toma solo si no es igual al hondo; con coma o punto según el idioma.
- [ ] Al confirmar con un problema, la vista vuela a él (CE-07). El plano confirmado en pausa se ve «en cola» hasta aplicarse, también con otra herramienta abierta.
- [ ] Con otra herramienta abierta, el plano se ve tenue y sin textos de motivo; sin ninguna, no se ve (base, regla 7).
- [ ] Ni el plano ni el panel dicen si el agua va a entrar o a salir (regla 29).

### Capturas (las revisa el usuario)
1. Un trazo construible y otro que pisa un camino, con su motivo escrito.
2. Un trazo que cruza una zanja: dos franjas con el hueco en medio.
3. Una acequia de 0,2 m vista a 40 m: la franja se distingue. Hasta la 016d, el ancho se pone desde el MCP.
4. En pausa, un plano confirmado con su marca «en cola».
5. Un plano que cae entero dentro de una zanja: el texto «El plano no excava ninguna acequia nueva» se entiende (pregunta de la 015).

## Archivos
Producción: 4 (≤ 5).
- src/Presentation/Tools/DitchSight.cs (nuevo: marcas, piezas y texto del cursor; se lleva la franja neutra de la 016a)
- src/Presentation/Tools/DitchToolFeed.cs (da el detalle, el resultado de confirmar y los ejes en cola)
- src/Game/Tools/DitchToolNode.cs
- src/Game/Valley/ValleyTools.cs (formato de cantidades y vuelo de la cámara)

Tests: `tests/Presentation.Tests/Tools/DitchSightTests.cs` (nuevo) y `DitchToolFeedTests.cs`.

## Fuera de alcance
- El fantasma (016c) y el perfil dibujado (CA-28 y regla 36; fuera de lo jugable mínimo, ver la 014).
- La nota `tramo_bajo_agua` y retirar una orden en cola durante la pausa (CE-91): sin historia; las decide la principal.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` (de la 015) Si al revalidar han cambiado las caras de una acequia, aunque la clase sea la misma, no se envía y el panel dice que el plano ha cambiado. Aquí se ve por primera vez: si molesta al jugar, historia de arreglo.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 016a.
- Desbloquea: 016c, 016g y la compuerta (AR1 de [acequias-que-riegan](../../epics/acequias-que-riegan.md)).
- En serie con: 016c a 016f (comparten `DitchToolNode.cs` o `ValleyTools.cs`).

## Evidencias
**Tipo**: Visual · **Exigido**: tests de lo que vive en Presentation, con el test antes, y las cinco capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchSight|FullyQualifiedName~DitchToolFeed" -m:1`, con `DitchSight` en firmas (dibuja la franja neutra de la 016a): 11 fallan y 20 pasan. Entre ellas:
- `DitchSightTests.EachDitch_HasAMarkWithItsClassAndTheTextOfEachReason`: `Expected [Buildable, NotBuildable] · Actual []`.
- `AStrokeAcrossATrench_GivesTwoMarksWithAGapBetweenThem`: `Expected 2 · Actual 0`.
- `NextToTheCursor_…`: `Expected "0.5 × 0.5 m · 0 %" · Actual null`.
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
