# Historia 085: Al intentar confirmar un plano en rojo, la vista va al problema

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (r856, 2026-12-26: archivos contados contra `42b37fe0`; la 081a está en `main`)
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: previa r646 (m-3).
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 4, «Atajos de confirmar»: con partes no construibles ni Intro, ni el segundo clic, ni el botón envían nada, «y llevan la vista a la primera».
**ADR**: ADR-0016 (aprobado), D7.

**Hoy**: `PlanConfirmation.Confirm` (`:103-112`) ya da `ConfirmationResult.Problems` con la posición de la primera parte en rojo (`Position`), y `TerrainPlanController` lo mismo (`StartOf`). Nadie usa esa posición. `CameraRig.FlyTo` existe (`Camera/CameraRig.cs:82`) y en `Game` solo se llama al montar la cámara (`CameraNode.cs:51`).

## Criterios de aceptación
- [ ] CA-H085-1: con un resultado `Problems` con posición, la vista vuela a ese punto, en metros del mapa. Test en `Presentation.Tests` con un `CameraRig` o un destino falso; hoy falla.
- [ ] CA-H085-2: cada confirmación rechazada mueve la vista una sola vez: el mismo resultado leído en fotogramas siguientes no la vuelve a mover (el jugador puede seguir moviéndose); confirmar otra vez sí.
- [ ] CA-H085-3: vale para caminos y para zanja, con botón, Intro y segundo clic (los tres acaban en el mismo resultado).
- [ ] CA-H085-4: con otros resultados, o sin posición, la vista no se mueve.
- [ ] CA-H085-5: captura o vídeo revisado por el usuario: confirmar un plano en rojo mirando lejos de él.

`[PREGUNTA: aplicada la recomendada: se vuela (con transición) y no se salta; todavía no hay ajuste de «reducir movimiento» en la partida]`

## Archivos (3)
- `src/Presentation/Tools/ProblemView.cs` (nuevo: de un resultado de confirmar a un vuelo, una vez)
- `src/Game/Valley/CameraNode.cs` (expone el vuelo)
- `src/Game/Valley/ValleyView.cs` (le pasa los resultados de las dos herramientas después de sus fotogramas, `:116-117`)

## Dependencias
081a (en `main`). En serie con las historias que tocan `ValleyView.cs` (097, 115).

## Evidencias
**Tipo**: Integración · **Exigido**: test antes que la implementación y captura revisada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Captura aceptada por el usuario el 2026-12-27** (`2-intro-la-vista-va-al-problema`, CA-H085-5).
