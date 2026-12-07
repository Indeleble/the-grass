# Historia 002: Predicados enteros exactos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-002
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), «Geometría de uniones robusta»
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (degenerados); criterios de ADR-0016 (D2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D2; ADR-0004 (D10)
**Resumen del ADR**: orientación, lado, punto en polígono, orden angular y comparaciones con ángulos mínimos se deciden en enteros exactos (`long`/`Int128`); los ángulos de `data/` se convierten a un par entero.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: decisiones discretas en enteros exactos.
- Prohibido: decidir con ángulos o distancias de trascendentes.
- Límite: coordenadas hasta 8 000 000 mm sin desbordar.

## Criterios de aceptación
- [x] CA-GEO002-1: GIVEN puntos en los extremos del mapa (0 y 8 000 000) WHEN se calcula orientación y lado THEN no desborda y da el signo exacto, incluido el colineal (0). — `Side_AcrossTheWholeMap_GivesTheExactSign`
- [x] CA-GEO002-2: punto en polígono distingue dentro, fuera y sobre el borde, también en un vértice. — `Locate_TellsInsideOutsideAndBoundary`, `Locate_OnAPolygonAsLargeAsTheMap_IsExact`
- [x] CA-GEO002-3: orden angular de ramas por cuadrante y producto vectorial; dos direcciones idénticas dan empate explícito. — `CompareAngularOrder_SortsBranchesAnticlockwiseFromEast`, `CompareAngularOrder_SameDirectionOfAnyLength_IsATie`
- [x] CA-GEO002-4: GIVEN un ángulo mínimo de `data/` WHEN se comparan dos ramas a ese ángulo, 0,01° menos y 0,01° más THEN decide sin trascendentes en la comparación. — `CompareBetween_AroundTheMinimumAngle_DecidesWhichSide`, `CompareBetween_AtExactlyTheAngle_IsEqual` (el «igual» solo existe en 45°, 90° y 135°; ver sugerencia 1)
- [x] CA-GEO002-5: un ángulo fuera de (0°, 180°) al convertirlo lanza `ArgumentOutOfRangeException` (confirmado por el usuario, 2026-12-05); un vector nulo, `ArgumentException`. — `FromDegrees_OutsideTheOpenHalfTurn_Throws`, `NullVector_Throws`
- [x] Determinismo: la conversión del ángulo usa `DetMath`. — `FromDegrees_GivesTheGoldenIntegerPair` y `SimulationGeometry_UsesOnlyExactOperations`
- [x] Rendimiento: sin asignaciones. — `Predicates_DoNotAllocate`

## Notas de implementación
- `long` para productos de diferencias; `Int128` con tres factores.

## Fuera de alcance
- Intersecciones derivadas: historias 005 y 010.

## Archivos
- src/Simulation/Geometry/Predicates.cs
- src/Simulation/Geometry/IntegerAngle.cs
- tests/Simulation.Tests/Geometry/PredicatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~Geometry.PredicatesTests"`, con solo las firmas:
`Con error: 60, Superado: 0, Total: 60`. Motivo en todos: `System.NotImplementedException` en `Predicates` o `IntegerAngle` (en los `Assert.Throws`, «Actual: typeof(System.NotImplementedException)»).

**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: Simulation 3144 pasan y Presentation 442 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios. Commits: test `b42e23c6` → feat `dc19133c`.

## Desviaciones
- Soak aplazado: no existe SimCli (respuesta dada en el encargo).
- Implementada y revisada en la misma sesión, sin subagentes (encargo).

## Decisiones propias
- Decidido (2026-12-07): izquierda = +1, vista en el mapa (este +X, sur +Z), como la flecha de los arcos.
- Decidido (2026-12-07): el orden angular es antihorario en el mapa y empieza en el este; empezar por el tramo de menor id (ADR-0016 D4) lo hace quien ordena.
- Decidido (2026-12-07): un vector nulo lanza excepción en `Side`, `CompareAngularOrder` y `CompareBetween`; `Orientation` con puntos coincidentes da 0.
- Decidido (2026-12-07): `Locate` con menos de tres vértices lanza `ArgumentException`.
- Decidido (2026-12-07): si el cálculo no cabe en `long` (muy fuera del mapa), `OverflowException`, nunca un signo erróneo.
- Decidido (2026-12-07): comparar con un `IntegerAngle` sin convertir (`default`) lanza `InvalidOperationException`.
- Decidido (2026-12-07): par entero escalado por 2^30 (valor técnico, justificado en un comentario), con seno mínimo 1 en los extremos del rango; `FromDegrees` recibe `Ratio`, como `GeometryTolerance`.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md; production/stories/numeros-exactos/historia-008-detmath-trig-potencias-conversion.md
- Desbloquea: historias 007, 009, 010, 011

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Predicates.cs, IntegerAngle.cs, PredicatesTests.cs
1. En la rejilla de milímetro no existen dos ramas a 30° o 20° justos: el punto redondeado puede quedar un pelo por debajo (5 000 000, 2 886 751 da «más estrecho») y `pruebas.md` de trazado dice que el límite de 30° «se admite» — Consecuencia: un trazo puesto justo en el límite puede salir `union_angulo` — Propuesta: deuda (disparador: la historia que aplica los límites de unión, 009 o 010; decidir allí si hay margen)
2. `CompareBetween` y `CompareAngularOrder` reciben nodo y extremo en `Mm2`; la tangente exacta de un arco no cabe en un `Mm2` — Consecuencia: en ramas curvas (CU-08) se compararía una tangente redondeada — Propuesta: deuda (disparador: la historia de uniones con arcos; añadir entonces la sobrecarga con vector `long` si hace falta)

Registradas como deuda al cerrar: sugerencia 1 → TD-156; sugerencia 2 → TD-157.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 7 de 7 (aplazados: ninguno) · **Desviaciones**: soak aplazado porque no existe SimCli (decisión del usuario) · **Evidencias**: `tests/Simulation.Tests/Geometry/PredicatesTests.cs`; tras `git merge main`, build sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` con 3189 de Simulation y 491 de Presentation en verde
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las de «Decisiones propias»: se quedan, 2026-12-07.
