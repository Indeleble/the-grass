# Historia 134: Cada trazo guarda su modo en alzado y su límite de pendiente

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y tras la 079 y la 100) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: r417 H4 (Alzado sin historia de pantalla). Parte 1 de 2: aquí el plano; el montaje, en la 134b
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 6, 9 y 12 · **ADR**: ADR-0016 (aprobado) D2
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna
> **Cambia la simulación**: no (el evaluador ya admite rasante fija: caminos 006 y 007).

## Criterios de aceptación
- [ ] CA-H134-1: sin tocar nada, los trazos llevan «seguir el terreno» y ningún límite.
- [ ] CA-H134-2 (trazo en curso, como la 100: «solo lo nuevo»): cambiar de modo o de límite no toca los puntos ya puestos; en el clic siguiente, ese trazo termina en su último punto y empieza otro desde ahí con los valores nuevos. Es un solo paso de deshacer.
- [ ] CA-H134-3: Esc tras ese corte lo deshace entero; deshacer y rehacer conservan el valor con que se creó cada paso.
- [ ] CA-H134-4: cambiar de modo o de límite con contenido en el plano es un paso de deshacer y sube su versión; con el plano vacío no es un paso (`ToolPlan.Adjust`).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` El trazo en curso se corta como en la zanja, no cambia entero.

## Archivos (4)
`src/Presentation/Tools/`: `RoadProfileOptions.cs` (nuevo, como `TrenchOptions`), `PlanStroke.cs`, `ToolPlan.cs`, `PlanHistory.cs`. La 100 da la fuente de valor por trazo (solo tamaño de zanja): **recontar al integrarla**.
Tests: `tests/Presentation.Tests/Tools/RoadProfileOptionsTests.cs` (nuevo).

## Fuera de alcance
Montaje, fantasma y comando (134b); botones (135); teclas, rueda, rango y paso del límite en `data/`, altura de un nodo y cota de cada nodo a la vista: «Para desbloquear» de la épica.

## Dependencias
079 y 100.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
