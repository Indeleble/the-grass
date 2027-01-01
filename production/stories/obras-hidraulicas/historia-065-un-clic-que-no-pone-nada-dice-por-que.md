# Historia 065: Un clic que no pone punto ni curva dice por qué

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`)
> **Arreglo de**: PJ-7
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: PJ-7, segunda parte («si es aún más cerrada el clic no dice nada»). Recoge también la [062](historia-062-avisar-del-punto-demasiado-cercano.md): es el mismo código.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobadas), base, reglas 4 y 11; extensión, regla 32 · **ADR**: ADR-0016 (aprobado), D3; ADR-0027 (aprobado).
**Ensamblados**: Presentation y `data/locale`.

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `RoadToolInput.Add` calla si la curva no tiene solución, y tira el motivo que devuelven `ToolPlan.PlacePoint` y `PlaceCurve` (`node_spacing` si el punto está demasiado cerca).
- `CursorHint` solo habla con un gesto armado en modo curva. `RoadEditNode` ya lo escribe junto al cursor para la herramienta abierta, también la de acequias.
- La herramienta de acequias no abre el radio (mínimo 0): los casos sin curva son puntos casi coincidentes, atrás en línea recta o fuera del mapa.

## Criterios de aceptación
- [ ] CA-H065-1. Test antes (aserción que falla: `CursorHint` es null): un clic a menos de la distancia mínima, recto o en curva, dice que está demasiado cerca del punto anterior. La distancia sale de `data/`, como hoy.
- [ ] CA-H065-2: un clic en curva sin solución (o que saldría del mapa) dice que desde ahí no sale una curva.
- [ ] CA-H065-3: el texto se quita con el siguiente clic que pone algo, al cambiar de modo, al deshacer y al soltar el gesto.
- [ ] CA-H065-4: textos en inglés y español; en caminos pasa lo mismo y sus tests siguen en verde.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` El texto **se queda hasta la siguiente acción**, sin tiempo de caducidad.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/Tools/RoadToolInput.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

Si al probarlo `RoadEditNode` no lo escribe sin gesto armado, sería el cuarto (`src/Game/Tools/RoadEditNode.cs`).

Tests: `tests/Presentation.Tests/Tools/DitchCurveTests.cs` y `RoadToolInputTests.cs`.

## Fuera de alcance
- La silueta ([064](historia-064-la-silueta-de-lo-dibujado-se-distingue.md)). La herramienta de terreno.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres. `RoadToolInput.cs` ya pasa de 300 líneas.

## Qué cambia en el hash, la huella y el soak
Nada.

## Evidencias
**Exigido**: test antes y captura de los dos avisos.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
