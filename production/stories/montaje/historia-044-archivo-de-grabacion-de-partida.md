# Historia 044: El archivo de grabación de una partida

> **Épica**: montaje (`production/epics/montaje.md`) · **Estado**: Hecha (2026-12-30) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Rama**: sesion/r1068-grabacion · **Origen**: petición del usuario, 2026-12-28 (ayudas de depuración del MVP), parte 1 de 2; la parte 1 se reparte en 044, 045 y 046 para no pasar de 6 archivos por historia
> **Especificación**: [partida/tiempo](../../../docs/10-sistemas/partida/tiempo/especificacion.md), regla 10 (aprobada)
> **ADR**: ADR-0003 D5, D8 y D11, ADR-0025 D5, ADR-0029 D2 (aprobados) · **Requisito**: TR-tiempo-003
> **Hash**: no cambia. **Paga**: TD-159, TD-173, TD-174, TD-175, TD-177, TD-185, TD-227, TD-254, TD-257 (en la grabación), TD-258, TD-260

## Contexto
`OrderLog` guarda en memoria las órdenes del jugador y `CommandCodecs.WriteOrderLog` sabe escribirlas, pero nada las lleva a disco: si el juego se cierra, se pierden. Aquí se hacen el archivo y su lectura; 045 lo repite en SimCli y 046 lo conecta al juego.

El formato de las órdenes es el que ya existe: cada bloque del archivo es lo que escribe `WriteOrderLog` para un registro de una orden. Lo nuevo es solo la cabecera y la longitud delante de cada bloque, para poder añadir al final y reconocer un final cortado.

## Criterios de aceptación
- [x] CA-H044M-1: GIVEN una sesión que se graba WHEN el jugador da una orden THEN el bloque queda escrito **antes** de que su dueño la aplique y otra vez con su resultado; si el dueño lanza una excepción, la orden ya está en la grabación. — `OrderRecordingTests`
- [x] CA-H044M-2: los comandos de sistemas y mods no se graban. — `OrderRecordingTests`
- [x] CA-H044M-3: GIVEN una grabación leída WHEN se repite desde la misma semilla THEN el hash final es el de la partida grabada y no hay diferencias de resultado. — `SessionRecordingTests`
- [x] CA-H044M-4: si al repetir una orden da otro resultado que el grabado, o no llega a darse, la repetición la nombra con su paso, su secuencia y los dos resultados. — `OrderRecordingTests`
- [x] CA-H044M-5: grabar no cambia el hash de la partida. — `SessionRecordingTests`
- [x] CA-H044M-6: el archivo se lee con otro proceso escribiéndolo, sin cerrarlo, y conserva semilla, hash de `data/`, compilación y mods. — `GameRecordingTests`
- [x] CA-H044M-7: un archivo cortado en cualquier byte del último bloque se lee hasta el bloque anterior y lo dice; uno que no es una grabación se rechaza con `InvalidDataException`. — `GameRecordingTests`
- [x] CA-H044M-8: al crear una grabación quedan como mucho las que se piden, contando la nueva: se borran las más antiguas por nombre y sus archivos acompañantes, y ningún otro archivo de la carpeta. — `GameRecordingTests`
- [x] CA-H044M-9: un fallo de disco al escribir no llega a la simulación: la grabación se detiene y guarda el motivo. — `GameRecordingTests`

## Archivos (5)
`src/Simulation/Commands/CommandQueue.cs`, `src/Simulation/Commands/OrderLogReplay.cs`, `src/Simulation/Session/GameSession.cs`, `src/Content/Saves/GameRecording.cs` (nuevo), `src/Content/Saves/GameRecordingWriter.cs` (nuevo).

## Fuera de alcance
SimCli (045), el juego (046), el agua (047). Grabar una partida cargada: el juego todavía no carga partidas; una grabación empieza siempre en el paso 0.

## Dependencias
Ninguna.

## Evidencias
**Fallo inicial** (17 de 18 fallan; pasa la de que grabar no cambia el hash): `Apply_AnOrder_IsRecordedBeforeItsOwnerIsAskedAndAgainWithItsResult`, Expected "recorded", Actual "asked"; `Apply_CommandsOfASystemAndAMod_AreNotRecorded`, Expected 2, Actual 0.

**Arreglo de la revisión previa (hallazgo 2), fallo inicial**: `Differences_OfAnOrderRecordedWithoutItsResult_AreNoneAndItIsCounted`, Assert.Empty, Collection was not empty; `Replay_OfAnOrderWithoutItsResult_GivesItWithoutADifference`, Expected (2, 1), Actual (2, 0).

**Deudas de la cola (TD-173, 174, 175, 227)**: tests en `ddb120438`, antes del cambio de `878432199`: `ApplyPending_AfterAHandlerThrew_SaysSoAndKeepsWhatItThrew`, `ApplyWithoutAStep_LeavesThePlayersOrdersForTheFirstStep`, `RequireHandlers_WithATypeThatHasNone_ThrowsNamingOnlyIt`, `ApplyingWithoutAStep_IsOnlyForTheCreation` y `ASinkByItsId_IsOnlyForWhoMountsTheGame`. **El fallo inicial de estos tests no se conserva**: no quedó anotada la aserción que fallaba.

**Deudas solo de tests (TD-159, 177, 185, 254)**: `49e3c1513`, sin cambio de producción.

**Coste por comando (TD-176, no se paga aquí)**: `8bc425ee3` lo mide para 10, 1000 y 10 000 órdenes por paso y lo escribe en la salida del test, pero **la cifra no se conserva**, ni las condiciones en que se midió. La medida queda para la tanda C6, con la máquina en reposo; TD-176 sigue abierta.

**Verde final** `OrderRecordingTests`, `GameRecordingTests`, `SessionRecordingTests` y los que ya había de `OrderLog` y `CommandQueue`, en verde. El juego real, arrancado con Godot headless y matado a la fuerza, deja una grabación que se lee y se repite.

## Revisión de código
Autorrevisión de la sesión, 2026-12-28 (falta la independiente, `previa-r1068-grabacion.md`). La grabación escucha a la cola y no es estado: ni el hash ni el guardado la conocen. Cada orden cuesta dos escrituras pequeñas y solo cuando se da. TD-260 pagada: la ida y vuelta de una orden con array se compara por los bytes de su códec (`CommandCodecTests.WriteThenReadOrderLog_WithAnArray_GivesTheSameBytes`, que pasa a la primera: la repetición solo compara resultados) y `LoggedOrder` lo dice. Comprobado tras ello: rápidas, Simulation 11110 (1 omitida) y Presentation 3482; lentas de lo tocado en Release, 465; día 1 12:00 `d0dd847bbbbb5eac`.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: el hash no cambia; día 1 con río y semilla 1 igual a la línea base (12:00 `d0dd847bbbbb5eac`, 24:00 `52eada2e84f6e527`).
- [x] Si cambia lo visible: no cambia nada visible.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: decisiones menores sin recopilar
