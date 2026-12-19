---
titulo: Revisión independiente retroactiva — montaje y guardado-y-carga
sistema: transversal
estado: borrador
fecha: 2026-12-19
relacionados: [production/epics/montaje.md, production/epics/guardado-y-carga.md, docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, production/informes/revisiones/codigo-montaje-2026-12-12.md, production/informes/revisiones/codigo-raiz-2026-12-12.md, production/informes/revisiones/codigo-carga-2026-12-12.md, production/informes/revisiones/cableado-2026-12-12.md]
---

# Revisión independiente retroactiva — montaje y guardado-y-carga

Sesión `r396-revision-montaje-guardado`, **solo lectura**, sin compilar ni pasar tests (había otra sesión compilando).
Ámbito: `src/Simulation/Session/*`, `src/Simulation/Saving/*` y las secciones de guardado que monta la raíz. Revisado contra `main` en `7003cb90`.

**Filtro sin modelo (paso 1):** `comprobar-premisas.ps1` sin hallazgos en `src/Simulation/Session`, `src/Simulation/Saving`, `src/Simulation/Mods`, `src/Simulation/Water/WaterSaving.cs` y `src/Simulation/World/Terraforming`. La última batería completa (`production/informes/baterias/2026-12-19-bateria-b.md`, `cc04f63f`) dio PASS: 9474 y 1878 tests.

**No se repite** lo que ya está en las revisiones del 2026-12-12, en `hallazgos-abiertos.md` ni en `deuda-tecnica.md`. Siguen abiertos y no se cuentan aquí: TD-370, 372, 373, 402, 403, 404, 437, 439, 440, 443, 445, 446, 447, 474, 475, 486, 492 y 517, y M6 (`[PREGUNTA]` de `SessionTerraforming.cs:173`). Los estados de caminos que nadie monta (`WearLayer`, `MudState`, `Passability`, `SiteWaterState`) son del tipo «construido y no conectado», pero ya tienen historia: montaje 019c-1a, `Lista`.

## Resumen
La raíz está **mucho mejor que el 2026-12-12**. Se han cerrado los bloqueantes de entonces:
- B-1 y B-2 de la raíz: `LoadsASave`, y las vistas `OnNeeds` reconstruyen sobre las partes cargadas.
- I-1 e I-2 de la carga: la carga ya compara mods y calendario.
- El lecho cargado se reenvía al solver (S1, hidrología 048).
- `LiveOutcrops` está conectado a `ApplySegmentHandler` y entra en el hash.
- Las versiones por trozo del terreno se guardan.
- `terraforming.sheet_requests` es estado guardado.
- La cola, el reloj y el diferido son secciones propias.

Determinismo: limpio. `ModHost` ordena por id ordinal, los ausentes van en un `SortedSet` y los diccionarios de `SessionLoad` solo se usan para buscar.

Lo nuevo que encuentro:
- **2 medios**, los dos del patrón «cargar no restaura todo lo que decide la partida»: el `data/` cambiado entra sin aviso, y la composición (río D104, puertos) no se guarda.
- **6 menores.**
- Ningún serio.

## Hallazgos

### M1 (medio) — Cargar con otro `data/` entra sin aviso: `AcceptData` está construido y nadie lo llama
- **Dónde:** `src/Simulation/Saving/ModSetCheck.cs:76-86` define `AcceptData`, y `ILoadDecisions.EnterWithChangedData` (`ILoadDecisions.cs:13`) existe. Solo los llaman los tests (`ModSetCheckTests.cs:194-223`). `SessionLoad.ModsRefusal` (`SessionLoad.cs:119-137`) compara solo los mods. `SaveHeader.DataHash` no se lee en ningún sitio de `Session`.
- **Escenario:**
  1. Se guarda una partida y después se cambia un parámetro de `data/` que no es estado, por ejemplo el Manning del asentamiento (`HydrologyParameters.Settlement.ManningN`), los umbrales de desgaste de necesidades (que `needs.step` lee de `data/`, `SessionProcesses.cs:95-96`) o una tasa de obra de caminos.
  2. Se carga sin mods.
  3. El hash del estado al cargar coincide, porque los parámetros no son estado: la carga da `Loaded`.
  4. La partida sigue con otras reglas y el jugador no recibe ningún aviso. ADR-0012 D12 y la regla 20 de opciones-y-mods piden preguntar.
- **Registro:** montaje 027 lo dejó «fuera de alcance» (`historia-027…:31`) sin abrir deuda ni hallazgo. Sin este informe se perdería.
- **Arreglo (S, 3 archivos):**
  - En `ModsRefusal`, tras aceptar los mods, llamar a `ModSetCheck.AcceptData(file.Header, request.Content, report, decisions)`.
  - Sin decisor, un hash de datos distinto rechaza con un estado propio (`LoadStatus.DataDiffers`, o `ModsDiffer` con un aviso nuevo).
  - Archivos: `SessionLoad.cs`, `LoadResult.cs` y el test en `SessionLoadModsTests.cs`. Test primero: guardado con `DataHash = "x"` y contenido con otro hash, sin decisor, da rechazo; con un «sí», carga.

### M2 (medio) — La composición de la partida no se guarda: una partida sin río (D104) vuelve a tener río al cargar
- **Dónde:**
  - El río apagado solo existe en `NewGameRequest.River`. `SessionCreation.PortsOf` lo convierte en `WithoutRiver` (`SessionCreation.cs:59-68`), pero la decisión no queda en `GameSession`, en la cabecera (`SaveHeader.cs:38-81`) ni en ninguna sección.
  - `SessionLoad.OfTheSave` (`SessionLoad.cs:155-161`) toma los puertos de la petición del anfitrión.
  - Lo mismo pasa con la lista `AbsentSystems`: no se guarda ni se compara.
- **Escenario:**
  1. Con SimCli `--no-river`, el modo de los soaks largos, se guarda la partida. Pasará en cuanto exista guardado-y-carga 015, que es justo el guardado de SimCli.
  2. Se carga.
  3. Al cargar, el hash coincide: el resto del río y sus picos son estado igual, porque el río solo se quita en el solver.
  4. Desde el primer paso entra agua del río y la partida diverge de la que se guardó, sin aviso.
  - Con puertos: una partida guardada con lluvia real y cargada con `AbsentRain` (o al revés) tampoco avisa.
- **Arreglo (M, ≤ 4 archivos, mejor dentro de 015):**
  - `GameSession` expone `RiverFlows` (o la lista de ausentes con `river` incluido).
  - Va al guardado como sección propia `session.composition` (hash y guardado), o como campo de cabecera con su versión.
  - `SessionLoad` aplica `WithoutRiver` al cargar si el guardado lo dice y rechaza o avisa si los ausentes difieren.
  - Test: crear sin río, guardar, cargar y correr un día da el hash de la partida no guardada.

### m1 (menor) — Un fallo de importación que no sea `InvalidDataException` sale como excepción, no como «dañado»
- **Dónde:** `WorldLoader.cs:49` solo captura `InvalidDataException`. La cola ya convierte `ArgumentException` y `KeyNotFoundException` (`CommandQueueSaving.cs:39-43`); los demás `ImportState` no lo hacen.
- **Escenario:** un archivo con el pie y los bloques correctos pero un valor imposible, por ejemplo una `Ratio` con denominador 0 o un índice fuera de rango en una sección sin validar (TD-373, m5 de caminos 032). Lanza `ArgumentOutOfRangeException`, `OverflowException` o `IndexOutOfRangeException` a través de `SessionLoad.Load`. Como los bloques llevan xxHash, solo pasa con un archivo manipulado o con un error de programación.
- **Arreglo (S, 2 archivos):** en `Import`, capturar también `ArgumentException`, `OverflowException` e `IndexOutOfRangeException` como `Damaged` con la sección, y añadir un test con una sección que lanza `ArgumentOutOfRangeException`.

### m2 (menor) — Puerto muerto `SessionPorts.RoadFootprints`, con un setter público
- **Dónde:** `SessionPorts.cs:53` y `GameSession.cs:93-101`.
- Nadie da ese puerto: la única asignación está en la propia raíz.
- Si un anfitrión lo diera, terraformación leería sus huellas en vez de la red real montada. Los montones automáticos podrían caer sobre caminos reales, y los taludes al cerrar no los verían (`SessionTerraforming.cs:69,78`).
- `DeferredRoadFootprints` es `public` y tiene `Target { get; set; }` público (`SessionTerraformingPorts.cs:68-73`).
- **Arreglo (S, 3 archivos):** quitar el puerto y hacer `DeferredRoadFootprints` `internal`, con el destino fijado una sola vez.

### m3 (menor) — Neutros de terraformación que la lista de ausentes no declara
- **Dónde:**
  - `AbsentStoragePort.Instance` está fijo en `SessionTerraforming.cs:71`.
  - Los almacenes publicados son `() => []` (l. 84).
  - El modo de validación rellena sin suelo, `hasSoil: false` (l. 157).
  - La extracción espera a minería (l. 18).
  - En cambio, `storage` solo depende de `Sources` (`SessionPorts.cs:88`), y `mining` no aparece en la lista.
- **Escenario:** un anfitrión da un `INeedSources` real. `storage` desaparece de la cabecera de SimCli, pero el desalojo de almacenes sigue sin vaciar nada. Es la misma familia que I-1 del 2026-12-12 y que TD-475.
- **Arreglo (S, 2-3 archivos):** `IStoragePort` como puerto de `SessionPorts`, ligado a `storage`, y añadir `mining` a la lista.

### m4 (menor) — La raíz no exige un manejador por cada tipo de comando
- **Dónde:** existen `RequireCodecs`, `RequireSavable` y `RequireAudit` (`SessionCommands.cs:96`, `SessionStates.cs:89`, `SessionProcesses.cs:54`), pero no hay nada parecido para los manejadores.
- **Escenario:** un tipo registrado sin manejador solo falla al emitirse (`CommandQueue.cs:190`): un mod falla, o el paso cae horas después. Una carga con ese comando en la cola da «dañado» con «No system handles» (`CommandQueueSaving.cs:158`). Hoy todos los tipos tienen manejador; lo he comprobado leyendo `SessionStates.Handle`, `SessionTerraforming.Handle` y `SessionRoads.Handle`.
- **Arreglo (S, 2 archivos):** `CommandQueue.RequireHandlers()` tras los `Handle` del constructor (ADR-0029 D3: «falla al montar»).

### m5 (menor, calidad) — La raíz crece por encima de los umbrales
- **Dónde:**
  - El constructor de `GameSession` ocupa unas 80 líneas (`GameSession.cs:67-147`). El 2026-12-12 eran 50 y se aceptaron por estar numeradas.
  - La clase tiene 312 líneas.
  - El constructor de `SessionTerraforming` ocupa 47 líneas y la clase tiene 12 campos.
  - `AbsentPorts.cs` tiene 325 líneas.
- **Arreglo (refactor aparte):** sacar «agua, terraformación y caminos» a un `SessionWorldSystems.Mount` que devuelva procesos, estados, publicadores y manejadores. Disparador: el próximo sistema que se monte (019c-1a).

### m6 (menor, cobertura) — No hay ninguna prueba de guardar, cargar y seguir con todo a la vez
- **Dónde:**
  - Las pruebas de continuidad son buenas, pero cada una mira un sistema sobre la llanura de 32×32 sin río (`SessionFixture.cs:32-33`): colonos y mods en `SessionContinuityTests.cs:39`, caminos, terraformación y agua por separado.
  - La única con el valle generado y asentado (`SessionWaterSettlementTests.cs:166-183`) compara el hash del agua al cargar, pero no sigue corriendo.
  - S1 era justo un fallo que solo salía al seguir con agua sobre una celda editada.
- **Arreglo (S, 1 archivo de test, `Slow`):** sobre `SettledValley`, con río, colonos, una orden a medias, un camino en obra y un mod con estado: guardar a mitad de día, cargar, correr hasta el día 2 y comparar el hash total con la partida no guardada.

## Revisado sin hallazgos nuevos
- **Orden de montaje (D3):**
  - el agua se monta antes que terraformación;
  - la publicación del agua se pasa a terraformación;
  - las huellas de caminos son diferidas;
  - los mods arrancan antes que el mundo.
- **Sin ciclos:** `SimulationStep` se lee por `Func`.
- **Crear frente a cargar:**
  - `StartNewGame` solo al crear;
  - el asentamiento solo al crear (`ALoadedGame_IsNotSettled`);
  - afloramientos de la generación con el resto guardado;
  - `Deliver` en las dos.
- **La carga rechaza antes de montar:**
  - lados del mapa;
  - calendario imposible o reloj de otra versión;
  - mods ausentes o de otra mayor.
  - Los mods no usados se quitan antes de montar.
  - `ThrowIfOtherSystems` y `FormatVersionCheck` se comprueban antes de importar nada.
- **El estado derivado se reconstruye** con `RebuildDerived` en todos los estados guardados que monta la raíz.
- **Hash frente a guardado:** `RequireSavable` hace que no haya estado hasheado sin guardar.

## Veredicto por submódulo
| Submódulo | Archivos | Veredicto |
|---|---|---|
| Raíz: comandos, estados, procesos | `GameSession`, `SessionCommands`, `SessionStates`, `SessionProcesses`, `SessionNeedsViews` | CON SUGERENCIAS (m4, m5) |
| Puertos y neutros | `SessionPorts`, `AbsentPorts`, `AbsentProcesses`, `AbsentCreationSteps` | CON SUGERENCIAS (m2, m3) |
| Agua en la raíz | `SessionWater`, `SessionWaterSettlement` | CON SUGERENCIAS (M2) |
| Terraformación y caminos en la raíz | `SessionTerraforming*`, `SessionRoads`, `SessionRoadRules` | CON SUGERENCIAS (m2, m3) |
| Creación | `SessionCreation`, `SessionCreationSteps`, `SessionValley` | SÓLIDO (quedan TD-474 y TD-517) |
| Carga por la raíz | `SessionLoad` | CON DEFECTOS (M1, M2) |
| Formato y cargador | `Saving/*` | CON SUGERENCIAS (m1; quedan TD-372, 373, 403, 443) |
| Cobertura de carga | `tests/Simulation.Tests/Session/*Load*`, `*Continuity*` | CON SUGERENCIAS (m6) |

## Lo que NO he revisado
- **El interior de agua, terraformación y caminos** (manejadores, `WaterSaving`, `WorkOrders.Saving`, `RoadNetwork.Saving`) más allá de su conexión con la raíz. Tienen revisiones retroactivas propias (hidrología, caminos, terraformación del 2026-12-19).
- **`src/Game`** (`SessionHost`, `HostedGame`): solo he mirado cómo se libera el agua.
- **El cargador de contenido (`Content`), `ModApi` y los códecs de cada comando:** cubiertos el 2026-12-12.
- **Escribir un guardado desde una partida real:** no existe en producción (guardado-y-carga 015 sigue `Lista`). Solo hay cabeceras de test, y la cabecera, su hash y la lista de mods de una partida real no se han podido revisar. M2 y TD-446 deben entrar en sus criterios.
- **Nada compilado ni ejecutado:** las afirmaciones de cobertura salen de leer los nombres y el cuerpo de los tests citados.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 8
