# Historia 099: Cada trazo del plano de terreno lleva su ancho y su profundidad (el puerto)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Núcleo (Simulation) y Presentación (solo para seguir compilando)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r928)
> **Rama**: `sesion/r928-099`

## Decisión tomada (usuario, 2026-12-24)
Cambiar el ancho o la profundidad solo afecta a lo que se dibuje a partir de ahí (regla 6). Cierra la `[PREGUNTA]` de la 088b (`historia-088b-...md:77`). Parte 1 de 3: el plano admite un valor por trazo; la 100 hace que la herramienta los guarde y corte el trazo en curso cuando cambia la opción («solo lo nuevo»), y la 100b los usa en la consulta, el comando y el dibujo.

## Unidad: el trazo, no el segmento (decidido aquí, según la especificación)
- Regla 18: el modo lineal es «una polilínea con ancho»; regla 19: «una profundidad relativa al terreno del primer vértice [del trazo] y una pendiente de fondo desde él». Ancho y profundidad son atributos de la polilínea entera.
- Regla 6: lo ya dibujado se cambia seleccionándolo (regla 15), y lo que se selecciona es un trazo.
- El evaluador ya da una parte por trazo y fija el fondo en el primer punto de cada trazo (`TrenchPlan.Dig`).
- Por segmento, el fondo tendría un escalón a mitad de trazo sin que la regla 19 diga desde qué terreno se mide. `[PREGUNTA: aplicada la recomendada: unidad = trazo. Alternativa: por segmento, que pediría definir el fondo de cada tramo en la regla 19]`
- Cambiar el valor a mitad de una zanja no contradice esto: la herramienta termina el trazo en su último punto y empieza otro desde ahí (100), así que cada trazo sigue teniendo un solo ancho y una sola profundidad. Dos trazos que comparten un extremo son aquí dos trazos cualesquiera (CA-H099-3); el fondo en esa unión lo fija la 100b.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 18 y 19.
**Requisitos**: TR-trazado-003 (el plano que evalúa el dueño), TR-trazado-008.
**ADR**: ADR-0016 (aprobado), D7 y D8.
**Ensamblados**: Simulation y Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `TerraformingPlan` (`TerraformingPlan.cs:37-44`): `Strokes` es una lista de polilíneas y `WidthMm` y `Level` son del plano entero; su igualdad y su hash los cuentan una vez.
- `TrenchPlan.Dig` (`TerraformingPlanEvaluator.cs:196-225`) lee `plan.WidthMm` y `plan.Level` para todos los trazos; donde dos se encuentran, el fondo más bajo.
- **Comando, códec, validación y huella no llevan ancho ni profundidad**: `CommandOf` (`:84-88`) manda las celdas ya resueltas con su cota (`TargetCell`), y `WorkOrderFingerprint` se calcula sobre el encargo. No cambian ni cambia la versión del comando.
- Construyen el plano: `TerrainPlanController.Assemble` (`:150-157`) y `TrenchSight.PlanOf` (`:114-116`); leen `plan.WidthMm`: `TrenchMarks.cs:56` y `:72`.

## Criterios de aceptación
- [x] CA-H099-1 (`TerraformingPlanTests`): `TerraformingPlan.Strokes` es una lista de `TerraformingStroke(Points, WidthMm, Level)` y el plano ya no tiene `WidthMm` ni `Level` propios. Dos planos iguales salvo el ancho o la profundidad de un trazo no son iguales y su hash difiere; iguales trazo a trazo, sí (igualdad por elemento y hash estable, sin `System.HashCode`). Test antes que el cambio (firmas que compilen primero; aserción que falla: los dos planos son distintos).
- [x] CA-H099-2 (`TerraformingPlanEvaluatorTests`): un plano con dos trazos, de 2 m y 1 m de hondo el primero y 4 m y 2 m el segundo, excava para cada uno las celdas de su banda con su fondo (terreno del primer punto del trazo menos su profundidad). Aserción que falla: las celdas del segundo trazo son las de 4 m.
- [x] CA-H099-3: donde las bandas de dos trazos de distinta profundidad comparten celda, queda el fondo más bajo, una sola vez (regla de hoy). «Tramo sin excavar» y «no cambia nada» se calculan por trazo con su propio ancho y profundidad; un trazo de ancho 0 no cambia nada y no afecta a los demás.
- [x] CA-H099-4: un plano con todos los trazos del mismo ancho y profundidad da la misma evaluación, el mismo comando y la misma huella que hoy (los tests existentes del evaluador, de `SessionTerrainPlanningTests` y de `TrenchFromTheRiverTests` pasan solo adaptando la construcción del plano).
- [x] CA-H099-5: la herramienta se comporta como hoy: `Assemble` y `PlanOf` dan a todos los trazos el ancho y la profundidad actuales (lo cambia la 100b). Los tests de `Presentation.Tests` pasan sin cambiar aserciones.

## Archivos
Producción: 5 (≤ 5), contados contra `9c472de5` y recontados al empezar contra `3b70df20b`: los mismos.
- src/Simulation/World/Terraforming/TerraformingPlan.cs (`TerraformingStroke`; igualdad y hash)
- src/Simulation/World/Terraforming/TerraformingPlanEvaluator.cs (`Dig` por trazo)
- src/Presentation/Tools/TerrainPlanController.cs (`Assemble`)
- src/Presentation/Tools/TrenchSight.cs (`PlanOf`)
- src/Presentation/Tools/TrenchMarks.cs (el ancho de cada trazo)
Tests: `TerraformingPlanTests.cs`, `TerraformingPlanEvaluatorTests.cs`, `TrenchFromTheRiverTests.cs`, `CaptureTerraformingReaderTests.cs`, `SessionTerrainPlanningTests.cs`, `TerrainPlanControllerHarness.cs`, `TrenchMarksTests.cs`, `CancelTrenchFromTheRiverTests.cs` (posterior a la ficha) y `ArchitectureTests.cs` (`TerraformingStroke` en la lista de lo que `Presentation` puede leer).

## Fuera de alcance
- Que la herramienta guarde el valor de cada trazo y corte el trazo en curso: historia 100. Que los use: 100b.
- Borde por trazo: quien añada esa opción la pone en `TerraformingStroke`; se avisa en el informe.
- Seleccionar un trazo y cambiarle el ancho (regla 15 en terreno): sin historia aún; lo propone la principal en la épica.

## Dependencias
Depende de: 088c (integrada), 093 y 093b (integradas). Tras la **098** (`TrenchMarks.cs`).
**Antes de 089a** (añade una rama al evaluador que lee `Level` y los campos del plano: mejor sobre la forma nueva; si va antes, esta historia recuenta sus archivos al empezar). En serie con 096, 088e y 092 (`TerrainPlanController.cs`) y con 096 (`TrenchSight.cs`). No toca `TerrainToolNode.cs`: compatible con 097 y 088e2.
Desbloquea: 100b (la 100 no depende de esta: puede ir en paralelo).
Repaso r788 contra `af97825f` (leído, sin ejecutar): el plano sigue con un solo ancho y profundidad (`TerraformingPlan.cs:37-44`) y los archivos de `src/` que lo construyen o leen son esos cinco. `TerrainPlanController.cs` lo reclama `r774-herramientas-105-104`, sin integrar: **esperar a integrarla**; además `StartOf` (`:399-400`) pasa a leer los puntos del trazo (mismo archivo).

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: `TerraformingPlan` no entra en el estado ni en el guardado; el comando y la huella llevan celdas. Basta el punto del día 1 12:00 y los tests lentos de `World/Terraforming`, `Preview` y `Session`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio.
**Fallo inicial** (con la forma nueva ya compilando y todos los trazos leyendo todavía el valor del primero): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TerraformingPlan"`, 8 fallan y 42 pasan; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TrenchMarks"`, 2 fallan y 25 pasan.
- CA-H099-1, `Equals_PlansThatDifferInTheWidthOrTheLevelOfOneStroke_AreNotEqualNorIsTheirHash` (2 casos): `Assert.NotEqual() Failure: Values are equal`.
- CA-H099-2, `CommandOf_TwoStrokesOfDifferentSize_DigsTheBandOfEachToItsOwnBottom`: `Assert.Equal() Failure: Collections differ` (el segundo trazo sale de 2 m y a 1 m: cota 1025000 en vez de 1015000).
- CA-H099-3, `CommandOf_StrokesOfDifferentDepthThatCross_KeepTheLowestBottomOnce` (2 casos): `Collections differ`; `Evaluate_TwoStrokesAcrossAHollow_WarnsOnlyOfTheOneThatDoesNotReachIt`: `Assert.Single() Failure: The collection was empty`; `Evaluate_AStrokeWithoutWidthOrDepth_ChangesNothingAndLeavesTheOtherAsItWas` (2 casos): esperado `[NotBuildable, Buildable]`, sale `[NotBuildable, NotBuildable]`.
- Dibujo, `TwoStrokesOfDifferentWidth_AreEachTheBandOfItsOwn` y `TheGhost_IsAsWideAsTheLastStroke`: `Collections differ` (banda de 2 m en vez de 4 m).
**Verde final** (2026-12-27): build sin warnings y `dotnet format --verify-no-changes` limpio.
- Rápidas (`Category!=Slow`, Debug): Simulation 10703 pasan, 0 fallan, 1 omitida; Presentation 2834 pasan, 0 fallan.
- Lentas en Release: `World.Terraforming`, `Preview` y `Session`, 35 pasan; `Tools` de Presentation, 4 pasan.
- Hash con río, `SimCli --seed 1 --days 1`: día 1 12:00 `1622e6deff71784a`, igual que la referencia. Se paró ahí, sin llegar a las 24:00.
- CA-H099-4 y 5: los tests anteriores pasan cambiando solo cómo construyen el plano. `ArchitectureTests` suma `TerraformingStroke` a lo que `Presentation` puede leer.

**Decisiones propias**: `TerraformingStroke` es un `readonly record struct`; el dibujo (`TrenchMarks`) y el fantasma usan ya el ancho de su trazo, con su test.
**Deuda**: ninguna EXACTA; TD-479, TD-503 y TD-511 (misma carpeta) siguen sin cumplir su disparador.

## Revisión de código
Revisión independiente (`previa-r928-099.md`, sesión r931, 2026-12-27, sobre `450464755`..`110b4f2e4`): **CON DEFECTOS**, 1 hallazgo, deuda solucionable pendiente 0. Comportamiento correcto y sin choque con la 100.
- m1 (menor): la clase auxiliar de `TerraformingPlan.cs` se llamaba `StableHash`, como la de la ADR-0005. Arreglado por la vía corta: ahora es `PlanHash` (`25b879eae`, sin cambio de comportamiento ni test nuevo). Build y 50 tests de `TerraformingPlan` en verde.

Pendiente: repaso corto del diff para que `previa-r928-099.md` diga `APROBADA` y `Hallazgos abiertos: 0`.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Hash igual: punto del día 1 12:00.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
