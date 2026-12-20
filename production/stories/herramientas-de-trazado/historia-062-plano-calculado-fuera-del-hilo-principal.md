# Historia 062: El corte y la triangulación del plano se calculan fuera del hilo principal

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (a recontar los archivos antes de lanzar)
> **Capa**: Presentación (con una API pura en la simulación)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: decisión del usuario (2026-12-20) sobre CA-H059-3, que quedó PARCIAL: en un plano de 600 m, un tramo recto nuevo cuesta en el hilo principal 0,93 ms con la máquina libre, 1,8-2,1 ms en uso normal, 2,5 ms con medio procesador ocupado y 5,3 ms con todo ocupado, frente al presupuesto de 2 ms (ADR-0016 D6). Además, el corte de piezas de la simulación (`RoadPlanPieces`) cuesta unos 2,5 ms por clic. Medidas: `previa-r478-caminos-059.md` y la ficha 059.
**Qué hace**: lleva el corte de piezas (`RoadPlanPieces.Of`) y la triangulación (`EarCutter`/`PlanMeshCache`) a un trabajador, de modo que el clic no bloquee el hilo principal: mientras llega el resultado nuevo se sigue dibujando el último, y los resultados de planos ya superados se descartan.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), requisitos de rendimiento; ADR-0016 (aprobado) D4/D6; ADR-0017 D9.
**Decisión de arquitectura (usuario, 2026-12-20, alternativa A)**: nota posterior a ADR-0016 D6 (aplicada): el corte y la triangulación del plano colocado van al hilo de trabajo de D7 (una en vuelo y una pendiente, descarte por versión, casilla recogida en `OnFrame`, un solo hilo compartido con la validación); el tramo fantasma sigue síncrono. El ejecutor con hilo dedicado actual (`ThreadPreviewExecutor`) usa `Task.Run` (grupo compartido) y no cancela: se arregla en esta historia.
**Ensamblado**: Presentation y Game; Simulation (funciones puras, sin estado compartido).

## Criterios de aceptación (borrador, se afinan al resolver la pregunta)
- [ ] CA-H062-1: el resultado del corte y de la triangulación es idéntico con y sin trabajador (misma malla, mismos triángulos, mismo orden) para los trazos del test de propiedad de la 040 (semilla fija); el trabajador no escribe estado compartido.
- [ ] CA-H062-2: un clic nunca bloquea el hilo principal más de lo que fija `data/` (el presupuesto de ADR-0016 D6); un plano nuevo cancela o descarta el trabajo del plano anterior, y nunca se pinta un resultado de una versión superada.
- [ ] CA-H062-3: un fallo en el trabajador no repite el error cada fotograma ni deja de dibujar las etiquetas (como CA-H040-M1); se avisa una vez por versión.
- [ ] CA-H062-4: sin reservar memoria por fotograma; el trabajador es un hilo propio (no `Task.Run` del grupo compartido), con cancelación cooperativa entre piezas cuando hay una petición pendiente, y termina limpio al cerrar la herramienta o la partida (test del ejecutor).
- [ ] CA-H062-5 (captura, la revisa el usuario): trazar a mano un camino largo, sin tirones y sin parpadeo al llegar el resultado nuevo.

## Archivos
Producción (a recontar contra `main`; máximo 5, si salen más, partir): `src/Presentation/Tools/ThreadPreviewExecutor.cs` (hilo propio y cancelación), `src/Presentation/Tools/PlanMarkModel.cs` (petición y casilla), `src/Presentation/Tools/PlanPieceMesh.cs` (caché por versión), `src/Game/Tools/PlanDrawing.cs` (recoger en `OnFrame`) y, si hace falta, `src/Presentation/Tools/PreviewQuery.cs`.

## Fuera de alcance
Hilos para el cálculo de la simulación (otro ADR); el presupuesto en `data/` (tarea aparte).

## Dependencias
- Depende de: 059 y 040 integradas (hecho), nota de ADR-0016 D6 aplicada (hecho). En serie con la 058 por `PlanMarkModel.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
