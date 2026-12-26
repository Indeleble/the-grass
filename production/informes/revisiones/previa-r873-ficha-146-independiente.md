# Revisión previa INDEPENDIENTE: r873-ficha-146 (2026-12-26)

Hecha por r875, de solo lectura, sobre `git diff main...sesion/r873-ficha-146` (`15e917a7`). **Sustituye a la autorrevisión** `previa-r873-ficha-146.md` de esa rama, que no vale. Sin compilar ni ejecutar tests.

**Por qué está en otro archivo:** `previa-r873-ficha-146.md` sigue reclamado por la sesión `r873-ficha-146` y no se ha podido reclamar. `integrar.ps1` lee ese nombre, donde la rama dice `APROBADA`: **no integrar con ese veredicto**. Al liberar el reclamo, la principal (o una sesión de arreglo) copia este contenido sobre él.

## Hallazgo abierto

### Menor: la ficha no trata el coste que añade a `RoadFootprints.At`
- **Dónde:** ficha 146, CA-H146-1 y «Notas»; `src/Simulation/Roads/RoadFootprints.cs:23-28` y `:72-79`.
- **Escenario:** hoy `At` filtra por la huella del encargo y solo calcula la franja (`StripOf`) de los tramos que ya contienen la celda. Un tramo sin encargo no tiene huella, así que para saber si toma la celda hay que calcular su franja. Con la ficha, cada consulta la calcula para todos los tramos empezados sin encargo del mapa, estén cerca o no. `At` se llama celda a celda (cierre de taludes y montones automáticos), y tras varios cortes en T muchos tramos construidos quedan así.
- **Por qué hay que decirlo:** `hallazgos-abiertos.md` ya tiene abierto el coste de `RoadFootprints.At` («m2, m3», «medir antes de tocar»), y la ficha toca justo eso sin citarlo.
- **Arreglo (solo documento):** una nota o criterio que diga cómo se evita (por ejemplo, franjas calculadas una vez por `network.Revision`, como en `RoadSurfaceCells`, o descarte por la caja del eje) o que lo descarte con motivo. No añade archivos.

## Comprobado contra el código de `main`
- **Defecto real:** `RoadFootprints.cs:55-56`; `RoadNetwork.Split` inserta sin encargo; `BuildRoadHandler.ReplaceOrders` (`:243-247`) solo lo pide a los tramos sin empezar; `SplitSectionHandler` no pide ninguno. Los dos lectores de `At` son `ClosingSurroundings.cs:21` y `SessionTerraformingPorts.cs:216`.
- **CA-H146-1 a 3:** comprobables con el arnés de `RoadFootprintsTests`; los estados de la teoría se alcanzan por `RoadSectionTransitions`. Con encargo, la huella incluye toda el área pedida y no solo las celdas que cambian (`TargetSurface.Of`), así que «sale como hoy» no deja un hueco en la franja.
- **CA-H146-4:** el corte en T de un camino construido no pide encargo para las partes; hoy fallaría por aserción en las celdas lejos del nodo.
- **CA-H146-5:** hoy fallaría (el talud entra en la fila 1). El reparto de celdas entre bordes se repite hasta que ningún borde aceptado contiene camino (`ClosingBatters.cs:64-105`), así que «ningún talud toca la fila 1» se puede exigir. La fila 0 no tiene camino: no sale `BetweenRoads`, sale `Treads`.
- **CA-H146-6:** `Footbridge` es nulo en la partida (`SessionRoadRules`), como dice la ficha.
- **Montones automáticos:** usan el mismo `At`; CA-H146-4 los cubre.
- **`PlannedGrade`:** nadie lo lee en `src/`; la cota de CA-H146-2 no cambia conducta hoy.
- **Archivos:** 2 de producción, cierto. `SessionRoads.cs:46` es el único `new RoadFootprints` de `src/`, y `Rules` ya está asignado antes. En tests, el otro constructor está en `RoadFootprintsTests`, ya listado.
- **Índices:** la fila 146 de la épica y la F146 del registro concuerdan con la ficha.

## Para la principal
- La cabecera de la ficha dice «criterios revisados como `qa-tester` por r873»: era la misma sesión. Esta pasada comprueba que son comprobables y tienen test, pero no es el agente; decidir si basta.
- No se han pasado `validar-docs.ps1` ni `comprobar-epicas.ps1` sobre la rama (este worktree no la tiene activa).
- Los dos archivos de previa pueden chocar al integrar (los dos se añaden); vale este contenido.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1
