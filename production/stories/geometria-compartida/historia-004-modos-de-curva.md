# Historia 004: Curva tangente, curva de tres puntos y apertura al radio mínimo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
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
**Segunda vuelta, decisiones exactas** (2026-12-07). Rojo con el código en `double` (`a2462f28`), 3 de 44: `AtAnyDeparture_*` (radio justo en el mínimo, final justo de costado, final justo a la tolerancia) — `Assert.Empty() Failure: Collection was not empty`. El caso de costado pedía además, por error del test, un radio bajo el mínimo en la dirección (3, 4); corregido en `1af46803`. Rojo del desbordamiento (`d0445bd6`): `Assert.Throws() Failure: No exception was thrown`.
**Verde de la segunda vuelta**: `dotnet test TheGrass.sln`: Simulation 3237/3237 y Presentation 491/491; build sin warnings; formato limpio. Los vectores dorados no cambian.
**Soak**: aplazado, no existe SimCli (respuesta del usuario; desviación). Esta historia no añade estado ni procesos.
**Decisiones propias** (se quedan todas, ver «Decisiones fuera del diseño»):
- Decidido (2026-12-07): Tres puntos: la curva sale hacia el control y llega desde él; no pasa por él. Dos arcos que se juntan en el incentro del triángulo (allí van paralelos a la recta inicio–final); con brazos iguales, uno solo (`CurveModes.cs`).
- Decidido (2026-12-07): Un arco demasiado cerrado conserva su dirección de salida y su ángulo de giro y crece; su final, y lo que venga detrás, se desplazan, así que la curva ya no acaba en el clic. Solo se marca «ajustada» la parte abierta, no la desplazada (`ArcFromTangent.cs`, `CurveModes.cs`).
- Decidido (2026-12-07): Curva tangente con el final por detrás pero fuera de la recta: arco de más de media vuelta, en dos partes. Si es tan casi recta que el círculo se sale de la rejilla `int`: «sin solución». No hay un tope menor.
- Decidido (2026-12-07): Tres puntos alineados: con el control entre los extremos, recta; fuera de ellos, «sin solución».
- «Mismo punto» y «colineal»: a menos de `ToleranceMm` (estrictamente), que el llamante saca de `tolerancia_geometrica_m`; el radio mínimo, de `radio_curva_min_m` (`CurveLimits`). No se añade nada a `data/`.
- La tangente de salida es un tipo `Tangent` (de una recta o del final de un arco), no un punto.
- La flecha se redondea hacia cero y, si la rejilla deja el radio justo por debajo, 1 mm más plana. El arco abierto apunta a radio mínimo + 1 mm (valor técnico).
- Aritmética (ADR-0016 D2): todo en enteros. Los puntos entre milímetros (incentro, mitad del arco) van en 1/1024 mm; las comparaciones sin raíz, con productos de 256 bits propios (`BigInteger` asignaría memoria). Las raíces son enteras y exactas hacia abajo: `DetMath.Sqrt` solo da la primera aproximación, que corrigen los enteros; es el único `double` de los tres archivos. Sin trigonometría. La tangente al final de un arco es irracional: se redondea una vez a un vector entero (una parte en 2·10⁹).
- Resultado en un `struct` `CurveFit` de 0 a 2 partes, sin asignaciones.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CurveModes.cs, ArcFromTangent.cs, FittedPart.cs, CurveModesTests.cs
Revisión hecha por la misma sesión que implementó, sin contexto limpio.
1. RESUELTA (2026-12-07, `f96489ac`): las decisiones de rama son enteras exactas; sin desvío de ADR-0016 D2.
2. RESUELTA por el mismo cambio: con cualquier tangente, un radio exactamente mínimo ya no sale «ajustada» (`AtAnyDeparture_AnArcOfExactlyTheMinimumRadius_IsNotAdjusted`).
3. Una curva tangente casi recta hacia atrás da un arco de cientos de kilómetros en vez de «sin solución» — Consecuencia: el fantasma puede dibujar un arco que sale del mapa — Propuesta: deuda (disparador: la historia del fantasma o del evaluador, que conoce los límites del mapa)
4. Al abrir un arco, el final deja de estar en el punto pedido aunque estuviera anclado a un nodo o tramo; `FittedPart` no dice cuánto se ha movido — Consecuencia: quien monte el `Stroke` puede conservar un ancla que ya no toca — Propuesta: deuda (disparador: historia 013)
5. `ArcSampling.ChordCount` se llama solo por su excepción, como en `Stroke` — Consecuencia: trabajo de más por parte (sin medir) — Propuesta: deuda ya abierta, TD-155
6. `Chain` pasa de las 30 líneas orientativas y `ArcFromTangent.cs` lleva tres tipos (`Tangent`, `RequestedArc`, `ArcFromTangent`) por los archivos de la historia — Consecuencia: ninguna — Propuesta: descartar
7. El glosario de identificadores no recoge `tangent`, `curve fit`, `fitted part` ni «ajustada» (`adjusted`) — Consecuencia: otra historia puede nombrarlos de otra forma — Propuesta: arreglar ahora (lo escribe la sesión principal al integrar)

Segunda revisión (2026-12-07, solo lo cambiado desde `00ee7d47`; misma sesión, sin contexto limpio) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CurveModes.cs, ArcFromTangent.cs, CurveModesTests.cs. La 6 se agrava (ver 8).
8. `ArcFromTangent.cs` tiene 290 líneas y seis tipos; `Exact` y `UInt256` son aritmética general — Consecuencia: otra historia que las necesite no las encontrará y puede duplicarlas — Propuesta: deuda (disparador: primer uso fuera de las curvas; moverlas a archivo propio)
9. `Exact.Rounded` y `Exact.ToGrid` repiten en enteros la regla de `GeoRound` (mitades lejos de cero, lanzar fuera de `int`) — Consecuencia: si la regla cambia, hay que cambiarla en dos sitios — Propuesta: deuda (mismo disparador que la 8)
10. `CurveLimits` no valida: con radio o tolerancia negativos, la conversión a `UInt128` da la vuelta y el resultado no tiene sentido — Consecuencia: un dato mal validado daría curvas erróneas sin error — Propuesta: deuda (disparador: historia 013, que construye `CurveLimits` desde `data/`)
11. Un arco que al abrirse sale de la rejilla `int` lanza `ArgumentOutOfRangeException`, como antes, no «sin solución» — Consecuencia: ninguna dentro de un mapa (hace falta estar a unos 2 000 km del origen) — Propuesta: descartar
12. `TwoArcs` tiene 5 parámetros (orientativo: 4) y se extrajo dentro del commit `feat`, no en un `refactor` aparte — Consecuencia: ninguna — Propuesta: descartar
13. Coste por llamada sin medir (mcd, raíces enteras, productos de 256 bits); sin asignaciones, comprobado — Consecuencia: ninguna esperada con una curva por fotograma — Propuesta: descartar

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-003-trazos-rectas-y-arcos.md
- Desbloquea: historia 006

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario) · **Evidencias**: `CurveModesTests`; tras traer `main`, `dotnet test TheGrass.sln` con Simulation 3291/3291 y Presentation 491/491, build sin warnings y formato limpio
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Sugerencias**: 1 y 2 resueltas; 3 → TD-160; 4 → TD-161; 5 ya es TD-155; 7 (glosario) la escribe la sesión principal; 8 → TD-162; 9 → TD-163; 10 → TD-164; descartadas 6, 11, 12 y 13

## Decisiones fuera del diseño
- Tres puntos: la curva sale hacia el control y no pasa por él; brazos iguales, un arco; si no, dos (`CurveModes.cs`) · se queda, 2026-12-07
- Curva demasiado cerrada: mantiene salida y giro, crece y ya no acaba en el clic; solo se marca «ajustada» la parte abierta (`ArcFromTangent.cs`, `CurveModes.cs`) · se queda, 2026-12-07
- Final por detrás y fuera de la recta: arco de más de media vuelta en dos partes (`CurveModes.cs`) · se queda, 2026-12-07
- Tres puntos alineados: control entre los extremos, recta; fuera, «sin solución» (`CurveModes.cs`) · se queda, 2026-12-07
- Las demás de «Evidencias» (tolerancia estricta, `Tangent`, redondeo de la flecha, aritmética entera, `CurveFit`) · se quedan, 2026-12-07
