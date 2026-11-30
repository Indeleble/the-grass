---
titulo: Arquitectura — bucle de pasos, comandos y determinismo
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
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
---

# Bucle de pasos, comandos y determinismo

Fase 4 de `/create-architecture` (flujo de datos) en lo que toca al tiempo, los comandos y el determinismo. Recoge lo que ya deciden las especificaciones aprobadas y deja como opciones lo que decide un ADR (ADR-0002 a ADR-0005 de `vision-general.md`).

## 1. El paso de simulación
Ya decidido por el diseño (`partida/tiempo`, aprobada: reglas 4, 7 y 10–12, que incorporan la opción C del tiempo observable; la propuesta sigue en borrador y solo es contexto):
- Paso fijo de mundo `paso_mundo_s`, divisor de 86.400 y de 1.800; ningún paso cruza la medianoche ni el límite de una franja.
- Velocidades: pausa, 0,1x, 0,25x, 1x, 5x y 50x; día de 600 s a 1x; franjas solo a 1x; modo adaptativo con N = 4. Todo eso cambia **cuántos pasos por segundo real**, no qué pasa (TR-tiempo-011, 015).
- Cinco clases de procesos: reloj del día (×1), flujos de la actividad (× k), tasas lentas (× k, por día natural), eventos (sin escalar) y muestra diaria. k = `factor_calendario` = 1461/240 = 6,0875 con 15 días por estación.
- Lo que se pierde cuando el equipo no llega es tiempo real, nunca pasos (regla 11; decisión del atraso).

Pendiente de ADR-0002 (tras SP-2): el valor de `paso_mundo_s`, la latencia en las velocidades lentas (TR-tiempo-010; opciones en la decisión 2 de `vision-general.md`), el tope de pasos por fotograma y el modelo de hilos.

## 2. Fases del paso k
| Fase | Qué pasa | Quién escribe | Notas |
|---|---|---|---|
| 1 | Órdenes y comandos pendientes en orden total (§3) | El dueño del estado, al aplicar cada comando | Cotas cambiadas y canales van a `ElevationEdits` y `ChannelEdits` del agua (`agua-nucleo` §8) |
| 2 | Procesos por paso, con la fecha del inicio del paso, en el orden declarado (§2.1) | Cada proceso, solo su estado | El contador suma k al terminar la fase |
| 3 | Si el paso cierra el día: anuncio y pasos diarios internos en el orden declarado (§2.2) | Cada sistema, solo su estado | Ven los días naturales hasta las 24:00 |
| 4 | Suscriptores externos (mods), por identificador estable, anuncio por anuncio | Nadie: solo leen y emiten comandos | Errores aislados (`mods.md`) |
| 5 | Avanza el reloj; si cierra el día, clima cambia (estación, año, tiempo del día, foto del microclima) | Tiempo y clima | Clima es el único que cambia aquí |
| 6 | Avisos críticos del paso y pausa automática | Avisos (simulación) | La pausa se aplica al terminar el paso |

Todo comando emitido en k, en cualquier fase y por cualquier origen, se aplica en la fase 1 de k + 1.

**Subfases del agua dentro de la fase 2** (propuesta para ADR-0002; conflicto C1): 2a extracciones y aportes de los sistemas, sumados en orden estable a `CellDeltas`; 2b `BeginStep(k, entradas, N)` y `Advance` (el número de subpasos sale del resumen k − R); 2c publicación del resumen y, si toca, petición de la lámina. ADR-0001 y `agua-nucleo` llaman a estas subfases «fase 4» y «fase 5»: es solo nombre.

### 2.1 Orden declarado de la fase 2 (lo que dicen las especificaciones)
- Agua (2a–2c) temprano: lo que lee la lámina del paso va después.
- Edificios (Anegado): después del agua y antes de las publicaciones a necesidades (TR-edif-004).
- Obras: después del agua y de «Bajo agua», antes del rescate de caminos (TR-obras-005).
- Publicar antes, asignar después (C-A8): obras y logística publican puestos → trabajo asigna → necesidades → colonos/transporte → logística asigna viajes (TR-ltrans-006).
- Ocio: después de necesidades y trabajo, antes de emitir comandos (TR-ocio-004).
- Rescate por paso de caminos: el último (tiempo, regla 12).

**Conflicto C7** (nuevo, para `vision-general.md`): colonos/transporte declara «necesidades → transporte de colonos → trabajo»; logística, «trabajo → necesidades → colonos/transporte». Recomendada: la de logística, que aplica C-A8 de la revisión cruzada (más reciente); colonos/transporte recibe la corrección por `/propagate-design-change`.

### 2.2 Orden declarado de la fase 3
- Mundo: hidrología → suelo → vegetación → cultivos (decisión del usuario, 2026-11-27); caminos después de hidrología (el barro usa la humedad del día); los reinicios por estación (caminos, avisos) después de la evaluación de Inundado.
- Colonos: trabajo → atributos → ciclo de vida → necesidades (decisión del usuario, 2026-11-27).
- Otros diarios: extracción de pozos al acuífero (TR-agua-018), rejilla de paseo de ocio, lotes de maduración de procesos, deterioro y caducidad (recursos, × k).
- Entre los dos grupos no hay dependencias declaradas: desempate por identificador.

**Lista única** (TR-tiempo-013): cada sistema declara «después de» y «antes de» por identificador de sistema; al arrancar se ordena topológicamente con desempate por identificador; un ciclo es un error de validación. Un test fija la lista resultante del MVP para que un cambio de orden se vea en la revisión.

**Foto del día del agua (conflicto C3, TR-agua-021):** la lámina del último paso del día llega R pasos después. Recomendada: los estados diarios de hidrología del día d se evalúan como paso diario **diferido** en el paso R del día d + 1, declarado así en el orden; quien los lee (suelo, caminos) lee los del día d − 1 o espera a ese paso. Requiere propagación a `partida/tiempo` e hidrología.

## 3. Comandos
- **Orígenes:** jugador (Game, sellado con el próximo paso; puede estar en cola en pausa y retirarse), sistemas (emitidos en fases 2–3 de la simulación) y mods (fase 4 o sus ganchos).
- **Orden total** (TR-tiempo-003, TR-trazado-006): (origen, número de secuencia). Los números salen del orden de emisión determinista (orden de procesos y orden de iteración estable), nunca de hilos. Orden entre orígenes: decisión pendiente 6 (recomendada jugador → sistemas → mods).
- **Validación al aplicar:** el dueño valida; si no vale, rechazo sin cambiar el estado. Jugador: entra en el registro como «rechazada» y da un aviso informativo agrupado. Sistemas y mods: error de su emisor, sin registro ni aviso.
- **Huella de confirmación** (TR-trazado-002): el comando del jugador lleva la huella de lo que vio (clase y código de motivo de cada parte, coste) y se rechaza de forma atómica si no coincide con el estado al aplicarse.
- **Operaciones indivisibles:** un traspaso de recursos, un servicio de necesidades, un ciclo de proceso, `extraer_celda` y un plano entero se aplican como una sola operación o ninguna (TR-recur-001, TR-nec-005, TR-proc-002, TR-min-001, TR-trazado-011).
- **Viajes cortos** (C2, TR-ltrans-003): pendiente de ADR-0002/0003.
- **Registro de órdenes:** solo las del jugador, con su paso y su resultado. Repetir una partida = misma semilla + mismos datos y mods + registro.

Esquema (interno, no es ModApi):
```csharp
namespace TheGrass.Simulation.Commands;

public enum CommandOrigin : byte { Player = 0, System = 1, Mod = 2 } // order: pending decision 6

public readonly record struct CommandKey(long Step, CommandOrigin Origin, int SourceId, long Sequence);

// Each owner exposes its own narrow interface (IStockOwner, ITerrainOwner...);
// no global state interface that every story would have to extend.
public interface ICommand<in TOwner>
{
    // Validates against the owner's current state; must not mutate it.
    CommandResult Validate(TOwner owner);
    // Applies atomically; only called after Validate succeeded in the same phase 1.
    void Apply(TOwner owner);
}
```
Un comando que toca varios dueños (un traspaso entre un almacén y una obra) lo coordina el dueño de la operación (recursos) con su interfaz estrecha; ADR-0003 lo fija.

## 4. Azar por clave (ADR-0005)
- Sin flujos secuenciales que dependan del orden de nacimientos o de iteración: cada tirada = H(semilla, entidad, día, propósito, índice) (TR-determinismo-002). Lo piden atributos, ciclo de vida, ocio, inicio y fin (fundadores), vegetación (por año y especie) y clima (año, estación).
- Propósitos e IDs: de texto estable de `data/` o constantes del sistema, convertidos con un hash estable propio (nunca `string.GetHashCode`), para que un mod que añade un atributo no desplace las tiradas de otro.
- Opciones para H: un hash no criptográfico de 64 bits con especificación pública (xxHash64, SplitMix64 encadenado, PCG con clave). Recomendada: la que tenga implementación de referencia y vectores de prueba; se fija en el ADR con vectores dorados en los tests.
- Distribuciones (normal, Weibull, muestra sin repetición) a partir de enteros, con las funciones de §5.
- `ModApi` da a los mods la misma derivación, con su ID de mod en la clave (TR-mods-006). Nada lee el reloj del sistema.

## 5. Números (ADR-0004)
- **Lo que se conserva** (agua, tierra, recursos, horas de trabajo, avance de obras): enteros de 64 bits en unidad mínima por magnitud; el agua ya en 0,1 L (ADR-0001 D4). Opciones de unidad en la decisión 7 de `vision-general.md`.
- **k no entero** (1461/240): acumulador racional por puesto o acto que reparte 6 o 7 unidades sin deriva (TR-tiempo-009, TR-proc-003). El tiempo y los días naturales, con aritmética entera o racional desde el contador (TR-tiempo-002).
- **Lo real** (atributos, clima, ocio, Tobler): opciones (a) `double` con funciones trascendentes propias en C# (sin `Math.Exp` del sistema, que puede variar entre plataformas y con FMA), (b) tablas, (c) coma fija de 64 bits. Requisitos: resolución ≤ 1e-7 a ~100 (atributos), tolerancia ± 1e-6 (clima), seno, coseno y raíz bit a bit (ocio F3). SP-4 mide y ADR-0004 decide. `float` de 32 bits queda descartado por atributos.
- Generación: sin trascendentes en las comparaciones (tangentes precalculadas; TR-mapa-009).

## 6. Hash del estado y pruebas
- Hash por tiempo de mundo, a mitad y al final de cada día (CA-20/CA-21 de tiempo), sobre el estado exportado de cada sistema en orden fijo de sistema (TR-determinismo-006).
- **Contrato desde la primera historia** (revisión del lead-programmer): cada sistema implementa `IHashableState` y escribe su estado con un escritor binario canónico (orden fijo, sin diccionarios sin ordenar, enteros en little-endian). El guardado (ADR-0012) reutiliza el mismo escritor; así no hay que reabrir historias cuando llegue.
- Con un solver de agua falso en los tests, el contrato de `IWaterSolver` ya es no bloqueante (`BeginStep`/`Advance`/`TryTakeSummary`), de modo que los tests no cambian si la simulación pasa a su propio hilo.
- El orden de procesos se prueba con dos tests: la lista resultante del MVP y que un ciclo falla al validar.
- Alcance: misma máquina y mismo solver de agua (ADR-0001 D11). SimCli y /soak-test usan la gemela; la GPU se compara con tolerancia en pruebas de integración.
- Cada sistema con tests de semilla fija; lo no exacto, por propiedades (conservación, rangos, estabilidad) con tolerancias de `data/` o `pruebas.md` (`.claude/rules/simulation.md`).

## 7. Hilos
- La simulación nunca toca el árbol de escena. Los servidores de Godot son seguros entre hilos; el árbol no; la GPU desde otro hilo provoca esperas (documentación 4.7, verificado con Context7).
- Paralelismo dentro de un proceso (por trozos del mapa, por colonos) permitido si el resultado es el mismo con 1 y con N hilos: particiones fijas y reducción en orden fijo (TR-determinismo-005).
- Generación y cálculo del plano de terraformación y de la vista previa del trazado: en segundo plano, con resultado inmutable entregado al hilo principal (TR-mapa-004, TR-terra-011, TR-trazado-010).
- Dónde corre el paso: decisión pendiente 3 (`vision-general.md`). Con un hilo propio, la publicación es doble (la vista lee la del paso anterior completo) y las llamadas a `IWaterSolver` se despachan desde el hilo principal (conflicto C5).

## Preguntas abiertas
1. [PREGUNTA] `paso_mundo_s`, latencia a 0,1x y modelo de hilos (ADR-0002, SP-2).
2. [PREGUNTA] Orden entre orígenes de comandos (decisión 6).
3. [PREGUNTA] Conflictos C1, C2, C3 y C7.
4. [PREGUNTA] Función H del azar y tipo real (ADR-0005, ADR-0004, SP-4).
