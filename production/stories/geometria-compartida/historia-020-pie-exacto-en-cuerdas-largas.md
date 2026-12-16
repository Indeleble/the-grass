# Historia 020: Pie exacto sobre cuerdas largas en `AxisQueries`

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r48-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), imán y pilares junto a un camino
**Requisitos**: TR-trazado-004, TR-cam-008
**ADR**: ADR-0016 (aprobado), D2 y D10; ADR-0004 (aprobado), D5 y D6
**Resumen del ADR**: posiciones cuantizadas una sola vez; un `double` derivado debe quedar exacto donde el código lo promete, o calcularse con enteros.
**Versión del ADR**: ADR-0016 2026-12-02 · ADR-0004 (vigente)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: hallazgo 3 (baja) de la [revisión de código del 2026-12-12](../../informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md)
**Comprobado en el código (2026-12-12)**: `AxisQueries.cs:108-109` calcula `start + (double)(end − start) * projection / lengthSquared`; el producto pasa de 2^53 en cuerdas de ≈ 208 m o más y el pie puede redondearse al milímetro contiguo, contra lo que dice el comentario.

## Criterios de aceptación
- [x] CA-GEO020-1: GIVEN una cuerda de 2 km y un punto cuyo pie exacto cae a medio milímetro THEN el pie es el que da el redondeo único (mitades lejos de cero) del valor exacto. El test falla antes del cambio. — `FootAtHalfAMillimetreOfALongChord_IsRoundedAwayFromZero`
- [x] CA-GEO020-2: batería aleatoria (semilla fija) de cuerdas hasta 8 km: el pie coincide con el calculado en `Int128`/racional exacto. — `FootOfRandomChords_IsTheExactOneRoundedOnce` (20 000 casos, contra `BigInteger`)
- [x] CA-GEO020-3: los tests actuales de `AxisQueriesTests` y `NetworkChunkIndexTests` siguen en verde. — 57 de 57 con los nuevos

## Notas de implementación
- Numerador en `Int128` y redondeo con `Exact.Rounded` (o el equivalente existente), como propone la revisión.

## Fuera de alcance
- La longitud a lo largo (`LengthAlongMm`) en `double`, salvo que el mismo cambio la haga exacta sin coste.

## Archivos
- src/Simulation/Geometry/AxisQueries.cs
- tests/Simulation.Tests/Geometry/AxisQueriesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~AxisQueriesTests"` → 4 fallan, 26 pasan.
- `FootAtHalfAMillimetreOfALongChord_IsRoundedAwayFromZero` (3 casos): `Expected: Mm2 { X = -2003, Z = -2003 } · Actual: Mm2 { X = -2002, Z = -2002 }`; `Expected: 2005 · Actual: 2004`.
- `FootOfRandomChords_IsTheExactOneRoundedOnce`: `trial 6: … expected Mm2 { X = -7896691, Z = 701248 }, found Mm2 { X = -7896691, Z = 701247 }`.

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Simulation 7042 pasan y Presentation 1119 pasan, 0 fallan. `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios.

**Desviaciones**: sin /soak-test (sin línea base hasta montaje 017).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED (hecha por la misma sesión, sin subagentes) · Archivos: `AxisQueries.cs`, `AxisQueriesTests.cs`. Sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: geometria-compartida 009 (hecha).
- Desbloquea: imán y pilares con ejes muestreados largos.
- En paralelo con: 018, 019, 021, 022, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
