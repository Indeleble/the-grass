# Historia 044: El anuncio antes del clic (qué unión hará el imán)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r570-044
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide feedback visual del enganche. Esta historia decide qué se anuncia (sin Godot); la 045 lo pone en pantalla.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 «Anuncio antes del clic»: «unión en T», «cruce en X», «unión a nodo (3 → 4 ramas)», «prolongar camino», «cerrar anillo» o «no se puede unir aquí», con su motivo; «Trazar desde lejos» («acércate para unir»); Requisitos visuales «Imán y uniones» (icono y texto). `pruebas.md`: con `union_ramas`, el anuncio es `union_nodo{n→n+1}` (CU-04).
**ADR**: ADR-0016 (aprobado) D6 (geometría síncrona en el fotograma: las causas del límite de la unión salen de `JunctionLimits`, la misma función que el evaluador) y D10; ADR-0027 (aprobado): textos en `data/locale`.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H044-1: una función sin Godot (nombre provisional `MagnetAnnouncement.Of`) da, para el ancla de la 043 y el trazo en curso, una de estas clases, con su icono y su clave de texto: T (ancla en un tramo), X (el tramo nuevo cruza un tramo), unión a nodo con el número de ramas antes y después, prolongar (ancla en el extremo de un camino de 1 rama), cerrar anillo (ancla en el primer nodo del trazo en curso, con ≥ 3 nodos), acércate para unir (CA-H043-4) o no se puede unir (con el motivo). — `MagnetAnnouncementTests`: `OnASection_IsAJunctionInT`, `TheNewSpanCrossesASection_IsACrossingInX`, `OnANodeOfTwoBranches_JoinsItFromTwoToThree`, `OnTheEndOfARoadOfOneBranch_ExtendsIt`, `OnTheFirstPointOfTheStrokeInProgress_WithThreeNodes_ClosesTheRing`, `TooFarToJoin_SaysComeCloser`, y los tres del plano propio (extremo, punto intermedio, tramo).
- [x] CA-H044-2: «no se puede unir aquí» sale con `junction_branches` si el nodo pasa de `union_ramas_max` (`union_nodo{5→6}`, CU-04) y con `junction_angle` si la rama nueva queda a menos de `union_angulo_min_grados` de otra (CU-01, CU-04), con la misma función de límites que el evaluador; un anillo de 2 nodos sale con `min_ring` (CU-11). — `OnANodeOfAsManyBranchesAsAllowed_CannotJoinByTheBranches` (5→6), `OnANode_TheAngleToTheOtherBranches_DecidesWhetherItJoins` (45° une, 20° no), `OnASection_TooNarrowAnAngle_CannotJoinByTheAngle` (15°), `OnTheFirstPointOfTheStrokeInProgress_WithTwoNodes_CannotJoinByTheRing`. Las causas salen de `JunctionLimits.CheckBranchCount` y `CheckAngles`.
- [x] CA-H044-3: sin ancla no hay anuncio. — `WithoutAnAnchor_ThereIsNoAnnouncement`.
- [x] CA-H044-4: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen las claves `tools.snap.t_junction`, `tools.snap.crossing`, `tools.snap.node_join` (con los dos números), `tools.snap.extend`, `tools.snap.close_ring`, `tools.snap.cannot_join` y `tools.snap.zoom_in_to_join`; el validador de idiomas sigue en verde. `[PREGUNTA: aplicada la recomendada: nombres de clave en inglés británico; el texto en español es el de la regla 11]` — `EveryKeyOfTheAnnouncement_HasATextInEachLanguage` (7 claves × en/es), `TheTextOfAJoinToANode_HasTheBranchesBeforeAndAfter`; validador de idiomas: los 601 tests `Text.` de `Presentation.Tests` en verde.

## Archivos
Producción: 3, recontados contra `0955466f` al empezar (los mismos). Test: `tests/Presentation.Tests/Tools/MagnetAnnouncementTests.cs` (nuevo).
- src/Presentation/Tools/MagnetAnnouncement.cs (nuevo)
- data/locale/en/tools.po
- data/locale/es/tools.po
- src/Simulation/Roads/AxisBranch.cs (arreglo de la previa r572 M1: pasa a público; M2: `StopsOf`)
- src/Simulation/Roads/RoadPlanJunctions.cs (M2: usa `AxisBranch.StopsOf`)
- src/Simulation/Publication/PublishedRoadNetwork.cs (M2: publica las paradas de cada tramo)
- src/Simulation/Roads/RoadNetworkPublisher.cs (M2: las calcula al publicar)

**Recuento tras M2** (contra `main...HEAD`, 2026-12-21): 7 archivos de producción. Pasa del tope de 6 de CLAUDE.md por el arreglo M2 de la previa r572: el usuario lo admitió el 2026-12-21 en esta rama (hasta 7) en lugar de partirlo en otra historia, porque el anuncio y el evaluador tienen que leer la rama con las mismas paradas y la red publicada no las tenía. Tests (no cuentan): `MagnetAnnouncementTests.cs`, `ArchitectureTests.cs`, `CaptureReadersTests.cs` (el constructor de la publicación recibe las paradas).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

**Fallo inicial** (firmas que compilan, `Of` y `Arguments` con `NotImplementedException`; las claves aún no están en `tools.po`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MagnetAnnouncementTests" -m:1`
```
Con error! - Con error: 24, Superado: 0, Omitido: 0, Total: 24
OnANodeOfTwoBranches_JoinsItFromTwoToThree: System.NotImplementedException
EveryKeyOfTheAnnouncement_HasATextInEachLanguage(key: "tools.snap.node_join"): 'tools.snap.node_join' has no text in 'en'.
TheTextOfAJoinToANode_HasTheBranchesBeforeAndAfter(language: "es"): la clave no existe todavía (sin entrada que leer)
```

**Verde final** (2026-12-21, tras el refactor):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MagnetAnnouncementTests" -m:1`: 24 pasan, 0 fallan.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2138 y Simulation 8986 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` OK.
- Lentas por cambiar `data/`: Content 381, Session 30 y SimCli 27 pasan, 0 fallan.
- SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d` (sin cambios; `data_hash` cambia por los `tools.po`).

**Commits**: test `7c2ecdfb` → feat `856a26ef` → refactor `d57fa39f` (cuerdas del eje sin copia) → docs.

**Arreglo de la previa r572 M1** (2026-12-21, tras `git merge main` con la 069):
- Fallo inicial (`ed87c31a`, test de un camino en arco de 60° y R ≈ 20 m, rama nueva a 29° de la tangente, con un mínimo de 30°): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MagnetAnnouncementTests" -m:1`
  ```
  OnANodeOfACurvedRoad_TheAngleIsToItsTangent(fromTheTangent: 29, expected: CannotJoin): Assert.Equal() Failure: Expected: CannotJoin  Actual: NodeJoin
  OnACurvedSection_TheAngleIsToItsTangentAtTheFoot(fromTheTangent: 29, expected: CannotJoin): Assert.Equal() Failure: Expected: CannotJoin  Actual: TJunction
  ```
  Los casos a −31° ya pasaban: la cuerda queda a ~29,2°, dentro de la tolerancia de `CheckAngles`. Se dejan como guarda del lado contrario.
- Arreglo (`e683ba1b`): `AxisBranch` pasa a público y `JoinSite.AtANode`/`Along` leen cada rama con `AxisBranch.Of` (eje del nodo hacia fuera; en la T, cada mitad desde el pie), con un conjunto de paradas vacío, porque la red publicada no publica el trazo. `e5457888` añade `AxisBranch` a la lista de lo que Presentation puede nombrar (`ArchitectureTests`).
- Verde final: Magnet* de Presentation 63/63; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2142 y Simulation 9015 pasan, 0 fallan; SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d`.

**Arreglo de la previa r572 M2** (2026-12-21):
- Fallo inicial (`33c15879`, tramo de la red línea de 10 m → arco de 60° y R = 20 m desde el nodo, y la T con el pie en la recta a 5 m de la curva; rama nueva a ±0,5° del mínimo de 30°, medida desde la recta): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MagnetAnnouncementTests" -m:1`
  ```
  Con error! - Con error: 4, Superado: 32, Total: 36
  OnANodeOfALineIntoACurve_TheAngleIsToTheLine(fromTheLine: 29,5, expected: CannotJoin): Expected: CannotJoin  Actual: NodeJoin
  OnANodeOfALineIntoACurve_TheAngleIsToTheLine(fromTheLine: -30,5, expected: NodeJoin): Expected: NodeJoin  Actual: CannotJoin
  OnTheLineOfASectionNextToItsCurve_TheAngleIsToTheLine(fromTheLine: 29,5, expected: CannotJoin): Expected: CannotJoin  Actual: TJunction
  OnTheLineOfASectionNextToItsCurve_TheAngleIsToTheLine(fromTheLine: -30,5, expected: TJunction): Expected: TJunction  Actual: CannotJoin
  ```
  A ±1° (lo que proponía la previa) el test no fallaba: el eje real muestrea el arco con cuerdas de unos 0,65 m, no de 1,26 m, y el arco ajustado sin paradas se aparta de la recta unos 0,97° en el nodo (sagita −45 mm sobre 10,65 m), no 1,6°. El defecto es el mismo, con un margen menor; los casos a ±0,5° lo cubren por los dos lados.
- Refactor (`82cb41cc`): `InnerPointsOf` del evaluador sale a `AxisBranch.StopsOf(Stroke)`, pública y pura; el evaluador la usa. Sin cambio de comportamiento (Roads rápidos 835/835).
- Arreglo (`60bd1aa6`): `RoadNetworkPublisher` publica `AxisBranch.StopsOf` del trazo de cada tramo y `PublishedRoadNetwork.Stops(id)` las da; `JoinSite.AtANode` y la T sobre la red las pasan a `AxisBranch.Of`. La publicación es derivada del trazo: no entra en el hash ni en el guardado.
- Verde final: `MagnetAnnouncementTests` 36/36; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 2150 y Simulation 9015 pasan, 0 fallan; lentas de Roads 3/3 y de Preview/Publication 1/1; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos; `comprobar-deuda.ps1`: solo TD-368 EXACTA (por `ArchitectureTests.cs` del arreglo M1), cuyo disparador (una clase de `Game` que lea una publicación) no se cumple; SimCli Release `--seed 1 --days 1`: 12:00 `b8dd4e089ab7259d` (sin cambios).

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada: X solo con ancla]` CA-H044-3 manda (sin ancla no hay anuncio): «cruce en X» sale cuando hay ancla y el tramo nuevo, recto desde el último punto del trazo en curso, cruza un tramo de la red o del plano lejos de sus extremos; el cruce sin ancla lo marca el fantasma (046). Si la captura de la 045 (CA-H045-4, «cruzándolo») pide el X sin ancla, es un cambio de esta función.
- `[PREGUNTA: aplicada la recomendada: X por delante de la clase del ancla]` Si el tramo nuevo cruza algo, el anuncio es X aunque el ancla sea un nodo o un tramo; «no se puede unir» va por delante de todo salvo «acércate».
- `[PREGUNTA: aplicada la recomendada: el icono es la clase]` `MagnetJoin` hace de icono; la 045 le da a cada valor su icono.
- `[PREGUNTA: aplicada la recomendada: tramo nuevo recto]` En los modos curva y libre la rama nueva se toma recta hasta el último punto; el evaluador decide la clase con la forma real (llega con la consulta).
- La rama de un camino de la red en un nodo o en una T se lee con `AxisBranch.Of` y las paradas de su trazo (`AxisBranch.StopsOf`, publicadas con la red), igual que en el evaluador (arreglos de la previa r572 M1 y M2).
- La T sobre un tramo del propio plano (`PlanSpan`) sigue con paradas vacías: el evaluador lee el trazo ya ajustado por `RoadPlanAssembler` (quiebros redondeados), que el anuncio no tiene. Queda para la 046, que da al anuncio la forma real del tramo (pendiente P2 de la previa r572).
- El texto de «no se puede unir» no lleva números; el motivo es la clave `tools.reason.<código>` del evaluador (la misma convención que `PlanMarkModel`), y `BranchesBefore`/`BranchesAfter` llevan el 5→6 de CU-04 para la 045. Un anillo de 2 nodos se detecta como «cerrar volvería por el primer tramo» (`points[^1] == points[1]`), sin el número 3 en el código.

## Revisión de código
Autorrevisión (filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde). Pendiente la revisión independiente previa a integrar.
- Arquitectura: `Presentation` puro, sin Godot; solo lee la red publicada y el plano; sin valores de diseño (límites de `JunctionLimits`, ancho del llamador). Textos en `data/locale`.
- Reutiliza: `JunctionLimits.CheckBranchCount`/`CheckAngles` (mismas causas que el evaluador), `RoadPlanReasons.MinRing`, `AxisQueries.ClosestPointOnAxis`, `ArcSampling`, `Predicates.Orientation`.
- ~~Menor: rama de un camino curvo por la primera cuerda~~. La previa r572 lo subió a medio (M1). Está arreglado en `ed87c31a`→`e683ba1b`→`e5457888`. El repaso abrió M2 (paradas del trazo), arreglado en `33c15879`→`82cb41cc`→`60bd1aa6` y pendiente del repaso del revisor.
- Coste: por fotograma recorre los trazos del plano y los tramos cercanos al tramo nuevo; `SpanCrosses.AxisOf` reserva un arreglo por trazo. Aceptable para la 045; si la medida de la 046 (CA-H046-4) lo pide, cachear los ejes por versión del plano.
- Veredicto de la autorrevisión: APROBADA CON SUGERENCIAS (el menor de arriba).

## Dependencias
- Depende de: 043; caminos 005 (Hecha: límites). En serie por `tools.po` con 041.
- Desbloquea: 045.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 045.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
