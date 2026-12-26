# Revisión previa de `sesion/r890-fichas-borrado` (fichas de borrar caminos)

Fecha: 2026-12-26 · Sesión: r894-previa-r890 · Alcance: `git diff main...sesion/r890-fichas-borrado` (`3418acf5`, `34219d55`; 7 fichas); repaso de `1b8d4e9d` (142, 143, 145, 147)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-26): el último commit de `sesion/r890-fichas-borrado` cierra lo que quedaba de M2 (CA-H143-4, trozo de una sola cuerda; solo texto, 3 líneas de ficha). Aprobada.

M1, M3, m1, m2 y m3 quedan cerrados. Queda M2 en parte: la 143 no puede pasar a `Lista` hasta corregir CA-H143-4. La 137 y la 147 están listas para desarrollar. Se arregla con texto en la ficha.

## Filtro sin modelo
- Primera pasada: `comprobar-historia.ps1 -Rama`, 7 historias sin problemas; `git merge-tree` con `main` sin conflictos; `validar-docs.ps1` sobre `main` (no sobre la rama), 0 errores.
- En el repaso no se han repetido los scripts. No se ha compilado ni pasado ningún test (lo pide el encargo).

## Abierto

### M2 · medio · 143, CA-H143-4: un trozo de curva de una sola cuerda pasa por recta en el paso 2 · ABIERTO
- El paso 1 ya resuelve los arcos enteros. Cortados antes por otra T, los trozos son cuerdas con flecha 0 (`SplitSectionHandler.PartOf`, `BuildRoadHandler.Chords`), y si el trozo junto a N es una cuerda `AxisBranch.Of` lo lee recto. El paso 2 une dos rectas con giro suave sin llegar a comprobar el arco (paso 3).
- Escenario: recta X-N, curva tangente de 100 m de radio desde N, y una T en la curva a una cuerda de N (cuerdas de hasta 2,8 m; `min_node_spacing_m` es 2 m). Se quita un ramal de N: las dos ramas se leen rectas, el giro es de medio ángulo de cuerda (menos de 1°, suave) y se unen. La curva deja de poder borrarse sola.
- Contradice el test de la propia ficha «nodo entre recto y curva… ya cortada antes por otra T (se queda)», que con radio mínimo pasaría sin ver el fallo. Lo mismo vale para dos arcos de radios distintos con una cuerda a cada lado.
- Arreglo propuesto: si algún lado tiene solo dos vértices, unir como rectas exige además que N esté a 10 mm como mucho de la recta entre los otros dos extremos (o la regla que se prefiera para ese caso), y el test «ya cortada antes» se pide con la T a una cuerda de N en una curva de unos 100 m.

## Cerrados en `1b8d4e9d`
- **M1** (arco de una cuerda no reconocido): el paso 3 ajusta un arco a los dos ejes y el nodo único de una curva corta se queda por el paso 1, los dos con test.
- **M3** (cancelar un reemplazo): CA-H143-9 lleva la excepción de CA-8, con test. `CancelRoadHandler` es uno de los 4 archivos.
- **m1** (clave `not_buildable` muerta): quitada; CA-1 y CA-3 piden dos claves.
- **m2** (estado del panel): la 145 lo compone en `RoadToolFeed` y CA-H142-1 lo conecta en `RoadToolSession.RoadsState()`, que ya está en los archivos de la 142.
- **m3** (TD-465): la 143 la cita con su destino, `caminos/historia-035`.

## Premisas comprobadas en el código
- **137**: `CanEnd` y `End` se comportan como dice la ficha, también con la obra de id menor que el viejo (`Split` copia el reemplazo a las partes). Registro, códecs y manejadores están en los 4 archivos listados. Los tres tests que fijan la lista de comandos son los que nombra. No choca con los reclamos de r888.
- **143**: el orden `AddSection`, `Replace`, `UnderConstruction`, `Built` es válido en `RoadSectionTransitions` y deja los viejos en `Replaced`. `IsGentleTurn` es `internal` del mismo ensamblado. Los 4 archivos bastan. La 146 figura como hecha.
- **147**: los códigos de construir y de editar repiten números, como dice. Los 3 archivos bastan.
- **Borrar por tramos** (decisión del usuario): 133, 137 y 141 la respetan; el nodo de dos ramas sigue aplazado (138).
- **140, 141, 142**, por encima: listas de 5 archivos o menos, y existen los nombres citados que se han buscado (`IToolPlanSlot`, `DialogInputGuard`, `edit_delete`, `min_selection_radius_px`).

## Para la principal
- La tabla de la épica no tiene la 147 y está atrasada en la 137 (estado y dependencia de la 079), la 143 (estado) y la 145 (le falta la 147).
