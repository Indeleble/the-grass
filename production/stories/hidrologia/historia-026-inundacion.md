# Historia 026: Inundación junto al cauce

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r321-hidrologia-026
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 14
**Pruebas**: `pruebas.md` (en borrador), CA-17a, CA-17b, CA-17c, CA-17d, CA-47
**Requisitos**: TR-agua-021
**ADR**: ADR-0022 — Avisos (aprobado), D5; ADR-0001
**Resumen del ADR**: hidrología publica la lista de sitios que entran y la de los que salen de Inundado, en orden de índice.
**Versión del ADR**: ADR-0022 2026-12-03 · ADR-0001 2026-11-29 (con sus notas)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: listas en orden de índice.
- Prohibido: previsiones; identidad de masas de agua.
- Límite: sin recorrer el mapa quien lee las listas.

## Criterios de aceptación
- [ ] CA-17a y CA-17c: Inundado con agua conectada al cauce por encima de orilla + margen; el cauce nunca.
- [ ] CA-17b: histéresis estricta.
- [ ] CA-17d: la orilla es la más alta de los puntos cercanos dentro de `tolerancia_orilla_m`.
- [ ] CA-47: listas de entradas y salidas.
- [ ] Determinismo de las listas: la de entradas y la de salidas van en orden creciente de índice de celda y son idénticas, elemento a elemento, en dos ejecuciones con la misma lámina y con el cauce y sus puntos pasados en otro orden.
- [ ] La histéresis es estado y sobrevive al guardado: GIVEN el escenario de CA-17b con la celda ya Inundada y la superficie en la orilla + 0,17 (dentro de la banda), y otra celda nunca inundada con la superficie a esa misma altura sobre su orilla WHEN se guarda, se carga y se evalúa el día siguiente THEN la primera sigue Inundado, la segunda sigue sin inundar, y el hash y las listas de entradas y salidas son iguales a los de la misma partida seguida sin guardar.

## Hash montado
Toca `CellWaterStates`, que **ya está montado en la raíz** (`SessionWater.cs`), **entra en el hash** (`WaterStateHashing.WriteState`) y **se guarda** (`WriteState` / `ReadState`). Inundado, o lo que se añada para la histéresis, tiene que entrar en los dos. Sin ninguna celda inundada, los bytes hasheados y guardados de un estado fijo no cambian (test con el valor tomado antes del cambio) y el soak solo se compara. Si el hash de la partida de la línea base cambia, se para: renovarla pide OK del usuario (017, D18).

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada — la histéresis se guarda como el propio estado Inundado de la celda en CellWaterStates, sin columna nueva, así que no cambia el formato de la sección]`.
- La línea central del cauce con su fondo y profundidad llega como argumento (generación).
- Manifiesto 2026-12-12b (ADR-0029 D3, D4): si la evaluación entra como proceso nuevo o con una arista nueva, la registra la raíz y se actualiza la lista dorada de orden.

## Fuera de alcance
- El aviso (interfaz/avisos).

## Archivos
- src/Simulation/Water/FloodStates.cs
- src/Simulation/Water/BankElevation.cs
- src/Simulation/Water/CellWaterStates.cs
- tests/Simulation.Tests/Water/FloodStatesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FloodStatesTests"` con firmas vacías que compilan (`BankElevation.TryGetAt` sin orilla, listas vacías, `Evaluate` que no mira la inundación) — 10 fallan, 2 pasan, todos por aserción:
```
CA17b_FallingSurface_LeavesFloodedOnlyBelowMarginMinusHysteresis [FAIL]
  Assert.Equal() Failure: Collections differ  Expected: [Flooded, Flooded, Flooded, Wet]  Actual: [Wet, Wet, Wet, Wet]
CA17d_BankBetweenTwoLoops_IsTheHighestWithinTheTolerance(60, 12500, Wet) [FAIL]
  Assert.True() Failure  Expected: True  Actual: False   (TryGetAt)
CA47_EnteredAndLeft_ListOnlyTheCellsThatChanged_ByIndex [FAIL]
  Assert.Equal() Failure: Collections differ  Expected: [9, 11, 19]  Actual: []
CA17a_…, CA17c_…, Hysteresis_SurvivesSaveAndLoad, CA17b_RisingSurface(0,2001, Flooded) [FAIL]
  Assert.Equal() Failure: Values differ  Expected: Flooded  Actual: Wet
WithoutFloodedCells_TheBytesOfTheStateDoNotChange [FAIL]
  Expected: 0  Actual: 8927541745462651046   → valor tomado con el código de la 025 y fijado en el test
```
Pasan sin implementación, como es de esperar: `CA17b_RisingSurface(0,2, Wet)` (no inunda) y `EnteredAndLeft_AreTheSame_…` (dos listas vacías son iguales); con la implementación prueban lo que dicen.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-025-estados-diarios-por-celda.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
