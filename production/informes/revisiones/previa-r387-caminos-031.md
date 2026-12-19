# Revisión previa: sesion/r387-caminos-031 (caminos 031, TD-480)

> **Fecha**: 2026-12-19 · **Revisor**: sesión r391-previa-r387 (solo lectura, Opus) · **Diff**: `main...sesion/r387-caminos-031` (d8cd8b8d) · **Origen**: M2 de `2026-12-19-caminos-revision-independiente.md`

## Filtro sin modelo
- `comprobar-premisas.ps1` (una llamada por archivo, `-Raiz` del worktree r387) sobre `EditRoadHandlers.cs`, `TerrainFollowingProfile.cs` y `SessionRoads.cs`: sin hallazgos.
- Última batería registrada: `baterias/2026-12-19-bateria-b.md` (cc04f63f, PASS); no incluye la rama. No he compilado ni pasado tests (otra sesión compilando); el verde lo declara la ficha.

## Lo revisado y conclusión por punto
- **(A) Cambio de CA-H031-3 a cresta plana: legítimo.** La regla 3 de `caminos` (`especificacion.md:92-95`) suaviza el perfil sobre `longitud_suavizado_m` = 8 y cuenta el suavizado dentro de `ajuste_terreno_max_m` = 0,5. En el lomo triangular de 3 m (base 20 m) la media en ±4 m de la cresta es 2,4 m: el **propio tramo existente** queda ~0,6 m bajo la cresta y saldría `terrain_adjustment` (`TerrainFollowingProfile.cs:282`); no se puede construir en «seguir el terreno» y el test solo lo tiene porque lo crea a mano (`game.Built`). El nodo a la cota del perfil está, por tanto, sobre la superficie del camino, que es el diseño correcto; un camino unido hereda el mismo desfase que ya tenía el tramo. El defecto del informe (nodo 3 m bajo el suelo) sí queda cerrado: con el lomo triangular el nodo nace a ~2,4 m (`EditRoadTests.cs` CA-H031-1, rango 2–3 m) y con la cresta plana sobre el suelo y la unión sin ajuste. No es una [PREGUNTA]: lo decide la especificación aprobada. Pero ver m2 (la ficha no lo dice en el criterio).
- **(B) Cableado** `SessionRoads.cs:90`: el test de sesión (`SessionRoadsTests.cs` `SplitSection_…TheNodeOfTheSessionTakesTheHeightOfTheProfile`) exige 2–3 m sobre `Ground` con tramo de extremos a `Ground`; con un terreno plano o la cota lineal daría `Ground` y caería. Distingue terreno real de plano; la mutación `null!` es evidencia más débil pero no hace falta otro test.
- **(C) Rasante fija**: `SplitSection_OnAFixedGrade_TheNodeTakesTheLinearHeight` cubre la lineal. «Extremos mixtos» no aplica: el modo es del tramo y ambos extremos se clavan siempre (`TerrainFollowingProfile.cs:453-455`). t=0/t=1 y tramos cortos los excluye `CanCutAt` (ambas partes ≥ separación mínima); longitud cero no rompe `HeightAt` (`steps`=1, ventana 0).
- **(D)** `ImposedByTheNetwork` (`:429-438`): `null` → `stop.HeightTenthMm` reproduce la rama anterior; el perfil se calcula con los mismos datos (`SpacingOf`, suavizado, rampa). Sin cambio de comportamiento en la construcción ni duplicación.
- **(E) Cruce con la 030**: real (parte Construida, nodo nuevo, `road_being_replaced` ausente y construible); antes del arreglo habría caído por `NotBuildable` (ajuste), no por la 030, lo cual es aceptable para un test de cruce.
- **(F) Hash del día 1**: `SplitSectionCommand` solo lo emite un jugador (códec, registro y manejador; ninguna emisión en `src/` ni `tools/`). Sin cambio.
- **(G)** `SessionFixture.RequestOverRelief`: limpio salvo m3.
- **(H) Ficha**: 3 archivos de producción; `test` (84cca0fa, 373eaa64) antes que `fix` (2f2fbea0); Evidencias y `## Revisión de código` presentes. El Fallo inicial de CA-H031-3 es del lomo triangular (commit 84cca0fa); el de la cresta plana no se anota, pero con la cota lineal (nodo a 0 m bajo una cresta de 3 m) caería igual: no lo cuento.

## Hallazgos

### m1 (menor). TD-481 cerrada sin medir y fuera de alcance
- **Dónde**: `production/informes/deuda-tecnica.md:487` (TD-481, «Rendimiento … Medir»), cambiada a «Cerrada (historia 031…)».
- **Escenario**: la 031 no mide nada ni toca `PointAt`; al contrario, Dividir añade otra llamada que rehace el perfil entero (`EditRoadHandlers.cs:295`, `TerrainFollowingProfile.cs:442-458`). La deuda desaparece del registro sin resolverse.
- **Arreglo**: dejar TD-481 `Abierta` (y, si se quiere, anotar que Dividir es otro llamador).

### m2 (menor). El criterio CA-H031-3 de la ficha sigue diciendo «lomo de 3 m» y está marcado [x]
- **Dónde**: `historia-031-dividir-con-la-cota-del-perfil.md`, CA-H031-3.
- **Escenario**: quien cierre con `/story-done` lee un criterio cumplido que el test no prueba (el test usa cresta plana; con el lomo triangular la unión sigue saliendo con `terrain_adjustment`, correctamente). La justificación está solo en `## Revisión de código`.
- **Arreglo**: reescribir el criterio en la ficha: nodo a la cota del perfil (no 3 m bajo el suelo) en el lomo triangular; unión sin ajuste sobre una cresta que el propio tramo puede seguir (cresta plana de 8 m), citando la regla 3 (el suavizado cuenta en `ajuste_terreno_max_m`).

### m3 (menor). `SessionFixture.Terrain` muestrea el relieve en la esquina de la celda, no en su centro
- **Dónde**: `tests/Simulation.Tests/Session/SessionFixture.cs` (`Terrain`, `(cell % MapSide) * CellMm`), frente a `EditRoadTests.cs:873-874` (`+ CellMm / 2`) y `GroundSurface.CentreFrom` (`TerrainFollowingProfile.cs:98`).
- **Escenario**: en el test de sesión la cima de `peakX` = 32 000 cae en la celda cuyo centro es x = 33 000: el pico real está 1 m al este del punto de división. Hoy pasa por el rango amplio (2–3 m), pero el comentario «given its x and z in mm» engaña y el próximo test con relieve fino heredará el desfase. Además repite `2_000` en vez de `GridResolve.CellSizeMm`.
- **Arreglo**: sumar `CellMm / 2` (o usar `GridResolve.CellSizeMm`) y ajustar el comentario.

## Sin hallazgo (anotado)
- `HeightOnSection` lee el terreno **actual**, no el de cuando se construyó el tramo; es lo mismo que ya hacía `ImposedByTheNetwork` (anterior a la rama).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
