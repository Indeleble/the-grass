# Historia 079b-3: La rama de una unión sigue más allá de su primera recta o arco

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r691-079b
> **Capa**: Base (geometría)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: decisión del usuario del 2026-12-24 («que la unión siga la curva»; `production/informes/cambios-de-diseno/2026-12-24-muro-y-union-en-curva.md`). Hoy una rama es una sola recta o un solo arco (`JunctionBranch`, `JunctionPieces.cs:7`): si la esquina de la plataforma pide más longitud, `Cuts` (`JunctionBuilder.cs:306-322`) da `overlap`. Esta historia solo da a la geometría una rama que continúa; la usa la 079b.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D3 y D4. No cambia: sigue habiendo una plataforma y una tira por rama.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Regla
`JunctionBranch` admite, detrás de su primera recta o arco, los siguientes en orden. El eje de `BranchAxis` es la concatenación de sus muestras. La tangente en el nodo, las esquinas y `IsStraight` se siguen leyendo de la primera, como hoy. Sin continuación, el resultado es el de hoy.

## Paso 0: retirar la exención de contacto (no se integra)
En `main` no existe. En esta rama vive en `0b34d9a9` (firma y tests) y `120ea32a` (código). No se usa `git revert` (chocaría con las fichas). Tras `git merge main`, un commit `revert(herramientas-de-trazado-079b): retira la exencion de contacto` con:
1. `git rm src/Simulation/Roads/CurveNodeContact.cs`
2. `git checkout main -- src/Simulation/Roads/RoadPlanEvaluator.cs`
3. `git rm tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs` (la 079b lo reescribe; sus planos se recuperan de `0b34d9a9`)

Comprobación: `git diff main -- src tests` queda vacío.

## Criterios de aceptación
Cruce en X de un camino recto B con otro cuya rama es recta de 2 m, arco de 3 m de radio que gira 60° alejándose de B (3,1 m de largo) y recta de 10 m. Anchos y forma de unión leídos de `data/`. Primero se deja la firma nueva sin efecto, para que el fallo sea de aserción.
- [x] CA-H079b3-1: 1,5 m a 90° → `JunctionBuilder.Build` da piezas. Hoy: `null` (cabe desde 2,8 m).
- [x] CA-H079b3-2: 1,5 m a 35° → piezas (cabe desde 6 m: pasa la recta y el arco). Hoy: `null`.
- [x] CA-H079b3-3: en CA-2, el corte es mayor que la primera recta y sus dos esquinas están a medio ancho del eje continuado, no de la prolongación recta.
- [x] CA-H079b3-4 (guarda): con el corte dentro de la primera recta, las piezas con y sin continuación tienen la misma plataforma y el mismo corte; sin continuación, los vértices son los de hoy.
- [x] CA-H079b3-5 (en contra): si toda la rama continuada es más corta que la esquina (recta y arco solos, 5,1 m a 35°) → `null`.
- [x] CA-H079b3-6: determinista; el orden de las ramas de entrada no cambia el resultado.

Tests, todos en `JunctionContinuedBranchTests`: CA-1 y CA-2 `Build_CornerLongerThanTheFirstLine_FitsTheContinuedBranch`; CA-3 `Build_CutPastTheArc_FollowsTheContinuedAxis`; CA-4 `Build_CutInsideTheFirstLine_KeepsThePlatformAndTheCut` y `Build_WithoutContinuation_GivesTheVerticesOfBeforeTheStory`; CA-5 `Build_ContinuedBranchShorterThanTheCorner_Overlaps`; CA-6 `Build_DoesNotDependOnTheOrderOfTheBranches`.

## Archivos (5)
En `src/Simulation/Geometry`: `JunctionPieces.cs`, `JunctionBuilder.cs`, `BranchAxis.cs` (nuevo), `CompoundJunction.cs` y `SideBySideRoads.cs` (nuevo). Los dos últimos, por la previa (r803).

Tests: `tests/Simulation.Tests/Roads/JunctionContinuedBranchTests.cs` (nuevo; en `Roads` por el encargo y porque lee los datos con `RoadRulesOfData`).

## Fuera de alcance
Decidir qué tramos continúan una rama, las tiras del plano y el contacto (079b). Las otras lecturas de `JunctionBranch` (herramienta, imán) no cambian.

## Dependencias
Ninguna sin integrar. Desbloquea la 079b. Puede integrarse sola: nadie usa todavía la continuación. Aun así cambia dos clases de planos de hoy:
- **De `overlap` a construible:** una unión compuesta de caminos pegados, uno de ellos con quiebros hasta otra unión. La rama acaba hoy en el primer punto del trazo (`AxisBranch.Of`) y `JoinFarEnds` la emparejaba con una longitud falsa (punto 6 de los arreglos).
- **De construible a `overlap`:** dos caminos pegados de los que uno acaba en otra unión y el otro la atraviesa sin unirse (TD-442, segunda pasada de la previa).
- **De construible a `overlap`:** un tramo entre dos uniones más corto que la suma de sus dos cortes, salvo que un extremo sea una esquina y nadie vaya pegado al tramo (tercera pasada).

## Evidencias
**Fallo inicial** (2026-12-25, con la firma `JunctionBranch.Continuation` sin efecto): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~JunctionContinuedBranchTests" -m:1`. Fallan 5 casos por su aserción:
- `Build_CornerLongerThanTheFirstLine_FitsTheContinuedBranch` (90° y 35°), `Build_CutPastTheArc_FollowsTheContinuedAxis` y `Build_DoesNotDependOnTheOrderOfTheBranches`: `Assert.NotNull() Failure: Value is null`.
- `Build_StretchThatEndsWhereItStarts_Throws`: `Assert.Throws() Failure: No exception was thrown`.

Las guardas (CA-4) y el caso en contra (CA-5) pasan ya con el código anterior, como corresponde; el hash de `Build_WithoutContinuation_GivesTheVerticesOfBeforeTheStory` se tomó en esa misma ejecución.
**Verde final** (2026-12-25): build sin warnings, `dotnet format --verify-no-changes` limpio en los archivos cambiados y `comprobar-premisas.ps1` sin hallazgos.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 11.962 pasan, 0 fallan, 1 omitido (ya lo estaba).
- `dotnet test tests/Simulation.Tests`, lentas de `Geometry` y `Roads`: 32 pasan, 0 fallan.
- SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, igual que la referencia del 2026-12-25.

**Deuda pagada** (commit `refactor` aparte): TD-213 y TD-247 en lo que toca a `JunctionBuilder.cs` (`BranchAxis` a su archivo, `Between` partido).

**Decisiones propias**
- Donde una recta se junta con un arco, los bordes siguen la dirección de la recta. Con la media de las dos cuerdas, como en los demás vértices, se torcía toda la recta anterior y CA-4 fallaba.
- La continuación es `JunctionBranch.Continuation`, una lista de `JunctionStretch(End, SagittaMm)`. Dos ramas con listas distintas de igual contenido no son iguales con `==`; nadie las compara.
- Un tramo que acaba donde empieza lanza `ArgumentException`, como ya hacía una rama que acaba en su nodo (`Build_StretchThatEndsWhereItStarts_Throws`).

## Revisión de código
Autorrevisión de la sesión (2026-12-25); falta la revisión independiente previa a la integración. Sin Godot, azar ni valores de diseño en el código. Sin defectos abiertos.
- El aviso sobre `SideBySideRoads` e `IsStraight` quedó arreglado aquí (previa de r803, abajo).

**Arreglos de la previa r803** (2026-12-25), cada uno con su test antes, en `JunctionContinuedBranchTests`:
1. Borde compartido: no pasa de la recta inicial de ninguno de los dos caminos (`BranchAxis.StraightLength`); si tendría que pasar, `overlap`. Además, tras el borde la tira saltaba en línea recta hasta el final del camino y se comía la curva: ahora sigue sus vértices, también hacia otra unión. Barrido `Merge_ParallelRoadsOneOfWhichBends_KeepsEachStripOnItsAxis`: 288 casos, cada uno en los dos órdenes de entrada, 72 construidos.
2. CA-4 entre dos rectas: dentro de una recta los bordes van paralelos a ella. Solo giran junto al quiebro, en un ancho por el seno del medio giro (unos 0,1 m con 4 m y 3°), para que el borde interior no se doble. Un corte que caiga ahí no es del todo perpendicular.
3. Tests del primer tramo en arco y de la cadena vista desde sus dos extremos.
4. y 5. En la ficha 079b. El aviso del imán (5) se descarta: `MagnetAnnouncement` no calcula si la plataforma cabe.
6. De paso: dos ramas con el mismo `SegmentId` que no llegan a la otra unión se emparejaban con longitudes falsas y daban `overlap`. Ya no.

**Fallo inicial de los arreglos:** 13 casos por aserción (`Collections differ`, `Value not in range`: 2.015 a 2.136 mm del eje con medio ancho de 2.000, `is not in strip 100`), más 2 del punto 6 (`Assert.NotNull`).
**Verde final de los arreglos** (2026-12-25): rápidas de `TheGrass.sln`, 11.996 pasan, 0 fallan, 1 omitido (ya lo estaba); lentas de `Geometry` y `Roads`, 32 pasan; SimCli, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.
**Deuda:** `SideBySideRoads` a su archivo y `ShareBorder` partido. El resto de TD-213, TD-214 y TD-247, en geometria-compartida 027, 028 y 029.

**Arreglos de la 2.ª pasada de la previa r803** (2026-12-25), con el test antes:
1. Una rama con continuación no funde las dos uniones que une. Si los cortes de sus dos extremos no dejan camino entre ellos, las dos dan `overlap`. Si las dos uniones ya se funden por otro camino, la cadena que las rodea da `overlap`: antes desaparecía del dibujo en silencio. Tests: `Merge_CloseCrossingsJoinedThroughACurve_StayTwoWithTheSameChain`, `Merge_ChainShorterThanBothCuts_OverlapsInBoth`, `Merge_CloseCrossingsJoinedByALine_AreFused` y `Merge_ChainBetweenNodesFusedByAnotherRoad_Overlaps`.
2. Dos caminos pegados de los que uno pasa de largo la unión donde acaba el otro → `overlap`, con curva o sin ella y a los dos lados. Paga TD-442; sobran `Follow` y `Border.Follows`. Tests: `Merge_RoadBesideAnotherThatPassesItsFarJunction_Overlaps`, `Merge_PartnerPastTheFarJunction_Overlaps` y el barrido de 600 casos `Merge_AnyTwoJunctionsSharingAnAbsorbedRoad_NeverDisagree`.
3. «Dependencias» dice ya qué planos cambian.

`[PREGUNTA]` **Una esquina junto a un cruce, sin curva** (ya pasaba antes de esta rama; no se cambia). El plano de `RoadPlanEndGroupTests.Ends_WhoseFootLiesOnASectionOfTheirOwnGroup_DoNotCutItShort` (074) tiene una T de 1,5 m y una esquina a 2,8 m. Los cortes miden 2.750 y 1.700 mm: las plataformas se pisan 1,65 m y el plano sale construible. Extender ahí el `overlap` hace fallar ese test aprobado, así que la esquina se deja pasar (salvo en una cadena o con otro camino pegado al tramo). Decidir: aceptarlo, `overlap` o fundir la esquina con el cruce.

**Fallo inicial de la 2.ª pasada:** 10 casos por aserción: `Expected: 2, Actual: 1` uniones (4), y `Assert.Null() Failure: Value is not null` en las piezas (6: la cadena que rodea, 2 de los 4 casos con curva tras la unión, los 2 en recta y el barrido). Los otros 2 casos con curva daban ya `overlap`.
**Verde final de la 2.ª pasada:** (2026-12-25) build sin warnings, formato limpio y `comprobar-premisas.ps1` sin hallazgos. Rápidas de `TheGrass.sln`: 12.004 pasan, 0 fallan, 1 omitido (ya lo estaba). Lentas de `Geometry` y `Roads`: 32 pasan, 0 fallan. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

**Arreglos de la 3.ª pasada de la previa r803** (2026-12-25), con el test antes:
1. Sin sitio para los dos cortes, las dos uniones dan `overlap`, también en una recta. El cálculo de la revisión se confirma con un test: la unión lejana no se funde y las plataformas se pisan. Formas de la clase:
   - dos cruces, con el vecino largo, corto, igual o unido a la otra unión, y en espejo → `overlap`;
   - una esquina con otro camino pegado al tramo → `overlap`: el vecino entraba en la plataforma de la esquina (no estaba en la previa);
   - una cadena con curvas → `overlap`, como ya hacía;
   - una esquina sin nadie pegado → pasa, como en la 074 (la `[PREGUNTA]` de arriba).

   Tests: `Merge_LineBetweenCrossingsShorterThanBothCuts_OverlapsInBoth` y `Merge_BendCloserThanBothCutsBesideAnotherRoad_OverlapsInBoth`. `NeverDisagree` prueba ahora `Skew` de 35° a 145°, tramos desde 6 m y esquinas: sortea 600 escaleras y deduce lo esperado de los cortes que cada unión tiene sola. Salta las que se funden o no se dibujan ni solas. Con esto TD-442 queda pagada.
2. Ficha 079b: cadena que vuelve a la misma unión, con CA-13 a CA-16. Sus dos premisas de geometría están probadas: `Merge_ChainBackToItsOwnCrossing_NeedsANameForEachEnd` y `Merge_LongWayRoundBetweenFusedNodesWithANameForEachEnd_IsBuilt`.
3. Fichas geometria-compartida 027 y 029 y 079b, al día con `main`.

**Fallo inicial de la 3.ª pasada:** 9 casos por aserción, `Assert.Null() Failure: Value is not null` en las piezas de las dos uniones: 6 entre cruces, 2 con esquina y el barrido (32 de 600 escaleras). Los 2 tests de la 079b pasan ya sin cambios: son guardas.
**Verde final de la 3.ª pasada:** (2026-12-25, con `main` fusionado) build sin warnings, formato limpio en los archivos cambiados, `comprobar-premisas.ps1` sin hallazgos. Rápidas: 12.079 pasan (9.612 de Simulation y 2.467 de Presentation, en dos llamadas), 0 fallan, 1 omitido (ya lo estaba). Lentas de `Geometry` y `Roads`: 32 pasan, 0 fallan. SimCli Release, semilla 1, día 1 12:00: `85950f9b58720786`, sin cambios.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
