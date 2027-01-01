# Historia 064: La silueta de lo dibujado se distingue sobre la franja ajustada

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Arreglo de**: PJ-7
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Visual (con un dato nuevo)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `production/informes/evidencias/obras-hidraulicas-016f/03-DEFECTO-curva-cerrada-no-se-distingue-lo-dibujado.png`.
**Especificación**: `interfaz/herramientas-de-trazado`, base, regla 3, y extensión, regla 32 (CE-94) · **ADR**: ADR-0016 (aprobado), D3; ADR-0027 no aplica.
**Ensamblados**: Content, Game y `data/`.

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `DitchSight` ya da la marca ajustada con el trazo dibujado; `PlanSilhouette` hace los trazos discontinuos.
- `PlanDrawing.DrawSilhouette` los pinta como líneas de 1 píxel (`PrimitiveType.Lines`).
- `PlanMaterials` les da el color del borde de «ajustada»: amarillo oscuro sobre la franja amarilla rayada.

## Criterios de aceptación
- [ ] CA-H064-1. Test antes (aserción que falla: el valor leído): `plan_view` admite `silhouette_colour` y `silhouette_width_m`, validados por el esquema, y el color no es `adjusted_colour`.
- [ ] CA-H064-2: la silueta se pinta con ese color y como cinta de ese ancho, que crece de lejos igual que sus trazos (story 149b). Sin marcas ajustadas no se dibuja nada.
- [ ] CA-H064-3 (captura): en un arco demasiado cerrado de acequia se ve qué se dibujó y qué se va a excavar, a 10 y a 40 m, dentro y fuera de la franja.
- [ ] CA-H064-4 (captura): lo mismo en un camino ajustado, que comparte el dibujo.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` Aspecto: **trazos blancos de unos 0,08 m**. Alternativa: negros.

## Archivos
Producción: 5 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/PlanViewParameters.cs
- src/Game/Tools/PlanMaterials.cs
- src/Game/Tools/PlanDrawing.cs

Tests: `tests/Simulation.Tests/Content/PlanViewDataTests.cs`.

## Fuera de alcance
- El clic que no pone nada ([065](historia-065-un-clic-que-no-pone-nada-dice-por-que.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada (dato de dibujo).

## Evidencias
**Exigido**: test del dato antes y las dos capturas, revisadas por el usuario.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
