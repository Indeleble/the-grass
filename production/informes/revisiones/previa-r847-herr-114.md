# Revisión previa de r847-herr-114 (herramientas 114 y 121 a 130)

> **Fecha**: 2026-12-26 (quinta ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `0aaaa9d2`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

**Lo que importa**: los 4 hallazgos de la cuarta ronda están cerrados y no he encontrado fallos en lo que hacen los comandos. Quedan 3 menores, todos de pocas líneas: un motivo falso en la vista previa de mover, comentarios desfasados y un cálculo repetido.

## Cómo se ha revisado
- Código leído entero en lo que cambia desde `72b7e44c` (126 a 130), y de nuevo donde se cruza con la 114 y la 121 a 125.
- Sin `dotnet`: de build, formato, `using` y pruebas valen las evidencias de las fichas (12.585 rápidas y 101 lentas sobre `51a6a95e`; después solo hay documentos).
- `comprobar-premisas.ps1` (Roads, Terraforming, Session y Geometry), `comprobar-historia.ps1` (12 fichas) y `validar-docs.ps1`: sin hallazgos. La rama se fusiona con `main` sin conflictos.
- Los hallazgos están leídos en el código, no ejecutados.

## Hallazgos abiertos (los tres, menores)

### m1 · La vista previa de mover dice «solape» aunque el motivo sea otro
`EditRoadHandlers.cs:36-40`, `RoadPlanEvaluator.cs:43-46`
- **Qué pasa**: `CanReplace` devuelve falso por cualquier motivo de terraformación, no solo por solape (`RoadWorkOrders.cs:349`). `Preview` lo traduce siempre a `earthworks_rejected` con `OverlapsWorkOrder`. Como ese motivo se añade antes de preguntar a terraformación, el verdadero ya no se calcula.
- **Escenario**: mover un ramal a un sitio donde su talud no asienta. En `72b7e44c` la vista previa daba `BatterDoesNotLand`; ahora da solape con otro encargo, aunque no haya ninguno cerca.
- **Alcance**: el movimiento se rechaza bien en los dos casos. `src/Presentation` todavía no llama a `Preview`, así que hoy no lo ve nadie, pero es el dato que leerá la herramienta de mover.
- **Arreglo propuesto**: evaluar primero sin `against` y añadir el solape solo si todas las partes salen construibles y `CanReplace` dice que no; o que el ensayo devuelva su motivo.
- **Test**: mover un ramal a donde su talud no asienta, sin otros encargos, y comprobar el parámetro del motivo.

### m2 · Comentarios que ya no dicen lo que hace el código
- `RoadWorkOrders.cs:65` (`RoadOrderRequest.Nodes`): «los nodos donde acaba el tramo y los que añaden otros cortes». Desde la 127 incluye también los nodos de la red bajo sus plataformas. Lo mismo en `RoadWorkOrders.cs:156` y en `WorkOrders.Roads.cs:11, 37, 214 y 302` («donde acaba», «donde acaban los dos»).
- `RoadTerraformingRequest.cs:163-168` y `:221` (`BuildRequests`, `OfPartsOf`): presentan las cotas del encargo entero como lo que piden las partes. Desde la 129 es solo la alternativa, cuando no se pueden plantear de nuevo sobre `NetworkAsBuilt`.

### m3 · El plano se vuelve a construir por cada pieza
`BuildRoadHandler.cs:158`: `BuiltBy` llama a `BuildRoads.PlanOf(command)` dentro del bucle, y ese plano ya lo tienen `Apply` (línea 55) y `WhatTheRoadsAllow` (línea 84). El coste crece con las secciones por las piezas. Basta con pasarlo en `PlannedRoad`, en un commit `refactor`.

## Deuda solucionable pendiente
m1, m2 y m3. Los tres tocan archivos que la rama ya cambia.

Lo que no se puede ahora y tiene destino:
- Cruzar, mover, quitar o unirse con la obra empezada: 118 (CA-H118-1 a 10), que espera a terraformación 014b-4.
- La tierra que mueve entera otro encargo (TD-508): 120.
- `comprobar-deuda.ps1`, EXACTAS con historia: TD-214, TD-242 y TD-247 (geometría 028, 032 y 029), TD-467, TD-481 y TD-497 (herramientas 075, 076 y 090) y TD-502 (caminos 010d).
- TD-465 y TD-495 esperan un disparador que no se ha cumplido; la rama no las agrava.
- **TD-246** (esfuerzo M, sin historia): su disparador, «el evaluador de caminos», ya se cumplió. La rama solo cambia en ese archivo la visibilidad de una constante. Necesita historia, y la escribe la principal.

## Cuarta ronda: los 4, cerrados
- **M1** (quitar un ramal de un nudo fundido): `Leaving` toma los nodos de `PlanJunctionSet.JunctionsAt` antes de cambiar la red, y `NeighboursOf` los recorre. Sin segunda regla de distancia. Test para borrar, cancelar, desmantelar y mover.
- **m1** (dos T cercanas seguidas): cada pieza lleva los nodos bajo sus plataformas (`PlannedPiece.Under`), así que el tramo del otro nodo pide de nuevo su encargo. Con test.
- **m2** (historia 126): hecha. `Validate` usa el resultado de `Preview`, y el barrido ya no admite ningún rechazo.
- **m3** (constante repetida): queda solo `CompoundJunction.FewestBranchesOfAJunction`.

## Comprobado y correcto
- **Unirse a un nodo existente de un camino en obra, fuera de la rejilla**: no se rechaza (121), tampoco si el nodo está fundido con otro.
- **Cancelación**: los encargos nuevos se ensayan antes de cancelar, con las mismas peticiones en `Validate` y en `Apply`. Solo se cancelan los que no han empezado, sin cierres. El barrido comprueba que no queda encargo sin tramo ni ligado a un nodo que ya no existe.
- **Determinismo**: sin azar ni reloj. Los conjuntos solo se consultan o se ordenan. Los identificadores provisionales van detrás de los existentes, como los reales, así que el orden es el mismo al validar y al aplicar.
- **Guardado**: el formato no cambia. `NetworkAsBuilt`, `IsOfTheNetwork` y los taludes del nudo solo viven durante el comando.
- **Taludes del nudo** (128): el estado y la captura usan la misma evaluación.
- **Comentarios y `using`**: `RoadPlanReasons.cs:61-63` dice lo que hace el código, y no quedan menciones a `EarthworksAtNodes`. Leídos los `using` de los archivos cambiados desde la cuarta ronda, no veo ninguno de más.
- **TDD**: cada arreglo tiene su test en rojo antes. Excepción ya declarada en la ficha 129: parte de su código entró en el commit `wip` `916bd5d6`, antes que sus tests propios. No se puede corregir sin reescribir la rama.

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` para el usuario, con la recomendada aplicada: CA-H114-5 (cortar la obra nueva de un tramo En reemplazo), 126 (motivo «solape» si un movimiento uniría o cortaría otro camino) y 129 (las partes conservan sus cotas pasados los 8 m de rampa).
