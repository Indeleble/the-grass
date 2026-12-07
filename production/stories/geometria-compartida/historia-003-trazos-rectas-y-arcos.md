# Historia 003: Trazo canónico de rectas y arcos y radio mínimo

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-003
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), reglas 1 y 2
**Pruebas**: criterios de ADR-0016 (D3)
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3 y nota del 2026-12-03 (ids `long`)
**Resumen del ADR**: un `Stroke` es una lista de puntos (`Mm2`, ancla, altura opcional) unidos por rectas o arcos (flecha entera con signo); |flecha| ≤ media cuerda; radio mínimo exacto en `long`.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: trazos = rectas y arcos; identificadores `long`.
- Prohibido: Bézier o splines como forma canónica; `float`.
- Límite: —

## Criterios de aceptación
- [x] CA-GEO003-1: GIVEN cuerda c, flecha f y r_min WHEN se comprueba c²/4 + f² ≥ 2·|f|·r_min THEN el límite exacto se admite y 1 mm más cerrado no; flecha 0 (recta) siempre vale. — `AnArc_IsAdmittedDownToTheExactMinimumRadius`, `ALine_IsAdmittedWhateverTheMinimumRadius`, `TheMinimumRadius_IsExactForAnyIntegers`
- [x] CA-GEO003-2: `Stroke` válido: al menos 2 puntos y exactamente puntos − 1 primitivas; |flecha| ≤ media cuerda; dos puntos consecutivos iguales o cualquier incumplimiento lanzan `ArgumentException` (confirmado por el usuario, 2026-12-05: tipo y puntos coincidentes). — `AStroke_*`, `ASagitta*`, `TwoConsecutivePointsAtTheSamePosition_AreRejected`, `AnEarlierPositionRepeatedLater_IsAdmitted`
- [x] CA-GEO003-3: `Anchor` con tipo Ninguno no lleva id; Nodo o Tramo con id ≤ 0 lanza `ArgumentOutOfRangeException`; `default(Anchor)` = Ninguno; `default(Primitive)` = recta. — `TheDefaultAnchor_IsNoneWithoutId`, `AnAnchorToAnEntity_KeepsItsKindAndId`, `AnInconsistentAnchor_IsRejected`, `TheDefaultPrimitive_IsALine`
- [x] CA-GEO003-4: un `Stroke` es inmutable: cambiar los arrays de origen no lo cambia. — `AStroke_DoesNotChangeWithItsSourceArrays`
- [x] Determinismo: todo entero. — `GeometryArchitectureTests`
- [x] Rendimiento: sin impacto. — nada llama todavía a estos tipos

## Notas de implementación
- Un arco de más de 180° se parte en dos antes de construir el trazo.
- Sentido de la flecha (decidido, 2026-12-07; historia 005, `ArcSampling`): positiva a la izquierda de la marcha, con este +X y sur +Z; yendo al este, el arco se abomba hacia −Z.
- La regla |flecha| ≤ media cuerda ya está en `ArcSampling.ChordCount`: unificarla en un solo predicado (TD-151).

## Fuera de alcance
- Historias 004 y 006: modos de curva y ajuste libre. Estado de la red: épica de caminos.

## Archivos
- src/Simulation/Geometry/Stroke.cs
- src/Simulation/Geometry/Anchor.cs
- src/Simulation/Geometry/Primitive.cs
- src/Simulation/Geometry/ArcRadius.cs
- tests/Simulation.Tests/Geometry/StrokeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Geometry.StrokeTests"` con solo las firmas:
```
Con error! - Con error: 44, Superado: 1, Omitido: 0, Total: 45
StrokeTests.AStroke_DoesNotChangeWithItsSourceArrays: System.NotImplementedException (Stroke..ctor)
StrokeTests.AnArc_IsAdmittedDownToTheExactMinimumRadius(...): System.NotImplementedException (ArcRadius.IsAtLeast)
StrokeTests.ASagittaOverHalfTheChord_IsRejected(...): Expected ArgumentException, Actual NotImplementedException
```
El único que pasa es `TheDefaultPrimitive_IsALine`: `default` de un struct no ejecuta código; fija el criterio, no puede estar en rojo.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Simulation 3129/3129 y Presentation 442/442; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio.
**Soak**: aplazado, no existe SimCli (respuesta del usuario; desviación). Esta historia no añade estado ni procesos.
**Decisiones propias**:
- Decidido (2026-12-07): un ancla `None` con id distinto de 0, o un tipo de ancla desconocido, lanza `ArgumentOutOfRangeException` (`Anchor.cs`).
- Decidido (2026-12-07): una flecha mayor que media cuerda lanza `ArgumentOutOfRangeException` (subtipo de `ArgumentException`, con `sagittaMm` como parámetro), porque es la que lanza `ArcSampling.ChordCount` (`Stroke.cs`). TD-151 queda resuelta sin tocar `ArcSampling.cs`: la regla está escrita una sola vez.
- Decidido (2026-12-07): dos puntos consecutivos coinciden si coincide su posición, aunque difieran ancla o altura; repetir una posición no consecutiva (trazo cerrado) vale.
- `ArcRadius.IsAtLeast` compara en `Int128` (el ADR dice `long`): exacto para cualquier entero de entrada. No comprueba el límite de media cuerda ni el signo de `minRadiusMm` (llega de `data/`).
- `StrokePoint` vive en `Stroke.cs`, con ancla `None` y sin altura por defecto.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Stroke.cs, Anchor.cs, Primitive.cs, ArcRadius.cs, StrokeTests.cs
1. `Stroke` comprueba la media cuerda llamando a `ArcSampling.ChordCount` por su excepción; convendría un predicado con nombre en `ArcSampling`, usado por ambos — Consecuencia: al depurar un trazo rechazado, el error dice `sagittaMm` y no qué primitiva falla, y se calculan de más las mitades de cada arco (coste sin medir) — Propuesta: deuda (disparador: la próxima historia que toque `ArcSampling.cs`)
2. El glosario de identificadores no recoge trazo (`stroke`), ancla (`anchor`), flecha (`sagitta`) ni tramo (`segment`), y ADR-0026 pide añadir lo que falte; no se añadió por estar fuera de los reclamos — Consecuencia: otra historia puede nombrar «tramo» de otra forma — Propuesta: arreglar ahora (lo escribe la sesión principal al integrar)

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-001-puntos-en-milimetros-y-redondeo.md
- Desbloquea: historias 004, 005, 006, 013

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Evidencias**: `StrokeTests` y `GeometryArchitectureTests`; tras traer `main`, build sin warnings, formato limpio, Simulation 3129/3129 y Presentation 491/491
**Desviaciones** (aceptadas por el usuario):
- Soak aplazado: no existe SimCli.
- Menor, respecto a ADR-0016: `ArcRadius` compara en `Int128` y el ADR dice `long`. El ADR no se ha editado.

**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencia 1 → TD-155; sugerencia 2, glosario: la escribe la sesión principal al integrar) · **Captura revisada por**: N/A
**Deuda**: TD-151 resuelta (`Stroke` usa `ArcSampling.ChordCount`); TD-155 abierta.

## Decisiones fuera del diseño
- Ancla `None` con id distinto de 0, o tipo de ancla desconocido: `ArgumentOutOfRangeException` (`Anchor.cs`) · se queda, 2026-12-07
- Flecha mayor que media cuerda: `ArgumentOutOfRangeException` (`Stroke.cs`) · se queda, 2026-12-07
- Dos puntos consecutivos coinciden por posición, aunque cambien ancla o altura; un trazo cerrado vale (`Stroke.cs`) · se queda, 2026-12-07
