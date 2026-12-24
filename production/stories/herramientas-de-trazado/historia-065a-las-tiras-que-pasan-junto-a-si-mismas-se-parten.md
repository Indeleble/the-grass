# Historia 065a: Las tiras que pasan junto a sí mismas se parten

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-24)
> **Rama**: sesion/r516-065a
> **Capa**: Simulación (corte de piezas y razón del evaluador) + Presentación (texto de la razón)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (r516: implementada, evidencias y revisión; arreglos de la previa r520). Antes, 2026-12-20 (r507: entradas sustituidas, detección en el evaluador, archivos recontados. Tras la previa r509, M3: la 065 se parte en 065a, esta, y 065b, la triangulación y su aviso; entra `PlanMarkModel.cs` por `ReasonKeys`)

## Contexto
**Origen**: captura `caminosmal4` (usuario, 2026-12-20): un triángulo de quiebros agudos sale solo con contornos, sin relleno. El diagnóstico está en `production/informes/diagnosticos/diagnostico-triangulo-sin-relleno-2026-12-20.md` (sesión r492, solo lectura; causa probable, no ejecutada).
- `StripRing` (`src/Simulation/Roads/RoadPlanPieces.cs:382-416`) calcula los dos lados de cada cinta sin comprobar que el contorno no se cruce.
- Una cinta solo se parte en los quiebros (`BendsOf`, `:278-287`) y en los nodos, así que un trazo que vuelve a pasar a menos de su ancho de sí mismo, sin cortarse, da un contorno no simple.
- `EarCutter.Cut` (`src/Presentation/Tools/PlanPieceMesh.cs:362-387`) se atasca y devuelve los triángulos que salieron, sin error. Eso lo arregla la **065b**.
- Rompe CA-H038-3 (ningún contorno se cruza consigo mismo; sus tests solo prueban desvíos de 30/45/90/135°) y CA-H040-2 (área de los triángulos = área del polígono).

**Por qué la tira entera (comprobado por r507)**: desde la 039 (`StraightStroke.Round`), cada quiebro de un trazo recto se redondea con un arco de `radio_curva_min_m` = 3 m tangente a los dos tramos. Así, en las esquinas redondeadas no hay `Bend` (`Turns`, `RoadPlanPieces.cs:293`), y el triángulo entero es **una sola tira**. Eso confirma el mecanismo del diagnóstico.
- La consecuencia es que **la U de la versión anterior no sirve**. Con patas a 3 m, dos arcos de 3 m no caben (hacen falta 6 m). Y con patas a 6 m o más, una cinta de 4 m no se solapa: `2·R` = 6 m > ancho de 4 m, como ya anota el diagnóstico en su punto 3. La U se sustituye por un lazo casi cerrado.

**Qué hace**:
- parte la cinta donde su anillo deja de ser simple (en escuadra, como un quiebro sin plataforma);
- el evaluador rechaza el plano con una razón nueva («el camino se solapa consigo mismo», `NotBuildable`), y la marca del plano la muestra con su texto.
- El tercer punto de antes (un corte incompleto de la triangulación se informa en vez de callarse) pasa a la **065b**.

**Por qué se parte la 065** (previa r509, M3, comprobado en el código): la marca del plano convierte cada razón en texto con `ReasonKeys` (`src/Presentation/Tools/PlanMarkModel.cs:41-59`, usado en `:227` con `GetValueOrDefault(reason.Code, UnknownReasonKey)`). Una razón que falte ahí sale como `tools.reason.unknown` («razón desconocida»), aunque tenga su clave en los `.po`: el test de textos `RoadToolInputReasonTextsTests` solo comprueba los `.po`, no el diccionario. Con `PlanMarkModel.cs`, la 065 tenía 6 archivos de producción (tope 5), así que se aplica el partido que ya preveía la ficha: simulación y razón aquí; triangulación y aviso en la 065b.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4.
- **Decisión aplicada** `[PREGUNTA: aplicada la recomendada]`: partir la pieza (se dibuja todo; el solape doble se acepta porque el plano ya es inconstruible), frente a fusionar el solape como una unión de la tira consigo misma (diseño nuevo de ADR-0016 D4: otra épica si el usuario lo pide).
- **Premisa falsa corregida** (r507): la versión anterior decía que el evaluador lo detecta porque `RoadPlanLimits` lee una marca de la pieza. No es posible. `RoadPlanLimits.ReasonsOf` (`RoadPlanLimits.cs:36`) recibe el tramo pedido, el del plano y las reglas, no las piezas, y el evaluador no llama a `RoadPlanPieces` (lo comprueba un Grep de `RoadPlanPieces` en `RoadPlanEvaluator.cs`, que no da nada). `[PREGUNTA: aplicada la recomendada: el evaluador lo detecta por su cuenta. Lo implementado (r516) no extiende PlanOverlaps ni usa Touch: PieceReasons (RoadPlanEvaluator.cs:296-299) da self_overlap con AxisSelfOverlap.Find, la misma prueba que usa el corte de RoadPlanPieces; un test cruza las dos detecciones en piezas sin anillo]`

## Criterios de aceptación
Las entradas en mm, con sección de 4000 de ancho, en modo recto, pasando antes por `StraightStroke.Round` como hace la herramienta.
- **Triángulo** `(0,0)→(8000,-12000)→(16000,-4000)→(1500,-1000)`, el de `caminosmal4`.
  - Ángulos de 78,7° y 56,7°; tangentes de los arcos de 3,67 m y 5,55 m, que caben en patas de 14,4 m, 11,3 m y 14,8 m.
  - Los extremos no se cruzan: (16000,-4000) y (1500,-1000) quedan del mismo lado de la recta del primer tramo, así que la 066 no pone nodo.
  - El final queda a 693 mm del eje del primer tramo (< 2000, la media anchura).
- **Lazo** `(0,0)→(20000,0)→(20000,20000)→(0,20000)→(0,1500)`: tres esquinas de 90° con tangentes de 3 m; el final queda a 1500 mm del primer tramo.

Criterios. Entre paréntesis, el número que tenían en la 065 sin partir; la 067 aún cita «CA-H065-4», que ahora es CA-H065a-4:
- [x] CA-H065a-1 (antes CA-H065-1; `RoadPlanSelfOverlapTests.StripPassingBesideItself_HasSimpleContours`): con las dos entradas, el contorno de cada pieza de `RoadPlanPieces.Of` es simple: ninguna arista de un contorno cruza otra no contigua del mismo contorno.
  - Se hace con la sobrecarga `AssertNoEdgesMeet(pieces, mayOverlap)` que trae la 067 (`RoadPieceChecks.cs:44-58` en r505): mira cada contorno consigo mismo y las parejas que `mayOverlap` no exime. Aquí `mayOverlap` exime las partes de una misma tira, que tras el arreglo se solapan a propósito (decisión aplicada). No se escribe ayudante nuevo (previa r508, m1).
  - Aserción que falla hoy: dos aristas de la misma tira se cruzan.
  - Para fijar la entrada, primero se comprueba en el test que cada entrada da hoy una sola `Strip` sin `Bend`. Si no la da, la premisa es falsa: se para y se anota.
- [x] CA-H065a-2 (antes CA-H065-3; `StripPassingBesideItself_IsRejectedAsOverlappingItself`, `StripThatStaysAwayFromItself_IsOneStripWithoutSelfOverlap`, `EvaluatorAndPieces_AgreeOnWhereAStripOverlapsItself`, `RoadToolInputReasonTextsTests`): el evaluador rechaza las dos entradas con la razón nueva.
  - Constante en `RoadPlanReasons.cs` (nombre provisional `self_overlap`) y clave en `data/locale/{en,es}/tools.po`. `RoadToolInputReasonTextsTests` recoge la constante sola, por reflexión, y comprueba los dos `.po`.
  - Ojo: el triángulo ya se rechaza hoy por `node_spacing`, porque sus extremos están a 1803 mm (< 2 m), y el lazo también (1500 mm). La aserción es que la razón nueva **está** entre las razones, no que el plano se rechace.
  - Cruce de detecciones: con el lazo abierto `(0,0)→(20000,0)→(20000,20000)→(0,20000)→(0,6000)`, cuyo final queda a 6000 mm (> ancho), ni el evaluador da la razón ni `RoadPlanPieces` parte la cinta.
  - Guarda contra falsos positivos (no regresión, previa r508, m2): en un desvío suave los puntos de tangencia del arco de 3 m quedan cerca (a 30°, unos 1,55 m, menos que el ancho), y una prueba `Touch` entre cuerdas no contiguas los marcaría. Los desvíos de 30, 45, 90 y 135° de CA-H038-3 no dan `self_overlap` ni parten la tira, y los casos con anillo de la 067 siguen en verde.
- [x] CA-H065a-3 (nuevo, previa r509, M3; `PlanMarkModelTests.ALoopPassingBesideItself_IsMarkedWithTheTextOfSelfOverlap`): la marca del plano muestra la razón con su texto. En `PlanMarkModelTests`, con el lazo de arriba, la marca de la parte lleva `tools.reason.self_overlap` entre sus textos y **no** `tools.reason.unknown`.
  - Se añade la entrada a `ReasonKeys` (`PlanMarkModel.cs:41-59`); nada más de `PlanMarkModel.cs` cambia.
  - Aserción que falla hoy (con la constante ya creada por CA-H065a-2): la marca lleva `tools.reason.unknown`.
  - `[PREGUNTA: aplicada la recomendada: solo la entrada nueva. Un test que recorra todas las razones del evaluador contra ReasonKeys evitaría que vuelva a pasar, pero exige exponer el diccionario o probar cada código con un plano que lo dé; queda como propuesta para la principal]`
- [x] CA-H065a-4 (antes CA-H065-4; comprobación hecha, **con hallazgo**: ver Evidencias; `DiagonalCrossingALoopTwice_HasAPlatformAtEachCrossing_OrIsRejected`): caso del «ojo» (diagnóstico B): una diagonal que cruza dos veces un lazo a 25-35° da plataforma a toda unión de 3 o más ramas, o el evaluador da la razón de ángulo.
  - Si falla, se anota como hallazgo en la ficha y no se arregla aquí.
  - Lo que ya cubre la 067 (CA-H067-3, unión compuesta sin piezas) no se arregla aquí.
  - Es comprobación, no arreglo: puede pasar desde el primer momento.
- [x] CA-H065a-5 (`SimCli -c Release -- --seed 1 --days 1`: día 1 12:00, paso 360, `b8dd4e089ab7259d`; antes CA-H065-5; no regresión de la semilla 1): hash del día 1 sin cambios (`b8dd4e089ab7259d` el 2026-12-20).
  - Corregido tras la previa r520 (H1a): las piezas del plano no entran en el hash, pero el evaluador decide qué órdenes de construir o editar caminos acepta la simulación (`BuildRoadHandler.cs:34-43`, `EditRoadHandlers.cs:53-63`). Una orden de un camino que pasa junto a sí mismo con los extremos lejos (sin `node_spacing`) se aceptaba y ahora se rechaza con `NotBuildable`, así que cambia el estado de una partida que la emita. El hash del día 1 no cambia solo porque la semilla 1 no emite esa orden.
- La captura del triángulo con relleno (antes CA-H065-6) pasa a la 065b (CA-H065b-2): mientras no se avise del corte incompleto, una captura sin relleno no dice cuál de las dos cosas falla.

## Archivos
Producción: 5 (4 planeados por r507, r508 y r509, más el archivo nuevo del refactor H3 de la previa r520). Datos aparte: `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- src/Simulation/Roads/RoadPlanPieces.cs (corte de cada parte de la tira tras los `Bend`, `:297-314`: parte la cinta)
- src/Simulation/Roads/AxisSelfOverlap.cs (nuevo: la prueba que comparten el corte y el evaluador; movida desde `RoadPlanPieces.cs` en el refactor H3)
- src/Simulation/Roads/RoadPlanEvaluator.cs (`PieceReasons`, `:296-299`: da `SelfOverlap` con `AxisSelfOverlap`; `PlanOverlaps` y `Touch` no cambian)
- src/Simulation/Roads/RoadPlanReasons.cs (la razón nueva)
- src/Presentation/Tools/PlanMarkModel.cs (`ReasonKeys`, `:41-59`: el texto de la razón nueva; entra por M3 de la previa r509)
- Fuera: `RoadPlanLimits.cs` (no ve piezas); `PlanPieceMesh.cs`, `PlanDrawing.cs` y `RoadToolNode.cs` (son de la 065b).

## Fuera de alcance
Informar del corte incompleto de la triangulación y la captura con relleno ([065b](historia-065b-el-corte-incompleto-del-plano-se-avisa.md)); fusionar el solape como unión (otra épica); el imán y los cruces con lo construido (042-046).

## Evidencias
**Exigido**: test xUnit antes que la implementación en CA-H065a-1 a 3, con **Fallo inicial** (la aserción que falla) y **Verde final**. CA-H065a-4 y CA-H065a-5 se anotan como comprobación o no regresión.

**Premisa** (CA-H065a-1, comprobada en el test antes de los contornos): el triángulo y el lazo, redondeados, dan hoy una sola `Strip` de una sección y ninguna `Bend` (las dos primeras aserciones de `StripPassingBesideItself_HasSimpleContours` pasan en rojo). Las entradas se desplazan 100 m en X y Z para que `off_map` no aparezca; la geometría es la de la ficha.

**Fallo inicial** (con la constante `SelfOverlap` ya creada como firma):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanSelfOverlapTests" -m:1` → 4 fallan, 13 pasan:
  - `StripPassingBesideItself_HasSimpleContours(loop)`: `edges Mm2 { X = 100000, Z = 98000 }-Mm2 { X = 100000, Z = 102000 } and Mm2 { X = 102000, Z = 101500 }-Mm2 { X = 98000, Z = 101500 } meet` (dos aristas de la misma tira se cruzan).
  - `StripPassingBesideItself_HasSimpleContours(triangle)`: `edges Mm2 { X = 101664, Z = 101109 }-Mm2 { X = 107601, Z = 92202 } and Mm2 { X = 110081, Z = 95183 }-Mm2 { X = 101095, Z = 97041 } meet`.
  - `StripPassingBesideItself_IsRejectedAsOverlappingItself(triangle|loop)`: `Assert.Contains() Failure: Item not found in set`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelTests|FullyQualifiedName~RoadToolInputReasonTextsTests" -m:1` → 3 fallan:
  - `ALoopPassingBesideItself_IsMarkedWithTheTextOfSelfOverlap`: `Assert.Contains() Failure: Item not found in collection — Collection: ["tools.class.not_buildable", "tools.reason.unknown"]`.
  - `EveryReasonCodeOfTheEvaluator_HasItsOwnKey(self_overlap)`: `Actual: "tools.reason.unknown"`.
  - `RoadToolInputReasonTextsTests.EveryReasonCodeOfTheEvaluator_HasATextInEachLanguage(self_overlap)`.
- Pasan desde el principio, como guardas: los cinco casos sin solape (lazo abierto y desvíos redondeados de 30, 45, 90 y 135°), el cruce de detecciones y CA-H065a-4.

**Verde final** (commit `e90f79b2`):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadPlanSelfOverlapTests" -m:1` → 17 pasan, 0 fallan.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanMarkModelTests|FullyQualifiedName~RoadToolInputReasonTextsTests" -m:1` → 61 pasan.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8913 y Presentation 2028 pasan, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio.
- Lentas de lo tocado (`Category=Slow` en Roads, Content, Session y SimCli, por cambiar `data/locale`) → 441 pasan, 0 fallan.
- `tools/comprobar-premisas.ps1 -Rama sesion/r516-065a`: sin hallazgos.
- CA-H065a-5: `dotnet run --project tools/SimCli -c Release -- --seed 1 --days 1` → `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d`, sin cambios.

**Arreglos de la previa r520** (3 menores):
- H2 (`15843c56`): entrada «P» `(0,-20000)→(0,20000)→(15000,20000)→(15000,5000)→(1500,5000)` en `Overlapping`, más `StripComingBackBesideTheMiddleOfItself_IsRejectedOnlyAsOverlappingItself`, que exige que `self_overlap` sea la **única** razón (extremos a 25 m, sin `node_spacing`). Pasa a la primera, como guarda: `RoadPlanSelfOverlapTests` → 21 pasan, 0 fallan.
- H3 (`e69b13af`, refactor sin cambio de comportamiento): `AxisSelfOverlap` pasa a `src/Simulation/Roads/AxisSelfOverlap.cs`; `RoadPlanPieces.cs` vuelve a 480 líneas. En verde antes (21 de `RoadPlanSelfOverlapTests`) y después (178 de `RoadPlan*`); `dotnet format --verify-no-changes` limpio.
- H1: corregidas en la ficha las tres frases (CA-H065a-5 y revisión, sobre el hash; `[PREGUNTA]` de Contexto y «Archivos»; «no pueden divergir» en Decisiones).
- Verde final tras los arreglos (`e69b13af`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Simulation 8917 y Presentation 2028 pasan, 0 fallan, sin warnings. SimCli `-c Release -- --seed 1 --days 1` → `hash day=1 time=12:00 step=360 total=b8dd4e089ab7259d`, sin cambios.

**CA-H065a-4, hallazgo de la comprobación** (no se arregla aquí): con un lazo `(0,0)→(60000,0)→(60000,20000)→(0,20000)` redondeado y una diagonal a 30° que lo cruza dos veces, ninguna de las dos uniones de cuatro ramas tiene plataforma (salen 7 tiras y una `Bend`) y el evaluador no da `junction_angle`. Lo rechaza con `min_ring` (y `overlap`): los dos cruces forman un anillo de dos nodos, que es el «ojo», y la 067 dibuja las piezas con anillo fuera de toda unión. Así, el «ojo» de `caminosmal4` no puede verse con plataformas en un plano evaluado con este código; si la captura las mostraba, el trazo no era este. Propuesta para la principal: decidir con el usuario si un anillo de dos nodos debe dibujar las plataformas de sus cruces (otra historia).

**Decisiones propias**:
- La prueba compartida es `AxisSelfOverlap` (`AxisSelfOverlap.cs` desde el refactor H3), y la usan el evaluador y el corte. Pero no miran lo mismo (corregido tras la previa r520, H1c): el evaluador mira la pieza entera del plano, sin anillo; el corte mira cada parte tras los `Bend` y también parte caminos construidos (`OfNetwork`), que el evaluador no evalúa. Un solape que salte un `Bend` da `self_overlap` sin corte, lo cual es correcto pero no cumple `isCut ⇔ self_overlap`: el cruce del test vale solo para tiras sin `Bend` ni anillo. Un vértice y una cuerda no contiguos solapan si están a no más del ancho (lo mismo que `Touch`: suma de las dos medias anchuras) y cada uno es el más cercano del eje a su alrededor al otro (la cuerda vecina no queda a más de 1 mm más cerca). Así, los puntos de tangencia de un arco suave no cuentan: la cuerda siguiente siempre está más cerca.
- El corte se hace en el vértice intermedio, por índice, entre los dos sitios, y se repite en cada mitad hasta que ninguna parte solape.
- El evaluador no da `self_overlap` en una pieza con anillo (ya da `min_ring`: vuelve a su nodo o a uno cercano). El corte sí la parte si hace falta, para que se dibuje simple. El cruce de detecciones vale para piezas sin anillo.
- Textos: «The road overlaps itself» y «El camino se solapa consigo mismo». El parámetro de la razón es cero, como en `overlap` dentro del plano.
- CA-H065a-3 se prueba con el lazo y una evaluación hecha a mano, porque `Presentation.Tests` no monta el evaluador. Ya existía `EveryReasonCodeOfTheEvaluator_HasItsOwnKey`, que recorre por reflexión todas las constantes de `RoadPlanReasons` contra `ReasonKeys` y también falló en rojo. La propuesta del `[PREGUNTA]` de CA-H065a-3 ya está cubierta.
- Las entradas del test se desplazan 100 m para que no salga `off_map`.

**Deuda** (`comprobar-deuda.ps1 -Rama`): la única EXACTA es la TD-493 (M, en «Espera», de `RoadPlanEvaluator.cs`), y su disparador (la primera pantalla con el coste del camino) no se ha cumplido. De las CARPETA de `src/Simulation/Roads`, ninguna tiene su disparador cumplido por este cambio.

## Revisión de código
Autorrevisión de la sesión r516 (filtro sin modelo antes: premisas sin hallazgos y batería rápida en verde). Revisión independiente previa: r520 (`previa-r516-065a.md`), CON DEFECTOS con 3 menores (H1 ficha, H2 test de la «P», H3 = m1), arreglados en la rama (ver Evidencias); falta el repaso del revisor.
- Arquitectura y determinismo: todo en `src/Simulation` sin Godot; doble con operaciones básicas y `DetMath.Sqrt`, sin colecciones sin orden. Las piezas del plano no entran en el hash, pero el evaluador sí decide qué órdenes acepta la simulación (ver CA-H065a-5).
- Sin defectos que arreglar. Menores, anotados:
  - m1: `RoadPlanPieces.cs` pasaba de 456 a unas 560 líneas (umbral orientativo: 300). Cerrado por el refactor H3: `AxisSelfOverlap` en su propio archivo; `RoadPlanPieces.cs` queda en 480.
  - m2: `AxisSelfOverlap.Find` es O(n²) en vértices por pieza y por evaluación. Con los arcos de 3 m va bien. En un trazo libre de cientos de vértices conviene medirlo, si la vista previa se nota lenta.
  - m3: el corte también se aplica a `OfNetwork` (caminos construidos). Un camino construido que pase junto a sí mismo, de antes de esta historia, se dibuja ahora partido. Es coherente con el plano.

## Dependencias
- Depende de:
  - 058 (en `main`; mismo `RoadPlanLimits.cs`, que esta no toca, y mismo `PlanMarkModel.cs`, del que solo toca `ReasonKeys`);
  - **066 integrada** (si no, la α se tomaría por «se solapa consigo mismo» en vez de hacer nodo);
  - **067 integrada** (comparten `RoadPlanPieces.cs`: la 067 va antes, y las piezas con anillo que dibuja también pasan por el corte de esta).
- Orden completo: **066 → 067** (una sesión, r505) → **065a** (otra sesión, sobre `main` con las dos integradas) → **065b**. La **061** va después de la 065a (comparten `RoadPlanEvaluator.cs`) y puede ir en paralelo con la 065b, porque no comparten archivos. La **063** va después de la 065b.
- **En serie con la 063** (comparten `PlanMarkModel.cs`; la 065b comparte con ella `PlanDrawing.cs`, previa r508 S1): no van en paralelo. `[PREGUNTA: aplicada la recomendada: la 065 antes que la 063]`; tras el partido, la 065a y la 065b van antes que la 063.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1 12:00).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
