# Historia 021: Ida y vuelta al final del trazo libre sin redondeo viejo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r51-geometria
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` y `logistica/caminos` (aprobadas), trazo libre
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D3 (ajuste del trazo libre con radio mínimo)
**Resumen del ADR**: el trazo libre se ajusta a rectas y arcos con radio mínimo, de forma determinista.
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: hallazgo 4 (baja) de la [revisión de código del 2026-12-12](../../informes/revisiones/codigo-hidrologia-001-geometria-caminos-2026-12-12.md)
**Comprobado en el código (2026-12-12)**: `StrokeFitting.Drop` (`StrokeFitting.cs:265-287`): cuando al quitar el vértice se elimina el `i-1` repetido de una ida y vuelta al final, el bucle de limpieza no reinicia `Smooth` ni `Fillet` del vértice `i-2`, que ha cambiado de vecino; el retroceso vuelve a la pierna `i-2` y la `i-3` conserva el redondeo antiguo. El efecto es sospecha (posible ajuste peor por `MakeKink`).

## Criterios de aceptación
- [ ] CA-GEO021-1: GIVEN un trazo que acaba en ida y vuelta (el último tramo vuelve sobre el anterior) THEN el ajuste es el mismo que el del trazo sin la excursión (vectores del caso escritos a mano). Si este test no falla antes del cambio, se anota en «Fallo inicial» y el criterio 2 decide.
- [ ] CA-GEO021-2: tras el `Drop` de ese caso, ningún vértice conserva `Smooth` o `Fillet` calculados con un vecino que ya no tiene (test sobre el estado interno expuesto a tests o sobre su efecto en el ajuste).
- [ ] CA-GEO021-3: los vectores dorados del ajuste de `StrokeFittingTests` no cambian salvo en casos con ida y vuelta al final; cada cambio se justifica.

## Notas de implementación
- Corrección propuesta por la revisión: limpiar desde `min(i, repeated) - 1` y retroceder una pierna más en ese caso.

## Fuera de alcance
- TD-169 (trazo cerrado) y TD-170 (etiquetas de ajuste).

## Archivos
- src/Simulation/Geometry/StrokeFitting.cs
- tests/Simulation.Tests/Geometry/StrokeFittingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

```
dotnet test TheGrass.sln --filter "FullyQualifiedName~StrokeFittingTests"
Fit_AStrokeThatEndsGoingOutAndBackPastACorner_IsFittedWithoutTheExcursion(legs: 1 y 2) [FAIL]
  Expected: [(0,0), (16999,0), (20000,3001), (20000,5000)]
  Actual:   [(0,0), (20000,5000)]
Con error: 2, Superado: 29, Total: 31
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: geometria-compartida 006 (hecha).
- Desbloquea: la herramienta de caminos.
- En paralelo con: 018, 019, 020, 022, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
