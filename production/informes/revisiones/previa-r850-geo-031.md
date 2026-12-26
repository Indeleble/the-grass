# Revisión previa: r850-geo-031 (geometria-compartida 031 y 027)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` hasta `b7989076`, pasada completa, solo lectura, sin `dotnet`. Sustituye a las anteriores (hasta `bc8d3f97`).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1 (m9)

El código de producción está limpio. Queda un método de 5 parámetros en un test que la rama toca.

## Hallazgo
- **m9 · menor** · `tests/Simulation.Tests/Roads/JunctionContinuedBranchTests.cs:481-482` · `Bent(headingDegrees, firstMm, throughAnArc, turnDegrees, lastMm)` tiene 5 parámetros. Es anterior a la rama, pero está en un archivo que la rama toca (`:248`) y cabe en ella (los tests no cuentan para el tope). La pasada anterior dijo que no quedaba ninguno: era un error. Escenario: quien añada otra variante del tramo doblado suma un sexto argumento posicional, y las llamadas como `Bent(-90, 1_000, ..., turnDegrees, lastMm: 1_000)` ya cuestan leer.
  Arreglo: bajar a 4, por ejemplo juntando `throughAnArc` y `turnDegrees` en un `readonly record struct` privado. En commit `refactor(...)`, sin cambiar valores ni aserciones, y anotado en las fichas como excepción a CA-G031-2 y CA-G027-4.

## Comportamiento: sin cambios
- 031: cuerpos movidos con las mismas condiciones y orden; `Prepare` y `FarthestOn`, partidos, dan los mismos resultados y motivos (`AngleReason`, `OverlapReason`).
- 027: `Of`, `Between`, `CutsOf`, `CutOf`, `RadiusOf` y `RoundingOf` conservan las condiciones. `OpeningOf` solo adelanta cálculos puros. `BranchesOf` mantiene el orden (anillo y luego tomadas enteras).
- `FromRing` y `Prepare` devuelven pareja con los mismos motivos; `Build` de 4 parámetros devuelve lo mismo. No quedan llamadas a los miembros movidos ni a la sobrecarga con `out`.
- Tests: tres llamadas pasan a `BuildOrReason`; las comprobaciones no cambian.
- Batería, build y hashes: los que anotan las fichas; no se repiten.

## Lo pedido
- `FarthestOn`: ya no necesita excepción (`SidesOf`, `FarthestOfSegment`).
- 5 parámetros: ninguno en producción (`JunctionDraft` y `Round` son registros de datos); en tests, solo m9.
- Archivos de producción: `JunctionBuilder.cs` 248 líneas, `JunctionCorners.cs` 259, `LooseEnds.cs` 298, `LooseEndCorners.cs` 108. Cinco tocados, dentro del tope.
- `using` de los siete `.cs`: no veo ninguno sin uso (leídos, sin compilar).

## Registro de deuda (m7 y m8): cerrados en `b7989076`
- TD-246: el cierre se sostiene por lectura. `BranchCut` guarda el corte; `RoadPlanEvaluator.Overlaps` y `PlanOverlaps` miran pasado el corte (`CurveBranches.Touch`), y su umbral (media suma de anchos) es el de `SideBySideRoads.AreOnTop`. Ningún test fija este caso.
- TD-247 ya no cita `JunctionBuilder.cs`; TD-214 lo conserva con razón (la 029 toca `CoreRadius`).

## Queda apuntado (no se puede en esta rama)
- `CompoundJunction.cs` (más de 300 líneas; `OuterRing` pasa de 30): historia 029 (CA-G029-2). Con esta rama pasaría de 6 archivos.
- TD-214: historia 028. TD-242: historia 032 (cambia comportamiento). TD-247: historia 029.

## Para el repaso
Solo el commit de m9 y sus notas en las fichas. Basta la batería filtrada de `JunctionContinuedBranchTests`.
