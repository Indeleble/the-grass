# Historia 023: Redondeo y error de la curva de distancias de las uniones

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-geometria-023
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
- [ ] CA-GEO023-1: 1,0005 m se lee como 1001 mm y −0,0005 como −1 (mitades lejos de cero, como `GeoRound`); el test falla antes del cambio.
- [ ] CA-GEO023-2: un ancho que no crece en el punto i da un error cuyo puntero es `/curve/i/width` (o el nombre real del campo).
- [ ] CA-GEO023-3: la carpeta real de `data/` carga sin errores y con el mismo hash de `data/` (los valores actuales no tienen mitades).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: `decimal.Round(…, MidpointRounding.AwayFromZero)` en `Content`, sin hacer público `GeoRound` (es `internal` de `Simulation` a propósito); un test compara ambos en la batería de mitades]`.
- La revisión lo fechaba «al ampliar `junctions.jsonc` (TD-307)»; se adelanta por el plan de corrección.

## Fuera de alcance
- TD-307 (`junction_ramp_m`) y los demás parámetros de unión que faltan en `data/` (caminos).

## Archivos
- src/Content/RoadJunctionBinding.cs
- tests/Simulation.Tests/Geometry/CompoundJunctionTests.cs o un archivo nuevo `tests/Simulation.Tests/Content/RoadJunctionBindingTests.cs`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: caminos 005 (carga de las uniones).
- En paralelo con: 018, 019, 020, 021, 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia la simulación con los datos actuales.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
