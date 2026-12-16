# Historia 023: Redondeo y error de la curva de distancias de las uniones

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r60-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), parámetros de las uniones
**Requisitos**: TR-trazado-004, TR-datos-003
**ADR**: ADR-0016 (aprobado), D2 (un solo redondeo: mitades lejos de cero, `GeoRound`); ADR-0007 (aprobado), errores de validación con puntero al dato
**Resumen del ADR**: toda cuantización a milímetros usa la misma regla; un error de datos señala el dato concreto.
**Versión del ADR**: ADR-0016 2026-12-02 · ADR-0007 (vigente)
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Resuelve**: hallazgo 6 (baja) de la [revisión de código del 2026-12-12](../../informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md)
**Comprobado en el código (2026-12-12)**: `RoadJunctionBinding.MillimetresOf` (`src/Content/RoadJunctionBinding.cs:51-52`) usa `decimal.Round` (al par: 1,0005 m → 1000 mm), mientras `GeoRound` redondea las mitades lejos de cero (`GeoRound.cs:15`). El error «'width' must increase…» (`:70-72`) apunta al array `curve`, no al punto.

## Criterios de aceptación
- [x] CA-GEO023-1: 1,0005 m se lee como 1001 mm y −0,0005 como −1 (mitades lejos de cero, como `GeoRound`); el test falla antes del cambio. (`Widths_HalfAMillimetre_RoundAwayFromZeroAsGeoRound`, `Distances_HalfAMillimetre_RoundAwayFromZero`)
- [x] CA-GEO023-2: un ancho que no crece en el punto i da un error cuyo puntero es `/curve/i/width` (o el nombre real del campo). (`Widths_ThatDoNotIncrease_NameTheWidthOfThatPoint`)
- [x] CA-GEO023-3: la carpeta real de `data/` carga sin errores y con el mismo hash de `data/` (los valores actuales no tienen mitades). (`DataOfTheBaseGame_KeepsItsMillimetres`: el hash se calcula sobre los milímetros, que no cambian, y `data/` no se ha tocado)

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: `decimal.Round(…, MidpointRounding.AwayFromZero)` en `Content`, sin hacer público `GeoRound` (es `internal` de `Simulation` a propósito); un test compara ambos en la batería de mitades]`.
- La revisión lo fechaba «al ampliar `junctions.jsonc` (TD-307)»; se adelanta por el plan de corrección.

## Fuera de alcance
- TD-307 (`junction_ramp_m`) y los demás parámetros de unión que faltan en `data/` (caminos).

## Archivos
- src/Content/RoadJunctionBinding.cs
- tests/Simulation.Tests/Geometry/RoadJunctionBindingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-12): `dotnet test TheGrass.sln --filter FullyQualifiedName~RoadJunctionBindingTests` → 6 fallan, 4 pasan (10).

```
Widths_HalfAMillimetre_RoundAwayFromZeroAsGeoRound("1.0005")   Expected: 1001  Actual: 1000
Widths_HalfAMillimetre_RoundAwayFromZeroAsGeoRound("2.0025")   Expected: 2003  Actual: 2002
Distances_HalfAMillimetre_RoundAwayFromZero("1.0005")          Expected: 1001  Actual: 1000
Distances_HalfAMillimetre_RoundAwayFromZero("-0.0005")         Expected: -1    Actual: 0
Widths_ThatDoNotIncrease_NameTheWidthOfThatPoint (punto 1)     Expected: "min_junction_distance_by_width.1.width_m"  Actual: "min_junction_distance_by_width"
Widths_ThatDoNotIncrease_NameTheWidthOfThatPoint (punto 2)     Expected: "min_junction_distance_by_width.2.width_m"  Actual: "min_junction_distance_by_width"
```

Pasan ya antes del cambio: las mitades 0,0015, 1,0015 y −0,0015 (al par y lejos de cero coinciden) y `DataOfTheBaseGame_KeepsItsMillimetres`.

**Verde final** (2026-12-12): `dotnet build` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln` sin fallos (Simulation 7319 de 7319; Presentation 1119 de 1119, repetida aparte para ver su resumen). Los tests `Explicit` no se ejecutan en la batería normal.

## Desviaciones y notas
- Los tests van en `tests/Simulation.Tests/Geometry/` (y no en `Content/`, reclamado por `r57-hidrologia`).
- CA-GEO023-2: `ContentError` no expone el puntero; su `Key` es la forma con puntos (`min_junction_distance_by_width.1.width_m`), y eso comprueba el test.
- CA-GEO023-1: el esquema prohíbe distancias negativas (`minimum: 0`), así que con `data/` real el caso −0,0005 no puede darse; el test lo lee con una copia del esquema que las admite.

## Dependencias
- Depende de: ninguna.
- Desbloquea: caminos 005 (carga de las uniones).
- En paralelo con: 018, 019, 020, 021, 022.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación con los datos actuales.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: `RoadJunctionBinding.cs`, `RoadJunctionBindingTests.cs`, `KeyedRandomStatisticsTests.cs`
Sin cambios obligatorios ni sugerencias. ADR-0016 D2 y ADR-0007 cumplidos; test (9350be25) anterior a la implementación (d2145748).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
