# Historia 065: Las tiras que pasan junto a sí mismas se parten

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (tras la cadena 066 → 067: comparte `RoadPlanPieces.cs` con la 067; criterios revisados por r507)
> **Capa**: Simulación (corte de piezas) + Presentación (triangulación)
> **Tipo**: Lógica + Visual
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (r507: entradas sustituidas, detección en el evaluador, archivos recontados)

## Contexto
**Origen**: captura `caminosmal4` (usuario, 2026-12-20): un triángulo de quiebros agudos sale solo con contornos, sin relleno. El diagnóstico está en `production/informes/diagnosticos/diagnostico-triangulo-sin-relleno-2026-12-20.md` (sesión r492, solo lectura; causa probable, no ejecutada).
- `StripRing` (`src/Simulation/Roads/RoadPlanPieces.cs:382-416`) calcula los dos lados de cada cinta sin comprobar que el contorno no se cruce.
- Una cinta solo se parte en los quiebros (`BendsOf`, `:278-287`) y en los nodos, así que un trazo que vuelve a pasar a menos de su ancho de sí mismo, sin cortarse, da un contorno no simple.
- `EarCutter.Cut` (`src/Presentation/Tools/PlanPieceMesh.cs:362-387`) se atasca y devuelve los triángulos que salieron, sin error, así que no salta «The plan could not be cut into pieces» (`RoadToolNode.cs:91-99`).
- Rompe CA-H038-3 (ningún contorno se cruza consigo mismo; sus tests solo prueban desvíos de 30/45/90/135°) y CA-H040-2 (área de los triángulos = área del polígono).

**Por qué la tira entera (comprobado por r507)**: desde la 039 (`StraightStroke.Round`), cada quiebro de un trazo recto se redondea con un arco de `radio_curva_min_m` = 3 m tangente a los dos tramos. Así, en las esquinas redondeadas no hay `Bend` (`Turns`, `RoadPlanPieces.cs:293`), y el triángulo entero es **una sola tira**. Eso confirma el mecanismo del diagnóstico.
- La consecuencia es que **la U de la versión anterior no sirve**. Con patas a 3 m, dos arcos de 3 m no caben (hacen falta 6 m). Y con patas a 6 m o más, una cinta de 4 m no se solapa: `2·R` = 6 m > ancho de 4 m, como ya anota el diagnóstico en su punto 3. La U se sustituye por un lazo casi cerrado.

**Qué hace**:
- parte la cinta donde su anillo deja de ser simple (en escuadra, como un quiebro sin plataforma);
- el evaluador rechaza el plano con una razón nueva («el camino se solapa consigo mismo», `NotBuildable`);
- un corte incompleto de la triangulación se informa en vez de callarse.

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); ADR-0016 D4.
- **Decisión aplicada** `[PREGUNTA: aplicada la recomendada]`: partir la pieza (se dibuja todo; el solape doble se acepta porque el plano ya es inconstruible), frente a fusionar el solape como una unión de la tira consigo misma (diseño nuevo de ADR-0016 D4: otra épica si el usuario lo pide).
- **Premisa falsa corregida** (r507): la versión anterior decía que el evaluador lo detecta porque `RoadPlanLimits` lee una marca de la pieza. No es posible. `RoadPlanLimits.ReasonsOf` (`RoadPlanLimits.cs:36`) recibe el tramo pedido, el del plano y las reglas, no las piezas, y el evaluador no llama a `RoadPlanPieces` (lo comprueba un Grep de `RoadPlanPieces` en `RoadPlanEvaluator.cs`, que no da nada). `[PREGUNTA: aplicada la recomendada: el evaluador lo detecta por su cuenta en PlanOverlaps (RoadPlanEvaluator.cs:333-344), extendido a tramos no contiguos del eje de una misma pieza con la misma prueba Touch; un test cruza las dos detecciones para que no diverjan]`

## Criterios de aceptación
Las entradas en mm, con sección de 4000 de ancho, en modo recto, pasando antes por `StraightStroke.Round` como hace la herramienta.
- **Triángulo** `(0,0)→(8000,-12000)→(16000,-4000)→(1500,-1000)`, el de `caminosmal4`.
  - Ángulos de 78,7° y 56,7°; tangentes de los arcos de 3,67 m y 5,55 m, que caben en patas de 14,4 m, 11,3 m y 14,8 m.
  - Los extremos no se cruzan: (16000,-4000) y (1500,-1000) quedan del mismo lado de la recta del primer tramo, así que la 066 no pone nodo.
  - El final queda a 693 mm del eje del primer tramo (< 2000, la media anchura).
- **Lazo** `(0,0)→(20000,0)→(20000,20000)→(0,20000)→(0,1500)`: tres esquinas de 90° con tangentes de 3 m; el final queda a 1500 mm del primer tramo.

Criterios:
- [ ] CA-H065-1: con las dos entradas, el contorno de cada pieza de `RoadPlanPieces.Of` es simple: ninguna arista de un contorno cruza otra no contigua del mismo contorno.
  - Se hace con un ayudante nuevo en `tests/Simulation.Tests/Roads/RoadPieceChecks.cs` (nombre provisional `AssertEachContourSimple`).
  - **No** se usa `AssertNoEdgesMeet` (`:85-96`), porque mira aristas de todas las piezas, y tras el arreglo las dos partes de la cinta se solapan entre sí a propósito. Usarlo contradiría la decisión aplicada.
  - Aserción que falla hoy: dos aristas de la misma tira se cruzan.
  - Para fijar la entrada, primero se comprueba en el test que cada entrada da hoy una sola `Strip` sin `Bend`. Si no la da, la premisa es falsa: se para y se anota.
- [ ] CA-H065-2: si `EarCutter.Cut` termina con menos de `n − 2` triángulos para un anillo de `n` vértices (`_left > 3` tras el bucle, `PlanPieceMesh.cs:371-384`), `PlanMeshCache.Of` lanza una excepción con mensaje en vez de devolver la malla parcial.
  - `PlanMarkModel.CutOf` ya convierte cualquier excepción en `PiecesFailure` (`PlanMarkModel.cs:257-269`), y `RoadToolNode` ya avisa una vez por versión (`:91-99`).
  - Test en `Presentation.Tests` con un anillo no simple en forma de ocho, de 6 vértices, que la sesión elige. El **Fallo inicial** anota cuántos triángulos da hoy (menos de 4) sin informar de fallo.
  - Otro test: un anillo simple de 6 vértices da 4 triángulos y no lanza (no regresión).
- [ ] CA-H065-3: el evaluador rechaza las dos entradas con la razón nueva.
  - Constante en `RoadPlanReasons.cs` (nombre provisional `self_overlap`) y clave en `data/locale/{en,es}/tools.po`.
  - Ojo: el triángulo ya se rechaza hoy por `node_spacing`, porque sus extremos están a 1803 mm (< 2 m), y el lazo también (1500 mm). La aserción es que la razón nueva **está** entre las razones, no que el plano se rechace.
  - Cruce de detecciones: con el lazo abierto `(0,0)→(20000,0)→(20000,20000)→(0,20000)→(0,6000)`, cuyo final queda a 6000 mm (> ancho), ni el evaluador da la razón ni `RoadPlanPieces` parte la cinta.
- [ ] CA-H065-4: caso del «ojo» (diagnóstico B): una diagonal que cruza dos veces un lazo a 25-35° da plataforma a toda unión de 3 o más ramas, o el evaluador da la razón de ángulo.
  - Si falla, se anota como hallazgo en la ficha y no se arregla aquí.
  - Lo que ya cubre la 067 (CA-H067-3, unión compuesta sin piezas) no se arregla aquí.
  - Es comprobación, no arreglo: puede pasar desde el primer momento.
- [ ] CA-H065-5 (no regresión: el plano no entra en el hash): hash del día 1 sin cambios (`b8dd4e089ab7259d` el 2026-12-20).
- [ ] CA-H065-6 (captura, la revisa el usuario o el escenario automático de la 064): el triángulo de `caminosmal4.png` con relleno.

## Archivos
Producción: 4, recontados contra `main` (r507). Datos aparte: `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- src/Simulation/Roads/RoadPlanPieces.cs (`StripRing` y `AddStrip`, `:241-260`, `:382-416`: parte la cinta)
- src/Simulation/Roads/RoadPlanEvaluator.cs (`PlanOverlaps`, `:333-344`: la misma pieza consigo misma)
- src/Simulation/Roads/RoadPlanReasons.cs (la razón nueva)
- src/Presentation/Tools/PlanPieceMesh.cs (`EarCutter.Cut` o `PlanMeshCache`: informar del corte incompleto)
- Fuera respecto a la versión anterior: `RoadPlanLimits.cs` (no ve piezas) y `PlanMarkModel.cs` (ya convierte la excepción). Si la sesión ve que `PlanMarkModel.cs` hace falta, son 5 y va en serie con la 063.

## Fuera de alcance
Fusionar el solape como unión (otra épica); el imán y los cruces con lo construido (042-046).

## Evidencias
**Exigido**: test xUnit antes que la implementación en CA-H065-1 a 3, con **Fallo inicial** (la aserción que falla) y **Verde final**. CA-H065-4 y CA-H065-5 se anotan como comprobación o no regresión. CA-H065-6 queda pendiente de captura.

## Dependencias
- Depende de:
  - 058 (en `main`; mismos `RoadPlanLimits.cs` y `PlanMarkModel.cs`, que esta ya no toca);
  - **066 integrada** (si no, la α se tomaría por «se solapa consigo mismo» en vez de hacer nodo);
  - **067 integrada** (comparten `RoadPlanPieces.cs`: la 067 va antes, y las piezas con anillo que dibuja también pasan por el corte de esta).
- Orden: **066 → 067** (una sesión) y después **065** (otra sesión, sobre `main` con las dos integradas). Después, la **061** (comparte `RoadPlanEvaluator.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (basta el punto del día 1 12:00).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
