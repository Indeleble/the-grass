# Historia 021b: Al empezar la partida, la ribera ya está verde

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: En curso (r1041; lista desde r1003, 2026-12-27, contra `main` en `5ca75e99c`: 029 y 040 Hechas; 4 archivos de producción)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1041-veg021b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 27
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-35 (con el estado inicial)
**Requisitos**: TR-agua-017
**ADR**: [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado); [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado)
**Resumen del ADR**: 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios; 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos.
**Versión del ADR**: 0013 = 2026-12-01, 0029 = 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Al crear la partida, tras asentar el agua y antes del primer paso, la H_ef de cada celda es la suya, h es su objetivo (F8) y la biomasa seca es 0 (regla 27).
- [ ] En una partida sin río (`River = false`, SimCli `--no-river`) también se coloca: sin agua en el mapa, la H_ef de cada celda es la del suelo seco (10 %) y h es su objetivo, 0. Con su test.
- [ ] Ocurre una sola vez: cargar un guardado no la repite (cargar no pasa por `SettleWater`).
- [ ] Con una semilla fija, en el paso 0 hay hierba en la ribera y no a 12 m o más del agua. También con el solver de la tarjeta gráfica: el agua asentada la calcula la CPU.
- [ ] La hierba inicial toma la humedad de la misma fuente que el paso diario (`SessionVegetation.MoistureToday`, `SessionVegetation.cs:76-86`). Con una fuente real (puerto distinto de `AbsentCellMoisture`) no se crea `WaterProximityMoisture` (`:36-39`), así que nunca conviven las dos memorias (tope de 128 MB, ADR-0008 D9). Sin fuente real, la cercanía se conserva. Con un test de cada caso.
- [ ] Rendimiento: ≤ el de un paso diario (028).

## Notas de implementación
- `SessionWaterSettlement.Settle` ya deja los estados de las celdas como al cierre de un día (`SessionWaterSettlement.cs:21-22`), así que la cercanía (040) da humedad en el paso 0. No se engancha dentro de `GameSession.SettleWater` (`GameSession.cs:218-226`), que no se llama sin río: un método propio de `GameSession` que `SettlementStep` (`SessionCreationSteps.cs:34-42`) llama después de asentar, fuera del `if (river)`. No hace falta guardar si ya ocurrió.
- El cálculo va en un método nuevo de `HerbaceousDayStep` (ahí están las metas por celda, `_goals`, y el refresco de las celdas libres): H_ef = la humedad del suelo y h = su meta, sin memoria ni ritmo de crecimiento. No se imita con un `Run` de muchos días.
- Los tests de `SessionVegetationTests` que den por hecho que la partida nace sin hierba se ajustan.
- Cambia la línea base: se renueva con OK del usuario, a la vez que la de la 029 si van en la misma tanda.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousDayStep.cs
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionCreationSteps.cs
- Test: tests/Simulation.Tests/Vegetation/HerbaceousStartTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -c Release -m:1 --filter "FullyQualifiedName~HerbaceousStartTests|FullyQualifiedName~VegetationStart|FullyQualifiedName~Start_OfTheWholeMap"`, con solo las firmas (`Start` y `StartGrass` vacíos): 18 fallan y 1 pasa (el suelo a 0 %, cuyo resultado es 0).
- `ANewGame_StartsGreenByTheWaterItHasAndNotFarFromIt`: `Assert.Equal() Failure` · `Expected: Tuple (60, 3000, 0)` · `Actual: Tuple (0, 0, 0)`.
- `ANewGameWithoutItsRiver_FeelsDryGroundEverywhereAndIsBare`: `Expected: [Tuple (10, 0, 0)]` · `Actual: [Tuple (0, 0, 0)]`.
- `ACreatedGame_IsGreenByTheWaterAndBareFromTwelveMetresOnAtStep0`: `Assert.NotEmpty() Failure: Collection was empty`.
- `StartingTheGrassOfAGameThatHasRunAStep_IsRefusedAndChangesNothing`: `Assert.IsType() Failure: Value is null`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 029 y 040 (Hechas).
- Desbloquea: 038.
- Conflictos: `GameSession.cs` con render 042.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
