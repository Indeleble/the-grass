# Épica: Edición de caminos
> **Capa**: Presentación · **Estado**: Aplazada (después del MVP) · **Historias**: 8 (132, 134, 134b, 135, 135b, 136, 138, 138b)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 12, 14 y 15 · **Módulo**: `TheGrass.Presentation` y `TheGrass.Game`, con piezas de `TheGrass.Simulation.Roads`
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-26 por decisión del usuario («borrar entra en el MVP»; el resto de Editar, el alzado y el sendero, fuera).

## Visión general
Cambiar un camino sin borrarlo (mover y añadir nodos, ancho, tipo, dividir, reunir), elegir su alzado, convertir un sendero en camino y ver su ficha. Seleccionar y borrar por tramos se quedan en `herramientas-de-trazado` (131, 133, 137 y 139 a 146); borrar un punto de dos tramos uniendo sus vecinos (138, 138b) está aquí por decisión del usuario («por ahora borramos camino por tramos», 2026-12-26).

Las historias siguen en `production/stories/herramientas-de-trazado/`.

## Historias
| # | Historia | Tipo | Estado | Depende de |
|---|---|---|---|---|
| 132 | [Mover un nodo (r357 m10)](../stories/herramientas-de-trazado/historia-132-editar-mover-un-nodo.md) | Lógica | Aplazada | 131; ediciones acumuladas; puerto de la vista previa; unir al mover |
| 134 | [Cada trazo guarda su alzado y su límite](../stories/herramientas-de-trazado/historia-134-el-modo-en-alzado-entra-en-el-plano.md) | Lógica | Aplazada | 079, 100 |
| 134b | [El alzado llega al montaje y al comando](../stories/herramientas-de-trazado/historia-134b-el-alzado-llega-al-montaje-y-al-fantasma.md) | Lógica | Aplazada | 134 |
| 135 | [Los botones de alzado en el panel](../stories/herramientas-de-trazado/historia-135-elegir-el-alzado-en-el-panel.md) | UI | Aplazada | 134b |
| 135b | [Elegir el alzado en el valle](../stories/herramientas-de-trazado/historia-135b-cablear-el-alzado-en-el-valle.md) | UI | Aplazada | 135 |
| 136 | [Convertir un sendero en camino](../stories/herramientas-de-trazado/historia-136-trazar-un-sendero.md) | Lógica | Aplazada | `roads.daily` montado, colonos y desgaste publicado |
| 138 | [Borrar un nodo de dos ramas](../stories/herramientas-de-trazado/historia-138-borrar-un-nodo-de-dos-ramas.md) | Lógica | Aplazada | 137, 143; historia previa sin escribir (S1, tras la 144) |
| 138b | [Marcar un nodo de dos ramas](../stories/herramientas-de-trazado/historia-138b-marcar-un-nodo-de-dos-ramas.md) | Lógica | Aplazada | 138, 140 |

## Para desbloquear (filas pendientes, sin ficha)
- **Añadir un nodo** (regla 15, Ctrl+clic): `SplitSectionCommand` existe, pero rechaza un tramo sin terminar (D78) y la regla edita también lo confirmado.
- **Cambiar ancho o tipo, dividir el camino en un nodo y reunir dos nodos sueltos** (regla 15): sin comando en la simulación.
- **Ficha del camino y sus nodos dibujados** (reglas 15 y 16), con el botón de cancelar si está en obra.
- **Nodos del plano sin confirmar y planos en cola**: seleccionarlos, y Supr retira el plano en cola (regla 8), también un borrado en cola.
- **Confirmación aparte al tocar un tramo en obra** (regla 15), también al borrar. Disparador: `construccion/obras` (en el MVP la obra es al instante).
- **Desmantelar una pasarela como obra**: hoy se borra al instante (caminos 040, MVP); falta el trabajo y la madera recuperada cuando haya obras con duración.
- **Guías al mover un nodo** (prototipo `alineacion-trazado`, fila L15b; auditoría de spikes H8): propuesta sin probar; se escribe con la [132](../stories/herramientas-de-trazado/historia-132-editar-mover-un-nodo.md).
- **Resto del alzado** (regla 12): teclas y rueda del límite de pendiente, con su rango y paso en `data/`; altura de un nodo escrita o con cuentagotas; cota de cada nodo y pendiente de cada tramo a la vista. Se escribe cuando la 135b esté hecha.

## Reglas de la épica
- No se lanza ninguna hasta cerrar el MVP (`production/informes/plan-mvp-2026-12-22.md`).
