# Historia 025: Una curva imposible no tiene solución y los límites negativos se rechazan

> **Épica**: geometria-compartida · **Estado**: En curso · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A17 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-160, TD-164.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 2 · **ADR**: ADR-0016 D2 y D3 (aprobado)
> **Hash**: no cambia. Nada visible: `CurveModes.FromTangent` y `ThreePoints` no tienen hoy llamadas en `src/` (defecto latente).

## Defectos comprobados en el código
- `CurveModes.cs:82-97`: casi recta hacia atrás, `OverHalfATurn` solo rechaza si el punto medio se sale de `int` (unos 2147 km).
- `CurveModes.cs:6`: `CurveLimits` no valida; con tolerancia o radio negativos, las conversiones a `UInt128` (`CurveModes.cs:115`, `ArcFromTangent.cs:84` y `95`) dan la vuelta.

## Criterios de aceptación
- [ ] CA-H025-1: el alcance máximo es la distancia máxima desde la salida al punto medio por el que se parte la curva de más de media vuelta. Con 2 km, tolerancia de 1 mm (la de `data/`), salida (0,0) hacia +X y final (−100 000, 50) mm, `FromTangent` da `NoSolution`. Primero la firma; hoy falla por aserción: devuelve dos arcos de unos 100 km de radio.
- [ ] CA-H025-2: la misma llamada sin alcance declarado (valor por defecto) da lo de hoy, y `RoadPlan.cs:68` compila sin cambios.
- [ ] CA-H025-3: `CurveLimits` con radio, tolerancia o alcance negativos lanza `ArgumentOutOfRangeException`. Hoy falla: no lanza. Cero sigue valiendo.

## [PREGUNTA: aplicada la recomendada]
El alcance máximo lo da quien llama (el tamaño del mapa), opcional en `CurveLimits`; no entra ningún valor en `data/` hasta que haya quien use el modo.

## Punto de la tanda que NO se sostiene (se quita)
**TD-161**: `FittedPart.IsAdjusted` ya dice que el arco se ha abierto y `End` dónde acaba; quien llama tiene el punto pedido. Además ningún camino de producción abre arcos por aquí. Cerrar como obsoleta o anotar en la historia que use estos modos.

## Archivos (1)
`src/Simulation/Geometry/CurveModes.cs`. No se toca `ArcFromTangent.cs`, así que TD-162 y TD-163 no saltan.

## Dependencias
Ninguna. **Va antes de herramientas 051** (modo curva, MVP), que es la primera llamada a estos modos desde `src/` y la que dará el alcance máximo.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveModesTests" -m:1`, con solo la firma `MaxReachMm`): 9 fallan, 53 pasan.
```
FromTangent_SplitBeyondTheReach_HasNoSolution(z: 50 y -50)
  Expected: CurveFit { Count = 0, HasSolution = False }  Actual: CurveFit { Count = 2, HasSolution = True }
TheReach_IsMeasuredFromTheStartToTheSplit(..., reachMm: 15811, parts: 0) x3
  Expected: 0  Actual: 2
NegativeLimits_AreRejected x3, NegativeLimits_AreRejectedInACopyToo
  Assert.Throws() Failure: No exception was thrown (ArgumentOutOfRangeException)
```

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin llamadas)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
