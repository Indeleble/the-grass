# Historia 010b-1: Acopios que coloca el jugador

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r101-tierra
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Origen**: partición de la historia 010b (D52, `production/informes/decisiones-2026-12-12.md`).
**Condición previa**: reclamar `src/Simulation/World/Terraforming/`, `src/Simulation/Resources/` y sus carpetas de tests.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24l, CA-29d (la parte del acopio del jugador), CA-69a (la parte del jugador), CA-69b, CA-69c, CA-93b, CA-93f
**Requisitos**: TR-terra-002
**ADR**: ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación; ADR-0003 (estado: aprobado); ADR-0029 (estado: aprobado), raíz de composición
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; ocupa celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar o sacar de un acopio con agua.
- Límite: `stockpile_capacity_m3`.
**Comprobado en el código (2026-12-13)**: 010a está en `main` (`TerrainEdit.CloseToWalking` y `OpenToWalking`); `TerraformingDefinition` da `StockpileCapacity`, `StockpilePreparation` y `UnderwaterHysteresisM`; la lámina visible es `HydrologyParameters.VisibleMinDepthM`; existen `SiteKind.Storage`, `resources.set_storage_availability`, `WorkOrders.TryGetUnfinishedAt` e `Indexing/NearestSearch`. `ResourceSites.Create`, `Deposit`, `TryWithdraw` y `Retire` son internos, así que hace falta una puerta pública en `Resources` (`StorageSites.cs`). `ITerrainEditor` solo puede llegar a manejadores de comandos (`TerrainEditorArchitectureTests`).

## Comprobación de preparación (2026-12-13, sesión r99-historias, contra `main` d225e1dc)
**READY**: criterios comprobables; especificación y ADR aprobados; dependencias implementadas; 6 archivos; las dos decisiones propias van marcadas con la recomendada. No existe aún nada de acopios en `src/`. `pruebas.md` sigue en borrador, como en el resto de la épica.

## Criterios de aceptación
- [x] CA-24l: colocar un acopio sobre un almacenamiento se rechaza con su motivo; sobre un camino o un montón se admite. Tampoco se coloca sobre un edificio, bajo el tablero de una pasarela ni en la huella de un encargo sin terminar (regla 5). — `Place_OnWhatCannotHoldIt_…, Place_OverALoosePile_…, Place_InTheFootprint…`
- [x] CA-69a (jugador): preparar un acopio cuesta `stockpile_preparation_h` de trabajo; hasta entonces no recibe nada. — `Placed_CostsItsPreparation_…`
- [x] CA-69b: al vaciarlo, su contenido libre va a los demás acopios por cercanía (empate por identificador), con un doble de transporte; lo que no cabe se queda. — `Empty_HaulsTheContent…, Empty_Skips…`
- [x] CA-69c: se retira solo si está vacío y sin reservas. — `Retire_TheEmptyOneGoes_…`
- [x] CA-29d (jugador): vacío y sin reservas, el acopio del jugador se queda. — `Emptied_ThePlayersStockpileStays`
- [x] CA-93b: un acopio con agua se admite, pero no se prepara, no recibe ni entrega; lo que guarda sigue en las existencias. — `Place_OnWater_…, Wet_NothingGoesInOrOut_…`
- [x] CA-93f: entra «con agua» con 70 mm, no con 69, sigue con 50 y sale con 49 (lámina visible 50 mm, histéresis 20 mm). — `Wet_EntersFrom…, Wet_LeavesOnly…`
- [x] Un acopio corta el paso mientras guarde algo y deja de cortarlo al vaciarse. — `Walking_IsClosedWhileItHoldsSomething`

## Notas de implementación
- El agua se pregunta por una interfaz inyectada (doble en los tests). La evaluación de «con agua» es un método de `Stockpiles`: **el proceso de la fase 2 que lo llama va con la historia 017** `[PREGUNTA: aplicada la recomendada]`.
- Dónde hay edificios, almacenamientos y pasarelas lo dice otra interfaz inyectada, con doble.
- La celda se cierra y se abre con la edición de ocupación de la 010a. `[PREGUNTA: aplicada la recomendada]` En esta historia todo cambio de contenido de un acopio pasa por comandos de terraformación, que ponen al día la ocupación; cuando el transporte mueva contenido, su historia usa los mismos comandos.
- `StockpileCommands.cs` declara los comandos (colocar, preparar, recibir, vaciar y retirar; IDs propuestos al glosario) y su `Register`; los códecs van en `StockpileCodecs.cs`. El registro real sigue ADR-0029.
- El estado expone las celdas que deben estar cerradas, para que la 022 las reconstruya al cargar.

## Fuera de alcance
- Sobrante de las obras, acopio automático, CA-24i y valores de suelo de la tierra excavada (010b-2). Reservas (011). Transporte real. Absorber montones (024).

## Archivos
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- src/Simulation/World/Terraforming/StockpileCodecs.cs
- src/Simulation/World/Terraforming/StockpilePorts.cs
- src/Simulation/Resources/StorageSites.cs (crear, retirar y mover el contenido de un sitio de almacenamiento desde su dueño)
- tests/Simulation.Tests/World/Terraforming/StockpileTests.cs

6 archivos de 6, sin contar el de test. Si no cabe, se para y se consulta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~StockpileTests"`, con solo firmas: fallan todos los casos (`Place_*`, `Placed_*`, `Prepare_*`, `Receive_*`, `Empty_*`, `Retire_*`, `Wet_*`, `Walking_*`, `State_*`, `Register_*`, `Codecs_*`) con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 7056 + 1231 pasan, 0 fallan; lentas de `Resources`, `World` y `Architecture`: 239 pasan; `dotnet build` sin warnings y `dotnet format --verify-no-changes` limpio. SimCli no registra los acopios: su hash no cambia y no se ha renovado la línea base (sin soak).

## Dependencias
- Depende de: production/stories/terraformacion/historia-010a-ocupacion-en-la-rejilla.md (implementada), production/stories/terraformacion/historia-006-encargos-como-estado.md (implementada) y production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md (implementada)
- Desbloquea: historia 010b-2 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones y decisiones propias
- `[PREGUNTA: aplicada la recomendada]` La huella del acopio son las celdas que da el comando de colocar (una o varias); la huella «según su capacidad» queda para arquitectura.
- `[PREGUNTA: aplicada la recomendada]` Dos acopios no se solapan (`StockpileInFootprint`).
- `[PREGUNTA: aplicada la recomendada]` `prepare_stockpile` y `stockpile_receive` son solo del sistema; colocar, vaciar y retirar, también del jugador y de mods.
- La cercanía entre acopios se mide entre los centros de sus huellas.
- IDs para el glosario: `terraforming.place_stockpile`, `terraforming.prepare_stockpile`, `terraforming.stockpile_receive`, `terraforming.empty_stockpile`, `terraforming.retire_stockpile` y el sistema `world.terraforming.stockpiles`.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Stockpile*.cs`, `StorageSites.cs`, `StockpileTests.cs`. Revisión de la propia sesión.
1. Nada pone como no disponible el sitio de un acopio con agua: sus reservas por existencias siguen siendo posibles — Consecuencia: incumpliría «una reserva nueva se salta los acopios con agua» — Propuesta: deuda (disparador: historia 017, que llama a `EvaluateWater` y debe emitir la disponibilidad).
2. La ocupación solo se pone al día con comandos de terraformación; una salida por comandos de recursos deja las celdas cerradas — Consecuencia: celdas intransitables sin motivo — Propuesta: deuda (disparador: historia de transporte, o la primera que saque material de un acopio).
3. Vaciar no cuenta lo que ya va en camino: repetido antes de entregar, pide lo mismo dos veces — Consecuencia: pedidos de transporte de más — Propuesta: deuda (disparador: historia de transporte).
4. Recibir no filtra el recurso (solo tierra, piedra y madera de obra según la regla 5) — Consecuencia: un emisor podría dejar grano o leña — Propuesta: deuda (disparador: primer emisor real; el filtro va en `data/`).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
