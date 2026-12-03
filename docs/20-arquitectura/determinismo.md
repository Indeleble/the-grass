---
titulo: Arquitectura — bucle de pasos, comandos y determinismo
sistema: arquitectura
estado: borrador
fecha: 2026-12-03
relacionados:
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md
  - docs/10-sistemas/logistica/transporte/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
  - docs/40-decisiones/adr-0022-avisos.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/40-decisiones/adr-0024-secuencia-de-creacion-de-la-partida.md
---

# Bucle de pasos, comandos y determinismo

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007.** Donde este documento y un ADR difieran, manda el ADR.
>
> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** ADR-0002 y ADR-0003 aprobados; R = 8 pasos; subpasos de humedad dentro de 2b; §6 recoge guardar → cargar → seguir (§8 nueva).
>
> **Actualizado 2026-12-02 (2) con la revisión de arquitectura y ADR-0016:** §6, alcance del hash por solver (decisión del usuario; TR-determinismo-006); §5, exención del caudal `float32` y geometría en enteros de milímetro; §2.2, C3 verificado en `logistica/caminos` y barro con la H del mismo día; §7, hilo de trabajo de la vista previa (ADR-0016 D7 y D9).
>
> **Actualizado 2026-12-03 con ADR-0022 (avisos) y ADR-0023 (microclima), aprobados:** §2, procesos de avisos en las fases 3 y 6, foto del microclima en la fase 5 y lluvia por hietograma en 2a; §4, propósito `clima.tormenta_inicio`; §6, estado de avisos y foto del microclima dentro del hash.

> **Actualizado 2026-12-03 con ADR-0020, 0021 y 0024 (aprobados):** §2, listas de extracciones en 2a y mods en la fase 4; §3, creación de la partida; §4 y §5, `IModRandom` y números en `ModApi`; §6, caudales de canal, `mod:<id>`, presupuesto de operaciones y runtime de referencia.

Fase 4 de `/create-architecture` (flujo de datos) en lo que toca al tiempo, los comandos y el determinismo. Recoge lo que ya deciden las especificaciones aprobadas y los ADR-0002 a ADR-0005.

## 1. El paso de simulación
Ya decidido por el diseño (`partida/tiempo`, aprobada: reglas 4, 7 y 10–12, que incorporan la opción C del tiempo observable; la propuesta sigue en borrador y solo es contexto):
- Paso fijo de mundo `paso_mundo_s`, divisor de 86.400 y de 1.800; ningún paso cruza la medianoche ni el límite de una franja.
- Velocidades: pausa, 0,1x, 0,25x, 1x, 5x y 50x; día de 600 s a 1x; franjas solo a 1x; modo adaptativo con N = 4. Todo eso cambia **cuántos pasos por segundo real**, no qué pasa (TR-tiempo-011, 015).
- Cinco clases de procesos: reloj del día (×1), flujos de la actividad (× k), tasas lentas (× k, por día natural), eventos (sin escalar) y muestra diaria. k = `factor_calendario` = 1461/240 = 6,0875 con 15 días por estación.
- Lo que se pierde cuando el equipo no llega es tiempo real, nunca pasos (regla 11; decisión del atraso).

Decidido por ADR-0002 (SP-2): `paso_mundo_s` = 60 (1.440 pasos por día; en `data/`, guardado con la partida), contador de pasos `long`, excepción de latencia en 0,1x, 0,25x y el modo adaptativo (la pausa se ve al instante congelando la interpolación; D9), tope de pasos autorizados T = máx(1, ⌈2 × pasos_por_s / 60⌉) y `pasos_por_s_max` = 2.400 (D8), y el modelo de hilos del §7. La hora y la fecha se derivan del contador con enteros y `Ratio` (ADR-0004 D3).

## 2. Fases del paso k
| Fase | Qué pasa | Quién escribe | Notas |
|---|---|---|---|
| 0 (técnica) | Contexto del paso: k, fecha de inicio, si cierra el día, si es el paso diferido (ADR-0002 D2) | Nadie | No cambia estado |
| 1 | Órdenes y comandos pendientes en orden total (§3) | El dueño del estado, al aplicar cada comando | Cotas cambiadas y canales van a `ElevationEdits` y `ChannelEdits` del agua (`agua-nucleo` §8) |
| 2 | Procesos por paso, con la fecha del inicio del paso, en el orden declarado (§2.1) | Cada proceso, solo su estado | El contador suma k al terminar la fase |
| 3 | Si el paso cierra el día: anuncio y pasos diarios internos en el orden declarado (§2.2) | Cada sistema, solo su estado | Ven los días naturales hasta las 24:00 |
| 4 | Suscriptores externos (mods), por comparación ordinal del ID del mod, anuncio por anuncio | Nadie: solo leen y emiten comandos (cada mod, además, su estado privado) | Comandos y avisos retenidos; una llamada que falla (excepción o presupuesto de operaciones) los descarta (ADR-0021 D8) |
| 5 | Avanza el reloj; si cierra el día, clima cambia (estación, año, tiempo del día, sorteos y foto del microclima en celdas de 8 m) | Tiempo y clima | Clima es el único que cambia aquí. Foto ≤ 6 ms en paralelo a 4 km (ADR-0023 D5) |
| 6 | `avisos.resolver`: recorre el búfer de avisos del paso en orden, aplica F2 como predicado con el inicio del paso, asigna `AlertId`, enlaza las inundaciones y entrega las apariciones críticas y escaladas | Avisos (simulación) | La pausa la decide el planificador al terminar el paso (ADR-0022 D2 y D8) |
| 7 (técnica) | Publicación doble y, si toca, hash (ADR-0002 D7 y D11) | Nadie | No cambia estado |

Todo comando emitido en k, en cualquier fase y por cualquier origen, se aplica en la fase 1 de k + 1.

**Subfases del agua dentro de la fase 2** (ADR-0002 D3; conflicto C1 resuelto): son los tres primeros procesos de la fase 2. 2a `agua.entradas`: cierra las listas `Withdrawals` y `Transfers` (por celda, ordinal del sistema e identificador de quien pide, **sin sumar**) y `Deposits` (sumados por celda), en orden canónico y en enteros (ADR-0020 D7), más la lluvia del paso (que pide a clima como función pura de su estado y de k, con la fracción acumulada entera del hietograma; ADR-0023 D7) y las ediciones de la fase 1; 2b `agua.paso`: calcula N con el resumen k − R (**R = 8**) y envía la petición del paso k, con el subpaso de humedad si toca (§8) (espera si ese resumen no ha llegado); 2c `agua.publicacion`: publica el resumen k − R y, si toca, pide la lámina o da por usable la pedida en p (a partir de p + R). ADR-0001 y `agua-nucleo` llaman a estas subfases «fase 4» y «fase 5»: es solo nombre.

### 2.1 Orden declarado de la fase 2 (lo que dicen las especificaciones)
- Agua (2a–2c) temprano: lo que lee la lámina del paso va después.
- Edificios (Anegado): después del agua y antes de las publicaciones a necesidades (TR-edif-004).
- Obras: después del agua y de «Bajo agua», antes del rescate de caminos (TR-obras-005).
- Publicar antes, asignar después (C-A8): obras y logística publican puestos → trabajo asigna → necesidades → colonos/transporte → logística asigna viajes (TR-ltrans-006).
- Ocio: después de necesidades y trabajo, antes de emitir comandos (TR-ocio-004).
- Rescate por paso de caminos: el último (tiempo, regla 12).

**Conflicto C7** (nuevo, para `vision-general.md`): colonos/transporte declara «necesidades → transporte de colonos → trabajo»; logística, «trabajo → necesidades → colonos/transporte». Recomendada: la de logística, que aplica C-A8 de la revisión cruzada (más reciente); colonos/transporte recibe la corrección por `/propagate-design-change`.

### 2.2 Orden declarado de la fase 3
- Mundo: hidrología → suelo → vegetación → cultivos (decisión del usuario, 2026-11-27); caminos después de hidrología (el barro usa la humedad del día); los reinicios por estación (caminos, avisos) después de la evaluación de Inundado. En el paso diferido, `avisos.inundaciones` va después del paso diario de hidrología (lee los sitios que entran y salen de Inundado) y `avisos.reinicio_estacion` después de él (ADR-0022 D2 y D5).
- **Avisos en cualquier fase de 1 a 4:** emitir es anotar en el búfer del paso (`IAlertSink.Publish`), sin tocar el registro; en paralelo, búfer por partición combinado en orden de partición. El orden total es fase → orden de procesos → partición → orden de llamada (TR-avisos-006).
- Colonos: trabajo → atributos → ciclo de vida → necesidades (decisión del usuario, 2026-11-27).
- Otros diarios: acuífero exacto en la CPU y extracción de pozos, con la foto de humedad pedida en p − R_h (ADR-0013; TR-agua-018), rejilla de paseo de ocio, lotes de maduración de procesos, deterioro y caducidad (recursos, × k).
- Entre los dos grupos no hay dependencias declaradas: desempate por identificador.

**Lista única** (TR-tiempo-013; ADR-0002 D4): cada **proceso** (no solo cada sistema) tiene un identificador `<sistema>.<proceso>` y declara fase, cadencia, «después de» y «antes de» por identificador; al arrancar se ordena topológicamente por fase con desempate ordinal por identificador; un ciclo, una referencia inexistente o dos anclas iguales son errores de validación. Un test fija la lista resultante del MVP (lista dorada) y otro comprueba que un ciclo falla. Zonas (aforo y reparto de genéricos) van antes de «trabajo asigna» (P10).

**Foto del día del agua (conflicto C3, TR-agua-021; ADR-0002 D5):** la lámina del último paso del día llega R pasos después. Los estados diarios de hidrología del día d se evalúan como paso diario **diferido** en la fase 3 del paso p + R (p = último paso del día d), con la lámina pedida en p; quien los lee (suelo, caminos) lee los del día d − 1. El «diferido pendiente» es estado (hash y guardado). Propagado a `partida/tiempo` el 2026-11-30 y a `logistica/caminos` (verificado en la revisión del 2026-12-02). **Solo se difieren los estados de hidrología** (tramos cortados, días sin lámina): la foto de humedad H del día sí está en el cierre de ese día (ADR-0013 D2), y el **barro de caminos lee la H del mismo día** (decisión del usuario, 2026-12-02; propagado a `logistica/caminos`).

## 3. Comandos
- **Orígenes:** jugador (Game, sellado con el próximo paso; puede estar en cola en pausa y retirarse), sistemas (emitidos en fases 2–3 de la simulación) y mods (fase 4 o sus ganchos).
- **Orden total** (TR-tiempo-003, TR-trazado-006; ADR-0003 D3 y D4): una sola cola lógica por paso ordenada por `CommandKey` = (paso, etapa, instante, origen, emisor, secuencia). **Etapa:** `Terrain` (cambios de la rejilla del terreno) antes de `General`. **Instante:** ms desde el inicio del paso; solo lo llevan los traspasos de un viaje encadenado (0 en el resto). **Origen:** jugador → sistemas → mods (decisión 6, confirmada). **Emisor:** índice ordinal del ID del sistema o del mod, nunca el orden de carga. **Secuencia:** contador `long` por emisor, guardado, numerado en el orden de emisión determinista (orden de procesos y partición fija), nunca por hilos.
- **Validación en dos niveles** (ADR-0003 D2): al emitir, solo forma (tipo registrado, origen autorizado, IDs de contenido, rangos), sin leer estado; al aplicar, el dueño valida contra el estado, y es la única validación con autoridad. Si no vale, rechazo sin cambiar el estado. Jugador: entra en el registro como «rechazada» y da un aviso informativo agrupado. Sistemas y mods: error de su emisor, sin registro ni aviso.
- **Huella de confirmación** (TR-trazado-002): el comando del jugador lleva la huella de lo que vio (clase y código de motivo de cada parte, coste) y se rechaza de forma atómica si no coincide con el estado al aplicarse.
- **Operaciones indivisibles:** un traspaso de recursos, un servicio de necesidades, un ciclo de proceso, `extraer_celda` y un plano entero se aplican como una sola operación o ninguna (TR-recur-001, TR-nec-005, TR-proc-002, TR-min-001, TR-trazado-011).
- **Viajes cortos** (C2, TR-ltrans-003): **resuelto** por ADR-0002 D10 y ADR-0003 D4/D6. Sin excepción de aplicación en el mismo paso: los traspasos son comandos de la fase 1; el colono conserva el tiempo sobrante como crédito (tope de un paso) y, en cadenas de tramos más cortos que un paso, emite en k los traspasos siguientes de su viaje con su instante dentro de k + 1 (viaje encadenado); la fase 1 los aplica en orden de instante y, si uno se rechaza, descarta los posteriores del viaje. Pérdida esperada 0 %, por medir con logística real (CA-52) y SimCli.
- **Rechazo y resultado:** `CommandOutcome` (aplicado o rechazado, código de motivo, valor entero opcional); consultable durante un paso, no entra en el hash. Buzón del jugador aparte de la cola, sellado al empezar el paso; sin deshacer en la simulación. Comandos de mods en la misma cola, retenidos hasta que la llamada al mod termina bien (ADR-0003 D5, D8–D10).
- **Creación de la partida (ADR-0024 D2):** solo entonces, los comandos pendientes se aplican sin dar un paso (en orden de `CommandKey`, con el paso 0; un rechazo hace fallar la creación). Un test de arquitectura impide usar ese punto desde otro sitio.
- **Registro de órdenes:** solo las del jugador, con su paso y su resultado. Repetir una partida = misma semilla + mismos datos y mods + registro.

Esquema (interno, no es ModApi):
```csharp
namespace TheGrass.Simulation.Commands;

public enum CommandOrigin : byte { Player = 0, System = 1, Mod = 2 } // order: decision 6, confirmed

public enum ApplyStage : byte { Terrain = 0, General = 1 }

public readonly record struct CommandKey(
    long Step, ApplyStage Stage, int InstantMs, CommandOrigin Origin, EmitterId Emitter, long Sequence);

// A command is immutable data owned by one system; it has no business methods.
public interface ICommand<TOwner> { }

// The owner implements the handler: Validate must not mutate, Apply must not fail.
public interface ICommandHandler<TCommand> where TCommand : struct
{
    CommandResult Validate(in TCommand command, in CommandContext context);
    long Apply(in TCommand command, in CommandContext context);
}
```
Cambio respecto al borrador anterior: `Validate` y `Apply` pasan del comando al manejador del dueño (ADR-0003 D1), de modo que solo el código del dueño escribe su estado y el comando se puede serializar y enviar desde un mod como dato. Un comando que toca varios dueños lo coordina el dueño de la operación con la interfaz estrecha de escritura del otro (por ejemplo `IStockLedger`), solo dentro de un manejador (ADR-0003 D6). Recursos es el dueño único de las cantidades de todos los sitios.

## 4. Azar por clave (ADR-0005)
- Sin flujos secuenciales que dependan del orden de nacimientos o de iteración: cada tirada = H(semilla, entidad, día, propósito, índice) (TR-determinismo-002). Lo piden atributos, ciclo de vida, ocio, inicio y fin (fundadores), vegetación (por año y especie) y clima (año, estación; inicio y duración de cada tormenta, en minutos enteros, con el propósito propio `clima.tormenta_inicio` para no desplazar los sorteos de F2; ADR-0023 D7).
- Propósitos e IDs: de texto estable de `data/` o constantes del sistema, convertidos con un hash estable propio (nunca `string.GetHashCode`), para que un mod que añade un atributo no desplace las tiradas de otro.
- **Decidido (ADR-0005, aprobado; decisión del usuario A-3, 2026-11-30):** azar por clave sin estado, con **xxHash64** sobre una clave de forma fija e índice derivado con **SplitMix64**; vectores dorados en los tests. Las distribuciones reales dependen de ADR-0004 (`DetMath`). El mismo xxHash64 sirve al hash del estado (ADR-0002 D11).
- Distribuciones (normal, Weibull, muestra sin repetición) a partir de enteros, con las funciones de §5.
- `ModApi` define `IModRandom` y `Simulation` la implementa sobre `KeyedRandom`, con el prefijo `mod:<id>/` puesto por el anfitrión; el mod no recibe la semilla (ADR-0021 D1 y D7). Nada lee el reloj del sistema.

## 5. Números (ADR-0004, aprobado)
- **Dónde viven (ADR-0021 D1):** cantidades, `Ratio`, `RationalAccumulator`, `DetMath` y `Distributions` en `TheGrass.ModApi.Numerics`; una sola implementación, que usa `Simulation`.
- **Lo que se conserva** (agua, tierra, recursos, horas de trabajo, avance de obras): `long` en unidad mínima por magnitud: **volumen en cm³** (no mm³, que desborda al sumar un mapa de 8 km), masa en g, agua en 0,1 L (ADR-0001 D4), tiempo y trabajo en ms. Aritmética `checked` y productos intermedios en 128 bits (ADR-0004 D1 y D2).
- **k no entero** (1461/240): `RationalAccumulator` por puesto o acto que reparte 6 o 7 unidades sin deriva (SP-4 M7: diferencia 0 en 10⁹ actos) (TR-tiempo-009, TR-proc-003). El tiempo y los días naturales, con enteros y `Ratio` desde el contador (TR-tiempo-002).
- **Lo real** (atributos, clima, ocio, Tobler): **opción B, decisión del usuario (2026-11-30): `double` con funciones propias en C# (`DetMath`) sin FMA**, igual en todos los equipos (SP-4: mismo hash con y sin FMA, error ~1e-15, 1,7–2,5x el coste de `Math`). Reducciones de `double` con particiones fijas combinadas en orden de partición (D9). `float` y coma fija quedan descartados (no dan la resolución de atributos).
- **`float` prohibido en `Simulation` y `ModApi`, con una sola exención** (decisión del usuario, 2026-12-02; notas de ADR-0001 y ADR-0004; TR-agua-023): el caudal por cara del agua (y, desde ADR-0020 D9, el de canal y el del enlace de conducto) en `float32`, solo como almacén en los tipos de estado de `TheGrass.Simulation.Water`, admitido en el test de arquitectura por lista nominal y cerrada. `PathVertex` no la necesita: va en enteros de milímetro (nota de ADR-0010).
- **Geometría (ADR-0016 D2):** coordenadas públicas en enteros de milímetro (`Mm2`), decisiones discretas con predicados exactos en `long` o `Int128`, y `double` solo en puntos derivados, con `+ − × ÷` y `Sqrt` y un redondeo único al milímetro (`GeoRound`). Ningún `double` cruza una interfaz pública de geometría.
- Generación: sin trascendentes en las comparaciones (tangentes precalculadas; TR-mapa-009).

## 6. Hash del estado y pruebas
- Hash por tiempo de mundo, a mitad y al final de cada día (CA-20/CA-21 de tiempo), sobre el estado exportado de cada sistema en orden fijo de sistema (TR-determinismo-006).
- **Contrato desde la primera historia** (revisión del lead-programmer; ADR-0002 D11): cada sistema implementa `IHashableState` y escribe su estado con un escritor binario canónico: sistemas en orden ordinal de ID, campos en orden fijo, entidades en orden de id, rejillas por índice de celda, ningún `Dictionary` ni `HashSet` sin ordenar, enteros en little-endian de ancho fijo, `double` por sus bits (NaN o infinito es un error). Función xxHash64 por sistema; el total combina (ID, hash). Entran el contador, la cola de comandos pendientes con sus secuencias, los créditos de tiempo, el diferido pendiente, las entradas del agua y los R resúmenes pendientes, y `DetMath.Version`; también el estado de avisos (`siguiente_id`, vivos, huellas, inundaciones y etiquetas; ADR-0022 D7) y la foto diaria del microclima con las tormentas de la estación (ADR-0023 D6). No entran publicaciones, cachés ni datos de presentación: la lista y el historial de avisos van en la sección `presentacion` del guardado, fuera del hash (ADR-0022 D6), y la capa de relieve del microclima es derivada, con su test «incremental = completo» (ADR-0023 D4). Cuándo: a las 12:00 y a las 24:00 de mundo (en el juego solo a petición). El guardado (ADR-0012) reutiliza el mismo escritor.
- **Guardar → cargar → seguir (ADR-0012):** N pasos seguidos dan el mismo hash que N/2 + guardar + cargar + N/2, con cola pendiente y órdenes en pausa. Cada sistema implementa `ISavableState` (amplía `IHashableState`) desde su primera historia y lleva el test de ida y vuelta; lo derivable no se guarda y tiene su test «reconstruido = incremental». El guardado se hace en frontera de paso, copiando el estado y escribiendo en otro hilo (modo congelado de reserva, mismos bytes crudos); hacerlo o no no cambia el hash. Al cargar mandan los valores guardados de `paso_mundo_s`, `subpasos_por_dia_natural`, R y el calendario, se regenera el valle desde la semilla (comprobando su hash) y se compara el hash del estado con el del archivo. SP-9 dio el mismo hash en todos los casos con estado sintético.
- Con un solver de agua falso en los tests, el contrato de `IWaterSolver` ya es no bloqueante (`BeginStep`/`Advance`/`TryTakeSummary`), de modo que los tests no cambian si la simulación pasa a su propio hilo.
- El orden de procesos se prueba con dos tests: la lista resultante del MVP y que un ciclo falla al validar.
- **Alcance, por solver (decisión del usuario, 2026-12-02; redacción única de la revisión de arquitectura, con notas posteriores en ADR-0001, 0002, 0004 y 0013; TR-determinismo-006).** Sustituye a «igual en todos los equipos para todo salvo el solver de agua» (2026-11-30), que invitaba a esperar hashes por sistema iguales entre equipos en el juego:
  1. **Con `CpuWaterSolver`** (la gemela; SimCli, tests, /soak-test y CI la fuerzan): el objetivo es el **mismo hash en todos los equipos** para toda la partida. Es un objetivo, no un hecho comprobado: está pendiente de medir (ADR-0002 P11, no bloquea).
  2. **Con el solver de GPU** (el juego): el mismo hash solo **en la misma máquina y con el mismo solver durante toda la partida**. Entre máquinas y entre GPU y gemela vale la tolerancia de ADR-0001 D11, que se comprueba en pruebas de integración con ventana.
  3. **El hash por sistema solo aísla a los sistemas que no leen el agua.** Suelo, vegetación, caminos y todo lo que lee la lámina o la humedad heredan el alcance del agua: con la GPU su hash no se espera igual entre equipos.
  4. **Cargar un guardado es exacto en cualquier equipo** (ADR-0012): el estado cargado da el hash del archivo; lo que diverge después es lo que calcule otro solver u otra GPU.
  - El valle generado sí es igual en todos los equipos: el agua asentada no entra en su hash (TR-mapa-010).
  - La consulta de vista previa y su hilo (ADR-0016) no escriben estado ni entran en el hash.
- **Canales (ADR-0020 D9):** la resolución del trazo y las soleras son enteras, iguales en todos los equipos; los caudales de canal y de conducto entran en el hash por sus bits. Entre GPU y gemela, tolerancia en la lámina e igualdad bit a bit en lo entero (extracciones, traslados y lo servido).
- **Mods (ADR-0021):** la sección `mod:<id>` entra en el hash (`Save` pura y canónica); `fallo_de_mod` es determinista (excepción o presupuesto de operaciones, nunca el reloj). La partida depende también del conjunto de mods de código.
- **Runtime (ADR-0021 D11):** la referencia es .NET 8 (exportado, SimCli, tests); el juego lanzado desde el editor corre en .NET 10 y no se fija. Una ruta crítica compara el hash de una partida corta con semilla fija entre editor y SimCli.
- Cada sistema con tests de semilla fija; lo no exacto, por propiedades (conservación, rangos, estabilidad) con tolerancias de `data/` o `pruebas.md` (`.claude/rules/simulation.md`).

## 7. Hilos
- La simulación nunca toca el árbol de escena. Los servidores de Godot son seguros entre hilos; el árbol no; la GPU desde otro hilo provoca esperas (documentación 4.7, verificado con Context7).
- Paralelismo dentro de un proceso (por trozos del mapa, por colonos) permitido si el resultado es el mismo con 1 y con N hilos: particiones fijas y reducción en orden fijo (TR-determinismo-005).
- Generación y cálculo del plano de terraformación y de la vista previa del trazado: en segundo plano, con resultado inmutable entregado al hilo principal (TR-mapa-004, TR-terra-011, TR-trazado-010).
- **Vista previa (ADR-0016 D6, D7 y D9; nota de ADR-0011):** la geometría del fantasma se calcula en el hilo principal, en el fotograma; la validación, los costes y el plano de terraformación, en **un hilo de trabajo de `Presentation`** detrás de `IPreviewExecutor`, sobre una captura inmutable de lo publicado y con el evaluador puro del dueño (código de `Simulation`). Una consulta en vuelo y una pendiente; el resultado se recoge en `OnFrame`. Ese hilo no toca el de simulación ni su estado; SimCli y los tests usan el ejecutor en línea.
- **Dónde corre el paso (ADR-0002 D7, decisión 3 cerrada):** hilo propio de simulación, que usa un grupo de hilos de trabajo propio para el cierre del día; el hilo principal (Godot) planifica los pasos, renderiza y hace **todas** las llamadas al solver de GPU, que le llegan por la cola del agua (C5). Publicación doble (la vista interpola entre las dos últimas). La simulación puede ir hasta R pasos por delante del agua (P2). SimCli y tests usan un ejecutor en línea con `CpuWaterSolver`, con el mismo resultado.
- **Cierre del día en paralelo (ADR-0002 D6, SP-2):** particiones definidas por los datos (bandas de filas de trozos, bloques de filas por id), no por los hilos; cada partición escribe solo lo suyo y lo que cruza sale a búferes que se combinan en orden de partición; mismo resultado con 1 y con N hilos.

## 8. Humedad y generación (ADR-0013 y ADR-0009)
- **Calendario de humedad:** N = ⌈4 × `factor_calendario`⌉ subpasos por día de juego, función solo del número de paso, N y R_h (20); como mucho uno por paso; la foto de H se pide en p − R_h y el cierre la espera, nunca usa otra ni la lee de forma bloqueante. R = **8** (notas de ADR-0001 y ADR-0002).
- **Exactitud:** núcleo entero, idéntico entre GPU y gemela con la misma entrada; agua del suelo en 0,1 L más resto de denominador 65 536; tablas φ y ψ generadas con `DetMath.Exp`, con vector dorado; acuífero exacto en `long` con factores de `DetMath`. El hash de la partida sigue valiendo para la misma máquina y el mismo solver, porque la lámina viene del agua superficial.
- **P8 de ADR-0002 (tasas de varios días naturales):** cerrada para hidrología (cubo exponencial por subpaso, n = 4, F7 explícita; F5 exacta). Las tasas propias del suelo (TR-suelo-002) siguen sin fijar.
- **Generación:** función pura de semilla, tamaño y datos; fases por trozo puras y globales en orden fijo y en enteros; semilla sobre el texto ya normalizado a NFC por la capa de entrada; versión del generador y hash del valle (sin el agua asentada) para guardar y cargar. Igualdad entre equipos probada solo en una máquina.

## Preguntas abiertas
1. [PREGUNTA] Integración de las tasas lentas del suelo (TR-suelo-002; P8 de ADR-0002 queda cerrada para hidrología por ADR-0013).
2. [PREGUNTA] P11 de ADR-0002: ¿la gemela del agua da el mismo hash entre equipos? (se mide en el equipo de referencia). De ello depende el punto 1 del alcance del hash (§6).
3. [PREGUNTA] Medir el viaje encadenado con logística real (CA-52) y SimCli; propagar a `colonos/transporte`, `logistica/transporte` y `partida/tiempo` (CA-62, CA-70, CA-52).
4. Cerradas: aprobación de ADR-0002 y ADR-0003, conflictos C1, C2, C3 y C7, orden entre orígenes, función H del azar y tipo real.
