# Historia 079b-3: La rama de una unión sigue más allá de su primera recta o arco

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada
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

## Archivos (3)
- `src/Simulation/Geometry/JunctionPieces.cs`
- `src/Simulation/Geometry/JunctionBuilder.cs`
- `src/Simulation/Geometry/BranchAxis.cs` (nuevo en el refactor: `BranchAxis` sale de `JunctionBuilder.cs`)

Tests: `tests/Simulation.Tests/Roads/JunctionContinuedBranchTests.cs` (nuevo; en `Roads` por el encargo y porque lee los datos con `RoadRulesOfData`).

## Fuera de alcance
Decidir qué tramos continúan una rama, las tiras del plano y el contacto (079b). Las otras lecturas de `JunctionBranch` (herramienta, imán) no cambian.

## Dependencias
Ninguna sin integrar. Desbloquea la 079b. Puede integrarse sola: sin usuarios, no cambia ningún plano.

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
- **Aviso para la 079b:** `IsStraight` se lee solo de la primera recta, como pide la regla. En una unión compuesta, `SideBySideRoads` trataría como recta entera una rama continuada paralela a otra. Hoy no ocurre, porque nadie crea ramas continuadas; lo recoge CA-H079b-11.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
