# Revisión previa: r811-fichas-juego (`main...sesion/r811-fichas-juego`, `4e6cfdf5`)

> **Fecha**: 2026-12-25 · **Sesión**: r812 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 1.ª

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
Deuda solucionable pendiente: 1

La causa de J2 es correcta y 114 + 115 bastan, sobre el papel, para F3. Los defectos están en los casos de alrededor. La 117 no tiene hallazgos.

## Filtro sin modelo
- `comprobar-premisas`: sin hallazgos. `comprobar-historia -Rama`: 4 historias, sin problemas. `git merge-tree` con `main`: sin conflictos.
- `comprobar-deuda` con los archivos de las fichas: EXACTAS TD-495, 497, 502, 508 y 533. La 114 no cita la TD-508 (m1).

## Causa de J2, comprobada en el código
- **Huella**: `RoadPlanController.CaptureOf` lee la última publicación, sin la cola; `BuildRoadHandler.Validate` recalcula con A en la red y devuelve `ResultChanged`. Los identificadores no entran en la huella (`PlanEvaluation.WriteParts`), así que los provisionales de la 115 valen.
- **D78**: `CutsOfUnfinishedRoads` rechaza el cruce aunque la huella coincida. Hacen falta las dos historias, y en ese orden.
- **F3**: A y B se aplican en el mismo paso; A sigue sin empezar, su encargo pasa a Cancelado sin cierres y se puede partir. M1 y M2 no afectan a F3.
- **D78 y especificación**: la decisión decía «hasta la 011», la 011 la dejó para una historia aparte, y caminos (regla 11) pide partir el tramo en obra. Levantarla es coherente.

## Hallazgos

**M1 (medio, 114): con A empezado, los cierres no los resuelven los cinco archivos.**
- Cancelar un encargo `Started` lo pasa a `Closing` y encarga taludes (`CancelWorkOrderHandler.Close`). La nota dice «manda lo nuevo», pero caminos (regla 11) dice que esos cierres **no se encargan**.
- Evitarlo pide `CancelWorkOrderHandler.cs` y seguramente `ClosingBatters.cs`: 6 o 7 archivos. Ya es el alcance de terraformación 014b-4 (CA-88a, CA-50g), que la 114 no cita.
- Escenario 1: A tiene un relleno a la espera de tierra y B lo cruza. El cierre de A sigue vivo; si se aplica después que el encargo de una parte, cambia la cota de esa parte.
- Escenario 2: un talud de cierre cae donde B, fuera de las celdas del nodo. `Validate` no conoce ese talud, porque se calcula al cancelar; `RoadWorkOrders.Create` lanza una excepción dentro de `Apply` y se incumple CA-H114-6. La captura tampoco lo puede prever (CA-H114-4).
- Los tests de edición usan un doble de los encargos (`EditRoadTests.cs`), que no lo enseñaría.
- **Arreglo**: que la 114 admita solo A sin empezar (encargo `ConfirmedNotStarted` o sin encargo vivo). Con el encargo empezado sigue `unfinished_road` (a CA-H114-5) hasta la 014b-4, con fila o ficha que lo recoja. Ajustar CA-H114-1, CA-H114-2, CA-H114-7 y la frase «ya arregla el caso con el juego corriendo». Pedir en CA-H114-6 encargos reales, no el doble.

**M2 (medio, 115): B enganchado con el imán a un tramo que A parte se sigue rechazando.**
- Escenario: hay un camino S construido. En pausa, A lo corta y B se une a S en otro punto con el imán. El ancla de B es `Segment` con el identificador de S (`RoadMagnet.OnSectionOrNode`). Al aplicar A, S queda `Split`, que es final; `AnchorsStand` (`BuildRoadHandler.cs`) falla y B vuelve con `ResultChanged`, aunque la huella coincida.
- Es el mismo síntoma de J2 con dos ramales a un camino, un uso normal. Ningún criterio lo cubre.
- Además, `SectionEnds.Propose` lee el tramo del ancla por su identificador: con los lectores de la 115 leería S ya partido.
- **Arreglo**: un criterio con ese caso y la regla elegida (por ejemplo, un ancla a un tramo partido vale para la parte que contiene el punto), igual en la consulta y en el dueño. Suma `BuildRoadHandler.cs` y quizá `SectionEnds.cs`: con más de 5 archivos, partir o llevarlo a una ficha propia.

**m1 (menor, 114): falta la TD-508**, EXACTA sobre `WorkOrders.Roads.cs`, Media y de esfuerzo S. Trata de un tramo cuyas celdas ya planea otro y que nace Terminado; puede dar por construida una parte antes de mover la tierra (CA-H114-3). Pagarla o darle historia. Citar también la TD-496 y la historia 060, cerradas por «inalcanzable» gracias a la D78: la 114 vuelve a hacer alcanzable ese escenario.

**m2 (menor, 114): CA-H114-3 dice «a los pocos pasos».** No es comprobable: fijar el número de pasos y una situación con tierra suficiente.

**m3 (menor, 115): cita ambigua.** «(tiempo, regla 8; CA-27)» y «(regla 8; CA-25g)»: los dos criterios son de `herramientas-de-trazado/pruebas.md`. El CA-27 de tiempo trata de la pausa automática.

**m4 (menor, 115): CA-H115-7 no depende de la render 023c.** Sin ella los caminos construidos no se ven (J1) y la captura no puede demostrar F3. Añadirla a las dependencias.

**m5 (menor, 116): la segunda captura de CA-H116-4 no se puede hacer.** Retirar una orden solo existe en `OrderTracker.TryWithdraw`; nada de `src/Game` lo llama. Dejar solo la captura de los dos caminos y decir que se toma antes de integrar la 115.

## Comprobado sin hallazgos
- **Archivos**: 114, 5 (salvo M1); 115, 5 (previsión creíble, salvo M2); 116, 2; 117, 2.
- **116**: ningún test de `tests/` busca el texto actual; caminos y terreno comparten la clave.
- **117**: `TerrainToolFeed.Frame` avisa cuando cambia la cola, también con la herramienta cerrada; `Queued` da `PlanStroke` en las dos herramientas; la clave `tools.mark.queued` existe en los dos idiomas. Arrancar en pausa es lo que pide tiempo.

## Deuda solucionable pendiente
- TD-508: sin destino en la 114 (m1).

## Para la principal
- El diff de `r691-079b` contra `main` no toca `RoadPlanEvaluator.cs`: en `src/`, solo `Geometry/`. Lo que bloquea la 114 (y la 112) es el reclamo: se puede ceder sin esperar a la rama.
- Al integrar: filas 114 a 117 en la épica, J2 y J5 en `hallazgos-abiertos.md`, y `epics/caminos.md:116`, que dice que levantar la D78 «no tiene historia».
