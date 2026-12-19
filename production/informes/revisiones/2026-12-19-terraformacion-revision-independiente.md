# Revisión independiente: módulo terraformación (51 historias `Hecha`)

Sesión de solo lectura `r353-revision-terraformacion`, 2026-12-19. Regla 1 de «Revisión independiente y agentes especialistas» (`.claude/rules/sesiones.md`), decisión del usuario del 2026-12-19 (revisar lo anterior a la norma por módulos y por riesgo).

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/World/Terraforming` y `-Ruta src/Simulation/Roads`: sin hallazgos.
- Última batería: `production/informes/baterias/2026-12-19-bateria.md` (c0f6c8e2, PASS, 1732 + 9398). No he compilado ni pasado tests (batería completa en marcha).
- No repito lo ya registrado: retro de terraformación (fuga de `GiveUpBattersOver`, historia 039 bloque B), deuda TD-456 a TD-512 (solape O(n), `SegmentOrder` estricto, `release_stalled_earth` sin piedra, existencias sin posición, muro doble en una celda, etc.), las `[PREGUNTA]` aplicadas de 016c-2 y 019b (en validación el relleno no reserva) y lo de `hallazgos-abiertos.md`.

## Qué he leído
- Estado y guardado: `WorkOrders` (+ `.Saving`, `.Roads`), `Segments`, `Walls`, `Stockpiles` (+ `Saving`), `LiveOutcrops`.
- Reservas y cierres: `EarthReservations`, `CommittedEarth` (con `release_ended_order` y `release_stalled_earth`), `ReserveEarth`, `CancelWorkOrderHandler`, `ClosingBatters` (plan y reparto), `SetAsideRelocation`, `ClearingOfStores`.
- Ejecución: `ApplySegmentHandler`, `ValidationModeExecutor`, `UnderwaterProcess`, `StockpileSurplus`, `StockpileCommands` (vaciar, recibir, retirar), `StockpilePlacement`, `WallDemolition`, `WorkOrderBatch`, `ConfirmWorkOrderHandler`, `EarthworksPublisher`, `JunctionPlatform`, `RockWork`, `SegmentWork`.
- Montaje: `Session/SessionTerraforming.cs`, `SessionStates.Hashed`. Datos: `data/world/terraforming/terraforming.jsonc`.
- Tests por muestreo: `UnderwaterTests`, `WallDemolitionTests`, `EarthReservationTests`, `CancelClosingTests`.
- No he leído a fondo: `WorkOrderValidation`, `WallSupport`, `SlopeCheck`, `Batters`, `RoadWorkOrders`, `ConfirmWorkOrderCodec`.

Comprobado y bien:
- **Hash y guardado.** Todo el estado de órdenes, tramos (reservas y comprometido incluidos), muros, escalones abiertos, lotes y nodos entra en `WriteState`/`ExportState` con IDs de texto para el contenido (`WorkOrders.Saving.cs:37-124`); acopios y afloramientos también (`StockpilesSaving.cs`, `Outcrops.cs:78-125`); los cuatro están en `SessionTerraforming.States` y en `SessionStates.Hashed`. La carga valida antes de tocar nada.
- **Determinismo.** Ningún `Dictionary`/`HashSet` se recorre donde el orden cuenta: `ClosingBatters.OwnersOf` solo se consulta por clave, `JunctionPlatform.Lay` y `ApplySegmentHandler.EditsOf` ordenan antes de salir; todo lo demás va por `LiveRows` (id ascendente).
- **Aritmética de trabajo.** `RockWork` y `SegmentWork` con `Int128` y `checked`, sin redondeos intermedios; constantes solo de unidades, con comentario.
- **Lotes y grupos.** Bits 61/62 para grupos de lote y de camino sin choque; `ForgetBatchIfDone` no olvida mientras un muro terminado guarda piedra de un corte del lote.

## Hallazgos

### H1 (medio) · Un muro hecho sin material devuelve piedra al demolerlo
- `ApplySegmentHandler.cs:235-238`: en modo de validación un tramo de muro se aplica sin reserva (solo espera al vaciado). `ApplySegmentHandler.cs:165-177`: al demolerlo, `TakeDown` mete en acopios `need.Quantity - Free(...)`, y `Free` (`:180-191`) devuelve 0 si no hay reserva.
- Escenario: modo de validación (el del primer hito), muro de piedra de 5 celdas confirmado y terminado sin piedra en ningún sitio; `terraforming.demolish_wall` (origen `Player`, `DemolishWall.cs:22`) → el acopio recibe toda la piedra de la cara. Repetirlo fabrica piedra sin límite (Pilar 3, F3 `A_demolido`: «el recuperado»). `WallDemolitionTests.cs:273` fija ese comportamiento como esperado.
- Arreglo sugerido (historia nueva, 2 archivos: `ApplySegmentHandler.cs`, test): recuperar solo lo que el muro tomó (su reserva); sin reserva, nada. O decidir con el usuario que el modo de validación sí crea material y anotarlo junto a la `[PREGUNTA]` de 019b.

### H2 (medio) · El cierre cuenta tierra de acopios mojados que luego no puede reservar
- `EarthReservations.cs:82-91`: `AvailableEarthCm3` suma la tierra libre de **todos** los acopios y todo lo comprometido; `Reserve` (`:152-160`) solo mira `SourcesNear`, que salta los mojados (`StockpilePlacement.cs:59-60`) y el comprometido de un sitio mojado.
- Escenario: encargo empezado con su única tierra en un acopio con agua (regla 14); se cancela → `CancelWorkOrderHandler.cs:110` pasa esa tierra a `ClosingBatters`, que planea un talud de relleno en vez de un escalón abierto `NoEarth` (`ClosingBatters.cs:194`); `Reserve` (`:189-197`) falla y el relleno de cierre queda `Pending` sin tierra, y el encargo `Closing`, hasta que el acopio se seque. Es un cruce «cancelar + agua» sin test (`AvailableEarthCm3` no tiene ninguno con acopio mojado).
- Arreglo sugerido (1 archivo + test): que `AvailableEarthCm3` use los mismos `SourcesNear` y el mismo filtro de sitio que `CandidatesFor`, y redondee a unidades igual que `Reserve` (ver H4).

### H3 (medio, latente) · Nadie consume lo reservado: el relleno o el muro terminados lo dejan apartado en el acopio para siempre
- `IStorageSites` (`Resources/StorageSites.cs:15-56`) no tiene operación para sacar material; `ApplySegmentHandler.cs:43-52, 252-254` aplica las capas reservadas de un relleno y no toca el almacén. La reserva queda en el tramo terminado y en el acopio (`ContentOf` la cuenta, el acopio no se puede retirar, ocupa capacidad). Para el muro es el modelo elegido (`SetAsideRelocation.cs:34-40`, `WallDemolitionTests.cs:388`: la piedra «sigue» en el almacén mientras el muro está en pie).
- Escenario: en cuanto algo emita `terraforming.reserve_earth` (registrado, `SessionTerraforming.cs:111`), cada relleno con reserva deja su tierra dos veces: en el suelo y apartada en el acopio. Cuando `construccion/obras` consuma las reservas al entregar (`resources.leave` con `Reservation`), `TakeDown.Free` y `SetAsideRelocation` harán `Unreserve`/`Move` de algo que ya no está.
- Arreglo sugerido: no es una historia de código todavía; un criterio en la historia de obras que emita `reserve_earth` (o puerto primero, práctica 6): definir quién consume la reserva y que el tramo terminado la suelte. Mientras, no emitir `reserve_earth` en el modo de validación.

### H4 (menor) · Las reservas redondean cada lote a la baja por separado
- `EarthReservations.cs:166, 173, 197`: cada candidato es `cantidad / 400` (truncado). `StockpileSurplus.cs:138-149, 163`: el comprometido de un corte se parte entre acopios por el hueco que queda, que deja de ser múltiplo de 400 cm³ en cuanto un acopio tiene piedra recuperada (H1) o algo recibido a mano.
- Escenario: corte y relleno equilibrados; el comprometido llega partido 1,5 + 1,5 unidades → `Reserve` ve 1 + 1 < 3 y devuelve `null` aunque la tierra esté; sin otra tierra libre, el relleno espera sin fin. Además, un candidato comprometido de menos de 400 cm³ entra con 0 unidades (no se filtra, a diferencia de los libres en `:174`) y `Draw` (`:200-216`) apunta fuentes de cantidad 0.
- Arreglo: en la limpieza (sumar por sitio y variante antes de truncar; filtrar `Units > 0`).

### H5 (menor) · Dos procesos recorren cada paso todos los tramos de la historia de la partida
- `ValidationModeExecutor.cs:20-34` y `UnderwaterProcess.cs:41-52` llaman a `AppendInServiceOrder` cada paso; los encargos terminados nunca salen de la tabla, y con lotes `AppendWhere` (`WorkOrders.cs:449-458`) recorre todas las filas una vez por lote (O(filas × lotes)). Coste por paso que crece con la partida, no con lo pendiente. TD-463 solo cubre la consulta de solape.
- Arreglo: medir en la 023 (soak) y, si pesa, un índice de tramos vivos. Añadir a TD-463 como disparador.

### H6 (menor) · Un vaciado sin sitio se reintenta entero cada paso
- `ApplySegmentHandler.cs:83-106`: `NoRoom` deja el tramo `Pending`; el ejecutor lo reenvía cada paso y `ClearingOfStores.Clear` rehace `RoomsOutside` y la suma de contenidos. Correcto, pero gasto fijo mientras dure.

### Menores de limpieza (una línea cada uno)
- M1 `CommittedEarth.cs:111`: `Take` busca el registro con un `while` sin tope; un invariante roto da `IndexOutOfRange` en vez de un error con nombre.
- M2 `UnderwaterProcess.cs:34-35` recalcula el umbral de entrada que `Stockpiles.cs:56-57` ya tiene (`_entersWaterAtMm`): dos fuentes del mismo número.
- M3 `Walls.cs:257-270`: la carga no comprueba que el tramo de cada sección exista y sea de muro.
- M4 `StockpileCommands.cs:204-222`: vaciar calcula el hueco de los receptores sin lo que ya va en camino; dos órdenes seguidas mandan de más (luego `Full` en la recepción).
- M5 `Stockpiles.cs:125-126`: `OfSite` reserva una lista y recorre todos los acopios en cada consulta.
- M6 `[PREGUNTA: aplicada la recomendada]` sin confirmar en código: `EarthReservations.cs:143` (almacenes sin posición, por sitio) y `SessionTerraforming.cs:173` (sustrato del relleno en validación).

### Ya registrado, pero sin historia que lo cierre
- `LiveOutcrops.Cut` no tiene ninguna llamada en `src/` (`Outcrops.cs:53`): el volumen vivo de los afloramientos (regla 7, CA-68 de la 013 `Hecha`) nunca baja en una partida; se guarda y se hashea siempre el inicial. Anotado como deuda en la ficha de montaje 020b (punto 3) y fuera del alcance de la 039. **Gravedad medio**: según la regla 2b necesita historia (2 archivos: `ApplySegmentHandler.cs` pasando solo el intervalo de roca, como pide la revisión de la 013, y `SessionTerraforming.cs`).

## Recomendación sobre los menores
- **Agrupar en una historia de limpieza** (≤ 4 archivos: `EarthReservations.cs`, `CommittedEarth.cs`, `UnderwaterProcess.cs`, `Walls.cs`): H4, M1, M2, M3.
- **Al disparador de TD-463 / historia 023:** H5 y H6 (medir antes de tocar).
- **Descartar por ahora:** M4 (lo corrige la recepción, que rechaza con `Full`; revisar cuando exista el transporte real), M5 (pocas decenas de acopios; vuelve con TD-506).
- **M6:** a la lista de decisiones del usuario, no es código.

## Veredicto por submódulo
| Submódulo | Veredicto | Historias `Hecha` afectadas |
|---|---|---|
| Encargos, tramos, confirmar y lote (`WorkOrders`, `Segments`, `ConfirmWorkOrder*`, `WorkOrderBatch`) | CON SUGERENCIAS (H5) | 004, 006, 007, 019-1, 019-2, 019-3 |
| Aplicar en validación (`ApplySegmentHandler`, `ValidationModeExecutor`) | CON DEFECTOS (H1, H3, H6) | 008, 012-2, 012b-2 |
| Reservas y tierra comprometida (`EarthReservations`, `CommittedEarth`, `ReserveEarth`) | CON DEFECTOS (H3, H4, M1) | 011a, 011b, 012-3 |
| Cierres y cancelación (`CancelWorkOrderHandler`, `ClosingBatters`, `OpenSteps`) | CON DEFECTOS (H2) | 015, 016a, 016b-1, 016b-2, 016b-3, 016c-2 |
| Acopios y vaciado (`Stockpiles`, `StockpileSurplus`, `ClearingOfStores`, `SetAsideRelocation`, `StockpileCommands`) | CON SUGERENCIAS (H4, M4, M5) | 010b-1, 010b-2a, 016c-1, 016c-3, 026 |
| Muros y demolición (`Walls`, `WallPlan`, `WallDemolition`) | CON DEFECTOS (H1, M3) | 012-1, 012b-1, 012b-2, 027 |
| Roca y afloramientos (`RockWork`, `LiveOutcrops`) | CON DEFECTOS (`Cut` sin conectar) | 013 |
| Agua (`UnderwaterProcess`, agua de acopios) | CON SUGERENCIAS (H2 es su cruce, M2) | 017, 018 |
| Guardado y hash (`*.Saving`, `StockpilesSaving`, `Outcrops`) | SÓLIDO | 022a, 022b, 040 |
| Caminos (`WorkOrders.Roads`, nodos, plataforma) | SÓLIDO en lo leído (deuda ya registrada TD-460, TD-508, TD-509) | 014a-1, 014a-2, 014a-3, 014c, 041 |

Hallazgos: 0 serios, 4 medios (H1, H2, H3 y el de `LiveOutcrops.Cut`, ya registrado pero sin historia) y 9 menores (H4-H6, M1-M6).
