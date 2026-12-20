# Historia 063: El hilo de trabajo del plano tiene dueño y se apaga con la partida

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a la integración de la 062)
> **Capa**: Presentación / Game
> **Tipo**: Lógica + UI
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: hallazgo m3 de la previa de la 062 (`production/informes/revisiones/previa-r485-caminos-062.md`). La 062 lleva el corte y la triangulación del plano a un hilo propio (`PreviewWorker`), pero nadie lo crea ni lo desecha con la partida: `PreviewWorker.Shared` es estático, de fondo, y muere con el proceso. La parada limpia está probada en el ejecutor, no en el juego.
**ADR**: ADR-0016 D7 y su nota del 2026-12-20. **Ensamblado**: Game y Presentation.

## Criterios de aceptación
- [ ] CA-H063-1: `ValleyView` (o la raíz de composición de la partida) crea el trabajador, se lo reparte a `RoadToolNode` y lo desecha en `_ExitTree`; `PreviewWorker.Shared` deja de usarse en el juego (queda solo para herramientas sin partida, si procede).
- [ ] CA-H063-2: `Join` con tiempo máximo: cerrar la partida no puede colgarse si hay una validación en vuelo (`ThreadPreviewExecutor.cs`, hallazgo del revisor `:94`). Test con un trabajo que no termina.
- [ ] CA-H063-3: tras `Dispose` el carril no queda «calculando» para siempre, y pedir trabajo a un trabajador desechado no lanza (`ThreadPreviewExecutor.cs:181` antes de `:183`). Test.
- [ ] CA-H063-4: un `CancellationTokenSource` enlazado por partida cerrada a mitad de corte se libera (sin fuga). Test.
- [ ] CA-H063-5 (captura): abrir y cerrar la partida varias veces con la herramienta en uso; sin hilos huérfanos (anotar el recuento de hilos antes y después).

## Archivos
Producción: 3-4 (a recontar contra `main`).
- src/Presentation/Tools/ThreadPreviewExecutor.cs
- src/Game/Valley/ValleyView.cs
- src/Game/Tools/RoadToolNode.cs
- src/Presentation/Tools/PlanMarkModel.cs si hace falta

## Fuera de alcance
Cancelar la validación de la vista previa (los evaluadores no reciben token).

## Dependencias
- Depende de: 062 integrada. En serie por `ValleyView.cs` con render 020, 023b, 023c y 026.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
