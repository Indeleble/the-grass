# Historia 041: El trazo se recorta en la boca y se parte al cruzar un hueco

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1202-bocas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1202: regla del hueco simplificada por el usuario, tras el repaso r1211; antes, arreglos de r1207, r1208 y r1210); 2026-12-30 (r1202: implementada); antes, 2026-12-29 (r1141: el recorte no cambia con el desagüe de los extremos; r1137: creada)

## Contexto
**Origen**: respuesta 6 del usuario (2026-12-29): si el trazo cruza una zanja, quedan dos acequias. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 (boca) y caso límite del trazo que atraviesa un río; `agua/obras-hidraulicas` (aprobada), regla 3.
**Pruebas**: CA-50 y CA-52.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0020 (aprobado), D2 y nota del 2026-12-29; ADR-0010 y ADR-0011 (aprobados), captura.
**Ensamblados**: Simulation (Preview), Presentation y Game · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código)
- Las zanjas excavadas con forma se publican en `PublishedEarthworks.Excavations`. El cauce **no se publica**: solo está en `InitialTerrain.StaticWater` (cauce, ramblas, meandros y charca), que sale de la semilla. `ValleyTools.cs` crea el `CaptureBuilder` y puede pasárselo.

## Criterios de aceptación
- [x] `DitchMouths` recibe la cadena de celdas y las celdas de hueco, y devuelve los tramos de tierra con sus bocas. Test antes (aserción que falla: una cadena que acaba con 3 celdas dentro de una zanja conserva 3 caras (la de la orilla y 2 interiores) y se espera 1). *Test:* `DitchMouthsTests.Split_GivesTheStretchesOfLandWithTheirMouths`.
- [ ] Empieza dentro: se corta en la celda del hueco pegada a la orilla y `OpensAtStart` es verdadero. Acaba dentro: igual, con `OpensAtEnd`. *Test:* `Evaluate_StartingInTheWater_…`, `Evaluate_EndingInTheWater_…`. **Parcial con la regla nueva:** se corta siempre, pero solo hay boca (`OpensAt…`) si el hueco queda más bajo que la orilla; si no, el manejador la rechazaría (`Evaluate_AcrossAHollowOnAHillside_…`; ver Decisiones propias).
- [x] Cruza un hueco: dos acequias en el mismo plano, sin ninguna cara dentro. Cruza dos huecos: tres. La toma ajustada solo vale para la primera. *Test:* `Evaluate_CrossingAHole_…`, `Evaluate_CrossingTwoHoles_…`.
- [x] Un trazo entero dentro de un hueco no deja caras y se descarta sin preguntar (caso límite de la extensión). *Test:* `Evaluate_WhollyInAHole_IsDiscarded`.
- [x] La parte recortada conserva el trazo original: una recta sigue recta y un arco sigue siendo el mismo arco, más corto. El largo de cada acequia es el de su parte: ± 1 mm en rectas y hasta 1 cm de error en arcos (usuario, 2026-12-31). *Test:* `AssertStretch` (extremos ± 1 mm), `Evaluate_AnArcCrossingAHole_KeepsItsCircle`, `Evaluate_AnyCutArc_IsAsLongAsItsPartOfTheCircle` (la curva y sus cuerdas).
- [x] Una hondonada natural, una explanada, un bancal y un camino **no** son huecos **para recortar o partir el trazo**: la acequia corre por ellos. Una rama que nace de otra acequia tampoco. *Test:* `Evaluate_AcrossANaturalHollow_…`, `Evaluate_OverWhatWasDug_…`, `Evaluate_ABranchFromAnotherDitch_IsNotCut`.
- [ ] Un hueco es una celda del cauce, de una rambla o de la charca, o de una zanja excavada con forma, **si está más baja que su vecina de tierra** `[PREGUNTA: aplicada la recomendada: si el jugador rellena el cauce, esa celda deja de ser hueco]`. Para **desaguar** es otra regla: cuenta cualquier terreno más bajo que toque el extremo, explanadas y bancales incluidos, y la aplica el agua, no el trazo ([046](historia-046-la-acequia-desagua-en-terreno-mas-bajo.md); usuario, 2026-12-29). **No se cumple a la letra:** la regla del usuario del 2026-12-31 ya no mira la altura; una celda de agua o de zanja es hueco hasta que se rellena, aunque no quede más baja, y con cualquier relleno es terreno. Texto propuesto: «…o de una zanja excavada con forma, **mientras no se rellene**». *Test de la regla nueva:* `Evaluate_AnyHollow_IsAHoleUntilItIsFilled`.
- [x] De ida: evaluar → comando → manejar sobre el mismo mundo, sin rechazo, en los casos anteriores. *Test:* los `world.Send(…)` de `DitchPlanEvaluatorTests.Mouths.cs`.
- [x] La captura se pide una vez: tras 10 cambios del cursor sobre el mismo mundo, un contador da 1 cálculo del cauce. *Test:* `CaptureBuilderTests.Build_AfterTenMovesOfTheCursor_AsksForTheWaterOnce`.

## Archivos
Producción: 8 (la ficha preveía 5; `GameSession.cs` para dar el cauce y, para no pasar de 300 líneas por archivo, `DitchCutPath.cs` y `DitchHoles.cs`). `[PREGUNTA: aplicada la recomendada: aceptar el octavo archivo, que solo separa código de la propia historia]`
- src/Simulation/Preview/DitchMouths.cs (nuevo)
- src/Simulation/Preview/DitchCutPath.cs (nuevo; la geometría del corte)
- src/Simulation/Preview/DitchHoles.cs (nuevo; qué celdas son hueco; 63 líneas, antes 264)
- src/Simulation/Preview/DitchPlanEvaluator.cs
- src/Simulation/Preview/WorldCapture.cs
- src/Presentation/Tools/CaptureBuilder.cs
- src/Game/Valley/ValleyTools.cs
- src/Simulation/Session/GameSession.cs

Tests: `Preview/DitchMouthsTests.cs`, `Preview/DitchPlanEvaluatorTests.Mouths.cs`, `Preview/DitchPlanEvaluatorTests.Cuts.cs`, `Preview/DitchPlanEvaluatorTests.Holes.cs` (nuevos), `DitchPlanEvaluatorTests.cs` y
`tests/Presentation.Tests/Tools/CaptureBuilderTests.cs`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` El corte queda 1 mm dentro de la celda del hueco: en la orilla exacta el trazo
  no llegaría a cruzar la cara de la boca. En una esquina, o si el trazo roza la orilla, se busca hasta 256 mm más
  allá o 12 mm de lado, y vale el más cercano que da el trozo.
- **Qué es hueco** (usuario, 2026-12-31): una celda del agua generada (cauce, ramblas, meandros, charca) sin rellenar, o la que
  excavó una orden de zanja y nada ha rellenado después; lo excavado sobre un relleno anterior sigue siendo zanja. Todo lo
  demás es terreno, también una hondonada sin registrar. No se mira ninguna altura.
- Una zanja o un cauce con **cualquier** relleno en una celda cuenta esa celda como terreno: la acequia corre por ella.
- **Limitación aceptada, para mirarla jugando** (016): si se excava alrededor hasta el fondo de una zanja o del cauce, la
  acequia se sigue partiendo ahí, y un trazo que va entero por sus celdas se descarta como dentro de un hueco.
- `[PREGUNTA: aplicada la recomendada]` Un extremo cortado solo es boca si el hueco queda más bajo que la orilla. Si no (zanja
  en ladera por el lado de abajo, o terreno rebajado hasta el fondo), la acequia acaba en la misma celda sin marca de boca:
  marcada, el manejador rechazaría el plan entero con `ditch_mouth_without_hole`.
- Una esquirla de tierra se descarta como si fuera hueco (usuario, 2026-12-31): el trozo con boca cuyas
  caras no llegan al mínimo (5 mm), o el de menos de 2 m (una celda) que corre pegado a la orilla a menos de 10 mm (la
  tolerancia de las cuerdas) y ningún corte lo da. Uno más largo se rechaza con su motivo. Vale también con una sola boca, si el trazo empieza o acaba a milímetros de la orilla.
- Un trozo que ningún corte reproduce se rechaza con `ditch_faces_mismatch`, y con él el plan: 2 de 250.000 trazos al
  azar, arcos que rodean una celda del hueco por milímetros.
- Un trozo recortado puede tomar una esquina por la otra celda (las cuerdas de un arco más corto no son las mismas);
  empieza y acaba en las mismas celdas y nunca pasa por una de hueco.
- Un arco abierto al radio mínimo marca «ajustada» solo las acequias que lo contienen.
- El largo de un arco puede desviarse hasta 1 cm (usuario, 2026-12-31). Se comprueba en unos 1.100 trozos de arco al azar, en la curva y en las
  cuerdas, que son las que usa el agua (ADR-0020 D2). En la muestra mayor de r1210 (8.984 trozos) el peor fue de 10,9 mm por cuerdas.
- `DitchTracePreview.Source` dice de qué trazo dibujado sale cada acequia (lo necesitará la 016).

## Fuera de alcance
- Alargar el trazo hasta el terreno más bajo, o avisar de que el extremo va a desaguar: ni una cosa ni la otra (decisión del usuario).
- El dibujo del plano ([016](historia-016-trazar-una-acequia-en-el-valle.md)). Un acueducto para pasar sin llenar la zanja: fuera del MVP.

## Deuda
- `comprobar-deuda.ps1 -Archivos`: ninguna abierta en los cinco previstos; las de `GameSession.cs`, en «Revisión de código».

## Qué cambia en el hash, la huella y el soak
Nada: la captura y el evaluador están fuera del hash.

## Dependencias
- Depende de: 014, 040 y 052 (los trozos de un trazo partido van en el mismo comando).
- Desbloquea: 015 y 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con las firmas y sin comportamiento):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchMouthsTests|FullyQualifiedName~DitchPlanEvaluatorTests"` → 15 fallan, 38 pasan.
- `DitchMouthsTests.Split_GivesTheStretchesOfLandWithTheirMouths` (8 casos): `NotImplementedException`.
- `Evaluate_EndingInTheWater_…`: `Assert.Equal() Failure: Collections differ` (sobran las caras 332 y 334).
- `Evaluate_CrossingAHole_…`: `Expected: 2 · Actual: 1`. `Evaluate_WhollyInAHole_IsDiscarded`: `Collection was not empty`.
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~CaptureBuilderTests"`:
`Build_AfterTenMovesOfTheCursor_AsksForTheWaterOnce` → `Expected: 1 · Actual: 0`.
**Verde final** (2026-12-30): `dotnet build` sin avisos y `dotnet format --verify-no-changes` limpio.
- Rápidas, `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3811 pasan; Simulation 12211 pasan y 1
  omitido. Después solo cambiaron comentarios y tests de `Preview`, que se repitieron: 57 pasan.
- Lentas en Release: `Session` 39 pasan; `Tools` (Presentation) 5 pasan.
- **Arreglos de la revisión** (2026-12-31). Rojo: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchPlanEvaluatorTests"`
  → 13 fallan, 50 pasan. `Evaluate_AnyTraceAcrossAnyRiver_…`: 18 de 1.500 arcos con «no ditch for DitchStretch»;
  `Evaluate_ALineAcrossADiagonalRiver_…`: `Assert.DoesNotContain() Failure` (celda de hueco dentro);
  `Evaluate_AlongABedFilledBack_…`: `Assert.Single() Failure: The collection was empty`. Verde: 172 pasan (`Preview` de
  acequias y `BuildDitchTests`); el barrido fijo es de 15.000 trazos y se pasó una vez con 250.000.
- **Arreglos del repaso r1208** (2026-12-31). Rojo, mismo filtro: 6 fallan, 66 pasan.
  `Evaluate_ALongTraceAlongAShore_…`: `Assert.Single() Failure: The collection was empty`;
  `Evaluate_AnyTraceAlongAShore_…`: «0 of 1»; `Evaluate_AcrossATrenchDugInFilledGround_…` y otros tres cruces (vuelta a
  excavar; zanja y cauce a medio rellenar con salida): una acequia sin bocas y se esperan dos. Aparte,
  `Evaluate_AnyCutArc_…`: 92 de 1.104 arcos fuera de ± 2 mm. Verde: `Preview` de acequias y `BuildDitchTests`, 180 pasan.
  Rápidas: Presentation 3811 pasan; Simulation 12240 pasan y 1 omitido.
- **Arreglos del repaso r1210** (2026-12-31). Rojo, mismo filtro: 10 fallan, 78 pasan. Hallazgo 9,
  `Evaluate_AcrossAHollowFilledHalfwayAndWiderThanLong_…`: `Assert.Equal() Failure: Collections differ` (una acequia sin
  bocas). Hallazgo 10, `Evaluate_AlongAHollowWithTheGroundDugAround_…`: `Assert.Null() Failure`, «0 ditches». Barrido de
  la clase: `Evaluate_AnyHollow_…`, 129 fallos en zanjas y 129 en cauces (504 huecos: ancho, largo, relleno, salida y
  terreno excavado; a través, hacia dentro y a lo largo); `Evaluate_AcrossATrenchAtAnyAngle_…`, 180 de 345. Verde:
  `Preview` de acequias y `BuildDitchTests`, sin fallos; el barrido a cualquier ángulo se pasó una vez con 36.000
  zanjas, sin fallos. Rápidas: Presentation 3811 pasan; Simulation 12259 pasan y 1 omitido.
- **Regla simplificada** (2026-12-31, tras r1211). Rojo: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchMouthsTests|FullyQualifiedName~DitchPlanEvaluatorTests"`
  → 11 fallan, 81 pasan. Hallazgo 11, `Evaluate_AHollowWithTheGroundDugAround_…`: `Assert.Empty() Failure: Collection was
  not empty`; el trazo a lo largo daba 1 acequia o 0 según se publicara la obra de alrededor. Hallazgo 12,
  `Evaluate_AlongABendOfTheBedFilledOverOneBank_…`: `Assert.Null() Failure`, «0 ditches». `Evaluate_AnyHollow_…`: 480 fallos
  en cada clase. Verde: mismo filtro, 90 pasan. Rápidas: Presentation 3811 pasan; Simulation 12245 pasan y 1 omitido.
  Tests de la regla antigua: 9 borrados (orillas, ejes, ángulos, zonas niveladas, hoyo junto al río, cauce a medio rellenar a lo
  largo y relleno que sale de la captura: no queda código que los distinga) y 5 reescritos en 4 (a medio rellenar es
  terreno; excavado alrededor sigue siendo hueco; el barrido de huecos; hondonada natural), más el caso `f` de `Split_…`.
- Hash con río y SimCli: no se pasan; el evaluador y la captura están fuera del hash y `GameSession` solo gana una lectura.

## Revisión de código
**Revisión independiente** (r1207, 2026-12-31): CON DEFECTOS, 5 hallazgos y 1 deuda; los cinco arreglados en la rama.
**Repaso** (r1208, 2026-12-31): CON DEFECTOS, hallazgos 6, 7 y 8; arreglados en la rama.
**Segundo repaso** (r1210, 2026-12-31): 6, 7 y 8 cerrados; hallazgos 9 y 10, arreglados en la rama.
**Tercer repaso** (r1211, 2026-12-31): 9 y 10 cerrados; hallazgos 11 y 12. El usuario decide no parchear más y simplificar la
regla: el 12 queda resuelto (lo rellenado es terreno) y el 11, por decisión (el terreno de alrededor ya no cuenta, se publique o no).
**Pendiente**: el repaso de la regla nueva. Deudas EXACTAS en `GameSession.cs`: TD-437 y TD-445, las dos con historia y
bloqueadas por una decisión del usuario; ninguna de carpeta cumple su disparador.
Qué mirar: `DitchHoles.Contains`, los extremos cortados sin boca (`StretchOf`), las esquirlas de una sola boca y el
trozo que se rechaza con `ditch_faces_mismatch`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
