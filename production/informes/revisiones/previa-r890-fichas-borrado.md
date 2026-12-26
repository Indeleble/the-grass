# Revisión previa de `sesion/r890-fichas-borrado` (fichas de borrar caminos)

Fecha: 2026-12-26 · Sesión: r894-previa-r890 · Alcance: `git diff main...sesion/r890-fichas-borrado` (`3418acf5`, `34219d55`; 7 fichas)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 0

La 137 está lista para desarrollar tal cual. La 147 lo está al corregir m1. La 143 necesita M1, M2 y M3 antes de pasar a `Lista`; de todos modos espera a la 137. Todo se arregla con texto en las fichas.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: 7 historias, sin problemas. `git merge-tree` con `main`: sin conflictos.
- `validar-docs.ps1` se ha pasado sobre `main`, no sobre la rama: 0 errores.
- No se ha compilado ni pasado ningún test (lo pide el encargo).

## Hallazgos

### M1 · medio · 143, CA-H143-4: `AxisBranch.Of` no reconoce un arco de una sola cuerda · ABIERTO
- La ficha (línea 15) decide «recta o arco» con `AxisBranch.Of`, «que reconoce las cuerdas de un arco cortado». Con un eje de dos vértices devuelve una recta: el bucle empieza en el tercero (`AxisBranch.cs`, `Of`). `RoadPlanJunctions.cs:342` ya lo avisa: «sampled as one chord, a line to AxisBranch».
- Escenario 1: con 10 mm de tolerancia (`ArcSampling.ToleranceMm`), en curvas de unos 50 m de radio o más una cuerda puede llegar a los 2 m de `min_node_spacing_m`. Una T cerca del final deja un trozo de una cuerda. Al borrarla, un lado se lee recta y el otro arco: el nodo se queda, contra «partes del mismo arco: se unen». El test de radio mínimo no lo ve.
- Escenario 2: el nodo único de una curva corta (regla 11) tiene media curva de una cuerda a cada lado. Si se le quita un ramal, la ficha no dice si se une.
- Arreglo: definir la comprobación de «mismo arco» también para trozos de una cuerda, decidir el nodo único de una curva y añadir un test de cada caso.

### M2 · medio · 143, CA-H143-4: falta el nodo entre dos arcos distintos · ABIERTO
- «Se queda si una es recta y la otra arco, o si hacen esquina» no nombra dos arcos distintos tangentes en N (curvas en S, o de radios distintos), y ningún test los cubre. La regla 11 pone ahí un nodo para poder borrar sola cada curva.
- Escenario: una implementación que una «arco con arco y giro suave» pasa todos los tests de la ficha y funde dos curvas.
- Arreglo: añadir el caso a «se queda», con un test en S y otro de radios distintos, y decir con qué tolerancia dos arcos son el mismo.

### M3 · medio · 143, CA-H143-8 y CA-H143-9: cancelar la obra de un reemplazo · ABIERTO
- CA-8 dice que borrar solo la obra nueva de un reemplazo no une nada. CA-9 dice que `roads.cancel` une igual que borrar, sin esa excepción.
- Escenario: X-A y A-B construidos, y se mueve B. `CancelRoadHandler` cancela la obra A-B' y el viejo A-B vuelve a `Built`. A queda con dos tramos `Built` alineados: por CA-9 se unen; por CA-8, no.
- Arreglo: extender la excepción de CA-8 a `roads.cancel`, con su test.

### m1 · menor · 147, CA-H147-1: texto para un motivo que un borrado nunca da · ABIERTO
- `DeleteSegmentHandler` y `DismantleRoadHandler` solo rechazan con `NoSuchTarget` y `NotEditable`, y CA-H137-2 hace lo mismo. `NotBuildable` solo lo dan mover y partir.
- Consecuencia: `tools.rejected.erase.not_buildable` sería una clave muerta en dos idiomas.
- Arreglo: quitarla (cae en `tools.rejected.other`) y dejar dos claves nuevas en CA-1 y CA-3.

### m2 · menor · 145, CA-H145-2 y CA-H145-6: el estado del panel se compone fuera de sus archivos · ABIERTO
- `PanelPlanState` lo rellena `RoadToolSession.RoadsState()` (`src/Game/Tools/RoadToolSession.cs`), que llama a `StatusOf` de construir. Ese archivo no está en la lista de la 145, y sus tests son de `Presentation`.
- Arreglo: decir que la 145 compone ese estado en `RoadToolFeed` y que la 141 o la 142, que ya tocan `RoadToolSession.cs`, lo conectan.

### m3 · menor · 143: no cita la TD-465 · ABIERTO
- Es EXACTA por `EditRoadHandlers.cs`, y cada unión añade filas muertas (dos tramos y un nodo). Su destino es `caminos/historia-035` («Paga: TD-465»).
- Arreglo: citarlas en la ficha. No pagarla aquí es correcto.

## Premisas comprobadas en el código
- **137**: `CanEnd` y `End` se comportan como dice la ficha, también con la obra de id menor que el viejo (`Split` copia el reemplazo a las partes). Registro, códecs y manejadores están en los 4 archivos listados. Los tres tests que fijan la lista de comandos son los que nombra. Criterios comprobables. No choca con los reclamos de r888.
- **143**: el orden `AddSection`, `Replace`, `UnderConstruction`, `Built` es válido en `RoadSectionTransitions` y deja los viejos en `Replaced`. `IsGentleTurn` es `internal` del mismo ensamblado. Los 4 archivos bastan. La 146 figura como hecha.
- **147**: los códigos de construir y de editar repiten números, como dice. Los 3 archivos bastan.
- **Borrar por tramos** (decisión del usuario): 133, 137 y 141 la respetan; el nodo de dos ramas sigue aplazado (138).
- **140, 141, 142**, por encima: listas de 5 archivos o menos, y existen los nombres citados que se han buscado (`IToolPlanSlot`, `DialogInputGuard`, `edit_delete`, `min_selection_radius_px`).

## Para la principal
- La tabla de la épica no tiene la 147 y está atrasada en la 137 (estado y dependencia de la 079), la 143 (estado) y la 145 (le falta la 147).
