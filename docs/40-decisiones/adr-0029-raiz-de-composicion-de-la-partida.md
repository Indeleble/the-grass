---
titulo: ADR-0029 — Raíz de composición de la partida
sistema: transversal
estado: aprobado
fecha: 2026-12-12
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/manifiesto-de-control.md, production/informes/revisiones/cableado-2026-12-12.md, production/informes/deuda-tecnica.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0021-modapi-y-mods.md, docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md]
sustituye:
---

# ADR-0029 — Raíz de composición de la partida

Redactado sin usuario delante (`sesion/r8-adr-raiz`), a partir de la [revisión del cableado del 2026-12-12](../../production/informes/revisiones/cableado-2026-12-12.md), contrastada con el código y con los ADR aprobados. Decisión previa del usuario (2026-12-12): ADR corto, **una sola raíz compartida por SimCli y el juego**, con alternativas para elegir. Las alternativas las contestó el usuario el 2026-12-12 (ver «Preguntas cerradas»).

## Resumen
Hoy ninguna pieza monta la partida: SimCli construye un mundo vacío y `Game` no usa la simulación. Se propone una única raíz de composición en `Simulation`, que recibe el contenido ya cargado y devuelve el mundo montado, más una única lista del contenido del juego base en `Content`. SimCli y el juego llaman a las dos y solo se diferencian en el ejecutor (en línea o con hilo). El ADR fija el orden de montaje, lo que la raíz comprueba al montar, qué se hace con lo que falta (procesos, `attributes.daily`, puertos de sistemas que no existen, mods en la fase 4, franjas, hilos) y la lista ordenada de historias.

## Fecha de la decisión
2026-12-12: aprobado por el usuario.

## Última verificación
2026-12-12, contra el código de `src/` y `tools/SimCli` de la rama y contra ADR-0002 (D2, D4, D5, D7), ADR-0012 (D2), ADR-0021 (D2, D12), ADR-0024 (D1 a D5), ADR-0007 (punto 11) y la tabla de referencias del manifiesto de control. No se ha compilado ni ejecutado nada. Resultado del contraste con el informe de cableado:
- **Confirmado en el código:** C1, C2, C3, C4, C5, A2, A4, A5 y A7. Los únicos `IStepProcess` de `src` son `SubscriberPhase`, `ModHost` y `TerrainChangeRecorder`. No hay ningún `ICommandCodec` ni ningún `IStepSubscriber` implementado.
- **Matices:**
  - El espacio de nombres `TheGrass.Simulation.Session` existe, pero sus archivos están en `src/Simulation/GameStatus/`: no hay carpeta `Session`.
  - `ShelterAssignment` declara el proceso `needs.shelter` (cierre del día, después de `lifecycle.daily`), pero tampoco es un `IStepProcess`.
  - `CreationOrchestrator` e `ICreationStep` (ADR-0024) no existen todavía en `src`.
  - De C6, `ISettlerAgeSource` no espera a ningún sistema: se resuelve con la tabla de colonos y el calendario.
- **Sin verificar aquí:** A1, A3, A6, M1 y M4 (se tratan como el informe los deja: sospecha o pendiente).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-tiempo-006 | Quién ejecuta los pasos y la pausa | D1 y D9: un mismo mundo montado para los dos ejecutores |
| TR-partida-002 | Creación de la partida como operación determinista en `Simulation` | D2: la raíz es lo que el orquestador de ADR-0024 y la carga usan para obtener el mundo |
| TR-ciclo-005 | Orden diario trabajo → atributos → ciclo de vida → necesidades | D4 y D5: cadena diaria como procesos y `attributes.daily` |
| TR-nec-004, TR-datos-003 | Validación cruzada del horario de necesidades con las franjas | D8: franjas en `data/` y una sola lista de contenido |
| TR-mods-002, TR-mods-005 | Los mods solo envían comandos; su fallo se aísla | D6: una sola vía en la fase 4 |
| TR-guardado-002 | Guardar en frontera de paso con el mismo hash al cargar | D3 (comprobaciones) y D9 (hilos) |
| Premisa `CLAUDE.md` y `.claude/rules/tests.md` | Simulación determinista; SimCli ejecuta la misma simulación que el juego y da su hash | D1: una raíz; D3: semilla y azar montados en ella |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica a la raíz (solo `Simulation` y `Content`). `Game` solo la llama |
| Ensamblado | `Simulation` (raíz), `Content` (lista del juego base), `tools/SimCli` y `Game` (puntos de entrada) |
| Capa | Base |
| APIs de Godot usadas | Ninguna en la raíz. En `Game`, una escena principal o un autoload que la llame: sin verificar, lo fija su historia |
| Verificación | Sin consulta a Context7: no hay API del motor en la decisión |
| Qué probar antes de dar por buena la decisión | Los criterios 1 a 6 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | Aprobados: ADR-0002 (fases, orden de procesos, ejecutores, hash), ADR-0003 (comandos y códecs), ADR-0005 (azar), ADR-0007 (carga y validación de datos), ADR-0010 (publicación), ADR-0012 (guardado en frontera), ADR-0021 (anfitrión de mods), ADR-0024 (creación de la partida) |
| Permite | Las historias de montaje de D10 y, con ellas, el primer soak con sistemas reales |
| Bloquea | Esas historias. Toda historia posterior que necesite el mundo montado |
| Nota de orden | D9 pide una operación nueva en `ISimulationRunner`: precisa ADR-0002 D7 sin contradecirlo (pide una nota posterior allí, en modo admin) |

## Contexto
### Problema
- `tools/SimCli/Program.cs` monta un registro de comandos cerrado sin tipos, una cola sin emisores y un `SimulationStep` sin procesos ni sistemas. `src/Game` no tiene escena principal y no usa `TheGrass.Simulation` para montar nada.
- Los sistemas tienen miles de tests en verde por separado, pero nada los prueba juntos. Varios defectos solo aparecen al montarlos:
  - El hash de la cola exige un códec por tipo de comando con manejador y no existe ninguno: el primer mediodía lanzaría una excepción.
  - `lifecycle.daily` declara que va después de `attributes.daily`, que no existe: `ProcessSchedule` lo rechaza.
  - Ni el paso diario de ciclo de vida ni ninguna pieza de necesidades es un proceso del bucle.
- Sin una decisión, cada historia inventaría su propio montaje y sus propios dobles, y SimCli y el juego acabarían ejecutando mundos distintos.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **Referencias entre ensamblados (manifiesto):** `Simulation` no ve `Content`; `Content` ve `Simulation` y `ModApi`; `Presentation` no ve `Content`; SimCli ve `Simulation`, `Content` y `Presentation`, pero no Godot; `Game` ve todo.
- `InternalsVisibleTo` de `Simulation` solo apunta a sus tests. `SimulationWorld.RunStep`, `SavableStates` y `AtBoundary` son `internal`.
- Mismo código del paso con los dos ejecutores (ADR-0002 D7). Guardar y calcular el hash los atiende la simulación entre dos pasos (ADR-0002 D7, ADR-0012 D2).
- Una referencia a un proceso inexistente es un error de validación (ADR-0002 D4).
- Un solo anfitrión de mods por partida; en el MVP la partida se crea sin mods y el anfitrión se prueba con mods de prueba (ADR-0021 D2 y D12).
- El orquestador de ADR-0024 «construye un mundo nuevo» y lo entrega al ejecutor.
- Proyecto, carpeta o dependencia nuevos: solo con permiso del usuario (`CLAUDE.md`).

### Spike
Sin spike: no hay nada que medir para elegir.

## Decisión
Diez decisiones. Ninguna elige ECS ni añade dependencias ni proyectos.

### D1. Ubicación: la raíz en `Simulation`, la lista del juego base en `Content`
`[decisión del usuario, 2026-12-12]`
- **Raíz** (`Simulation`): una única pieza pública que recibe lo ya cargado y devuelve la partida montada. Nombre orientativo: `GameSession`. Es el único sitio de `src` que construye `CommandTypeRegistry`, `CommandQueue`, `SimulationStep` y `SimulationWorld` para una partida.
- **Lista del juego base** (`Content`): una única función que carga y valida `data/` con todos los bindings y validadores del juego base. Es la lista que hoy está escrita a mano en `SimCli/Program.cs`.
- **Puntos de entrada:** SimCli y `Game` llaman a la lista, después a la raíz y eligen ejecutor. No construyen nada más de la simulación. `Game` añade lo que solo es suyo (idioma, `.pck`, vista).
- No se añade ningún ensamblado ni referencia. La tabla del manifiesto no cambia.
- **Carpeta:** `[decisión del usuario, 2026-12-12]` el espacio de nombres `TheGrass.Simulation.Session` ya existe, pero la carpeta no. Su creación está autorizada.

### D2. Qué es la raíz y qué no es
- La raíz **monta**: decide qué objetos existen y quién recibe a quién. No contiene reglas de juego ni valores de diseño.
- Devuelve un mundo **vacío y parado**, en el paso 0. A partir de ahí hay dos caminos, y los dos usan la misma raíz:
  - **Crear:** el orquestador de ADR-0024 recibe ese mundo y lo llena con sus pasos (D1 y D2 de ADR-0024).
  - **Cargar:** `WorldLoader` y `SaveCoordinator.Restore` importan el guardado en ese mundo recién montado (ADR-0012 D13).
- La entrega al ejecutor (pausa a 1x, primera publicación completa) sigue siendo de ADR-0024 D5.
- Los tests de integración montan el mundo con la raíz. Un test puede sustituir un puerto, pero no escribir otro montaje.

### D3. Orden de montaje y comprobaciones
La raíz monta siempre en este orden. Cada punto solo usa lo de los anteriores.
1. **Contenido:** recibe el conjunto de contenido ya validado (juego base más mods de datos) y su hash.
2. **Azar:** semilla de la petición → `WorldSeed`, `KeyedRandom` y el registro de propósitos del juego. Los de los mods los valida el anfitrión contra esos.
3. **Comandos:** registro de tipos de todos los sistemas montados y cierre del registro; tabla de emisores (sistemas y mods); cola; un manejador y **un códec** por tipo; propiedad de recursos (`ResourceOwnership`, `StockFlowOwners`).
4. **Estado:** los estados que entran en el hash y en el guardado, siempre por su envoltorio de guardado (`LifecycleSavableState`, `NeedsSavableState`), nunca la tabla suelta. El reloj, la cola y el día diferido los añade el propio mundo.
5. **Eventos entre sistemas:** muertes y nacimientos hacia todos sus suscriptores (D4); auditoría de conservación de recursos.
6. **Mods:** el anfitrión (D6), iniciado antes de construir el mundo, porque sus secciones de guardado solo existen después de iniciarlo.
7. **Procesos:** todos los de D4, y con ellos el `SimulationStep`.
8. **Publicación:** registro de publicadores con los de cada dueño y el canal del estado de la partida.
9. **Mundo:** `SimulationWorld` con todo lo anterior.
10. **E/S:** coordinador de guardado y cargador sobre ese mundo. El ejecutor lo crea el punto de entrada (D9).

**La raíz falla al montar, con un error que nombra la pieza, y no más tarde:**
- si un tipo de comando con manejador no tiene códec (hoy fallaría en el primer mediodía);
- si un estado que entra en el hash no se puede guardar (hoy fallaría al primer guardado);
- si falta la auditoría de conservación (hoy se apaga en silencio: `ResourceSites.Audit` admite nulo);
- si el orden de procesos no es válido (ya lo hace `ProcessSchedule`).

El orden de procesos resultante se fija en un test de lista dorada sobre la raíz real (ADR-0002 D4).

### D4. Los procesos que faltan
La raíz no llama a piezas sueltas: todo lo que corre en un paso es un `IStepProcess` con su descriptor. Faltan, y cada uno es una historia (D10):
- **`needs.step`** (fase 2): desgaste, decisión de servicio, servicio, descanso por agotamiento, muerte por privación y avisos, en el orden de la especificación de necesidades.
- **`lifecycle.daily`** (cierre del día) como proceso: muerte por riesgo → parejas → concepción → nacimiento, encadenados; los sorteados para morir quedan fuera del resto del día.
- **`needs.shelter`** como proceso, y el cambio de día de las jornadas (`DayScheduleBook.StartNewDay`), que hoy nadie llama.
- **`terrain.changes`** ya es proceso (fase 1, ancla `último`): la raíz lo registra siempre.
- **Muertes y nacimientos con varios suscriptores:** `DieHandler` admite hoy un solo `IDeathEvents`. Se reparte a todos en orden fijo (ordinal del identificador del sistema suscrito), para que recursos pueda soltar las reservas de quien muere.

Los procesos de sistemas que aún no tienen código (agua, trabajo, transporte, logística, clima…) no se registran: entran con su épica.

### D5. `attributes.daily`
`[decisión del usuario, 2026-12-12]`
- **(a) Recomendada: la raíz registra un proceso neutro con el identificador real `attributes.daily`,** que no hace nada, hasta que exista atributos.
  - `lifecycle.daily` conserva su arista y la lista dorada conserva el orden de TR-ciclo-005.
  - No se puede olvidar: cuando atributos registre su proceso real, el identificador repetido falla al montar («declared twice») y obliga a quitar el neutro.
- (b) Quitar la arista de `lifecycle.daily` hasta que exista atributos. Más simple, pero el orden decidido deja de estar escrito en el código y hay que acordarse de reponerlo.
- (c) Aristas opcionales en `ProcessSchedule`. Contradice ADR-0002 D4 (una referencia a un identificador inexistente es un error): exigiría sustituirlo. No se recomienda.

La misma regla vale para cualquier otra arista hacia un sistema sin código que aparezca al montar.

### D6. Mods en la fase 4: solo `ModHost`
`[decisión del usuario, 2026-12-12]`
- **(a) Recomendada: la única vía de los mods es `ModHost` (`mods.host`).** La raíz lo registra siempre, también con cero mods (MVP, ADR-0021 D12), y lo inicia una vez antes del primer paso. `SubscriberPhase` (`loop.subscribers`) no se registra y se retira en una historia de limpieza: no tiene ningún suscriptor implementado y su contención de mods duplica la del anfitrión.
- (b) Mantener `SubscriberPhase` solo para suscriptores de origen Sistema y hacer que rechace el origen Mod. Deja dos procesos en la fase 4 sin que hoy ningún sistema lo necesite.
- **Carga:** el anfitrión se inicia con el contador de pasos de la cabecera del guardado (ADR-0012 D2), porque hay que iniciarlo antes de construir el mundo que se va a restaurar.
- **Fallos de mods:** `IModFailureSink` se conecta al aviso `mod_failure` de ADR-0022 cuando exista avisos. Hasta entonces, a un destino que guarda los fallos para el resultado del paso y el informe de SimCli; nunca se descartan.

### D7. Puertos de sistemas que no existen
Regla general:
- **Un neutro por puerto, en un solo sitio** (junto a la raíz), con nombre `Absent…` y un comentario que dice a qué sistema espera. Ninguna historia inventa el suyo.
- **Un neutro dice «no hay nada», nunca inventa abundancia:** sin fuentes, sin camino, sin vivienda. No tiene estado (no entra en el hash) y no lee `data/`.
- La raíz publica la lista de sistemas ausentes y SimCli la escribe en su cabecera, para que dos ejecuciones se puedan comparar sabiendo qué mundo era.
- Cuando el sistema real existe, sustituye al neutro en la raíz y el neutro se borra.

| Puerto | Espera a | Neutro propuesto |
|---|---|---|
| `INeedSources`, `IWaterSource`, `IHomeCellSource` | almacenamiento, agua, edificios | Sin candidatas, sin coste, sin agua que sacar |
| `INeedReservations` | puente con recursos (D10, historia 12) | No concede ninguna reserva |
| `ISettlerMovement` | colonos/transporte | Nadie llega nunca |
| `IHousingPlaces`, `IHomeCapacity`, `IHomeColdSource` | edificios, clima | Sin viviendas ni plazas; la regla del frío en casa no se monta hasta que existan clima y edificios [decisión del usuario, 2026-12-12] |
| `IDeclineAges` | atributos | El declive no se monta hasta que exista atributos [decisión del usuario, 2026-12-12] |
| `IClockAndClimatePhase` | clima | No se asigna (ya es opcional en `SimulationStep`) |
| `ISubscriberErrorSink` | — | Desaparece con `SubscriberPhase` (D6) |
| `ISettlerAgeSource` | nada: no es un sistema ausente | Implementación real sobre la tabla de colonos y el calendario |

- **Consecuencia aceptada:** con estos neutros, un colono moriría de privación en pocos días. No se oculta: es el mundo sin agua ni comida.
- `[decisión del usuario, 2026-12-12]` Por eso el paso `fundadores` de ADR-0024 no se monta hasta que los puertos que mantienen vivo a un colono (fuentes, agua, movimiento) tengan implementación real. Hasta entonces el mundo montado no tiene colonos, salvo en tests que los crean por comando. La alternativa es un neutro «necesidad siempre cubierta», que este ADR descarta porque inventa un comportamiento que ninguna especificación describe.

### D8. Franjas horarias a `data/`
- Las franjas del día (tiempo, regla 6) pasan a un archivo de `data/` con esquema, y su binding entra en la lista del juego base de D1. Desaparece el parámetro `timeBandLimitsSeconds` que SimCli rellena hoy con «cada minuto es un límite»: SimCli y el juego validan lo mismo.
- **Dirección de la validación:** `[decisión del usuario, 2026-12-12]` las franjas son datos de presentación (ninguna regla de la simulación las lee) y ADR-0007, punto 11, deja que los datos de presentación lean los de simulación para validar, nunca al revés. Por eso la regla «el sueño y el trabajo del horario por defecto caen en límites de franja» pasa a ser un validador cruzado **del archivo de franjas**, que lee el horario de necesidades. La comprobación es la misma; cambia quién la declara.
- **Archivo:** `[decisión del usuario, 2026-12-12]` junto a `time.jsonc`, cuyo comentario ya remite las franjas a la presentación.
- **Valores:** confirmados como punto de partida los de tiempo, regla 6: noche 22–6 con peso bajo (el de su tabla de parámetros), 7:30–12 y 13:30–17 con 0,6 y el resto 1 [decisión del usuario, 2026-12-12].
- Si el hash de `data/` incluye o no los datos de presentación lo fija ADR-0007; la historia lo comprueba y no lo cambia.

### D9. Hilos: una operación «entre pasos» en el ejecutor
- `ISimulationRunner` gana una operación para **ejecutar una acción en el hilo de la simulación entre dos pasos** y esperar su resultado. Nombre orientativo: `RunBetweenSteps`.
  - `InlineSimulationRunner`: la ejecuta en el acto.
  - `ThreadedSimulationRunner`: la encola bajo su cerrojo; el hilo de simulación la atiende antes de tomar el paso siguiente, también en pausa.
- **Todo lo que hoy «pertenece al hilo de la simulación» pasa por ahí** cuando lo pide el hilo principal: `SaveCoordinator.RequestSave`, `PublisherRegistry.PublishBetweenSteps` y `StandAt`. Ningún punto de entrada los llama directamente con el ejecutor con hilo.
- `SimulationWorld.AtBoundary` deja de ser la vía entre hilos: su cola no está sincronizada. Queda para uso dentro del hilo de la simulación o se retira; lo fija la historia.
- En el guardado en segundo plano (ADR-0012 D9), solo la copia en la frontera corre en el hilo de la simulación; la serialización y la escritura a disco, fuera.
- **Alternativa:** ejecutar la acción en el hilo que la pide, con el hilo de simulación detenido, como hace hoy `HashState`. Es menos código, pero ADR-0002 D7 dice que guardar y el hash «los atiende la simulación», y lo que tenga afinidad de hilo (el grupo de hilos de trabajo de D6 de ADR-0002) quedaría en el hilo equivocado. `HashState` puede pasar a la operación nueva o quedarse como está: no cambia el resultado.

### D10. Historias de montaje, en orden
Cada una cabe en 6 archivos o se parte al crearla. Las crea la sesión principal con `/create-stories`; aquí solo se fija el orden y de dónde sale cada una.

| # | Historia | Resuelve | Depende de |
|---|---|---|---|
| 1 | Códecs de los comandos de ciclo de vida y necesidades | C2; TD-314, TD-378 | — |
| 2 | Códecs de los comandos de recursos, reservas y transferencias | C2; TD-378 | — |
| 3 | Franjas horarias en `data/` y su validador | A7; D8 | Valores confirmados (D8) |
| 4 | Lista única del juego base en `Content`; SimCli la usa | D1; M2 del informe | 3 |
| 5 | Operación «entre pasos» en los dos ejecutores; guardado y publicación por ella | A2; TD-402, TD-359; D9 | — |
| 6 | Muertes y nacimientos hacia varios suscriptores | A5; TD-287 | — |
| 7 | `lifecycle.daily` como proceso, con su cadena diaria | C4; TD-232, 266, 269, 273 | 6 |
| 8 | `needs.step`, `needs.shelter` y cambio de día de las jornadas como procesos | C5; TD-285 | 6 |
| 9 | Puertos neutros y `attributes.daily` neutro | C6, C3; D5, D7 | — |
| 10 | **La raíz:** monta el mundo vacío, comprobaciones de D3, lista dorada; SimCli la usa con semilla y azar | C1; TD-345; M2, M3, M4 | 1, 2, 4, 6 a 9 |
| 11 | Crear y cargar por la raíz: continuidad de hash con guardado en medio | D2; TR-guardado-002 | 5, 10 |
| 12 | Puente necesidades–recursos | A1 | Diseño previo (abajo) |
| 13 | `Game`: escena o autoload que monta con el ejecutor con hilo | C1 (parte de `Game`) | 5, 10 |
| 14 | Retirar `SubscriberPhase` (refactor, commit aparte) | A4; D6 | 10 |

- **Las historias 1, 2, 5, 6 y 9 no dependen entre sí:** se pueden repartir en paralelo.
- **Puente necesidades–recursos (A1): necesita su propio diseño antes de ser historia.** Necesidades reserva por colono, necesidad y fuente con un `Ratio` y pide soltar de forma síncrona; recursos reserva por sitio, variante, cantidad entera y grupo, por comando y con respuesta en la fase 1 siguiente. El adaptador tendría estado (qué colono tiene qué grupo), que entra en el hash y en el guardado y hoy no tiene dueño. Decidir el dueño de ese estado, la conversión de `Ratio` a cantidad entera y el destino de `Release` síncrono es una decisión de arquitectura: se propone un ADR corto propio (o una nota en ADR-0015, que ya fija las reservas por comando) antes de la historia 12. Mientras tanto vale el neutro de D7.
- **Fuera de esta lista, con dueño:**
  - Fundadores sin niveles de necesidad (A6, TD-325): es del paso `fundadores` de ADR-0024.
  - Versiones por trozo de `TerrainChangeRecorder` fuera del hash y del guardado (A3, sospecha): se comprueba en la historia 11; si se confirma, historia de la épica del terreno.
  - `OrderLog` crece sin fin y nadie lo guarda (M1): ya decidido en ADR-0012 (P7, 2026-12-02), se guarda entero en la sección `registro-ordenes`; la raíz debe conectarlo (historia 11).

### Diagrama
```
SimCli ──┐                                       ┌─ InlineSimulationRunner   (SimCli, tests)
         ├─ Content: lista del juego base ─┐     │
Game ────┘   (data/ + mods → contenido)    ├─► Simulation: raíz ─► mundo vacío, paso 0
                                semilla ───┘        │                  │
                                                    │      crear: orquestador ADR-0024
                                                    │      cargar: WorldLoader (ADR-0012)
                                                    └─ ThreadedSimulationRunner (Game)
```

### Interfaces
Orientativas; los nombres los fija la historia 10. Todo en inglés (ADR-0026).
```csharp
namespace TheGrass.Simulation.Session;

// What a host hands over: everything already loaded and validated.
public sealed record SessionRequest(
    ContentSet Content, string Seed, IReadOnlyList<LoadedMod> Mods, SessionPorts Ports);

// The ports of systems without code; Absent by default, replaced one by one.
public sealed record SessionPorts { /* INeedSources Sources = AbsentSources.Instance; ... */ }

public sealed class GameSession
{
    public static GameSession Build(SessionRequest request);   // throws, naming the piece, on an incomplete set

    public SimulationWorld World { get; }
    public ISimulationView View { get; }
    public SaveCoordinator Saves { get; }
    public IReadOnlyList<string> AbsentSystems { get; }
}

// ISimulationRunner, new member (D9):
// T RunBetweenSteps<T>(Func<T> action);
```
```csharp
namespace TheGrass.Content;

public static class BaseGameContent
{
    public static ContentSet Load(string dataFolder /*, mods */);
}
```

### Pautas de implementación
- **Debe:** existir un solo montaje de la partida en `src`; SimCli, `Game` y los tests de integración lo usan.
- **Debe:** fallar al montar, nombrando la pieza, lo que hoy fallaría horas de juego después (códec, estado sin guardado, auditoría, orden de procesos).
- **Debe:** todo lo que corre en un paso ser un `IStepProcess` registrado por la raíz, y su orden estar en la lista dorada.
- **Debe:** todo neutro vivir junto a la raíz, decir «no hay nada» y aparecer en la lista de sistemas ausentes.
- **Debe:** lo que el hilo principal pide a la simulación entre pasos ir por la operación del ejecutor.
- **No debe nunca:** un punto de entrada (`SimCli`, `Game`) construir colas, registros, pasos o mundos por su cuenta, ni tener su propia lista de bindings.
- **No debe nunca:** la raíz contener reglas de juego o valores de diseño.
- **No debe nunca:** un neutro inventar abundancia ni tener estado.
- **No debe nunca:** registrarse dos vías de mods en la fase 4.

## Alternativas consideradas
### A. Raíz en `Simulation`, lista del juego base en `Content` (recomendada, D1)
- **Pros:** sin ensamblado ni referencia nuevos; ve lo `internal` de `Simulation`; se prueba en `Simulation.Tests` sin Godot; la tabla del manifiesto no cambia; encaja con ADR-0024, cuyo orquestador también vive en `Simulation`.
- **Contras:** son dos piezas (lista y raíz); la raíz busca las tablas por tipo, no por el nombre del binding.

### B. Todo en `Content`
- **Pros:** una sola pieza; ve los bindings por su nombre.
- **Contras:** `Content` deja de ser «datos, cargador de mods y escritura de guardados» (cambia el manifiesto); no ve lo `internal`, así que habría que hacer público lo que hoy no lo es o añadir `InternalsVisibleTo`; el orquestador de ADR-0024, en `Simulation`, no podría llamar a la raíz.
- **Por qué no se recomienda:** invierte la dependencia que ADR-0024 ya da por hecha.

### C. Ensamblado nuevo `TheGrass.Composition`
- **Pros:** la separación más limpia: ni `Simulation` ni `Content` saben del montaje.
- **Contras:** proyecto nuevo (permiso del usuario y fila nueva en el manifiesto); necesita `InternalsVisibleTo` o más API pública; mismo problema que B con ADR-0024.
- **Por qué no se recomienda:** paga un proyecto por una pieza de pocos archivos.

### Dos raíces (una en SimCli y otra en `Game`)
Descartada por el usuario (2026-12-12): SimCli dejaría de probar el mundo que ejecuta el juego.

Las alternativas de D5, D6, D7 y D9 están en su decisión.

## Consecuencias
### Positivas
- SimCli ejecuta el mismo mundo que el juego: el soak empieza a significar algo.
- Los fallos de montaje aparecen al montar y con nombre, no al primer mediodía.
- Un solo sitio donde mirar qué sistemas hay y cuáles son neutros.
- Once deudas con disparador «la raíz» o sin historia pasan a tener historia (TD-232, 266, 269, 273, 285, 287, 314, 345, 359, 378 y 402).

### Negativas (costes aceptados)
- Catorce historias antes de ver una partida montada con colonos vivos, y aun así sin agua, transporte ni almacenamiento reales.
- La raíz es un archivo que casi toda épica nueva tendrá que tocar (una línea por sistema): punto de conflicto entre sesiones en paralelo. Conviene que la toque solo la historia de integración de cada épica.
- Los neutros son código que se escribe para borrarlo.

## Riesgos
- **La raíz crece hasta ser ilegible** → se parte por pasos de D3 (comandos, estado, procesos…), cada uno en su archivo, sin cambiar la decisión.
- **Un neutro se queda puesto cuando el sistema real ya existe** → la lista de sistemas ausentes sale en la cabecera de SimCli y en un test que fija la lista esperada.
- **El orden de inicio del anfitrión de mods al cargar** (antes de construir el mundo, con el paso de la cabecera) no está probado → criterio 4.
- **La historia 8 (`needs.step`) no cabe en 6 archivos** → se parte por pieza al crearla.
- **El puente necesidades–recursos tarda** → necesidades corre con el neutro y nadie consume existencias; no bloquea la raíz, pero sí cualquier partida con colonos.

## Rendimiento
- El montaje ocurre una vez por partida; su coste es despreciable frente a la generación del mapa.
- La operación «entre pasos» añade una comprobación bajo el cerrojo que el ejecutor ya toma en cada paso.
- Los neutros no añaden coste por paso apreciable.

## Determinismo y mods
- El orden de montaje no influye en el resultado: procesos, publicadores y suscriptores se ordenan por identificador (ADR-0002 D4, ADR-0010), y un test monta dos veces en distinto orden de registro y compara el hash.
- La semilla entra por la raíz y solo por ella.
- Mods: una vía (D6). En el MVP, cero mods; la lista de mods cargados que SimCli escribe sale de la raíz y deja de ser siempre «none».

## Migración
- `tools/SimCli/Program.cs`: su lista de bindings pasa a `Content` (historia 4) y su montaje, a la raíz (historia 10). SimCli es de `tools/`: lo edita la sesión principal o una sesión `-Admin`.
- Documentos que conviene poner al día (sesión principal): `README.md` de `docs/40-decisiones/`, `vision-general.md`, el registro TR, el manifiesto de control al aprobar, una nota posterior en ADR-0002 (D7: operación entre pasos) y en ADR-0021 o ADR-0002 (D2: `SubscriberPhase` retirada), el glosario de identificadores (`day_bands`, `attributes.daily`) y el registro de deuda (TD-318 y TD-408 parecen resueltas; TD-314 y TD-359 tienen el disparador vencido).

## Criterios de validación
1. **Una sola raíz:** un test de arquitectura comprueba que `CommandQueue`, `SimulationStep` y `SimulationWorld` solo se construyen en la raíz dentro de `src` y `tools`.
2. **Falla al montar:** quitar un códec, un envoltorio de guardado o la auditoría hace fallar el montaje con un error que nombra la pieza.
3. **Lista dorada:** el orden de procesos de la raíz real está fijado en un test, con `attributes.daily` antes de `lifecycle.daily` y `needs.shelter` después.
4. **Continuidad:** N días seguidos dan el mismo hash que N/2 + guardar + montar de nuevo + cargar + N/2, con un mod de prueba con estado.
5. **Mismo mundo con los dos ejecutores:** misma semilla y días, mismo hash en línea y con hilo, con guardados y publicaciones entre pasos pedidos desde otro hilo durante la ejecución.
6. **SimCli y el juego validan igual:** un horario por defecto que no cae en límites de franja se rechaza en los dos, con el mismo error.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Coherencia con la arquitectura:** no contradice ningún ADR aprobado. Precisa ADR-0002 D7 (operación entre pasos) y deja sin uso una pieza del código (`SubscriberPhase`), lo que pide notas posteriores. Resultado propio: CONCERNS, por las preguntas de D7 y D8 y porque A1 queda fuera. No sustituye a `/architecture-review`.
- **Idiomático en C#:** la raíz es composición manual, sin contenedor de dependencias ni librería nueva. Sin APIs de Godot.
- **Sincronía con las especificaciones:** NOT ASSESSED salvo tiempo, regla 6 (franjas). Los identificadores de proceso son los del código (`lifecycle.daily`, `needs.shelter`, `terrain.changes`, `mods.host`); `needs.step` es el de ADR-0028.

## Preguntas abiertas
Ninguna.

### Preguntas cerradas (decisiones del usuario, 2026-12-12)
1. **Ubicación (D1):** A, raíz en `Simulation` y lista del juego base en `Content`.
2. **Carpeta (D1):** autorizada `src/Simulation/Session/`.
3. **`attributes.daily` (D5):** (a), proceso neutro con el identificador real.
4. **Mods en la fase 4 (D6):** (a), solo `ModHost`; se retira `SubscriberPhase`.
5. **Fundadores (D7):** el paso `fundadores` espera a que fuentes, agua y movimiento sean reales.
6. **Frío en casa y declive (D7):** no se montan hasta que existan clima y atributos.
7. **Franjas (D8):** confirmados los valores propuestos.
8. **Validación franjas–horario (D8):** la declara el archivo de franjas.
9. **Puente necesidades–recursos (D10):** ADR corto propio antes de su historia.
10. **`OrderLog`:** ya estaba decidido en ADR-0012 (P7): se guarda entero.

## Decisión del usuario
- **2026-12-12:** ADR corto, con una sola raíz compartida por SimCli y el juego.
- **2026-12-12:** aprobado, con las respuestas de «Preguntas cerradas».

## Notas posteriores
- **2026-12-14 (admin; decisión D91 de `production/informes/decisiones-2026-12-12.md`; sin cambiar el texto anterior).** **D1, puntos de entrada:** además de lo que es suyo, el anfitrión (`Game` o SimCli) solo aporta a la raíz **adaptadores del motor** para puertos de la simulación; hoy, uno: el solver de agua de GPU, que entra por una entrada solo para el agua. La raíz sigue siendo la única que monta la partida. El riesgo de bloqueo entre hilos queda como deuda hasta que `Game` haga avanzar o guarde la partida.
- **2026-12-12 (admin; decisiones D2, D10 y D15 de `production/informes/decisiones-2026-12-12.md`; sin cambiar el texto anterior).**
  - **D2 de este ADR (D15 del usuario):** el montaje **recibe el terreno ya hecho**: generado al crear la partida y, al cargar, regenerado desde la cabecera (ADR-0012 D5). La raíz no genera terreno. La petición (`SessionRequest`) lleva además **el terreno y el paso de arranque de los mods**; el ejemplo de «Interfaces» es orientativo.
  - **Sección del registro de órdenes:** donde D10 escribe `registro-ordenes`, la sección se llama **`command-log`** (nombres en inglés, ADR-0026).
  - **«D2» del usuario** (ADR corto con una sola raíz, compartida por SimCli y el juego) es este ADR; no hay otro cambio.
- **2026-12-12 (admin; decisiones D23 y D24 de `production/informes/decisiones-2026-12-12.md`; sin cambiar el texto anterior).**
  - **D7, excepción (D23):** la salud efectiva no puede decir «no hay nada», así que su neutro `AbsentEffectiveHealth` recibe un valor de `data/` (los puntos de referencia de `lifecycle.jsonc`), que deja el riesgo de muerte como está. Es el único neutro que recibe una entrada.
  - **D7, puertos añadidos (D24):** `IExtraDeathRisk` (espera a salud; neutro `AbsentExtraDeathRisk`, riesgo 0; en la lista como `health`) e `INeedSupply` (consumo y quema; espera al puente con recursos; neutro `AbsentNeedSupply`; en la lista como `needs_resources_bridge`, junto con las reservas). La casilla de casa (`IHomeCellSource`) sigue declarada dentro de `buildings`: mientras sea neutra, `buildings` sale en la lista.
