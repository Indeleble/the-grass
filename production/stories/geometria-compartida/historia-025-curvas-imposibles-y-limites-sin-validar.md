# Historia 025: Una curva imposible no tiene solución y los límites negativos se rechazan

> **Épica**: geometria-compartida · **Estado**: Hecha (2027-01-01) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A17 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-160, TD-164.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 2 · **ADR**: ADR-0016 D2 y D3 (aprobado)
> **Hash**: no cambia. Nada visible: `CurveModes.FromTangent` y `ThreePoints` no tienen hoy llamadas en `src/` (defecto latente).

## Defectos comprobados en el código
- `CurveModes.cs:82-97`: casi recta hacia atrás, `OverHalfATurn` solo rechaza si el punto medio se sale de `int` (unos 2147 km).
- `CurveModes.cs:6`: `CurveLimits` no valida; con tolerancia o radio negativos, las conversiones a `UInt128` (`CurveModes.cs:115`, `ArcFromTangent.cs:84` y `95`) dan la vuelta.

## Criterios de aceptación
- [x] CA-H025-1 (`FromTangent_SplitBeyondTheReach_HasNoSolution`, `TheReach_IsMeasuredFromTheStartToTheSplit`): el alcance máximo es la distancia máxima desde la salida al punto medio por el que se parte la curva de más de media vuelta. Con 2 km, tolerancia de 1 mm (la de `data/`), salida (0,0) hacia +X y final (−100 000, 50) mm, `FromTangent` da `NoSolution`. Primero la firma; hoy falla por aserción: devuelve dos arcos de unos 100 km de radio.
- [x] CA-H025-2 (`FromTangent_WithNoReachDeclared_IsNotBoundedByOne`; la solución compila): la misma llamada sin alcance declarado (valor por defecto) da lo de hoy, y `RoadPlan.cs:68` compila sin cambios.
- [x] CA-H025-3 (`NegativeLimits_AreRejected`, `NegativeLimits_AreRejectedInACopyToo`, `ZeroLimits_AreValid`): `CurveLimits` con radio, tolerancia o alcance negativos lanza `ArgumentOutOfRangeException`. Hoy falla: no lanza. Cero sigue valiendo.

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

**Verde final** (código de `8e8b7f094`):
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3207 pasan; Simulation 11019 pasan, 1 omitido; 0 fallan.
- `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Geometry"`: 44 pasan.
- `dotnet format --verify-no-changes`: sin cambios.

**Decisiones propias**
- `MaxReachMm` es `int?`, `null` = sin límite; así `0` es un alcance de cero y sigue siendo válido (CA-H025-3).
- El alcance exacto vale (se rechaza solo lo que lo supera).

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión; falta la independiente) · Archivos: `CurveModes.cs`, `CurveModesTests.cs`
1. Ningún llamante declara todavía el alcance — Consecuencia: si herramientas 051 no lo pasa, TD-160 vuelve a darse en el fantasma — Propuesta: la principal añade a la 051 un criterio que pase el alcance en `CurveLimits.MaxReachMm`.
2. El alcance acota el punto de partición, no todo el arco, que puede alejarse de la salida hasta 1,41 veces ese valor (su diámetro) — Consecuencia: con el tamaño del mapa como alcance, una curva aceptada aún puede salirse del mapa — Propuesta: lo decide el evaluador o la herramienta, que comprueba los límites del mapa (herramientas 051).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: sin llamadas)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: solo logica; el usuario pide cerrar lo que se pueda.
