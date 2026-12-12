---
titulo: Revisión de código — montaje 001, 002, 006, 009 y 016
sistema: transversal
estado: borrador
fecha: 2026-12-12
relacionados: [production/stories/montaje/historia-001-codecs-de-ciclo-de-vida-y-necesidades.md, production/stories/montaje/historia-002-codecs-de-recursos-reservas-y-transferencias.md, production/stories/montaje/historia-006-muertes-y-nacimientos-a-varios-suscriptores.md, production/stories/montaje/historia-009-puertos-y-procesos-neutros.md, production/stories/montaje/historia-016-auditoria-de-conservacion.md, docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/20-arquitectura/manifiesto-de-control.md]
---

# Revisión de código — montaje 001, 002, 006, 009 y 016

Sesión `r28-revision-montaje`, sin usuario delante. Revisión independiente con los criterios de `/revisar-codigo`, **solo lectura**: no se ha compilado ni ejecutado ningún test (otras sesiones lo hacen). Referencias: ADR-0029 (2026-12-12), ADR-0012 (D1, D11 y nota 2026-12-03), manifiesto de control 2026-12-12. Foco pedido: determinismo, formato de guardado y lo que romperá al montar la raíz (004, 008, 010).

## Veredicto
**APPROVED WITH SUGGESTIONS**, con **una corrección importante antes de 010a o dentro de ella** (I-1).

| Historia | Arquitectura | Determinismo | TDD (historial) | Veredicto |
|---|---|---|---|---|
| 001 códecs ciclo de vida y necesidades | CLEAN | OK | OK (según la historia) | APPROVED WITH SUGGESTIONS |
| 002 códecs de recursos | CLEAN | OK | OK (según la historia) | **CHANGES SUGGESTED** (I-1) |
| 006 suscriptores de muertes y nacimientos | CLEAN | OK | OK | APPROVED WITH SUGGESTIONS |
| 009 neutros | CLEAN | OK | OK (`d5f3941e` → `d9e13519`) | APPROVED WITH SUGGESTIONS |
| 016 auditoría de conservación | CLEAN | OK | OK (`1878274d` → `d76a2ee2` → `2017973c`) | APPROVED WITH SUGGESTIONS (I-2) |

Sin `using Godot`, sin `Random`/`DateTime`, sin iteración de `Dictionary`/`HashSet` que afecte al resultado. Los suscriptores se ordenan por ordinal y el hash no depende del orden de registro. Los códecs de recursos ya no escriben enteros de carga (ADR-0012, TD-378).

## Importantes

### I-1. Un comando que pasa la comprobación de forma puede hacer fallar el hash y el guardado (002)
- `src/Simulation/Resources/ReservationCommands.cs:101-115` (`CheckAmount`, la comprobación de forma de los comandos con variante) solo mira `Discrete.IsDefault`, la cantidad y el grupo. No mira el contenido.
- En cambio, al escribir, el códec lanza `InvalidOperationException` («names nothing») ante:
  - un recurso que no está en la tabla o un índice discreto fuera de rango (`LotVariantCodec.cs:45-59`);
  - continuos desordenados o no continuos (`LotVariantCodec.cs:56,61-76`);
  - un `Continuous` sin asignar, que no comprueba nadie: `RejectingUnsetArrays` solo mira los campos del propio comando, no los de `LotVariant` (`CommandTypeRegistry.cs:138-155`). Además, `variant.Continuous.Length` sobre un array por defecto falla con otra excepción (`LotVariantCodec.cs:31`);
  - un `StockFlowKey` que no nombra ningún flujo (`StockFlowCodec.cs:26-27`);
  - una forma de retorno que no existe (`ResourceCommandCodecs.cs:102`).
- **Escenario:** un mod (origen admitido, `ReservationCommands.cs:99`) envía en la fase 4 un `resources.enter` con el recurso 999. La forma es válida y el comando queda en la cola hasta la fase 1 siguiente. El hash o el guardado de esa frontera escriben la cola y lanzan. La partida entera cae, cuando el manejador lo habría rechazado sin más (`LotOf` devuelve nulo). Esto contradice el aislamiento de mods (TR-mods-005) y el «falla al montar, no horas después» de ADR-0029 D3.
- **Propuesta:** que la comprobación de forma de los comandos de recursos valide la variante, el flujo y la forma contra el contenido, con un cierre sobre las tablas que ya recibe la raíz. Así, el `InvalidOperationException` del códec queda de verdad solo para errores de programación. Como alternativa, que la cola rechace al emitir lo que su códec no sabe escribir.
- **Test para 010a:** un mod de prueba emite un `resources.enter` con un recurso inexistente y con `Continuous` por defecto. El hash de la frontera siguiente no lanza y el comando sale rechazado.

### I-2. La auditoría ya no puede «faltar»: lo que puede faltar es el proceso (016 → 010a)
- `ResourceSites(IResourceAudit)` exige auditoría (`ResourceSites.cs:49-53`), y `ResourceState(resources)` crea una sola (`ResourceState.cs:22-25`). Por eso, el caso «quitar la auditoría» del CA-MON010a-2 ya no se puede escribir.
- Lo que sí se puede olvidar en silencio es registrar `ConservationCheck` (`resources.audit`, `ConservationAudit.cs:33-55`). En ese caso la cuenta suma, pero nadie comprueba: es justo el apagado silencioso que ADR-0029 D3 quiere evitar.
- **Propuesta para 010a:**
  - el CA-2 pasa a decir que `Build` falla, nombrando «conservation audit», si hay `ResourceState` y no hay proceso `resources.audit` sobre sus `Sites`;
  - el CA-3 (lista dorada) añade `resources.audit` (fase 1, antes de `terrain.changes` por el ancla `last`).
- Considerar que el constructor de conveniencia de `ResourceState` sea solo para tests.

## Medios

### M-1. La lista de sistemas ausentes no sabe de procesos (009 → 010a)
- `SessionPorts.AbsentSystems` (`SessionPorts.cs:32-48`) pone siempre `attributes` y `work`. La historia dice que «se quitan al registrar el proceso real», pero `SessionPorts` no ve los procesos.
- Si 010a reenvía esta lista tal cual en `GameSession.AbsentSystems`, mentirá cuando llegue atributos o trabajo. La raíz debe quitar `attributes` y `work` según los procesos registrados (`attributes.daily` y `work.assign` neutros o reales).
- Incoherencia menor en el mismo sitio: `AbsentNeedSources` dice esperar a «storage, water and buildings» (`AbsentPorts.cs:11`), pero en la lista solo marca `storage` (`SessionPorts.cs:42`).

### M-2. ADR-0012 D1 y D11 frente al formato de los códecs (002 → 011, 015)
- Los códecs escriben el ID de texto en línea, en cada comando (`LotVariantCodec.cs:22-35`, `StockFlowCodec.cs:27`, `ResourceCommandCodecs.cs:102`). ADR-0012 D1 pide en cambio un ordinal sobre una lista de IDs escrita delante. Cumple lo esencial (nunca el entero de carga), pero no la forma.
- Ante un ID desconocido, el códec lanza por el primero (`LotVariantCodec.cs:78-89`, `StockFlowCodec.cs:38-45`, `ResourceCommandCodecs.cs:113-121`). ADR-0012 D11 pide en cambio:
  1. resolver primero con la tabla de alias de migración;
  2. si falta, rechazar con la lista de los IDs que faltan y el sistema que los usa.
- Como el formato puede cambiar sin compatibilidad hasta el vertical slice (nota ADR-0012 2026-12-03), no bloquea. Pero 011 y 015 deben decidir dos cosas:
  - si la sección de la cola y la de `registro-ordenes` llevan la lista delante;
  - por dónde entran los alias y la lista agregada. Si los alias se añaden después en `IContentTable.IdOf`, estos códecs los heredan.
- Proponer a la principal una nota en ADR-0012 o deuda con disparador en 011.

### M-3. Crear la partida sin pasar por la cuenta (016 → 011)
- La cuenta solo se reabre al importar (`ResourceSites.cs:321-323`).
- Si el orquestador de ADR-0024 pone la comida o las existencias iniciales en los sitios sin `resources.enter`, el primer `resources.audit` dará violaciones `Balance` falsas.
- **Propuesta:** en 011 (o en el paso de creación que las ponga), o se crean por comando, o se llama a `Restart` al final de la creación. Añadir un test: crear y pasar un paso da cero violaciones.

### M-4. Muerte con reserva viva: dos caminos cuando exista el puente (006 → 012)
- Al morir un colono, `SourceSelection.SettlerDied` ya suelta por `INeedReservations.Release` (`SourceSelection.cs:139-144`). ADR-0029 D4 prevé además que recursos se suscriba a las muertes para soltar las reservas de quien muere.
- Con el puente real, habrá una doble liberación o una dependencia de orden entre los dos caminos.
- `NeedsLifecycleEvents` dice que el orden de `others` no importa (`NeedsLifecycleEvents.cs:13-16`). Solo es cierto mientras una única pieza emita comandos: si emiten dos, el orden de la lista (el que dé la raíz) entra en las secuencias de la cola y en el hash.
- Llevarlo al ADR corto de 012: un solo dueño de la liberación al morir. Mientras tanto, que 010a pase `others` en un orden fijo y documentado.

## Menores
- **m-1. Los códecs ignoran `version`.** Están en `LifecycleCommandCodecs.cs:60,76,88`, `NeedsCommandCodecs.cs:24` y en todos los de recursos. El contrato de `ICommandCodec.Read` pide lanzar ante una versión no soportada (`ICommandCodec.cs:17-20`). Si una declaración sube a la versión 2 sin tocar el códec, los bytes de la versión 1 se leerían con la forma de la 2 sin error. Propuesta: `Require(version == 1)` en cada `Read`, o un test que una `Declaration.Version` con la versión que admite el códec.
- **m-2. `_seen` con el hash de texto de .NET.** `ConservationCheck._seen` es un `HashSet<ConservationViolation>` (`ConservationAudit.cs:38`). El `GetHashCode` sintetizado del record usa `EqualityComparer<string>.Default` sobre `Resource`, con semilla por proceso. No afecta al resultado (las violaciones se guardan en una lista por orden de llegada y no entran en el hash), pero choca con la letra del manifiesto (l. 313). Propuesta: clave `(Kind, LotVariant)` o `SortedSet`.
- **m-3. Coste por paso.** `Check` copia todos los sitios en cada paso (ya anotado en 016), y `LotVariantCodec.DiscreteOf` crea un array en cada escritura (`LotVariantCodec.cs:136-137`), lo que pesa en el hash de una cola larga. Medir en el soak de 017.
- **m-4. Notas ya anotadas en sus historias (se confirman):**
  - `resources.audit` falta en el glosario y en ADR-0002;
  - `AbsentHomeCellSource` da la celda 0 (`AbsentPorts.cs:64`);
  - la lectura de `Ratio` está en tres sitios con validaciones distintas.
- **m-5.** `AbsentAttributesDaily` y `AbsentWorkAssign` crean el descriptor en cada lectura (`AbsentProcesses.cs:12,23`). El comentario supone que se lee una sola vez. Es inocuo con `ProcessSchedule`.
- **m-6.** En `LifecycleSubscribers`, un suscriptor que lanza deja aplicados los anteriores (`LifecycleSubscribers.cs:32-46`). Es aceptable porque es código de sistema, no de mod.

## Lo que romperá al montar (resumen para 004, 008 y 010)
- **010a:**
  - I-1 (hash que cae por un comando de mod);
  - I-2 (CA-2 imposible tal como está escrito; falta `resources.audit` en la lista dorada del CA-3);
  - M-1 (lista de ausentes);
  - construir `StockFlowCodec` con `StockFlowOwners` ya cerrado antes del primer hash, y pasar la tabla de formas de retorno a `ResourceCommandCodecs.AddTo`;
  - pasar `LifecycleSubscribers` a los dos manejadores, nunca necesidades suelto (ya anotado en 006).
- **008a y 008b:** sin choques. `work.assign` neutro existe con el identificador que declara 008a, y `needs.set_workday` tiene códec. Con los neutros, el CA-MON008a-2 (muerte por privación) es coherente: nadie llega y no hay fuentes.
- **004:** nada de estas historias depende de la lista de `Content`. Solo hay que comprobar que las tablas de recursos y de formas de retorno y la declaración de flujos salgan de la lista única con los mismos IDs que leen los códecs.
- **011 y 015:** M-2 y M-3.
