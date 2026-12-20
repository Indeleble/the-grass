# Historia 060: Partir un tramo conserva su encargo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Descartada
> **Capa**: Simulación
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Motivo
Descartada el 2026-12-20 (decisión del usuario y la principal, tras el repaso final de r497, `previa-r494-recuento-fichas.md`): la premisa de TD-496 quedó obsoleta con la 010b-3 (regla D78). Ningún camino parte hoy un tramo con encargo vivo: `RoadPlanEvaluator.cs:226-238` lo rechaza con `UnfinishedRoad`, y lo refuerzan `BuildRoadHandler.cs:41-43` y `EditRoadHandlers.cs:243-250`. `BuildRoadTests.cs:136-160` ya cubre la regresión. El texto original sigue debajo, solo como historial.

## Contexto
**Origen**: deuda TD-496 (disparador cumplido: su historia, caminos 011, está Hecha) confirmada por la previa de la 057 (`production/informes/revisiones/previa-r459-caminos-057.md`). `RoadNetwork.Split` no pasa el encargo (la obra en curso) a las dos partes: partir un tramo con un encargo vivo lo pierde y la obra no se puede cancelar. Es un defecto de estado de la partida (guardado y hash).
**Especificación**: `logistica/caminos` (aprobada), reglas de obra y de edición «partir tramo». **ADR**: el de la red de caminos y el del guardado (los citados en la ficha caminos 011).
**Ensamblado**: Simulation.

## Criterios de aceptación
- [ ] CA-H060-1: partir (por `BuildRoadHandler.SplitRoads`, con el tramo en `ConfirmedNotStarted` o `UnderConstruction`) un tramo con encargo vivo deja a **todas las partes (pueden ser más de dos) con `WorkOrderOf` igual al del tramo partido**; `CancelRoadCommand` sobre el camino cancela el encargo una sola vez y deja todas las partes `Cancelled`. Test que falla hoy por la aserción `WorkOrderOf(parte) == encargo` (hoy `null`).
- [ ] CA-H060-2: tras partir, la huella del encargo (`RoadFootprints`) y la obra pendiente se cuentan una vez, no una por parte; el total es el de antes de partir y la conservación de recursos queda intacta. Test con la huella antes y después de partir.
- [ ] CA-H060-3: guardar y cargar tras partir un tramo con encargo da el mismo estado y el mismo hash que sin recargar. Un guardado anterior carga igual (test de compatibilidad).
- [ ] CA-H060-4: el hash del día 1 (SimCli) no cambia en la partida base.
- [ ] CA-H060-5 (partir por edición no copia el encargo): `RoadNetwork.Split` también lo llama `SplitSectionCommand` (`EditRoadHandlers.cs:268`), solo con tramos `Built` o `Cut`. Un tramo construido **sí conserva su encargo terminado**: nada borra la columna (`RoadNetwork.cs:114-118`) y `RoadWorkProgress.cs:33-55` pasa a `Built` sin tocarla. Por eso `Split` **no** copia el encargo: la copia va solo en `BuildRoadHandler.Split` (el camino del tramo en obra), que tras `network.Split` hace `RememberWorkOrder(parte, encargo)` en cada id devuelto si `WorkOrderOf(id)` del tramo partido no es `null`. Así partir por edición se comporta como hoy. Tests: (a) partir por `SplitSectionCommand` un tramo `Built` con encargo terminado deja las partes con `WorkOrderOf == null`, igual que antes; (b) el hash y el guardado de una red editada con `SplitSectionCommand` son idénticos a los de antes del cambio (valor fijado del hash previo); (c) `SplitSectionCommand` sobre un tramo en `ConfirmedNotStarted` o `UnderConstruction` se rechaza con `NotEditable` (viene del filtro de estado de `EditRoadHandlers.cs:246-249`, no de `CanCutAt`, que solo mira geometría) y no queda encargo huérfano ni duplicado. El hash del día 1 no cambia (CA-H060-4).

## Archivos
Producción: 2, recontados contra `main` (r494, 2026-12-20; la 057 ya está integrada).
- src/Simulation/Roads/BuildRoadHandler.cs (`Split`, línea 147: tras `network.Split(id, parts)` copia el encargo del tramo partido a cada parte devuelta con `RememberWorkOrder`). `RoadNetwork.Split` (línea 230) **no cambia**: no copia `_workOrders`, para que partir por edición un tramo construido siga sin encargo en las partes. El guardado ya escribe y lee la columna (`RoadNetwork.cs:291`): no cambia.
- src/Simulation/Roads/RoadFootprints.cs (línea 56: la huella sale del encargo de la sección; si las dos partes comparten encargo, la huella se cuenta dos veces: CA-H060-2). Solo si el test del criterio lo demuestra; si no, la ficha queda en 1 archivo.

Diseño aplicado `[PREGUNTA: aplicada la recomendada: ambas partes refieren el mismo encargo, que sigue siendo uno solo]`: `CancelRoadHandler` y `Cancel` de `EditRoadHandlers.cs` ya toleran el encargo compartido (el primer `Cancel` lo cancela; el segundo ve `CanCancel` falso y `CanGiveUpOrder` lo admite si está `Cancelled`). **No se toca `EditRoadHandlers.cs`**; la dependencia con la 057 queda satisfecha.

## Fuera de alcance
La partición por índice (057), la rampa y la separación (061).

## Dependencias
- Depende de: 057 (integrada; ya no comparte archivos).
- **Va antes que la 052a** (ambas tocan `RoadNetwork.cs`, `Split`). Sin choque con 058 ni 018b-1b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
