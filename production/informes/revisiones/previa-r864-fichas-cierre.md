# Revisión previa: r864-fichas-cierre (fichas, sin código)

> **Fecha**: 2026-12-26 · **Sesión**: r865 (solo lectura, sin `dotnet` ni subagentes) · **Diff**: `main...sesion/r864-fichas-cierre` (`673ffcd8`, 9 archivos)

Veredicto: CON DEFECTOS

Hallazgos abiertos: 11

Deuda solucionable pendiente: 0

## Comprobado y correcto
- Las cinco fichas que no escribió **existían en `main`**: textos-traducibles 028 (Lista), caminos 035 (Bloqueada, 032), comandos 021 (Bloqueada, 112), rejilla-del-terreno 014 (Lista) y generación 038 y 038b (Lista). Cubren T4, TD-465, T16, TD-346 y TD-456.
- r357 m10: la regla 15 vigente (curva no rehecha, rechazo bajo el radio) sustituye a la decisión anterior; `PlanOf` conserva las primitivas (`RoadSectionsAgain.cs:47`), así que CA-H132-2 es viable.
- 083 y 075: bloqueo por r863 correcto (sus reclamos lo confirman); el `Skip` sigue en `CurveNodeCrossTests.Network.cs:188`, `FindReused` en `RoadPlanTopology.cs:300`, 298 y 279 líneas.
- ADR-0003, 0010, 0014, 0016 y 0027 aprobados. 131: 1 archivo, `PublishedRoadNetwork` da lo que pide. 136: `roads.daily` no está montado.

## Alcance: MVP o épica aplazada
La cabecera de la especificación (`:28`) marca toda la herramienta base como MVP. La meta posterior del usuario (2026-12-22) y `plan-mvp-2026-12-22.md` §5 no citan Editar, Alzado ni Sendero, y D129 deja el MVP sin colonos. La épica preveía unas 40 historias y va muy por encima del +25 % («Alcance congelado»).

| Fichas | Recomendación |
|---|---|
| 136 (Sendero) | Aplazada, sin duda: necesita colonos |
| 134, 135 (Alzado) | Aplazada: seguir el terreno basta para «caminos creíbles»; el alzado de pasarela es otra regla (13) |
| 132, y «añadir nodo» de 133 | Aplazada |
| 131 y «borrar» de 133 | Aplazada por defecto. Única excepción defendible (hoy no se puede borrar un camino construido): la deciden la principal y el usuario |

## Hallazgos
**H1 · medio · alcance.** `herramientas-de-trazado.md:233-240` suma seis historias a la épica abierta y la 131 queda `Lista` (repartible) sin excepción admitida. Arreglo: llevarlas a una épica aplazada según la tabla (o anotar la excepción del usuario) y que la 131 no quede `Lista` mientras tanto.

**H2 · medio · 134, recuento corto.** La 100 crea `Size` (ancho y profundidad de zanja, fuente `TrenchOptions`; caminos «sin fuente»). Un modo y un límite por trazo necesitan su propio valor, su corte y su paso: además de los cinco listados, `ToolPlan.cs` y `PlanHistory.cs` (100, `:54-57`). Son 7. Partirla ya (valor por trazo en el plano; montaje, control y fantasma).

**H3 · medio · 135, archivos equivocados.** El panel no se cablea en `RoadToolNode.cs` (no lo conoce), sino en `RoadToolSession.cs:19-25`; y el plano y el controlador de caminos se crean en `ValleyView.cs:281`, donde previsiblemente nacen las opciones (como `TrenchOptions`, `:189`, `:290`). Con ambos son 6 (`ToolPanel.cs`, `.tscn`, sesión, `ValleyView.cs`, dos `.po`). Decidir en 134 o 135 quién crea `RoadProfileOptions`, recontar y partir.

**H4 · medio · CA-H133-3 no está en la especificación.** La regla 15 y la tabla de acciones (`:101`, `:104`) no tienen «desmantelar el camino seleccionado»: hay borrar nodo, curva o recto, y cancelar un camino sin terminar solo sin herramienta. Falta gesto y condición, así que no es comprobable. Quitarlo, o `[PREGUNTA]` y cambio de especificación.

**H5 · medio · CA-H132-1, bloqueo omitido.** Pide mover «con el imán de Trazar», que en la regla 15 sirve para unirse a otro camino o reunirse; `MoveNodeHandler` ni une ni corta (`EditRoadHandlers.cs:50-54`, rechaza por solape). La 132 no lo cita en «Qué la bloquea» ni tiene criterio de unión ni de «reunir».

**H6 · medio · r417 H4 sin cerrar: pantalla de Editar sin destino.** La 131 deja fuera el clic en el valle, el resaltado, la ficha del camino, los nodos del plano y los planos en cola (con Supr, regla 8); 132 y 133 son de Presentation. Ninguna ficha ni fila los recoge (regla 5 de spikes). Añadir ficha o fila pendiente en la épica que se elija.

**H7 · medio · 131, empates sin definir.** CA-H131-3 a 5 no dicen qué gana con dos tramos de la misma categoría bajo el cursor (dos caminos, dos tramos del seleccionado), ni si una pasarela del camino seleccionado cuenta como CA-3 o CA-5. CA-H131-2 no dice de qué nodo (cualquiera o los del tramo) ni cuál si son dos. No hay test determinista posible. Falta además el caso sin selección (primer clic: selecciona el camino).

**H8 · medio · CA-H134-2, trazo en curso.** No dice qué pasa al cambiar de modo o límite con un trazo a medias: ¿cambia entero, o se corta como en la 100? «Dibujados desde ese momento» admite las dos lecturas. Fijarlo con criterio, deshacer y Esc.

**H9 · menor · 134 y Alzado.** El límite queda sin control en pantalla (la 135 solo pone el modo) y sin rango ni paso en `data/`. CA-H134-4 dice que todo cambio es un paso, pero con el plano vacío no lo es (`ToolPlan.cs:137-145`). La cota visible de cada nodo (regla 12, primer punto) no está en la 134, la 135 ni la fila «Resto del alzado».

**H10 · menor · 133, casos sin criterio.** Unir los dos tramos que quedan en un nodo tras borrar una rama (`especificacion.md:296`; `DeleteSegmentHandler` no lo hace y no está en los bloqueos) y el rechazo de una pasarela terminada al borrar (`EditRoadHandlers.cs:330-336`).

**H11 · menor · épica.** La fila 083 sigue dependiendo solo de «078» y la 075 no cita la 079b-5; la viñeta «Guías al mover un nodo» (`:272`) no enlaza la 132.

## Para la principal (fuera de la rama)
- `hallazgos-abiertos.md`: r417 H4 (`:168`) y las filas `:340-342` con las fichas y la decisión de r357 m10 (archivo suyo; al integrar).
- herramientas 112 dice estar bloqueada por `r691-079b`, que ya no tiene reclamo ni worktree: revisarla (desatasca comandos 021).
- Decidir cómo acumula el plano las ediciones (bloquea 132 y 133) solo si Editar sigue en el MVP.
