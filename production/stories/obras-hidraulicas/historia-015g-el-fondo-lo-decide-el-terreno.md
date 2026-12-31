# Historia 015g: El fondo de la acequia lo decide el terreno

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: En curso
> **Capa**: Presentación (y la vista previa de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1263-015g
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1240: creada)

## Contexto
**Origen**: decisión del usuario del 2026-12-31 (`production/informes/sentido-del-agua-2026-12-31.md`): «la dirección del agua la da el propio agua, irá donde haya hueco».
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 y F1; `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 y E2.
**Pruebas**: CA-04, CA-56 y CA-69 de obras (lo que no es «a nivel»); CE-16 (ídem).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2 y su nota del 2026-12-31 «el lado alto lo decide el terreno»; ADR-0016 (aprobado), D3 y D5.
**Ensamblados**: Simulation (vista previa) y Presentation (comentarios) · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `296ddfb49`)
- `DitchBed.Resolve` recorre las caras desde la primera y nunca sube; la toma solo puede ser la de la cara 0 (`BuildDitchHandler.cs`, `CanBeResolved`). Nada de eso cambia.
- `DitchPlanEvaluator` manda el trazo en el sentido dibujado (`Surveyed`). `DitchSurveyResult.FirstGround` solo dice el terreno de la primera cara; falta el de la última.
- `StretchOf` da la toma elegida a la primera acequia dibujada cuando el trazo cruza un hueco.
- `Stroke` no tiene inversa. `PlanStroke.Reversed` sí, pero es de Presentation.

## Criterios de aceptación
- [ ] Test antes (aserción que falla: la primera solera de un trazo dibujado cuesta arriba es la del lado bajo): con orillas a 10,00 y 10,50 y hondo 0,5, dibujado en cualquiera de los dos sentidos, el fondo va de 10,00 en el lado alto a 9,50 en el bajo y el comando empieza por el lado alto.
- [ ] **A→B igual que B→A** (CA-69): mismas caras, soleras, volumen y comando, con rectas, arcos y puntas recortadas en una boca. Las bocas de cada punta van con ella al dar la vuelta.
- [ ] El lado alto se compara con el terreno de la cara de cada punta; en una boca, con el de la orilla.
- [ ] **Empate:** parte de la punta que menos excava y, si empatan, de la celda de menor índice. Test con una hondonada más cerca de una punta que de otra.
- [ ] **Toma y pendiente** parten del lado alto (CA-56), dibujado en cualquier sentido.
- [ ] En un trazo que cruza un hueco, la toma ajustada vale solo para la acequia que tiene la punta alta del trazo; la otra toma a su hondo. Cada acequia busca su propio lado alto.
- [ ] Reabrir un trazo por cualquiera de sus puntas y terminarlo igual no cambia la acequia.
- [ ] El manejador acepta el comando, y uno que llegue en el otro sentido (de un mod, o ya en cola) se aplica como hoy.
- [ ] El test `Confirm_SendsOneCommandForThePlan_InTheDirectionDrawn` (015) se cambia y se renombra: el comando va desde el lado alto.
- [ ] Un problema sigue señalando el trazo dibujado que falla (`Source`).

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Preview/DitchPlanEvaluator.cs (257 líneas hoy: si la vuelta del trazo no cabe limpia, a un archivo propio en `Preview/`, y serían 5)
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs (que el resultado diga el terreno por el que corre cada cara, no solo el de la primera; lo usan también la 015h y la 015i)
- src/Presentation/Tools/PlanStroke.cs (comentario de `StrokeBed`: «first face»)
- src/Presentation/Tools/DitchOptions.cs (comentario de `IntakeDepth`)

Tests: `tests/Simulation.Tests/Preview/DitchPlanEvaluatorTests*.cs` y `tests/Presentation.Tests/Tools/DitchPlanControllerTests.cs`.

## Fuera de alcance
- «A nivel» (015h), continuar una acequia construida (015i) y el corte (015e).
- El agua en los dos sentidos (CA-70): es de tests con agua, en la 031 o detrás de ella.
- Lo ya construido: no se recalcula.

## Riesgos
- Los largos de cara se reparten con `⌊T·k/n⌋` desde el principio del trazo, y abrir un arco cerrado o recortar en la orilla también miran desde el principio. Para que A→B y B→A den lo mismo al milímetro, el trazo se orienta antes de esos pasos, no después.
- El lado alto de cada acequia solo se sabe **después** de recortar, y en un trazo que cruza un hueco puede no ser el mismo en todas. Son dos pasos: primero, un sentido fijo para el trazo entero que no dependa del dibujo (por ejemplo, desde la punta de menor índice), y con él se abren los arcos y se recorta; después, cada acequia se da la vuelta si su lado alto es el otro.
- `Levels`, `Segment` y `Place` pasan a contarse desde el lado alto, no desde donde se empezó a dibujar. Hoy no los lee nadie de Presentation; la 016b sí lo hará. Se dice en el comentario de `DitchTracePreview`.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
El estado, el guardado y el formato del comando no cambian. Toca `src/Simulation`: hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 015 (integrada).
- **Espera a que se integre `sesion/r1238-031-032`**: tiene reclamado `src/Simulation/HydraulicWorks/*`.
- Desbloquea: 015h, 015i, 015e y 016g.
- En serie con: las que toquen `DitchPlanEvaluator.cs`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests"` (12 fallan, 91 pasan) y `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchPlanControllerTests"` (3 fallan, 47 pasan), con las aserciones de la historia:

```
Evaluate_DrawnEitherWayOnASlope_TheBedFallsFromTheHighSide(isBackwards: False)
  Expected: Tuple (100000, 95000)   Actual: Tuple (95000, 95000)
Evaluate_OnTheFlat_StartsAtTheCellOfTheLowerIndex(isBackwards: True)
  Expected: 1000   Actual: 17000
Evaluate_DrawnFromAToBOrFromBToA_IsTheSameDitch (ALine, AnArc, AnArcUnderTheRadius, IntoTheWater, AcrossAHole)
  Assert.Equal() Failure: Collections differ
Evaluate_CrossingAHole_GivesTheIntakeToTheHighEndAndEachDitchItsHighSide(isBackwards: False)
  Expected: [0, 1]   Actual: [1, 0]
AReopenedStroke_IsSentAsItIsSeen(end: Start)
  Expected: Tuple (30000, 50000)   Actual: Tuple (50000, 30000)
```
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.
