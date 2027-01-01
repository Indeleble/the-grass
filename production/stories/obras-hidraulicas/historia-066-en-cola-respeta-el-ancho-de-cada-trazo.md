# Historia 066: La marca «en cola» de las acequias respeta el ancho de cada trazo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Arreglo de**: PJ-8
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Visual (con lógica en Presentation)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `production/informes/evidencias/obras-hidraulicas-016b/05-en-cola-en-pausa.png`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobadas), base, regla 8 y «Requisitos visuales»; extensión, regla 27 · **ADR**: ADR-0016 (aprobado).
**Ensamblados**: Presentation y Game.

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `DitchToolFeed.QueuedAxes` da solo las líneas: pierde `PlanStroke.Size`.
- `QueuedPlanMarks` pinta todo con el mismo ancho (el del patrón de `data/`).

## Criterios de aceptación
- [ ] CA-H066-1. Test antes (aserción que falla: el ancho dado es 0): la cola da, por cada trazo de cada orden, su línea y su ancho; dos trazos de 0,2 y 1 m salen con esos anchos.
- [ ] CA-H066-2: la marca en el suelo tiene el ancho de cada trazo, sin bajar nunca del ancho de hoy (de lejos se sigue viendo).
- [ ] CA-H066-3: caminos y terreno, sin cambio.
- [ ] CA-H066-4 (captura): en pausa, un plano confirmado con tres anchos se distingue.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` Forma: **una banda discontinua del ancho de la acequia**. Alternativa: dos líneas discontinuas en sus bordes.
- `[PREGUNTA: aplicada la recomendada]` Las zanjas en cola del terreno, que también tienen ancho propio, **quedan fuera**: PJ-8 habla de acequias.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/DitchToolFeed.cs
- src/Game/Tools/DitchToolNode.cs
- src/Game/Tools/QueuedPlanMarks.cs

Tests: `tests/Presentation.Tests/Tools/DitchToolFeedTests.cs`.

## Dependencias
- Antes que calidad 009. En serie con 012 y herramientas 162-2 (`DitchToolNode.cs`).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Nada.

## Evidencias
**Exigido**: test antes y la captura, revisada por el usuario.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
