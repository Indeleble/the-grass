# Revisión previa: sesion/r570-044 (historia 044, anuncio antes del clic)

> **Revisor**: r572-previa-044 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r570-044` (`7c2ecdfb` test → `856a26ef` feat → `d57fa39f` refactor → `101b39b6` docs)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation/Tools/MagnetAnnouncement.cs` (en el worktree de la rama): sin hallazgos.
- `comprobar-deuda.ps1 -Rama sesion/r570-044`: la rama no toca deuda abierta.
- `comprobar-historia.ps1` sobre la ficha 044: sin problemas.
- Batería: el último registro (`baterias/2026-12-19-bateria-b.md`) es anterior al código; cuenta la batería rápida de la sesión (Presentation 2138, Simulation 8986; lentas de Content, Session y SimCli en verde). No se ha vuelto a ejecutar (revisión de solo lectura).

## Lo comprobado (sin defecto)
- **CA-H044-1 a -4**: cada uno tiene su test (24 casos). T, X, unión a nodo 2→3, prolongar, cerrar anillo, acércate, y los tres casos del plano propio.
- **TDD**: el commit del test (con las firmas que lanzan `NotImplementedException`) va antes del feat, y el refactor va en un commit aparte que solo toca `MagnetAnnouncement.cs`. Fallo inicial: las 9 pruebas de locale fallan por aserción (`'tools.snap.node_join' has no text in 'en'`) y las de `Of` con `NotImplementedException`. La norma 7 lo admite con firmas que compilan y la previa r562 aplicó el mismo criterio. **Cuenta.**
- **CA-H044-2**: las causas salen de `JunctionLimits.CheckBranchCount` y `CheckAngles`, las mismas funciones que el evaluador (`CompoundJunction.cs:336,378`). No hay umbrales copiados. El 5→6 llega en `BranchesBefore/After`. `min_ring` sale de `RoadPlanReasons.MinRing` sin un 3 en el código (`points[^1] == points[1]`). No hay números de diseño.
- **CA-H044-3**: `MagnetTarget.None` sin `MustComeCloser` devuelve null.
- **Índice seguro**: un trazo en curso de un solo punto no da el candidato `PlanPoint` 0, porque `RoadMagnet.cs:240` lo descarta con `WithoutLast`. Por eso `points[1]` (`MagnetAnnouncement.cs:169`) no puede salirse del rango. `CheckAngles` siempre recibe 2 ramas o más.
- **Locale**: las claves están en inglés británico. Los textos en español coinciden con la regla 11 (`especificacion.md:248`: «unión en T», «cruce en X», «unión a nodo (3 → 4 ramas)», «prolongar camino», «cerrar anillo», «no se puede unir aquí»). «Acércate para unir» viene de CA-H043-4. Con el formato ICU `{after, number} ramas`, `after` vale 2 o más.
- **Sin Godot y determinista**: solo usa Presentation y Simulation, el diccionario solo se consulta y no hay azar.
- **Tamaño**: 246 líneas y 3 tipos. Todos los métodos tienen menos de 30 líneas y 4 parámetros o menos.
- **Decisiones propias**:
  - (a) **X solo con ancla**: es coherente con la regla 11. Lo que se anuncia es lo del punto de enganche, y «el fantasma marca también las uniones que crea por el camino», lo que deja a la 046 los cruces sin ancla. También es coherente con CA-H044-3.
  - (b) **X delante de la clase del ancla**: razonable y documentada.
  - (c) **El icono es la clase**: correcto.
  - (d) **Rama nueva recta en curva y libre**: ver Pendientes.

## Hallazgos

### M1 (medio): en un nodo o una T de un camino curvo de la red, la rama no es la que usa el evaluador
- **Dónde**: `MagnetAnnouncement.cs:138` y `:143` (`axis[1]` / `axis[^2]`) y `:176-183` (`Along`, la cuerda que contiene el pie). El evaluador toma la rama con `AxisBranch.Of` (`RoadPlanJunctions.cs:267`, `AxisBranch.cs:22`): el arco más largo que siguen los vértices, con su sagita, es decir, la tangente.
- **Gravedad**: la autorrevisión habla de «unas décimas de grado». Es más:
  - **Cuerda frente a tangente**: la tolerancia de muestreo es de 10 mm (`ArcSampling.ToleranceMm`). La primera cuerda se desvía de la tangente unos 1,8° con R = 20 m y unos 2,6° con R = 10 m. En la T, la cuerda que contiene el pie también se desvía hasta ese medio ángulo.
  - **Primera cuerda corta** (TD-478, el motivo de la historia 070): al partir un arco en una T, el pie se redondea al mm y la cuerda restante puede medir pocos mm. Con unos 10 mm, el error es de unos 4°. Con unos 2 mm, de unos 20°.
- **Escenario**: un camino construido en arco (R = 20 m) con una T en su mitad. El cursor engancha el nuevo nodo y la rama nueva queda a 31° de la tangente (mínimo de 30°). Si la primera cuerda está girada 2° hacia la rama nueva, el anuncio calcula 29° y dice «No se puede unir aquí: ángulo», pero el evaluador acepta la unión. Del otro lado, a 29° de la tangente, el anuncio dice «Unión a nodo (2 → 3 ramas)», el clic crea el plano y la consulta lo marca `junction_angle`. La regla 11 existe para que el anuncio diga lo que va a pasar, y aquí lo contradice.
- **Por qué no se puede arreglar ahora en la rama**: `PublishedRoadSection` no publica el trazo ni las sagitas, y `AxisBranch` es `internal` (no hay `InternalsVisibleTo` para Presentation). El arreglo toca `src/Simulation/Roads/AxisBranch.cs`, que está reclamado por r566-069. No es duplicable en Presentation sin copiar el ajuste de arco.
- **Arreglo propuesto** (en esta misma rama, cuando r566-069 esté integrada y la principal pida `git merge main`):
  1. Exponer `AxisBranch.Of` de forma pública, o con un envoltorio público en `Simulation.Roads`. A los ejes publicados se les pasa un conjunto de paradas vacío: el ajuste corta solo donde los vértices dejan el arco.
  2. Usarlo en `AtANode` y en las dos mitades de `Along`.
  3. Test antes del arreglo: un camino en arco de la red, partido con una primera cuerda corta, y una rama nueva a ±1° del límite. El anuncio debe coincidir con `CheckAngles` sobre las ramas de `AxisBranch`.
- **Archivos**: `src/Simulation/Roads/AxisBranch.cs`, `src/Presentation/Tools/MagnetAnnouncement.cs` y el test.
- **Alternativa** (la decide la principal con el usuario, no el revisor): integrar con el hallazgo pasado a deuda EXACTA en esos archivos y una historia `Lista` antes de la 045. La norma vigente (integrar sin defectos abiertos) no lo permite sin su permiso.

## Pendientes (no son hallazgos: decisiones del usuario)
- **P1, CA-H045-4 «cruzándolo (X)»**: con la decisión (a), el cursor más allá de un camino, sin ancla, no anuncia nada. La 045 no tiene fantasma. Para que la captura se cumpla, el cursor tiene que estar en un ancla cuyo tramo nuevo cruce el camino (como hace `TheNewSpanCrossesASection_IsACrossingInX`). Si no, hay que reescribir CA-H045-4.
- **P2, decisión (d)**: en el modo curva, la tangente real del tramo nuevo en el punto enganchado puede apartarse decenas de grados de la recta, así que el anuncio de ángulo será poco fiable en ese modo. Es aceptable mientras el evaluador decida con la consulta. Conviene que la 046 (fantasma con la forma real) dé al anuncio la primitiva del tramo hasta el cursor.

## Repaso del arreglo (`ed87c31a..3f58fc35`, 2026-12-21)
- **Lo comprobado**:
  - **TDD**: el test va antes y falla por aserción (`Expected: CannotJoin  Actual: NodeJoin/TJunction` a 29°). Los casos a −31° quedan de guarda. **Cuenta.**
  - **Lista de `ArchitectureTests`**: es legítimo. `AxisBranch` es una función pura de un eje, sin estado de trabajo (ADR-0011), como `RoadPlanPieces` o `RoadPlanEvaluator`, que ya están en esa lista. Se añade con nombre y motivo, sin abrir el espacio de nombres. No debilita la regla.
  - **Tamaño**: 4 archivos de producción (`MagnetAnnouncement.cs`, `AxisBranch.cs` y los dos `tools.po`). La ficha los lista.
  - **TD-478** (tramo de la red partido de un arco): conserva las cuerdas como líneas (TD-495) y el evaluador no encuentra paradas en ellas (`PiecePartition.Turns` las lee como vértices de arco). Con las paradas vacías, el anuncio y el evaluador coinciden. **M1 queda cerrado para los tramos de una sola primitiva y los partidos.**
- **M2 (medio, nuevo, lo introduce el arreglo)**: si un tramo de la red tiene puntos interiores en su trazo, las paradas vacías no son las del evaluador.
  - **Dónde**: `MagnetAnnouncement.cs` (`Leaving`/`NoStops`). Frente a ellas, `RoadPlanJunctions.cs` `InnerPointsOf` lee las paradas del trazo del tramo existente (`_roads.Section(id).Stroke`).
  - **Por qué se dan**: `BuildRoadHandler.StrokeOf` conserva el trazo dibujado cuando la pieza es todo el tramo. La herramienta recta redondea cada quiebro con el radio mínimo (`StraightStroke`), así que el caso más común es un tramo línea → arco → línea, con el punto de unión J1 en sus paradas.
  - **Escenario**: un camino recto con un quiebro redondeado (R = 20 m) y un nodo N al final de un tramo recto de 10 m. El evaluador corta la rama en J1, que es la recta exacta. `AxisBranch.Of` sin paradas ajusta un arco por los tres puntos [N, J1, a1], porque tres puntos siempre caben en un arco. Su tangente en N se aparta de la recta unos 1,8° · L/(L+c), es decir, unos 1,6° (c ≈ 1,26 m, la cuerda de muestreo). Una rama nueva a 30,5° de la recta, del lado del giro, se anuncia «no se puede unir» y el evaluador la acepta (o al revés, del otro lado). Antes del arreglo (`axis[1]`) este caso era exacto. Pasa lo mismo en la T (`Along`) con el pie en el tramo recto junto a la curva, y con los quiebros leves que se construyen tal cual se dibujan (línea → línea).
  - **Arreglo propuesto**:
    1. Sacar `InnerPointsOf` a una función pública y pura, `AxisBranch.StopsOf(Stroke)`, y usarla en el evaluador.
    2. Publicar en `PublishedRoadNetwork` las paradas de cada tramo (o los puntos y las primitivas del trazo).
    3. Pasárselas a `Leaving`.
    4. Test antes del arreglo: tramo línea → arco de la red y rama nueva a ±1° del mínimo, medida desde la recta.
  - **Archivos**: `AxisBranch.cs`, `RoadPlanJunctions.cs`, `PublishedRoadNetwork.cs` (y su constructor, si va aparte) y `MagnetAnnouncement.cs`. La rama tendría 6 o 7 archivos de producción y pasa del tope de 5 de una historia Lista. **Lo decide la principal**: admitirlo en esta rama (CLAUDE.md para en «más de 6») o partirlo en una historia de arreglo antes de la 045, que es integrar con el defecto abierto y exige el permiso del usuario.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
