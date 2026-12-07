# Historia 004: Curva tangente, curva de tres puntos y apertura al radio mínimo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-004
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 2
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (quiebros «ajustada», I6)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3
**Resumen del ADR**: curva tangente = un arco definido por la tangente de salida y el punto final; tres puntos = uno o dos arcos tangentes; un arco más cerrado que el mínimo se sustituye por el del radio mínimo y la parte queda «ajustada».
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: derivados con `+ − × ÷` y `Sqrt` y `GeoRound`.
- Prohibido: trascendentes; Bézier.
- Límite: radio ≥ `radio_curva_min_m`.

## Criterios de aceptación
- [x] CA-GEO004-1: GIVEN tangente de salida y punto final WHEN modo tangente THEN un arco (o recta si es colineal) tangente en el inicio, dentro de 1 mm. — `FromTangent_GivesOneArcTangentAtTheStart`, `FromTangent_WithTheEndStraightAhead_GivesALine`, `ACurveAfterAnArc_ContinuesItsTangent`, `FromTangent_OverHalfATurn_SplitsTheArcInTwo`
- [x] CA-GEO004-2: GIVEN inicio, control y final WHEN modo tres puntos THEN uno o dos arcos con tangencia continua. — `ThreePoints_*`, `ACurveWithNothingAdjusted_EndsExactlyWhereAsked_*`
- [x] CA-GEO004-3: GIVEN un arco pedido más cerrado que el mínimo THEN sale el del radio mínimo y la parte queda marcada «ajustada»; la comprobación entera de la historia 003 la admite. — `ATighterArc_IsOpenedToTheMinimumRadiusKeepingItsTurn`, `AnArcOfExactlyTheMinimumRadius_IsNotAdjusted`, `InThreePoints_OnlyTheTighterArcIsAdjusted`, `EveryFittedPart_PassesTheIntegerRadiusCheckAndBuildsAStroke`
- [x] CA-GEO004-4: puntos coincidentes o un caso sin solución (final detrás sobre la tangente) devuelven «sin solución» como resultado, no excepción (confirmado por el usuario, 2026-12-05). — `FromTangent_WithoutSolution_SaysSo`, `ThreePoints_WithoutSolution_SaysSo`, `AnArcThatWouldLeaveTheGrid_HasNoSolution`, `PointsCloserThanTheTolerance_Coincide`
- [x] Determinismo: vectores dorados de ambos modos. — `FromTangent_OverHalfATurn_SplitsTheArcInTwo`, `ThreePoints_WithUnequalArms_GiveTwoArcs`, `InThreePoints_OnlyTheTighterArcIsAdjusted`; `GeometryArchitectureTests`
- [x] Rendimiento: sin asignaciones innecesarias en el fotograma. — `FittingACurve_DoesNotAllocate`

## Notas de implementación
- La misma función la usan fantasma y evaluador.
- Sentido de la flecha (decidido, 2026-12-07; historia 005, `ArcSampling`): positiva a la izquierda de la marcha, con este +X y sur +Z; yendo al este, el arco se abomba hacia −Z.

## Fuera de alcance
- Historia 006: trazo libre. Trazado libre de acequias: bloqueado (historia 014).

## Archivos
- src/Simulation/Geometry/CurveModes.cs
- src/Simulation/Geometry/ArcFromTangent.cs
- src/Simulation/Geometry/FittedPart.cs
- tests/Simulation.Tests/Geometry/CurveModesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Geometry.CurveModesTests"` con solo las firmas:
```
Con error! - Con error: 37, Superado: 0, Omitido: 0, Total: 37
37 System.NotImplementedException: Tangent.Along (19), CurveModes.ThreePoints (14), Tangent.AtEndOf (4)
```
Segundo rojo (commit de test aparte, antes del `feat`), un defecto visto al implementar: `ACurveWithNothingAdjusted_EndsExactlyWhereAsked_*` — `Expected: Mm2 { X = 4004, Z = 0 }  Actual: Mm2 { X = 4004, Z = -1 }`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 3227/3227 y Presentation 491/491; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio.
**Soak**: aplazado, no existe SimCli (respuesta del usuario; desviación). Esta historia no añade estado ni procesos.
**Decisiones propias** (/story-done pregunta si se quedan):
- [PREGUNTA: aplicada la recomendada, el punto de control marca las direcciones] Tres puntos: la curva sale hacia el control y llega desde él; no pasa por él. Dos arcos que se juntan en el incentro del triángulo (allí van paralelos a la recta inicio–final); con brazos iguales, uno solo (`CurveModes.cs`).
- [PREGUNTA: aplicada la recomendada, mismo giro con radio mayor] Un arco demasiado cerrado conserva su dirección de salida y su ángulo de giro y crece; su final, y lo que venga detrás, se desplazan, así que la curva ya no acaba en el clic. Solo se marca «ajustada» la parte abierta, no la desplazada (`ArcFromTangent.cs`, `CurveModes.cs`).
- [PREGUNTA: aplicada la recomendada, partir en dos] Curva tangente con el final por detrás pero fuera de la recta: arco de más de media vuelta, en dos partes. Si es tan casi recta que el círculo se sale de la rejilla `int`: «sin solución». No hay un tope menor.
- [PREGUNTA: aplicada la recomendada, «sin solución»] Tres puntos alineados: con el control entre los extremos, recta; fuera de ellos, «sin solución».
- «Mismo punto» y «colineal»: a menos de `ToleranceMm` (estrictamente), que el llamante saca de `tolerancia_geometrica_m`; el radio mínimo, de `radio_curva_min_m` (`CurveLimits`). No se añade nada a `data/`.
- La tangente de salida es un tipo `Tangent` (de una recta o del final de un arco), no un punto.
- La flecha se redondea hacia cero (con `GeoRound`) y, si la rejilla deja el radio justo por debajo, 1 mm más plana. El arco abierto apunta a radio mínimo + 1 mm (valor técnico).
- Resultado en un `struct` `CurveFit` de 0 a 2 partes, sin asignaciones.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CurveModes.cs, ArcFromTangent.cs, FittedPart.cs, CurveModesTests.cs
Revisión hecha por la misma sesión que implementó, sin contexto limpio.
1. ADR DRIFT (ADR-0016 D2): colinealidad, «por detrás», brazos iguales y «más cerrado que el mínimo» se deciden en `double` derivado, no en enteros; la admisión final sí es entera (`ArcRadius`) — Consecuencia: ninguna de determinismo (solo `+ − × ÷ Sqrt`); en el umbral, el resultado depende del redondeo — Propuesta: descartar y anotarlo como desviación (la tangente al final de un arco es irracional)
2. Con tangente inclinada, un arco de radio exactamente mínimo puede calcularse una pizca por debajo y salir «ajustada»; solo está probado con tangente al este — Consecuencia: el jugador vería «ajustada» en una curva que está en el límite — Propuesta: deuda (disparador: historia 013, evaluador, CA-10)
3. Una curva tangente casi recta hacia atrás da un arco de cientos de kilómetros en vez de «sin solución» — Consecuencia: el fantasma puede dibujar un arco que sale del mapa — Propuesta: deuda (disparador: la historia del fantasma o del evaluador, que conoce los límites del mapa)
4. Al abrir un arco, el final deja de estar en el punto pedido aunque estuviera anclado a un nodo o tramo; `FittedPart` no dice cuánto se ha movido — Consecuencia: quien monte el `Stroke` puede conservar un ancla que ya no toca — Propuesta: deuda (disparador: historia 013)
5. `ArcSampling.ChordCount` se llama solo por su excepción, como en `Stroke` — Consecuencia: trabajo de más por parte (sin medir) — Propuesta: deuda ya abierta, TD-155
6. `Chain` pasa de las 30 líneas orientativas y `ArcFromTangent.cs` lleva tres tipos (`Tangent`, `RequestedArc`, `ArcFromTangent`) por los archivos de la historia — Consecuencia: ninguna — Propuesta: descartar
7. El glosario de identificadores no recoge `tangent`, `curve fit`, `fitted part` ni «ajustada» (`adjusted`) — Consecuencia: otra historia puede nombrarlos de otra forma — Propuesta: arreglar ahora (lo escribe la sesión principal al integrar)

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Desbloquea: historia 006

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
