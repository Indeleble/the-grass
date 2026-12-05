# Historia 009: Limpieza del azar

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-azar-009
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), determinismo
**Pruebas**: criterios de ADR-0005 (batería estadística y vectores dorados)
**Requisitos**: TR-determinismo-001, TR-determinismo-002
**ADR**: ADR-0005 — Azar por clave (estado: aprobado)
**Resumen del ADR**: fuente de azar por clave sin estado, con propósitos declarados una sola vez.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation, tests
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: ningún valor tirado cambia.
- Prohibido: cambiar los vectores dorados.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] TD-014: desde fuera de `Simulation` no se puede crear un `RollPurpose` saltándose el registro. — `RollPurpose_HasNoPublicConstructorNorSetter`, `Registry_HasNoPublicMethodThatTakesAHashFunction` (queda `default(RollPurpose)`, ver Desviaciones)
- [x] TD-044: `RealDraws_WithoutIndex_AreTheFirstRoll` distingue la primera tirada de otra, con varias claves. — el propio test, 6 claves
- [x] TD-045: el comentario de la tabla dorada dice que un cambio en los bits de la clave exige ADR. — comentario en `KeyedDistributionsTests.cs`
- [x] TD-058, TD-059, TD-060: la batería mide los bits bajos, rechaza también la cola baja del ji cuadrado y barre la tercera palabra y pares diagonales. — `LowBitsUniformity_*`, `*_SourceMoreRegularThanChance_IsRejected`, `NeighborCorrelation_*`, `Run_WholeBattery_ChecksBothEndsOfTheBitsAndEveryAxisAndDiagonal`
- [x] Los vectores dorados no cambian. — `Bits_GoldenTable_MatchesBitForBit`, `KeyedDraws_GoldenTable_MatchBitForBit`, sin cambios en sus filas

## Notas de implementación
- Origen: triaje de deuda del 2026-12-04. Si cerrar el constructor obliga a tocar más archivos, parar y consultar.

## Fuera de alcance
- TD-005 (coste de H): espera a la primera historia de vegetación.

## Archivos
Siete: el usuario permitió (2026-12-05) pasar de 6 si hacía falta, incluido lo que obligara cerrar el constructor de `RollPurpose`.
- src/Simulation/Randomness/RollKey.cs
- src/Simulation/Randomness/RollPurposeRegistry.cs
- src/Simulation/Randomness/KeyedRandom.cs (solo el comentario de `InternalsVisibleTo`)
- tests/Simulation.Tests/Randomness/RollPurposeRegistryTests.cs
- tests/Simulation.Tests/Randomness/KeyedDistributionsTests.cs
- tests/Simulation.Tests/Randomness/StatisticalBattery.cs
- tests/Simulation.Tests/Randomness/KeyedRandomStatisticsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~KeyedRandomStatisticsTests|FullyQualifiedName~RollPurposeRegistryTests|FullyQualifiedName~KeyedDistributionsTests"`
- `RollPurpose_HasNoPublicConstructorNorSetter`: `Assert.Empty() Failure: Collection: [Void .ctor(UInt64)]`
- `Registry_HasNoPublicMethodThatTakesAHashFunction`: `Assert.DoesNotContain() Failure: Filter matched in collection` (`Func<string, ulong> hash`)
- `Uniformity_SourceMoreRegularThanChance_IsRejected`: `Measurement { ... Statistic = 0,012288, Limit = 347,7, Passed = True }`
- `LowBitsUniformity_*`: `NotImplementedException` en `StatisticalBattery.LowBitsUniformity`
- `NeighborCorrelation_*` por la tercera palabra y las diagonales, `Run_WholeBattery_ChecksBothEnds…` y el resto de `Run_*`: `NotImplementedException` en `StatisticalBattery.KeyAt`

Sin fallo inicial (criterios que endurecen o documentan código que ya funciona):
- TD-044: `RealDraws_WithoutIndex_AreTheFirstRoll` (6 claves) pasa. Comprobado que detecta la rotura: con `UnitBelow(..., uint index = 1)` fallan los 6 casos; cambio revertido.
- TD-045: solo comentario.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 1671 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` limpio.
El generador actual pasa todas las medidas nuevas de la batería sin tocar ni él ni los umbrales. La batería entera tarda unos 4 s (presupuesto: 30 s).

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario): desviación aceptada.
- ADR-0005 dibuja `public readonly record struct RollPurpose(ulong Hash);`: ahora el constructor es interno y `Hash` no tiene `init`. No cambia ningún valor.
- `default(RollPurpose)` (hash 0) sigue pudiéndose escribir fuera de `Simulation`: C# no permite prohibirlo en una estructura.

## Decisiones propias
- La sobrecarga `RollPurposeRegistry.Validate(textIds, hash)` pasa a interna: con ella se podía fabricar un propósito con cualquier hash.
- Cola baja del ji cuadrado: 179,4 (255 grados de libertad, cola de 1e-4, la misma probabilidad que la alta).
- «Bits bajos»: los 8 de menor peso, con los mismos límites que los altos.
- «Pares diagonales»: las 6 parejas de componentes (entidad, día, índice, tercera palabra) avanzando a la vez; solo correlación. La tercera palabra parte de 0, así que las muestras que ya se medían no cambian.
- En la batería, `KeyAxis` pasa a `KeyAxes` (`[Flags]`) y `Measurement` dice qué comprobación es.
- Sin subagentes: implementó y revisó la propia sesión.

## Dependencias
- Depende de: production/stories/azar-determinista/historia-008-azar-de-mods.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 5 de 5 (aplazados: ninguno) · **Desviaciones**: soak aplazado hasta que exista SimCli (NOT ASSESSED, aceptada por el usuario); sin /story-readiness y 7 archivos de código y tests (permiso del usuario, 2026-12-05); constructor de `RollPurpose` interno frente al esquema de ADR-0005, que no se toca (documento aprobado) · **Evidencias**: `RollPurposeRegistryTests`, `KeyedDistributionsTests`, `KeyedRandomStatisticsTests`; tras `git merge main`, `dotnet test tests/Simulation.Tests` 1704 pasan, 0 fallan; build sin warnings y format sin cambios; test (4101fa3) antes que implementación (5e66a31), refactor aparte (114af79); sin soak
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (en la sesión de desarrollo), sin cambios obligatorios. Arreglada la sugerencia de la batería repetida: `KeyedRandomStatisticsTests` comparte una ejecución (`KeyedBatteryRun`) y la clase pasa de 19 s a 7 s, sin cambiar comprobaciones, umbrales ni valores. `default(RollPurpose)` queda como TD-110; las demás sugerencias (correlación desde una sola clave base y desfase 1, guardas por reflexión que no cubren una futura fábrica, antidiagonales sin medir), descartadas por el usuario · **Captura revisada por**: N/A
**Deuda**: resueltas TD-014, TD-044, TD-045, TD-058, TD-059 y TD-060; nueva TD-110

## Decisiones fuera del diseño
- La sobrecarga `RollPurposeRegistry.Validate(textIds, hash)` pasa a interna (`RollPurposeRegistry.cs`) · se queda, 2026-12-05
- Cola baja del ji cuadrado en 179,4 (`StatisticalBattery.cs`) · se queda, 2026-12-05
- «Bits bajos»: los 8 de menor peso, con los límites de los altos (`StatisticalBattery.cs`) · se queda, 2026-12-05
- «Pares diagonales»: las 6 parejas de componentes, solo correlación; la tercera palabra parte de 0 (`StatisticalBattery.cs`) · se queda, 2026-12-05
- `KeyAxis` pasa a `KeyAxes` (`[Flags]`) y `Measurement` dice qué comprobación es (`StatisticalBattery.cs`) · se queda, 2026-12-05
- Sin subagentes: implementó y revisó la propia sesión · se queda, 2026-12-05
