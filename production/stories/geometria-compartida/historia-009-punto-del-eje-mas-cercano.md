# Historia 009: Punto del eje más cercano (`ClosestPointOnAxis`)

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-geometria-009
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), pilares junto a un camino
**Pruebas**: criterios de ADR-0016 (D10)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D10
**Resumen del ADR**: la primitiva compartida del imán y de los pilares trabaja sobre la polilínea muestreada, con tolerancia en milímetros.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: distancias comparadas al cuadrado en enteros; derivados con `+ − × ÷` y `Sqrt`, redondeados con `GeoRound`; identificadores `long`.
- Prohibido: píxeles o `double` en la firma pública; `float` y trascendentes en `Simulation.Geometry`.
- Límite: —

## Criterios de aceptación
- [ ] CA-GEO009-1: GIVEN un punto junto a un tramo THEN devuelve el punto del eje en `Mm2`, la longitud acumulada y la distancia al cuadrado.
- [ ] CA-GEO009-2: empate entre dos tramos: gana el de menor identificador `long`; dentro de un tramo, la menor longitud acumulada (confirmado por el usuario, 2026-12-05: desempate dentro del tramo).
- [ ] CA-GEO009-3: sin candidatos o más allá de la distancia máxima: «ninguno» (no excepción).
- [ ] Determinismo: independiente del orden de los candidatos.
- [ ] Rendimiento: lineal en los candidatos dados.

## Notas de implementación
- El índice espacial que acota candidatos a escala queda fuera de esta historia (ADR-0015, aprobado el 2026-12-07): la función recibe la lista de candidatos.

## Fuera de alcance
- Imán en píxeles: Presentación.

## Archivos
- src/Simulation/Geometry/AxisQueries.cs
- tests/Simulation.Tests/Geometry/AxisQueriesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test TheGrass.sln --filter "FullyQualifiedName~AxisQueriesTests"`: fallan los 26 casos, todos por `System.NotImplementedException` en `AxisQueries.ClosestPointOnAxis`. Por ejemplo:
- `PointBesideAStretch_…(x: 1000, z: -200, …)`: `System.NotImplementedException : The method or operation is not implemented.`
- `NegativeMaximumDistance_Throws`: `Expected: typeof(System.ArgumentOutOfRangeException) · Actual: typeof(System.NotImplementedException)`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/geometria-compartida/historia-002-predicados-exactos.md
- Desbloquea: imán (Presentación) y pilares (caminos)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
