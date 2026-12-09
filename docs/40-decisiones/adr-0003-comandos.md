---
titulo: ADR-0003 — Comandos
sistema: transversal
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/capas.md, docs/20-arquitectura/mods.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/produccion/mineria/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md]
sustituye: nada
origen: sesión en paralelo adr-comandos (sin usuario delante); la decisión queda pendiente del usuario
---

# ADR-0003 — Comandos

## Resumen
Nadie escribe estado ajeno: el jugador, los sistemas y los mods cambian el mundo enviando comandos que el dueño del estado valida y aplica en la fase 1 del paso siguiente, en un orden total que no depende de hilos ni del orden de llegada. Este ADR fija la forma del comando, la cola, la clave de orden, la validación, el rechazo y su notificación, la atomicidad, la huella de confirmación, el registro de dueños de entradas y salidas de recursos y el contrato de serialización para el guardado y la repetición. Incluye el instante de los traspasos del viaje encadenado (ADR-0002 P13 (b)). **Decisión del usuario, 2026-12-01: D1 a D11 confirmadas; aprobación pendiente de la principal.**

## Fecha de la decisión
2026-12-01 (decisión del usuario sobre D1 a D11). Borrador del 2026-11-30.

## Última verificación
2026-11-30, frente a `determinismo.md` §2, §3 y §7, `capas.md`, `mods.md`, las especificaciones aprobadas citadas y los ADR-0001, 0004, 0005 y 0007 (aprobados). No toca APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| Premisa (CLAUDE.md, «Arquitectura» y «Datos y mods»); TR-mods-002 | Game solo lee y envía comandos; un mod no modifica el estado directamente | Única vía de escritura entre dueños: la cola de comandos (D1, D3, D10) |
| TR-tiempo-003, TR-trazado-006 | Cola única con número de secuencia; registro de órdenes sellado por paso; cola de órdenes en pausa | Cola única (D3), clave de orden (D4), buzón del jugador con sellado y retirada (D8), registro (D11) |
| TR-terra-004 | Clave canónica de los comandos de un mismo paso | `CommandKey` (D4) |
| TR-trazado-002 | Confirmación atómica con la huella de lo que vio el jugador | Huella de confirmación (D7) |
| TR-trazado-005 | Historial en la presentación; cancelar un plano confirmado es un comando que se puede rechazar | D9: no hay deshacer en la simulación; cancelar y retirar |
| TR-trazado-011 | Plano de zonas o acequias = un comando; plano de edificios = N; tamaño del comando de zona | D6 (lote y comando atómico; celdas por tramos de fila) |
| TR-recur-001, TR-nec-005, TR-proc-002 | Traspaso, servicio y ciclo de proceso indivisibles, aplicados en la fase 1 del paso siguiente | D6: un comando = una operación atómica; recursos es dueño único de las cantidades |
| TR-recur-003 (llegada como comando) | El deterioro que afecta a un sitio de otro sistema llega como comando | D6, «efectos en otro dueño» |
| TR-recur-005, TR-obras-004, TR-edif-003 | Registro de dueños de cada tipo de entrada y salida por recurso, también para mods | D10 |
| TR-suelo-006 | `AplicarEnmienda` con clave canónica y respuesta de la cantidad realmente aplicada | D4 (clave y etapa) y D5 (`ResultValue`) |
| TR-veg-008, TR-cult-002 | Talar, retirar, plantar, cosechar y consumo de semilla: formato y lugar en el orden total | D1, D4; plantar con su semilla es un solo comando (D6) |
| TR-min-001 (parte de comando) | `extraer_celda`: validación y aplicación en el dueño del terreno; orden con los encargos de obras del mismo paso | D2, D4 (etapa Terreno), D6. La exactitud de volúmenes es de ADR-0004 |
| TR-ciclo-007 | Origen y numeración de `nacer` y `morir` | Origen Sistema, emisor `ciclo-de-vida`, secuencia por emisor (D4) |
| TR-ctrans-004 | La posición es de colonos/transporte; otros la cambian con un comando de colocación | Comando de colocación con dueño colonos/transporte (D1) |
| TR-ohid-002 | Ocupación de celdas aplicada entre obras hidráulicas y terraformación | La ocupación es de la rejilla; ambos comandos se validan al aplicarse contra ese único dueño (D2) |
| TR-panel-004 | Comandos de asignación manual y «replantar»; vuelta del estado real a la ficha | Comandos del jugador; resultado publicado (D5) |
| TR-ltrans-003 (parte) | Cargar y descargar frente a «todo comando de k se aplica en k + 1» | Sin excepción: son traspasos de la fase 1. El «crédito de tiempo» es de ADR-0002 |
| TR-tiempo-014, TR-guardado-002 (parte) | Guardar la cola entera con su orden y los contadores de secuencia | Contrato de serialización por tipo de comando (D11). El formato del archivo es de ADR-0012 |
| TR-mods-005 (parte) | Descartar los comandos pendientes de un mod que falla | Emisión en dos tiempos por llamada (D10). Límites y reintentos, ADR-0021 |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo Simulation; Game y Presentation usan el buzón del jugador) |
| Ensamblado | Simulation (`TheGrass.Simulation.Commands`); la fachada para mods, en ModApi (ADR-0021) |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica |
| Qué probar antes de dar por buena la decisión | Coste y basura por paso con una carga sintética de comandos (ver Rendimiento); misma partida con 1 y N hilos de emisión; repetición desde el registro con el mismo hash |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | **ADR-0004** (aprobado): cantidades de los comandos en `long` de unidad mínima; ningún `float`. **ADR-0007** (aprobado): IDs de contenido (texto en disco, entero en memoria) dentro de los comandos y al serializarlos |
| Coordina con | **ADR-0002** (se redacta a la vez): él fija las fases, el orden de procesos, los hilos, la publicación, el hash y el escritor canónico; este ADR los usa sin decidirlos. Decisión del usuario ya tomada para ADR-0002: todo comando de k se aplica en la fase 1 de k + 1; viajes cortos con «crédito de tiempo»; simulación en hilo propio con publicación doble |
| Permite | ADR-0021 (comandos de mods sobre esta cola), ADR-0012 (guardado de la cola y del registro de órdenes) |
| Bloquea | Toda historia que cambie estado de otro sistema o reciba órdenes del jugador: en la práctica, todas las de Núcleo y Funcionalidad |
| Nota de orden | Puede aprobarse antes que ADR-0002 si este confirma lo ya decidido (aplicación en k + 1, fase 1). Los códecs (D11) se implementan cuando ADR-0002 fije el escritor canónico; hasta entonces el contrato existe y las historias lo cumplen con el escritor provisional de los tests |

## Contexto
### Problema
Las especificaciones aprobadas ya deciden el comportamiento (tiempo, reglas 8, 10 y 12): los comandos del paso k se aplican en la fase 1 de k + 1; se validan otra vez al aplicarse; el orden es total, por origen y secuencia, nunca por llegada; solo las órdenes del jugador entran en el registro; una orden en cola se puede retirar. Falta la mecánica: qué es un comando en C#, cómo se ordena, quién valida, cómo vuelve el resultado, qué es atómico, cómo se guarda. Una veintena de TR de casi todos los sistemas esperan esa respuesta, y `determinismo.md` §3 deja un esquema (`ICommand<TOwner>`) sin cerrar.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `src/Simulation` es C# puro y determinista; sin reflexión en el camino caliente ni dependencias nuevas.
- ADR-0004: cantidades en `long` de unidad mínima; reales solo `double` con `DetMath`, nunca en una cantidad que se conserva.
- ADR-0005: azar por clave sin estado. Un comando no lleva tiradas ni las pide al aplicarse con una clave que dependa de su posición en la cola.
- ADR-0007: los IDs de contenido son enteros en memoria y texto en disco; los parámetros viven en `data/`.
- ADR-0001: los cambios de cota y de canales llegan al agua como `ElevationEdits` y `ChannelEdits`, que escribe el dueño de la rejilla al aplicar; las llamadas al solver son de ADR-0002.
- Decisiones del usuario para ADR-0002 (arriba): no hay comandos de aplicación inmediata; el buzón del jugador se escribe desde el hilo principal y se lee desde el de la simulación.
- 500 colonos como objetivo y 50x: miles de comandos de sistemas por segundo real (traspasos, servicios, ciclos).

### Spike
Sin spike. La decisión es de contrato, no de método; el único punto que depende de medir (basura por comando, D1) tiene una salida sin cambio de contrato y se mide en la primera historia (Criterios de validación). SP-2 (bucle y entidades, concluyente) no midió comandos.

## Decisión
**Decisión del usuario, 2026-12-01:** D1 a D11 confirmadas tal como se recomendaban, más el instante del viaje encadenado (ADR-0002 P13 (b)) en D4 y D6. Las alternativas de cada punto están en «Alternativas consideradas».

**D1. Forma: el comando es un dato inmutable; la lógica es del dueño.** Cada tipo de comando es un `readonly record struct` sin métodos de negocio, declarado en el espacio de nombres del sistema dueño y marcado con `ICommand<TOwner>`. El dueño implementa `ICommandHandler<TCommand>` (validar y aplicar). Cambia el esquema de `determinismo.md` §3, que ponía `Validate` y `Apply` en el comando: así la escritura de un estado solo existe en el código de su dueño, el comando se puede serializar y un mod envía datos, no código. Los comandos de tamaño variable (planos) llevan `ImmutableArray<T>`.

**D2. Validación en dos niveles.** (a) **Al emitir, solo forma:** tipo registrado, origen autorizado para ese tipo, IDs de contenido existentes, rangos del propio comando. No lee estado. Un fallo es un error de programación del emisor: no se encola. (b) **Al aplicar, contra el estado, por el dueño** (tiempo, regla 8): es la única validación con autoridad. La vista previa de una herramienta es una consulta de solo lectura al dueño, no una validación.

**D3. Una sola cola lógica por paso.** Todos los comandos pendientes de un paso forman una única secuencia ordenada por `CommandKey`. Por dentro se guardan en búferes tipados por tipo de comando (sin boxing, reutilizados entre pasos) y un índice ordenado de claves; eso es implementación, no contrato.

**D4. Clave de orden: (paso, etapa, instante, origen, emisor, secuencia).**
- **Instante (P13 (b) de ADR-0002):** entero en ms desde el inicio del paso en que se aplica el comando (`InstantMs`, 0 ≤ valor < `paso_mundo_s` × 1000). Lo llevan como campo del propio comando los **traspasos de un viaje encadenado**: en el paso k el colono emite los traspasos siguientes de su viaje con su instante dentro del paso k + 1, calculado con su crédito de tiempo. Todos los demás comandos llevan instante 0. Un tipo de comando solo puede llevar instante distinto de 0 si lo declara al registrarse (`ITimedCommand`); la comprobación de rango es de forma, al emitir (D2 a).
- **Posición en la clave, justificada:** tras la etapa y antes del origen. Antes del origen, porque el instante es tiempo de mundo y debe mandar sobre quién emite: un traspaso del colono A a los 20 s no puede pasar antes que el de otro colono a los 10 s solo por ser de un emisor de menor índice. Tras la etapa, porque los cambios de terreno (instante 0) siguen aplicándose antes que todo. Efecto: dentro de cada etapa, todos los comandos de instante 0 (jugador, sistemas, mods) se aplican primero y en el orden de siempre, y los traspasos con instante van después, por instante creciente; los empates de instante se desempatan por origen, emisor y secuencia. Los traspasos de un mismo viaje van además en orden de secuencia, que coincide con el cronológico porque el colono los emite en ese orden.
- **Rechazo en cadena:** si un traspaso de un viaje se rechaza, los posteriores del mismo viaje se descartan y el colono replanifica (ADR-0002 D10). Cada traspaso lleva el identificador de viaje del colono para que el dueño lo reconozca.
- **Etapa:** dos valores fijos, `Terrain` y `General`. Los comandos cuyo dueño es la rejilla del terreno (cambios de cota y de columna: `editar_tramo`, `extraer_celda`…) se aplican antes que todos los demás del paso. Lo exige suelo (casos límite: «primero los cambios de columna, después las enmiendas») y deja las ediciones del agua listas antes de cualquier otro efecto. No se añaden más etapas sin sustituir este ADR; un test fija la lista de tipos de la etapa `Terrain`.
- **Origen:** jugador → sistemas → mods (decisión pendiente 6 de `vision-general.md`, recomendada).
- **Emisor:** para sistemas, el índice del sistema en el orden ordinal de su ID de texto; para mods, el del ID del mod (nunca el orden de carga; TR-tiempo-013); el jugador es un único emisor.
- **Secuencia:** contador `long` por emisor, creciente durante toda la partida, que se guarda (TR-guardado-002). Lo asigna la simulación en el orden de emisión, que debe ser determinista: un proceso que emite desde particiones en paralelo acumula por partición y vuelca en orden fijo de partición antes de numerar (TR-determinismo-005).
- La secuencia del jugador se asigna al confirmar, así que las órdenes en cola conservan el orden en que se dieron y retirar una deja un hueco sin renumerar (tiempo, regla 8).

**D5. Rechazo y resultado.** Aplicar un comando da un `CommandOutcome`: aplicado o rechazado, código de motivo (ID estable declarado por el dueño; el texto lo pone la presentación) y un `ResultValue` entero opcional cuyo significado declara el tipo (la cantidad realmente aplicada de `AplicarEnmienda`). Un rechazo no cambia nada.
- **Jugador:** el resultado entra en el registro de órdenes y en la publicación; avisos compone con ellos el aviso informativo agrupado y la herramienta recupera el plano («Plano que vuelve»).
- **Sistemas y mods:** el emisor puede consultar el resultado de sus comandos durante el paso en que se aplicaron; no hay registro ni aviso. Los rechazos se cuentan por tipo y emisor en un contador de diagnóstico (visible en SimCli y en /soak-test), porque un rechazo de sistema repetido es un defecto.
- Los resultados viven un paso; no son estado ni entran en el hash.

**D6. Atomicidad: un comando es una operación; no hay transacciones entre comandos.**
- El manejador valida todo sin mutar y, solo si todo vale, aplica; `Apply` no puede fallar.
- **Recursos es el dueño único de las cantidades** de todos los sitios (`capas.md`): un traspaso, un servicio o un ciclo de proceso es un solo comando de recursos. Los dueños de los sitios (almacenamiento, obras, montones) responden por interfaces estrechas de solo lectura si admiten la entrada.
- **Operación que toca varios dueños** (plantar consumiendo semilla, `extraer_celda` con su material): el comando es del dueño de la operación, que recibe por constructor la interfaz estrecha de escritura del otro dueño (por ejemplo `IStockLedger`), con el par `Can…`/`Apply…`. Esas interfaces solo se inyectan en manejadores; un test de arquitectura lo comprueba.
- **Efectos en otro dueño que no hacen falta en el mismo instante** (deterioro que cambia una reserva ajena, la retirada del difunto): un comando nuevo, con origen Sistema, que se aplica en el paso siguiente. Un manejador nunca aplica otro comando dentro del suyo.
- **Planos:** un plano de acequias o de zonas es un comando, que se acepta o se rechaza entero; un plano de edificios son N comandos independientes entregados como **lote**: secuencias consecutivas y mismo paso garantizado, cada uno con su resultado (extensión de trazado, regla 46). El comando de zona lleva sus celdas como tramos de fila ordenados (fila, x inicial, x final), no celda a celda.
- **Viajes cortos:** sin excepción de aplicación en el mismo paso; cargar y descargar son traspasos de la fase 1. El desfase lo absorbe el «crédito de tiempo» y, en cadenas de tramos más cortos que un paso, el **viaje encadenado** de ADR-0002 D10: el colono emite en k los traspasos siguientes con su instante dentro de k + 1 (D4) y la fase 1 los aplica en orden de instante. Si uno se rechaza, los posteriores del mismo viaje se descartan.

**D7. Huella de confirmación.** La consulta de vista previa del dueño devuelve la evaluación (clase y código de motivo de cada parte, coste) y su huella: un hash de 64 bits de esa evaluación escrita en forma canónica. El comando del jugador lleva la huella; al aplicar, el dueño evalúa con la misma función y, si la huella no coincide, rechaza entero con el motivo «el resultado ha cambiado». La herramienta vuelve a consultar para mostrar el resultado nuevo. La función de hash y el escritor son los que fije ADR-0002 para el estado.

**D8. Buzón del jugador.** La presentación entrega órdenes (sueltas o en lote) a un buzón seguro entre hilos y recibe un tique. La simulación vacía el buzón al empezar cada paso: lo recibido hasta ese corte queda sellado con ese paso. En pausa nada se vacía: las órdenes están «en cola» y `TryWithdraw` las quita sin dejar rastro; devuelve falso si ya se sellaron. Un lote nunca se parte entre dos pasos. En una repetición, el buzón lo alimenta el registro, orden por orden, en su paso.

**D9. Deshacer.** La simulación no tiene deshacer. El historial de pasos es de la presentación y solo actúa sobre planos sin confirmar. Lo confirmado se revierte con otra orden, que el dueño puede rechazar: cancelar un plano sin empezar, o la edición contraria.

**D10. Emisores, mods y registro de dueños.**
- Cada sistema recibe su propio `ICommandSink`, ya atado a su origen y a su emisor: no puede emitir en nombre de otro.
- Los tipos de comando y sus manejadores se registran al arrancar con un ID de texto estable y una versión; el registro se cierra antes del primer paso. Cada tipo declara qué orígenes lo pueden enviar.
- **Mods:** misma cola, origen Mod, emisor = ID del mod. Los comandos de una llamada a un mod se retienen y solo pasan a la cola si la llamada termina bien; si falla o excede su tiempo, se descartan (TR-mods-005). Qué tipos se exponen, con qué forma pública y si un mod puede declarar tipos propios es de ADR-0021.
- **Registro de dueños de entradas y salidas** (recursos, regla 6): cada sistema declara al arrancar, en código, de qué tipos de entrada y salida es dueño (para un recurso o para todos). Dos dueños para el mismo par (tipo, recurso) es un error de arranque. Recursos rechaza al aplicar todo cambio cuyo tipo falte o cuyo emisor no sea su dueño. Un mod lo declara por ModApi (ADR-0021); un recurso nuevo de un mod de datos queda cubierto por las declaraciones «para todos».

**D11. Serialización.** Cada tipo de comando tiene un códec escrito a mano (`ICommandCodec<TCommand>`) sobre el escritor canónico de ADR-0002: ID de texto del tipo, versión y campos en orden fijo. Lo usan el guardado de la cola pendiente con sus claves y de los contadores (TR-tiempo-014), el registro de órdenes del jugador (paso, secuencia, comando, resultado) y la huella. Un test por tipo comprueba ida y vuelta. El formato del archivo, la tabla de IDs y la migración entre versiones son de ADR-0012.

### Diagrama
```
hilo principal                         hilo de la simulación (ADR-0002)
Game / Presentation                    paso k                      paso k + 1
  Submit / SubmitBatch ─→ buzón ──────────────────────────────→ corte y sellado
  TryWithdraw (en pausa)               fases 2–3: sistemas ─Emit─┐    │
                                       fase 4: mods ─Emit (por   ├→ cola de k + 1
                                               llamada) ─────────┘    │
                                                                      ▼
                                              fase 1: ordenar por CommandKey
                                              (etapa, instante, origen, emisor, secuencia)
                                              por comando: dueño.Validate → Apply
                                                                      │
  publicación ←── resultados (órdenes del jugador) ───────────────────┤
  registro de órdenes ←── paso, secuencia, comando, resultado ────────┘
```

### Interfaces
Internas de `Simulation`; nada de esto es ModApi (ADR-0021 define la fachada pública).
```csharp
namespace TheGrass.Simulation.Commands;

public enum ApplyStage : byte { Terrain = 0, General = 1 }
public enum CommandOrigin : byte { Player = 0, System = 1, Mod = 2 }

public readonly record struct EmitterId(int OrderIndex);

public readonly record struct CommandKey(
    long Step, ApplyStage Stage, int InstantMs, CommandOrigin Origin, EmitterId Emitter, long Sequence)
    : IComparable<CommandKey>;

// Only command types registered as timed (chained-trip transfers) may carry a non-zero instant;
// every other command has instant 0.
public interface ITimedCommand { int InstantMs { get; } }

public readonly record struct CommandTicket(CommandOrigin Origin, EmitterId Emitter, long Sequence);

// Marker: a command is immutable data owned by exactly one system.
public interface ICommand<TOwner> { }

public readonly record struct ReasonCode(int Id);

public readonly record struct CommandResult(bool IsValid, ReasonCode Reason);

public readonly record struct CommandOutcome(
    CommandTicket Ticket, bool Applied, ReasonCode Reason, long ResultValue);

// Implemented by the owner. Validate must not mutate; Apply must not fail.
public interface ICommandHandler<TCommand> where TCommand : struct
{
    CommandResult Validate(in TCommand command, in CommandContext context);
    long Apply(in TCommand command, in CommandContext context);
}

public readonly record struct CommandContext(CommandKey Key);

// One sink per emitter, already bound to its origin and emitter id.
public interface ICommandSink
{
    CommandTicket Emit<TCommand>(in TCommand command) where TCommand : struct;
}

public interface IPlayerCommandInbox
{
    CommandTicket Submit<TCommand>(in TCommand command) where TCommand : struct;
    IPlayerCommandBatch BeginBatch();           // delivered whole to a single step
    bool TryWithdraw(CommandTicket ticket);     // false once sealed
}

public interface ICommandOutcomes
{
    bool TryGet(CommandTicket ticket, out CommandOutcome outcome);
}

public interface ICommandCodec<TCommand> where TCommand : struct
{
    void Write(in TCommand command, ICanonicalWriter writer);   // writer: ADR-0002
    TCommand Read(ICanonicalReader reader, int version);
}
```

### Pautas de implementación
- **Debe** cambiarse el estado de otro sistema solo con un comando; **no debe nunca** llamarse a un método de escritura de otro dueño fuera de un manejador de comandos.
- **Debe** declararse cada comando como `readonly record struct` inmutable, sin lógica, en el espacio de nombres de su dueño, con `ICommand<TOwner>`, ID de texto estable, versión y códec.
- **Debe** validarse todo comando al aplicarse, por su dueño, sin mutar; **debe** aplicarse entero o no aplicarse.
- **No debe nunca** aplicarse un comando en el paso en que se emite, ni aplicarse un comando desde dentro de otro.
- **No debe nunca** depender el orden de aplicación del orden de llegada, de hilos, de direcciones de memoria ni del orden de carga de los mods.
- **Debe** emitirse en orden determinista: iteración estable y, con paralelismo, volcado por partición en orden fijo.
- **Debe** llevar todo comando sus cantidades en `long` de unidad mínima (ADR-0004) y sus referencias como IDs; **no debe nunca** llevar referencias a objetos de la simulación, `float`, tiradas de azar ni tiempos de reloj real.
- **Debe** llevar huella de confirmación todo comando del jugador que nace de una vista previa.
- **Debe** registrarse solo lo que entra de fuera: las órdenes del jugador, al aplicarse, con su resultado. **No deben nunca** registrarse comandos de sistemas ni de mods.
- **No debe nunca** existir un deshacer en la simulación.
- **Debe** rechazar recursos toda entrada o salida sin tipo o cuyo emisor no sea el dueño declarado de ese tipo.
- **No debe nunca** Game ni Presentation tocar la cola: solo el buzón del jugador.

## Alternativas consideradas
### Forma del comando (D1)
- **Clase o `record` con `Validate`/`Apply` dentro** (esquema de `determinismo.md` §3). Pros: un archivo por comando; polimorfismo directo. Contras: el dueño tiene que exponer métodos de escritura a código que puede vivir en otro sistema; un comando de mod sería código ejecutándose sobre el estado; una asignación por comando; serializar exige separar igualmente los datos. No recomendada.
- **`sealed record` (clase) de solo datos + manejador.** Pros: la implementación más simple (una lista de referencias). Contras: una asignación por comando, miles por segundo a 50x. Es la **salida prevista** si los búferes tipados resultan demasiado complejos: el contrato no cambia.
- **`readonly record struct` de solo datos + manejador + búferes tipados** (recomendada). Contras: más piezas en la cola; hay que pasar por `in` y evitar el boxing.

### Validación (D2)
- **Solo al encolar:** contradice tiempo, regla 8 (el estado cambia entre la emisión y la aplicación). Descartada.
- **De estado al encolar y al aplicar:** doble coste y el emisor leería estado ajeno fuera de su fase; no añade garantías. No recomendada.
- **Forma al emitir, estado al aplicar** (recomendada).

### Cola (D3)
- **Una cola por dueño**, aplicadas en orden fijo de dueño. Pros: búferes tipados naturales; el caso de suelo sale gratis. Contras: rompe «primero el jugador» entre dueños y el orden entre comandos de un mismo emisor a dueños distintos; no es la «cola única» de TR-trazado-006. No recomendada.
- **Cola global** (recomendada), con la etapa `Terrain` como única concesión al orden por dueño.

### Clave de orden (D4)
- **Instante tras el origen, (paso, etapa, origen, instante, …):** los traspasos con instante de un sistema irían antes que los de un mod aunque ocurran después en el mundo, y un viaje de un emisor de mayor índice no podría intercalarse con el de otro. Descartada: el instante es tiempo de mundo y manda sobre el origen.
- **Instante antes de la etapa:** los cambios de terreno (instante 0) dejarían de ir antes que los traspasos con instante, contra el caso límite de suelo. Descartada.
- **(origen, secuencia global):** un contador único obliga a que todo emisor numere en un orden global; añadir un sistema o un mod desplaza a los demás. No recomendada.
- **(origen, emisor, secuencia) sin etapa:** más simple, pero no cumple el caso límite de suelo; exigiría cambiarlo con `/propagate-design-change`. Alternativa válida si el usuario prefiere tocar la especificación.
- **Prioridad numérica libre por tipo de comando:** flexible, pero convierte el orden en un ajuste que cada historia puede mover. Descartada.
- **Orden entre orígenes sistemas → jugador → mods:** los sistemas reaccionarían antes de validar lo que el jugador confirmó contra lo que vio. No recomendada.
- **Secuencia reiniciada en cada paso:** no hay contador que guardar, pero el tique deja de ser único. No recomendada.

### Rechazo (D5)
- **Excepciones:** caras y fuera del flujo normal; un rechazo es un resultado esperado. Descartada.
- **Eventos o callbacks al emisor en el momento:** el emisor ejecutaría código en la fase 1, fuera de su turno. Descartada.
- **Resultado consultable durante un paso** (recomendada). Variante: resultado tipado por comando en lugar de un único `ResultValue`; se adopta si aparece un comando que necesite devolver más de un entero.

### Compuestos (D6)
- **Transacción de varios comandos (todo o nada):** exige deshacer aplicaciones o validar en bloque con estado simulado. Descartada: lo que deba ser atómico es un solo comando.
- **Plano de edificios como un comando atómico:** contradice la decisión del usuario del 2026-11-30. Descartada.
- **Cada sitio dueño de sus cantidades y traspaso en dos fases entre dueños:** dos estados que cuadrar y un punto intermedio visible. No recomendada frente a recursos como libro único.

### Huella de confirmación (D7)
- **Enviar la evaluación completa y compararla campo a campo:** el rechazo podría decir qué parte cambió, pero el comando de un plano grande duplica su tamaño en la cola y en el registro, y la herramienta vuelve a consultar de todos modos. No recomendada.
- **Número de versión del estado del dueño:** barato, pero rechaza por cualquier cambio del dueño aunque no afecte al plano (a 50x, casi siempre). Descartada.
- **Sin huella, solo validación de estado:** incumple TR-trazado-002 (se aplicaría algo distinto de lo que el jugador vio y aceptó). Descartada.
- **Hash de 64 bits de la evaluación canónica** (recomendada).

### Buzón del jugador (D8)
- **Sellar al entregar, con el paso que la presentación cree vigente:** con la simulación en hilo propio la presentación no conoce el paso exacto; el sello dependería de una carrera. Descartada.
- **Órdenes en pausa ya dentro de la cola, con retirada de la cola:** la retirada dejaría rastro en el estado guardado y en las secuencias. No recomendada: tiempo, regla 8, pide que no deje rastro.
- **Buzón aparte, vaciado y sellado por la simulación al empezar el paso** (recomendada).

### Deshacer (D9)
- **Comandos inversos o instantáneas en la simulación:** el mundo no es reversible (plantas retiradas, material gastado; trazado, regla 6) y el registro crecería con pares orden/contraorden. Descartada.

### Comandos de mods (D10)
- **Cola o fase propia para los mods:** aísla sus fallos, pero crea un segundo orden que cuadrar con el primero y un segundo camino de escritura. No recomendada.
- **Emisión directa a la cola durante la llamada:** más simple, pero un mod que falla a medias deja comandos sueltos; incumple TR-mods-005. Descartada.
- **El mod aporta el manejador (código suyo en la fase 1) para tipos del juego:** un mod escribiría estado ajeno. Descartada; los tipos y manejadores propios para el estado del propio mod quedan para ADR-0021.
- **Misma cola, origen Mod, emisión retenida por llamada** (recomendada).

### Registro de dueños (D10)
- **En `data/`:** quién es dueño de un tipo de cambio es comportamiento, no balance, y un dato no puede nombrar código. No recomendada.
- **Sin registro, por convención:** incumple recursos, regla 6. Descartada.

### Serialización (D11)
- **Reflexión o `System.Text.Json`:** no canónica, lenta y frágil ante renombrados. Descartada.
- **Generador de código:** buena optimización futura sobre el mismo contrato; no hace falta ahora.
- **Códec a mano por tipo** (recomendada).
- **Guardar solo el registro y repetir desde el inicio para cargar:** tiempo de carga inasumible; la repetición queda como prueba, no como guardado.

## Consecuencias
### Positivas
- La regla «nadie escribe estado ajeno» se puede comprobar con tests de arquitectura.
- Mismo camino para el jugador, los sistemas y los mods; ADR-0021 solo añade una fachada.
- Repetición de partida: semilla + datos y mods + registro de órdenes.
- Los manejadores se prueban con TDD sin bucle ni cola: estado, comando, resultado.

### Negativas (costes aceptados)
- Un paso de retraso en toda interacción entre sistemas.
- Tres piezas por comando (dato, manejador, códec) más su registro.
- La etapa `Terrain` es una excepción al orden puro por origen: un cambio de terreno de un sistema se aplica antes que una orden del jugador de otra etapa.
- Las interfaces estrechas de escritura entre dueños dependen de un test de arquitectura, no del compilador (un solo ensamblado).

## Riesgos
- Boxing accidental o complejidad de los búferes tipados → medir en la primera historia; salida: `sealed record` con el mismo contrato.
- Emisión no determinista en procesos en paralelo → volcado por partición y test de 1 frente a N hilos.
- Proliferación de interfaces de escritura entre dueños → solo en manejadores; lista fijada por un test, visible en revisión.
- La huella de 64 bits puede colisionar (probabilidad despreciable) → la validación de estado se hace igualmente; la huella solo detecta «ha cambiado lo que viste».
- Rechazos silenciosos de sistemas que esconden defectos → contador de diagnóstico y umbral en /soak-test.
- Carrera entre reanudar y retirar una orden → `TryWithdraw` devuelve falso tras el sellado y la interfaz lo refleja.
- Nombres: las especificaciones nombran los comandos en español (`AplicarEnmienda`, `extraer_celda`, `editar_tramo`, `nacer`, `morir`); el código irá en inglés y el ID de texto seguirá la convención de ADR-0007. La correspondencia se anota en cada historia; no cambia ninguna especificación.
- Revisión: hecha por esta sesión sin especialistas (ahorro de tokens). Idiomático en C# (`in`, structs de solo lectura, genéricos sin reflexión); respeta Simulation/Game. La revisión del technical-director queda NOT ASSESSED hasta `/architecture-review`.

## Rendimiento
Sin medidas: son estimaciones a confirmar.
- CPU: por paso, ordenar el índice de claves (N log N; las claves de un mismo emisor ya llegan ordenadas) y una llamada virtual por comando. Los planos grandes son órdenes del jugador, poco frecuentes.
- Memoria: búferes reutilizados; sin asignaciones por comando de tamaño fijo en régimen estable.
- Carga: registro de tipos al arrancar, despreciable.
- Tamaño del guardado: la cola pendiente de un paso y el registro de órdenes, que crece con las órdenes del jugador (decenas de bytes por orden; los planos, según sus puntos). Si el registro se recorta o se guarda aparte es de ADR-0012.

## Determinismo y mods
- El orden de aplicación depende solo de la clave. Con el mismo registro de órdenes, la misma semilla y los mismos datos y mods, la cola de cada paso es idéntica.
- Los resultados no entran en el hash; la cola pendiente y los contadores de secuencia sí forman parte del estado guardado.
- Un mod nunca recibe un manejador ni una interfaz de escritura: solo emite datos por la fachada de ModApi, con su ID como emisor; añadir o quitar un mod no cambia las claves de los demás emisores.

## Migración
No hay código que migrar. `determinismo.md` §3 actualiza su esquema: `Validate`/`Apply` pasan del comando al manejador y `CommandKey` gana la etapa, el emisor y el instante (hecho el 2026-12-01 en el borrador). Con el viaje encadenado, `colonos/transporte`, `logistica/transporte` (CA-52, CA-70) y `partida/tiempo` (CA-62) deben matizar «tramos encadenados» (propagación pendiente).

## Criterios de validación
- Test de arquitectura: ningún tipo fuera de un manejador recibe una interfaz de escritura de otro dueño; ningún comando tiene campos mutables, `float` ni referencias.
- Test de orden: comandos emitidos en distinto orden de llegada dan la misma secuencia de aplicación; lista fija de tipos de la etapa `Terrain`; traspasos con instante se aplican por instante creciente y tras los de instante 0 de su etapa.
- Viaje encadenado: medir con logística real (CA-52) y SimCli que la pérdida de tiempo en tramos cortos es 0 % y el coste de los comandos extra por colono y paso cabe en el presupuesto de la fase 1.
- Test de repetición: partida corta con órdenes; repetida desde el registro da el mismo hash a mitad y al final de cada día.
- Test de guardado: guardar con cola pendiente y órdenes en pausa, cargar y seguir da el mismo hash que sin guardar.
- Ida y vuelta de cada códec.
- Medida en la primera historia: 0 asignaciones por comando de tamaño fijo en régimen estable y coste de la fase 1 dentro del presupuesto que fije ADR-0002.
- /soak-test: contador de rechazos de sistemas sin crecimiento sostenido.

## Preguntas abiertas
Las preguntas 1 a 11 (D1 a D11) están confirmadas con la recomendada: **decisión del usuario, 2026-12-01**. Solo la 12 y la 13 siguen abiertas, y son de otros ADR.
1. [Decisión del usuario, 2026-12-01] D1: comando como dato inmutable (`readonly record struct`) con manejador en el dueño.
2. [Decisión del usuario, 2026-12-01] D2: forma al emitir y estado al aplicar.
3. [Decisión del usuario, 2026-12-01] D3–D4: cola única con clave (paso, etapa, instante, origen, emisor, secuencia) y etapa `Terrain` antes que el resto.
4. [Decisión del usuario, 2026-12-01] D4: orden entre orígenes jugador → sistemas → mods (decisión pendiente 6 de `vision-general.md`).
5. [Decisión del usuario, 2026-12-01] D5: resultado consultable un paso, con contador de diagnóstico para rechazos de sistemas y mods.
6. [Decisión del usuario, 2026-12-01] D6: recursos como dueño único de las cantidades de todos los sitios; operaciones entre dueños por interfaz estrecha dentro de un solo comando.
7. [Decisión del usuario, 2026-12-01] D7: huella como hash de 64 bits de la evaluación.
8. [Decisión del usuario, 2026-12-01] D8–D9: buzón del jugador aparte de la cola, sellado por la simulación al empezar el paso, y ningún deshacer en la simulación.
9. [Decisión del usuario, 2026-12-01] D10: comandos de mods en la misma cola, retenidos hasta que la llamada al mod termina bien.
10. [Decisión del usuario, 2026-12-01] D10: registro de dueños de entradas y salidas declarado en código al arrancar (y por ModApi para mods), no en `data/`.
11. [Decisión del usuario, 2026-12-01] D11: códec a mano por tipo de comando sobre el escritor canónico de ADR-0002.
12. [PREGUNTA] Para ADR-0021: qué tipos de comando se exponen a los mods y si un mod puede declarar tipos y manejadores propios para su estado. Este ADR no lo impide.
13. [PREGUNTA] Para ADR-0012: recorte o archivo aparte del registro de órdenes en partidas largas.

## Decisión del usuario
**Decidido (2026-12-01):**
1. D1 a D11 confirmadas con las recomendadas (comando como dato inmutable con manejador en el dueño; validación en dos niveles; cola única con etapa `Terrain`; orden jugador → sistemas → mods; resultado de un paso; recursos como dueño único; huella de 64 bits; buzón del jugador sin deshacer; comandos de mods retenidos hasta que la llamada termina bien; registro de dueños en código; códec a mano).
2. Por ADR-0002 P13 (b), viaje encadenado: el **instante** (`InstantMs`, ms desde el inicio del paso de aplicación) es un campo de los traspasos del viaje encadenado y entra en la clave de orden **tras la etapa y antes del origen**: (paso, etapa, instante, origen, emisor, secuencia). El resto de comandos lleva instante 0.
3. Preguntas 7b y 7c renumeradas a 8 y 9; las siguientes pasan a 10 a 13.

**Aprobación: pendiente de la principal** (`/architecture-decision aprobar ADR-0003`, a la vez o antes que ADR-0002).

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-12-01**, con las decisiones del usuario de esa fecha (D1 a D11 con las recomendadas y el instante del viaje encadenado en la clave de orden). Las dos menciones «aprobación pendiente de la principal» (Resumen y «Decisión del usuario») y la `fecha: 2026-11-30` de la cabecera son anteriores a la aprobación; la fecha de aprobación es 2026-12-01.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Durante la creación de la partida, y solo entonces, los comandos pendientes se aplican sin dar un paso (ADR-0024 D2). La regla de aplicación en la fase 1 no cambia para la partida en curso.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** En D10, donde dice que los comandos de una llamada a un mod se descartan si «falla o excede su tiempo», se lee «falla o excede su **presupuesto de operaciones**» (ADR-0021 D8): el tiempo de reloj solo se mide como diagnóstico y no descarta nada. El mecanismo de retención no cambia.
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Los IDs de comando son en inglés, con la forma `<system>.<command>` (verbo en infinitivo; ADR-0026 R5 y «Convención para derivar nombres nuevos»). Este ADR no fija IDs de comando en español; los de pega de los tests cambian en M-6 (`recursos.traspaso` → `resources.transfer`, `suelo.aplicar_enmienda` → `soil.apply_amendment`). Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.
- **2026-12-07 (admin; registro propuesto por ADR-0014 D8 y D11, en borrador; no cambia ninguna decisión ni texto anterior).** Comando `settler_transport.request_path_cost`, origen **Sistema**: es la única forma de que otro sistema pida un coste de camino que no sirve un campo. Lo aplica colonos/transporte en la fase 1, que es el único que escribe en la cola de rutas. Existe cuando se apruebe ADR-0014.
- **2026-12-07 (admin; sin cambiar el texto anterior).** ADR-0014 está **aprobado** (2026-12-07): el comando `settler_transport.request_path_cost` de la nota anterior queda registrado.
- **2026-12-07 (admin, decisión del usuario; deuda TD-158; sin cambiar el texto anterior).** En «Determinismo y mods», donde dice que añadir o quitar un mod «no cambia las claves de los demás emisores», se lee «no cambia las claves de los **sistemas**». Como fija D4, la tabla de emisores (`EmitterTable`, historia comandos 002) numera sistemas y mods, cada grupo por su lado, por el orden ordinal de su ID de texto: añadir o quitar un mod cambia el índice de los mods que van después. Por eso el guardado debe escribir el **ID de texto del emisor**, no el índice. Las historias comandos 013 y 014 deben recogerlo como criterio (disparador de TD-158).
- **2026-12-08 (admin, decisión del usuario; deuda TD-224; sin cambiar el texto anterior).**
  - **D4, secuencia del jugador:** donde dice «La secuencia del jugador se asigna al confirmar […] retirar una deja un hueco sin renumerar», se lee: se asigna **al sellar**, en `ApplyPending`, en el orden en que se dieron las órdenes que siguen en cola. Una orden retirada no consume secuencia y no deja hueco. Así, quien retira una orden queda igual que quien nunca la dio (tiempo, CA-15c).
  - **Tique (D8):** el que recibe la presentación lleva un **número propio del buzón**, único mientras corre la partida. No se guarda ni entra en el hash. Sirve para `TryWithdraw` y `Outcomes.TryGet`. En las órdenes del jugador, tras una retirada ese número y `CommandKey.Sequence` dejan de coincidir; en sistemas y mods siguen coincidiendo.
  - **D8, API del buzón:** `QueuedCount` es parte de la API (cuenta comandos en cola, no planos), y el sellado lo hace `ApplyPending` al empezar: no hay una llamada de corte aparte (historia comandos 007).
  - **D11, guardado (TD-225):** las órdenes en cola del buzón se guardan **en orden y sin secuencia**, y reciben un tique nuevo al cargar. Se guarda el contador de secuencia de las claves (`CommandKey.Sequence`), no el de tiques.
- **2026-12-09 (admin; comandos 009, cerrada; el usuario confirmó `Trip` el 2026-12-05; sin cambiar el texto anterior).** `ITimedCommand` declara `Trip` además de `InstantMs`: un viaje se identifica por (origen, emisor, `TripId`), y `TripId.None` significa «sin viaje». Si se rechaza un traspaso de un viaje, la cola descarta los posteriores de ese viaje durante la fase 1 en curso; el traspaso descartado deja el resultado consultable `trip_discarded`, no se valida y no suma en el contador de rechazos. La duración del paso se inyecta en `CommandTypeRegistry(int worldStepSeconds)`: sin ella, registrar un tipo con instante falla al arrancar. Tras ese momento, `InstantMs` fuera de [0, paso) lanza `ArgumentOutOfRangeException` al emitir, también dentro de la llamada de un mod.
- **2026-12-09 (admin, decisión del usuario; deuda TD-272; sin cambiar el texto anterior).** En D4, donde dice «dos valores fijos, `Terrain` y `General`» y «no se añaden más etapas sin sustituir este ADR», el usuario decide **añadir una tercera etapa, `Births`, aplicada después de `General`** (`ApplyStage`: `Terrain` = 0, `General` = 1, `Births` = 2). Motivo: las muertes de cualquier emisor (también la de privación, que emite `needs`, y `lifecycle` va antes que `needs` en el orden de emisores) deben aplicarse antes que los nacimientos de ese paso (`colonos/ciclo-de-vida`, CA-36, CA-80 y C17). Solo declara la etapa `Births` el comando `lifecycle.give_birth`; ningún comando de un mod puede declararla; un test fija la lista de tipos de la etapa (como la de `Terrain`). La clave de orden sigue siendo (paso, etapa, instante, origen, emisor, secuencia). Se hace por esta nota y no por sustitución del ADR porque no cambia ninguna otra decisión; si el usuario prefiere sustituirlo, se hace con `/architecture-decision`. Propagar: manifiesto de control (D4) y glosario (`Births`); implementa la historia comandos 016.
