# Historia 021: Ida y vuelta al final del trazo libre sin redondeo viejo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-GEO021-1: GIVEN un trazo que acaba en ida y vuelta (el último tramo vuelve sobre el anterior) THEN el ajuste es el mismo que el del trazo sin la excursión (vectores del caso escritos a mano). Si este test no falla antes del cambio, se anota en «Fallo inicial» y el criterio 2 decide.
- [x] CA-GEO021-2: tras el `Drop` de ese caso, ningún vértice conserva `Smooth` o `Fillet` calculados con un vecino que ya no tiene (test sobre el estado interno expuesto a tests o sobre su efecto en el ajuste).
- [x] CA-GEO021-3: los vectores dorados del ajuste de `StrokeFittingTests` no cambian salvo en casos con ida y vuelta al final; cada cambio se justifica.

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

Segundo fallo (hallado en la revisión, dos excursiones seguidas; `e4ccfca8`): `Fit_AStrokeThatEndsWithTwoExcursionsInARow_IsFittedWithoutEither` daba `[(0,0), (20000,5000)]`, sin la esquina anterior.

**Verde final** (lo rellena /dev-story): `dotnet build TheGrass.sln` 0 advertencias · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln`: Presentation 1119/1119, Simulation 7052 pasan, 1 omitido, 0 fallan.

Criterios: CA-1 → `Fit_AStrokeThatEndsGoingOutAndBackPastACorner_IsFittedWithoutTheExcursion` y `Fit_AStrokeThatEndsWithTwoExcursionsInARow_IsFittedWithoutEither`. CA-2 → por su efecto en los mismos tests: la excursión se quita antes de calcular ningún `Smooth` ni `Fillet`. CA-3 → los vectores dorados no cambian.

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] No se aplica la corrección de las Notas (limpiar en `Drop` desde `min(i, repeated) - 1`): no cambia el resultado, porque el vecino nuevo de `i-2` está en el mismo punto que el viejo. La causa observable es que la punta influye en el ajuste antes de descartarse; se quita la excursión de los vértices simplificados antes de ajustar.
- [PREGUNTA: aplicada la recomendada] La parte que llega al punto de la excursión queda marcada como ajustada (como ya pedía `Fit_AStrokeThatEndsGoingOutAndBack_IsAdjusted`); la geometría es la del trazo sin la excursión.
- Manifiesto: la historia citaba 2026-12-08b; puesta en 2026-12-12b (sin cambios de reglas para geometría). Rama: la de la sesión.
- Sin soak (sin línea base hasta montaje 017).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `StrokeFitting.cs`, `StrokeFittingTests.cs` (revisión de la propia sesión)
1. Con dos excursiones seguidas solo se quitaba la última — Consecuencia: la esquina anterior se perdía — Propuesta: arreglado en 61a42592.
2. La excursión solo se reconoce si los vértices simplificados coinciden al milímetro: no con una vuelta aproximada, ni si la simplificación elimina el punto de partida (dos excursiones alineadas a través de él) — Consecuencia: ese trazo se ajusta con la punta influyendo en las esquinas anteriores — Propuesta: deuda (disparador: herramienta de caminos, al probar el trazo a mano).
3. La clase `Fitting` pasa de las ~300 líneas orientativas — Consecuencia: cuesta más mantenerla — Propuesta: deuda (disparador: próximo cambio de `StrokeFitting`, separar la preparación de vértices).

## Dependencias
- Depende de: geometria-compartida 006 (hecha).
- Desbloquea: la herramienta de caminos.
- En paralelo con: 018, 019, 020, 022, 023.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta montaje 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
