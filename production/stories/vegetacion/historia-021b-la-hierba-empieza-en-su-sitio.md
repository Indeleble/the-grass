# Historia 021b: Al empezar la partida, la ribera ya está verde

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-30)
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
- [x] Al crear la partida, tras asentar el agua y antes del primer paso, la H_ef de cada celda es la suya, h es su objetivo (F8) y la biomasa seca es 0 (regla 27).
- [x] En una partida sin río (`River = false`, SimCli `--no-river`) también se coloca: sin agua en el mapa, la H_ef de cada celda es la del suelo seco (10 %) y h es su objetivo, 0. Con su test.
- [x] Ocurre una sola vez: cargar un guardado no la repite (cargar no pasa por `SettleWater`).
- [x] Con una semilla fija, en el paso 0 hay hierba en la ribera y no a 12 m o más del agua. También con el solver de la tarjeta gráfica: el agua asentada la calcula la CPU.
- [x] La hierba inicial toma la humedad de la misma fuente que el paso diario (`SessionVegetation.MoistureToday`, `SessionVegetation.cs:76-86`). Con una fuente real (puerto distinto de `AbsentCellMoisture`) no se crea `WaterProximityMoisture` (`:36-39`), así que nunca conviven las dos memorias (tope de 128 MB, ADR-0008 D9). Sin fuente real, la cercanía se conserva. Con un test de cada caso.
- [x] Rendimiento: ≤ el de un paso diario (028).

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
- Test: tests/Simulation.Tests/Vegetation/HerbaceousDayStepCostTests.cs
- Test: tests/Simulation.Tests/Session/VegetationStartTests.cs (nuevo)
- Test: tests/Simulation.Tests/Session/VegetationStartCreationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -c Release -m:1 --filter "FullyQualifiedName~HerbaceousStartTests|FullyQualifiedName~VegetationStart|FullyQualifiedName~Start_OfTheWholeMap"`, con solo las firmas (`Start` y `StartGrass` vacíos): 18 fallan y 1 pasa (el suelo a 0 %, cuyo resultado es 0).
- `ANewGame_StartsGreenByTheWaterItHasAndNotFarFromIt`: `Assert.Equal() Failure` · `Expected: Tuple (60, 3000, 0)` · `Actual: Tuple (0, 0, 0)`.
- `ANewGameWithoutItsRiver_FeelsDryGroundEverywhereAndIsBare`: `Expected: [Tuple (10, 0, 0)]` · `Actual: [Tuple (0, 0, 0)]`.
- `ACreatedGame_IsGreenByTheWaterAndBareFromTwelveMetresOnAtStep0`: `Assert.NotEmpty() Failure: Collection was empty`.
- `StartingTheGrassOfAGameThatHasRunAStep_IsRefusedAndChangesNothing`: `Assert.IsType() Failure: Value is null`.
**Verde final** (2026-12-27, commit `5e5253c0e`):
- Rápidas de `TheGrass.sln` (Debug): Presentation 3316 pasan; Simulation 11.052 pasan y 1 omitido; 0 fallan.
- Lentas en Release: `Session`, 36 pasan; `Vegetation`, 8, con una salvedad; `SimCli` y `Content`, 408 pasan. `dotnet format --verify-no-changes` de las carpetas tocadas, sin cambios.
- La salvedad: en la primera pasada de `Vegetation`, con otra sesión compilando, dos bancos se pasaron del límite de 15 ms: el del paso diario de la 028 (20,6 ms) y el nuevo del arranque (15,8 ms). En tres repeticiones seguidas pasaron los dos. Es el efecto de la carga que ya anota la 028.
- Cifras del coste (2026-12-27, `HerbaceousDayStepCostTests` en Release, una pasada, 8 hilos): `start_ms` 6,52, `growing_ms` 8,16 y `withering_ms` 9,15; límite 15 ms. Los 3 bancos de la clase pasan. A la vez había otra sesión (`r1044-051c`) con sus pruebas rápidas en marcha.
- Tras quitar un `using` sin uso de `VegetationStartTests.cs`, los `VegetationStart*` vuelven a pasar (Release).
- `SessionVegetationTests` no ha necesitado cambios: montan la partida sin pasar por la creación.

**Hash nuevo** (SimCli Release, 8 hilos, semilla 1, día 1, con río; una ejecución):

| | Línea base (`baseline-s1-d10.json`) | Con la hierba inicial |
|---|---|---|
| 12:00 | `1622e6deff71784a` | `d0dd847bbbbb5eac` |
| 24:00 | `1ba03d3a9faf04ae` | `52eada2e84f6e527` |

Con `--per-system`, la única sección distinta es `vegetation.herbaceous` (`f0eec56d4fb1ade3` a las 12:00 y a las 24:00). El `data_hash` no cambia.

**Pendiente del usuario**: `baseline-s1-d10.json` queda desfasada desde el primer punto y no se ha renovado; `baseline-s1-d30.json` ya lo estaba desde la 029. El soak no se ha pasado: va con esa renovación.

## Revisión de código
Fecha: 2026-12-27 · Autorrevisión, sin hallazgos abiertos; falta la independiente antes de integrar. Filtro: `comprobar-premisas.ps1` sin hallazgos.
- Determinismo: cada banda escribe solo las celdas de sus trozos, y con 1 y con 8 hilos sale el mismo hash (`Start_WithOneThreadOrMany_GivesTheSameHash`).
- Sin duplicar: el arranque y el día leen la meta de `GoalOf` y la humedad de `MoistureToday`; asentar el agua y colocar la hierba comparten la guarda del paso 0.
- Sin valores nuevos de balance ni cambios en `data/`.
- Deuda EXACTA en los archivos tocados: TD-437 y TD-445 esperan una decisión del usuario; TD-517 (esfuerzo M) no cumple su disparador, porque aquí no se leen el punto de inicio, las plantas ni las formas del valle.

## Dependencias
- Depende de: 029 y 040 (Hechas).
- Desbloquea: 038.
- Conflictos: `GameSession.cs` con render 042.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo; la hierba en grava se revisa aparte (032b queda abierta)
