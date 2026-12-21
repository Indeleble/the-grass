# Historia 044: El anuncio antes del clic (qué unión hará el imán)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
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
- src/Simulation/Roads/AxisBranch.cs (arreglo de la previa r572 M1: pasa a público)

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

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada: X solo con ancla]` CA-H044-3 manda (sin ancla no hay anuncio): «cruce en X» sale cuando hay ancla y el tramo nuevo, recto desde el último punto del trazo en curso, cruza un tramo de la red o del plano lejos de sus extremos; el cruce sin ancla lo marca el fantasma (046). Si la captura de la 045 (CA-H045-4, «cruzándolo») pide el X sin ancla, es un cambio de esta función.
- `[PREGUNTA: aplicada la recomendada: X por delante de la clase del ancla]` Si el tramo nuevo cruza algo, el anuncio es X aunque el ancla sea un nodo o un tramo; «no se puede unir» va por delante de todo salvo «acércate».
- `[PREGUNTA: aplicada la recomendada: el icono es la clase]` `MagnetJoin` hace de icono; la 045 le da a cada valor su icono.
- `[PREGUNTA: aplicada la recomendada: tramo nuevo recto]` En los modos curva y libre la rama nueva se toma recta hasta el último punto; el evaluador decide la clase con la forma real (llega con la consulta).
- La rama de un camino de la red en un nodo o en una T se lee con `AxisBranch.Of`, igual que en el evaluador (arreglo de la previa r572 M1). Sin las paradas del trazo, que no se publican, la rama acaba donde los vértices dejan el arco.
- El texto de «no se puede unir» no lleva números; el motivo es la clave `tools.reason.<código>` del evaluador (la misma convención que `PlanMarkModel`), y `BranchesBefore`/`BranchesAfter` llevan el 5→6 de CU-04 para la 045. Un anillo de 2 nodos se detecta como «cerrar volvería por el primer tramo» (`points[^1] == points[1]`), sin el número 3 en el código.

## Revisión de código
Autorrevisión (filtro sin modelo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde). Pendiente la revisión independiente previa a integrar.
- Arquitectura: `Presentation` puro, sin Godot; solo lee la red publicada y el plano; sin valores de diseño (límites de `JunctionLimits`, ancho del llamador). Textos en `data/locale`.
- Reutiliza: `JunctionLimits.CheckBranchCount`/`CheckAngles` (mismas causas que el evaluador), `RoadPlanReasons.MinRing`, `AxisQueries.ClosestPointOnAxis`, `ArcSampling`, `Predicates.Orientation`.
- ~~Menor: rama de un camino curvo por la primera cuerda~~. La previa r572 lo subió a medio (M1). Está arreglado en `ed87c31a`→`e683ba1b`→`e5457888` y pendiente del repaso del revisor.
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
