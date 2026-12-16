# Historia 006: Entradas y salidas por comando, con tipo y dueño declarado

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r2-datos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 6, 13 y 14
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-05, CA-06b, CA-11, CA-11b, CA-11d
**Requisitos**: TR-recur-001 (usa el registro de dueños de `production/stories/comandos/historia-010-registro-de-duenos-de-recursos.md`, que cierra TR-recur-005)
**ADR**: ADR-0003 — Comandos (D6, D10, aprobado)
**Resumen del ADR**: toda entrada o salida es un comando con tipo; recursos rechaza lo que no tenga tipo o cuyo emisor no sea su dueño declarado; dos dueños del mismo par fallan al arrancar.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar forma al emitir y estado al aplicar; entero o nada; formas de devolución de `data/`.
- Prohibido: escribir existencias directamente; `float` en un comando.
- Límite: —

## Criterios de aceptación
- [x] CA-11: entrada sin tipo, con tipo inexistente o emitida por quien no es dueño: las tres rechazadas, nada cambia y el error nombra comando y causa; salida sin tipo o con forma de devolución no listada, igual. — `Apply_EntryWithoutType…`, `Apply_ExitWithoutTypeOrOwner…`, `Apply_Return_NeedsAFormOfTheList` (la causa es el `ReasonCode`; el comando, el contador de rechazos)
- [x] CA-11d: lo emitido por la interfaz o en nombre del jugador se rechaza. — `Submit_EntryByThePlayer_IsRefused`, `Apply_EntryByAMod_IsRejected`
- [x] CA-06b: salida de 0,5 con 0,3: rechazada, siguen 0,3. — `Apply_ExitOfMoreThanThereIs_IsRejectedWhole`
- [x] CA-05: una entrada de 2,5 piezas por comando se rechaza. — `Amount_TwoAndAHalfPieces_CannotBeSentInACommand` (la cantidad de un comando es entera en unidades mínimas: no se puede ni escribir)
- [x] CA-11b: 10 m³ iniciales antes del paso 0 entran; una entrada inicial después se rechaza. — `Apply_InitialEntry_OnlyEntersBeforeTheFirstStepOfTheGame`
- [x] Determinismo: orden de la cola de comandos. — `Apply_CommandsOfOneStep_FollowTheOrderOfTheQueue`
- [x] Rendimiento: sin búsquedas por texto. — el recurso va por entero; el tipo de cambio se busca por `StockFlowId`, como en el registro de comandos (sin medida)

## Notas de implementación
- El registro de dueños (y el error de arranque por dos dueños) es de comandos 010: aquí solo se declaran los dueños de recursos y se rechaza con su consulta.
- Las formas de devolución (`terreno`, `atmosfera`) son una lista de `data/`.

## Fuera de alcance
- Dueños declarados por mods de código: aplazados a la segunda tanda (ADR-0021 D7).

## Archivos
- src/Simulation/Resources/ResourceCommands.cs
- src/Simulation/Resources/ResourceCommandHandlers.cs
- src/Simulation/Resources/ResourceOwnership.cs
- data/recursos/formas_devolucion.jsonc
- tests/Simulation.Tests/Recursos/EntryAndExitTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test … --filter EntryAndExitTests`: 29 de 29 fallan por `System.NotImplementedException` de las firmas (commit `ff47010f`, 2026-12-11).
**Verde final** (lo rellena /dev-story): mismo filtro, 30 de 30. Batería completa: `Simulation.Tests` 5856 de 5856 y `Presentation.Tests` 641 de 641; `dotnet format --verify-no-changes` sin cambios (2026-12-11). `/soak-test` aplazado: no hay SimCli.

## Archivos cambiados
`data/resources/return_forms.jsonc` y su esquema, `src/Content/ResourceCatalogBinding.cs`, `src/Simulation/Resources/ResourceCommands.cs`, `ResourceOwnership.cs`, `ResourceSites.cs` (6) y sus tests (`EntryAndExitTests.cs`, `DataFolderTests.cs`, `WorldTimeDataTests.cs`).

## Desviaciones y decisiones propias
- Rutas en inglés (ADR-0026). Los manejadores van en `ResourceCommands.cs`, como en `ReservationCommands.cs`, y no en `ResourceCommandHandlers.cs`, para no pasar de 6 archivos.
- Comandos `resources.enter` y `resources.leave`; orígenes Sistema y Mod.
- [PREGUNTA: aplicada la recomendada] Cada tipo de cambio es `<sistema>.<nombre>` y se declara con una clase (extracción, producción, inicial, recuperación, consumo, devolución o transformación), que fija si entra o sale.
- [PREGUNTA: aplicada la recomendada] «Antes del paso 0»: la entrada inicial se acepta solo si el comando se aplica en el paso 0.
- [PREGUNTA: aplicada la recomendada] `resources.leave` saca solo lo libre; lo reservado o comprometido sale con los traspasos (009).
- La forma de devolución viaja como entero de carga; los IDs son `terrain` y `atmosphere`.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los de arriba
1. Los comandos `resources.enter` y `resources.leave` no tienen `ICommandCodec` (tampoco los de reservas) — Consecuencia: un guardado con uno pendiente, o una repetición, no puede escribirlo — Propuesta: deuda (disparador: primera historia de guardado que incluya la cola con comandos de recursos).
2. Nada registra aún `ResourceCommands` ni `ResourceOwnership` fuera de los tests (no hay raíz de composición) — Consecuencia: ninguna hasta montar la partida — Propuesta: deuda (disparador: historia que arranque la simulación completa).
3. `DataFolderTests` y `WorldTimeDataTests` repiten la lista de bindings del juego base — Consecuencia: cada tabla nueva obliga a tocar las dos — Propuesta: deuda (disparador: la próxima tabla nueva de `data/`).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-005-sitios-lotes-y-mezcla.md; production/stories/comandos/historia-010-registro-de-duenos-de-recursos.md y la cola de comandos
- Desbloquea: historias 009 y 010

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): BLOCKED
- Contradice ADR-0003 (un comando no lleva texto ni referencias): `resources.enter` lleva `Flow.TextId` y `Lot`, y `resources.leave` lleva `Flow.TextId` y `Variant`. Están fijados como excepciones en `CommandRulesTests.KnownViolations` (`2ade3276`). Contradecir un ADR bloquea (`/story-done`, fase 4) y aceptarlo es del usuario, igual que en comandos 006. Salidas: aceptar las excepciones y cerrar con deuda (TD-408), o cambiar los comandos en una historia propia.
- Lo demás está en regla: CA-11, 11d, 06b, 05, 11b y determinismo con test; test `ff47010f` antes que feat `88a06a40`; build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (deuda TD-409; los códecs ya estaban en TD-378); soak aplazado.

## Bloqueo resuelto (2026-12-11)
- La historia comandos 019 (con la 018) quita el texto y las referencias de `resources.enter` y `resources.leave`: ya no contradicen ADR-0003 y `CommandRulesTests.KnownViolations` está vacía. El estado no se cambia: falta repetir `/story-done`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
