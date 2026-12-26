# Revisión previa de r847-herr-114 (herramientas 114 y 121 a 130)

> **Fecha**: 2026-12-26 (sexta ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `bfea22f3`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

**Lo que importa**: m1, m2 y m3 de la quinta ronda están arreglados y el código no tiene fallos que haya encontrado. Quedan dos frases de comentario de la misma clase que m2, que yo no incluí entonces. No cambian ningún comportamiento.

## Hallazgo abierto

### m1 · Dos comentarios siguen diciendo que los nodos compartidos son solo los de los extremos (menor)
- `RoadWorkOrders.cs:16-17` (`RoadNodeCells`): «donde se juntan las calzadas de dos caminos **que acaban ahí**». Desde la 127, una pieza que solo tiende su plataforma sobre el nodo, sin acabar en él, también comparte las celdas donde pisa a un camino que sí acaba (`RoadTerraformingRequest.cs:68-84`, ya corregido ahí).
- `RoadSectionsAgain.cs:226` (`RequestsOf`): «los de varios caminos comparten los nodos **donde acaban**». Las peticiones salen de `pieces[i].Nodes`, que incluye los nodos bajo sus plataformas.
- **Arreglo**: «those where the strip of a road that ends there meets another road's» (o equivalente) y «share the nodes they end at or lay a platform over». Para repasarlo basta leer las dos líneas.

## Quinta ronda: los 3, cerrados
- **m1** (motivo falso al mover): la vista previa evalúa primero cada parte; solo si todas se pueden construir ensaya el movimiento y usa el motivo que devuelve `RejectionToReplace`. `CanReplace` pasa a derivarse de él, con el mismo resultado que antes en sus demás usos. Test en rojo antes (`8c4fc2c6`: esperaba 5 y daba 4).
- **m2** (comentarios): corregidos todos los que cité. Quedan los dos de arriba.
- **m3** (plano repetido): `PlannedRoad` lleva el plano; `BuiltBy` ya no lo rehace. En un commit `refactor` aparte.

## Cómo se ha revisado
- Todo el diff `0aaaa9d2..bfea22f3` (12 archivos), con `EditRoadHandlers`, `RoadPlanEvaluator`, `RoadWorkOrders`, `RoadSectionsAgain` y `BuildRoadHandler` leídos enteros.
- `comprobar-premisas.ps1`, `comprobar-historia.ps1` (126, la única ficha cambiada) y `validar-docs.ps1`, sobre el worktree de la rama: sin hallazgos. La rama se fusiona con `main` sin conflictos.
- Sin `dotnet`: de build, formato y pruebas valen las evidencias de la ficha 126 (12.586 rápidas y 25 lentas de `Roads` y `World.Terraforming`). Los hallazgos están leídos en el código, no ejecutados.

## Comprobado y correcto
- **Vista previa y comando**: `Validate` usa `Preview`, así que la huella y el motivo salen del mismo cálculo. El ensayo no escribe nada.
- **Determinismo y guardado**: sin azar, reloj ni estado nuevo.
- **Puerto**: todas las implementaciones de `IRoadWorkOrderReader`, también las de `main`, son las que la rama adapta.
- **Tamaños**: `Preview` queda en unas 30 líneas. `BuiltBy` tiene 5 parámetros, como antes: excepción justificada, los cinco son datos distintos y ninguno se deduce de otro.

## Deuda solucionable pendiente
El m1 de arriba.

Lo que no se puede ahora y tiene destino:
- Cruzar, mover, quitar o unirse con la obra empezada: 118 (CA-H118-1 a 10), que espera a terraformación 014b-4.
- La tierra que mueve entera otro encargo (TD-508): 120.
- `comprobar-deuda.ps1` (cuarta y quinta ronda), EXACTAS con historia: TD-214, TD-242 y TD-247 (geometría 028, 032 y 029), TD-467, TD-481 y TD-497 (herramientas 075, 076 y 090) y TD-502 (caminos 010d). TD-465 y TD-495 esperan un disparador que no se ha cumplido.
- TD-246 ya no cuenta: está **Cerrada** en el registro de `main` (`deuda-tecnica.md:252`).

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` para el usuario, con la recomendada aplicada: CA-H114-5 (cortar la obra nueva de un tramo En reemplazo), 126 (motivo «solape» si un movimiento uniría o cortaría otro camino) y 129 (las partes conservan sus cotas pasados los 8 m de rampa).
