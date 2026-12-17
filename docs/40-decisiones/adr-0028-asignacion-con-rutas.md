---
titulo: ADR-0028 — Asignación con rutas (coste de camino y llegada del colono)
sistema: transversal
estado: aprobado
fecha: 2026-12-07
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/revision-arquitectura-2026-12-06.md, docs/20-arquitectura/rendimiento.md, docs/30-investigacion/spike-rutas.md, docs/30-investigacion/spike-rutas-b.md, production/informes/decisiones-2026-12-07.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md, docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md, docs/40-decisiones/adr-0026-identificadores-en-ingles.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/colonos/transporte/especificacion.md, docs/10-sistemas/logistica/transporte/especificacion.md, production/informes/decisiones-2026-12-05.md]
sustituye:
---

# ADR-0028 — Asignación con rutas (coste de camino y llegada del colono)

**Aprobado por el usuario el 2026-12-07**, junto con ADR-0014, 0015, 0017, 0018 y 0019.

**Nota del 2026-12-17 (cambio de diseño aprobado por el usuario; no cambia la decisión).** Los porteadores pasan a existir solo donde hay un organizador en activo, y hasta entonces cada colono acarrea lo suyo (`logistica/transporte`, regla 2b). D2 y D3 siguen valiendo cuando hay porteadores. Quedan por resolver en la historia correspondiente: la retirada de porteadores con un viaje o una ronda en curso y la elección de fuente del colono que va a por su propio material. TR-trab-008.

Redactado sin usuario delante (`sesion/corregir-adr`). **Nace de partir ADR-0015** (decidido por el usuario, 2026-12-06, U5, novena ronda de `production/informes/decisiones-2026-12-05.md`): recoge lo que dependía de ADR-0014, es decir, la antigua D6 de ADR-0015 (porteadores y fuentes por coste de camino) y la llegada de su D5 («en el sitio»). Donde había alternativa se ha escrito la recomendada, marcada «asumida por el usuario al aprobar (2026-12-07)» y listada en «Preguntas resueltas». Recoge también los puntos I3.2 a I3.4 de la [revisión de arquitectura del 2026-12-06](../20-arquitectura/revision-arquitectura-2026-12-06.md).

**Corregido el 2026-12-07 (`sesion/corregir-adr-spikes`)** con las cifras de SP-6b ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), comprobaciones 3, 6 y 7) y las decisiones del usuario de la ronda 11 ([`decisiones-2026-12-07.md`](../../production/informes/decisiones-2026-12-07.md): R1, R3 y R9). Cambian el spike, D3 (valores de ronda revisados), D6 (presupuesto), riesgos, rendimiento y criterios.

## Resumen
Tres sistemas eligen «el más cercano por camino» o necesitan saber que un colono ya llegó: logística (porteador para un viaje), necesidades (fuente de una necesidad) y trabajo («en el sitio»). Se propone que ninguno lance rutas ni haga pruebas espaciales: leen el coste de un campo de flujo cuando lo hay; si no, ordenan a los candidatos por una cota inferior pura y piden pocos costes **por comando**, en rondas de tamaño fijo y con caducidad; y leen la llegada del colono de una columna que escribe colonos/transporte. Todo el contrato de rutas es de ADR-0014; los índices, las reservas y la clave de desempate, de ADR-0015.

## Fecha de la decisión
2026-12-07, aprobado por el usuario (borrador del 2026-12-06, corregido el 2026-12-07).

## Última verificación
2026-12-06: contrastado con ADR-0014 (borrador, corregido el mismo día: D5, D8, D10, D11 e interfaces) y ADR-0015 (borrador, partido el mismo día: D2, D3, D8, D9), con ADR-0002, 0003, 0004, 0006 y 0012 aprobados y con SP-6 (PARCIAL). No usa APIs de Godot. 2026-12-07: contrastado con SP-6b y con ADR-0014 y ADR-0015 corregidos el mismo día (tolerancia del pasillo 25 %, sin tope por trabajo en la cola, reparto provisional 3 + 0,5 + 0,5).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-ltrans-002 | Porteadores a viajes sin una ruta por pareja | D2 a D4: campo si existe; si no, cota inferior y pocas peticiones de coste por comando, en rondas |
| TR-nec-003 (solo el reparto; el coste de camino es de ADR-0014 D11) | Reparto cuando muchos colonos piden la misma fuente | D5: candidatas por el índice de existencias (ADR-0015 D2), elección por (coste, id), reserva por comando (necesidades, regla 12) |
| TR-trab-005 | Cómo se sabe que el colono está «en el sitio» | D1: trabajo lee la llegada que escribe colonos/transporte (ADR-0014 D10); sin prueba espacial por paso |
| Premisa: simulación determinista | Mismo resultado con 1 y N hilos y tras cargar | D6: las comparaciones en curso son estado; las peticiones van por comando; elección por clave total |
| Premisa: balance en `data/` | Sin valores de diseño en el código | Tamaño de ronda y número de rondas, en `data/` (D3) |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo `Simulation`) |
| Ensamblado | `Simulation` (logística, necesidades, trabajo) |
| Capa | Núcleo y Funcionalidad |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica |
| Qué probar antes de dar por buena la decisión | SP-6b hecho (2026-12-07, punto 6): peticiones de coste medidas; la espera de una demanda (100 pasos) está sin separar de la espera a un porteador libre. Los criterios 1 a 7 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | **ADR-0014 (aprobado):** `ZoneOf` (D5), cola y su orden (D8), llegada (D10), campos, `IPathCost.Query`, `IPathCost.LowerBoundMs`, comando `settler_transport.request_path_cost` y tabla de respuestas (D11). **ADR-0015 (aprobado):** índices por clave (D2), reservas por comando (D3), clave de desempate (D8), memoria de trabajo y presupuesto (D9). Aprobados: ADR-0002 (orden de procesos, hash), ADR-0003 (comandos), ADR-0004 (enteros), ADR-0006 (tablas), ADR-0012 (guardado del estado nuevo) |
| Permite | Las historias de asignación de viajes (logística), de elección de fuente (necesidades) y de presencia en el puesto (trabajo) |
| Bloquea | Esas mismas historias |
| Nota de orden | **No se puede aprobar antes que ADR-0014 ni que ADR-0015.** Orden decidido por el usuario: ADR-0015 → SP-6b → ADR-0014 → este ADR. SP-6b está hecho; los tres se aprueban juntos |

## Contexto
### Problema
- Logística, regla 7: para cada demanda, el porteador libre de **menor coste de camino** a su origen. Una ruta a un destino no compartido cuesta 1–10 ms (SP-6): no se puede pedir una por pareja.
- Necesidades, regla 12: entre las fuentes alcanzables, la de menor coste de camino; cuando muchos piden lo mismo, reservan por comando y el que llega tarde vuelve a elegir.
- Trabajo: saber que el colono está en su puesto sin una prueba espacial por colono y paso (TR-trab-005).
- La revisión del 2026-12-06 (I3) encontró que el borrador anterior usaba cuatro piezas que ADR-0014 no ofrecía o no definía: la cota inferior, la llegada como dato, el canal de las peticiones de coste (escribían en la cola de otro dueño sin comando) y el ritmo de la selección por cota. Las tres primeras están ya en ADR-0014 (D10 y D11); la cuarta se fija aquí (D3).

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0003 D6:** única vía de escritura entre dueños, el comando; se aplica en la fase 1 del paso siguiente.
- **ADR-0002 D4:** `work.assign` → `needs.step` → `settler_transport.step` → `logistics.trips`. Trabajo y necesidades corren **antes** que colonos/transporte; logística, después.
- **ADR-0014 D12:** qué mecanismo sirve un coste (campo o búsqueda) depende solo del estado. Nunca una búsqueda síncrona en el proceso de otro sistema.
- **ADR-0014 D6:** el coste de una búsqueda es casi óptimo (tolerancia decidida: mediana ≤ 5 %, R12; máximo ≤ 25 %, R2), no óptimo.
- **Presupuesto (U3, provisional):** este ADR comparte con ADR-0015 el 1 ms de «índices, reservas y asignación»; sus peticiones de coste cuentan en los 2 ms de rutas. SP-6b propone el reparto provisional 3 + 0,5 + 0,5 (rutas, índices y asignación, resto), válido solo con las salidas al pico de ADR-0014 (R1), que el usuario fijó como provisional (2026-12-07, R11). Equipo de referencia provisional: el portátil (R3).

### Spike
Sin spike propio. SP-6 (PARCIAL) midió la lectura de un campo (≈ 4 ns) y la comparación de zonas (≈ 20 ns). **SP-6b**, que el usuario decidió hacer antes de aprobar ADR-0014, mide lo que aquí falta (ADR-0014, «Spike», punto 6): cuántas peticiones de coste genera la asignación en la jornada sintética, cuánto esperan en la cola junto a las rutas de los colonos y cuántas rondas hacen falta por demanda.

**Resultado de SP-6b** ([`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md), comprobaciones 3 y 6; portátil, carga sintética, rondas de 4 y como mucho 3):
- **15.350 peticiones de coste al día**, el 57 % del número de peticiones de ruta: **13.784 de logística** (1.687 demandas de montón suelto, ≈ 8 por demanda) y **1.566 de necesidades**, que solo pide cuando el campo del comedor está pendiente (con crecida, casi siempre: ADR-0014 D11).
- **Sin tope por trabajo en la cola** (lo que queda en ADR-0014 D8): esperan ≤ 7 pasos en la cola; las rondas llegan a 3 (la caducidad actúa); las 1.687 demandas se asignan. **Espera máxima de una demanda «en asignación»: 100 pasos**, que incluye la espera a que quede libre un porteador (la medida no la separa). Elegir comedor: espera máxima 8 pasos.
- **Con tope por trabajo** las peticiones de coste atascan la cola (demandas esperando 900–990 pasos; solo 45–201 de 1.687 asignadas). Es una de las razones por las que ADR-0014 retira ese tope.
- La propuesta de espera ≤ 10 pasos para una demanda **no se cumple** (100), pero no se sabe cuánto es de la cola y cuánto de falta de porteadores.
- Índices y asignación juntos (con ADR-0015): p99 0,22–0,28 ms en el paso normal.

## Decisión
Seis decisiones.

### D1. «En el sitio»: trabajo lee la llegada (TR-trab-005)
`[asumida por el usuario al aprobar (2026-12-07) — llegada escrita por colonos/transporte (antes P5b de ADR-0015)]`
- Colonos/transporte escribe en su columna de **llegada** (ADR-0014 D10: entidad de destino como (tipo, id), nodo y paso de llegada) cuando el colono completa una intención, y la borra cuando el colono da el primer paso de otra ruta o recibe un comando de colocación. Es estado suyo; trabajo solo lee.
- **Un colono está en el sitio** si su llegada nombra la entidad de su puesto (el edificio, la obra o la zona donde trabaja). No hay prueba espacial por paso ni segunda definición de «llegar».
- **Cuándo lo ve trabajo:** `work.assign` corre antes que `settler_transport.step`, así que ve la llegada en el paso siguiente al de llegar. Ese paso de retraso es fijo e igual para todos.
- Un colono desplazado por un comando de colocación (rescate de caminos) pierde la llegada: deja de estar en el sitio y trabajo lo trata como a quien aún no ha llegado.
- El encadenado con los servicios de necesidades (la intención de necesidad sustituye a la vigente y quien la emitió la reemite) ya es contrato de `colonos/transporte`.

### D2. Porteadores a viajes: campo si existe; si no, cota inferior (TR-ltrans-002)
`[asumida por el usuario al aprobar (2026-12-07) — campo si existe; si no, cota inferior y pocas peticiones (antes P6 de ADR-0015)]`
- **Por evento:** `logistics.trips` asigna solo si hay demandas ejecutables sin porteador y porteadores libres.
- **Orden:** las demandas, por (nivel, paso de nacimiento, id) (ADR-0015 D2). Para cada una, el porteador libre de menor coste de camino a su origen y, en empate, de menor id (logística, regla 7; clave de ADR-0015 D8). Un porteador asignado a una demanda deja de ser candidato de las siguientes en el mismo paso.
- **Antes de cualquier coste:** se descartan los porteadores de otra zona conectada que el origen (`ZoneOf`, O(1)).
- **Coste leído:** si `IPathCost.Query(porteador, origen)` devuelve un coste (origen con campo «hacia» usable y porteador en su ventana), ese es el coste del candidato, en el mismo paso.
- **Coste sin campo** (`NoField`: montón suelto, obra, campo pendiente, candidato fuera de la ventana): el candidato entra con su **cota inferior** `IPathCost.LowerBoundMs`, que nunca supera el coste real, y su coste se pide solo si hace falta (D3).
- **Coste = el que devuelve ADR-0014**, sea óptimo (campo) o casi óptimo (pasillo). Este ADR no lo recalcula ni lo corrige.

### D3. Ritmo de la selección por cota: rondas de tamaño fijo y caducidad
`[asumida por el usuario al aprobar (2026-12-07) — rondas de `path_cost_requests_per_round` candidatos y como mucho `path_cost_rounds_max` rondas]`
Una demanda cuyo mejor candidato no se puede decidir solo con costes leídos pasa a **«en asignación»** (estado de logística) y sigue este ciclo:
1. **Ronda.** Se ordenan los candidatos sin coste por (cota inferior, id) y se emite una petición de coste (D4) para los `path_cost_requests_per_round` primeros (dato de `data/`; provisional 4). No se pide de uno en uno: cada respuesta tarda al menos un paso.
2. **Espera.** La demanda espera a que estén **todas** las respuestas de la ronda. Mientras tanto no reserva a nadie: los candidatos siguen libres para demandas anteriores en el orden.
3. **Cierre de la ronda,** en el `logistics.trips` del paso en que llega la última respuesta. Se descartan los candidatos que ya no están libres, los de respuesta «inalcanzable» y los que han cambiado de zona. Sea `m` el menor (coste, id) entre los candidatos con coste que quedan, y `c` la menor cota entre los porteadores libres de la zona **sin coste** en ese momento (los que no se pidieron y los que han quedado libres después).
   - Si no hay candidatos sin coste, o `m.coste ≤ c`: **gana `m`**. Es el mismo resultado que pedir el coste de todos.
   - Si no, y quedan rondas: otra ronda con los siguientes.
   - Si no quedan candidatos con coste ni sin él: la demanda vuelve a esperar a un evento (porteador libre).
4. **Caducidad.** Tras `path_cost_rounds_max` rondas (dato de `data/`; provisional 3) sin cumplir `m.coste ≤ c`, **gana `m`** si existe. Acota los pasos que una demanda puede pasar comparando mientras cambian los porteadores libres. En ese caso el elegido puede no ser el de menor coste entre todos: es una tolerancia declarada, del mismo orden que la del coste de pasillo (ADR-0014 D6), y pide la misma nota en logística, regla 7.
- **Si la rejilla de rutas cambia a mitad de una comparación** `[asumida por el usuario al aprobar (2026-12-07) — no se reinicia]`: cada respuesta lleva el `RouteGridStep` con que se calculó (ADR-0014 D11) y vale tal cual; solo se comprueba de nuevo la zona en el cierre. Es la misma regla que siguen los colonos (un cambio de coste cuenta en la siguiente planificación; colonos/transporte, regla 3). Reiniciar con cada cambio sería exacto en un instante, pero con crecida la rejilla cambia cada pocos pasos y la demanda no se asignaría nunca.
- **Tope por paso:** `logistics.trips` emite como mucho `path_cost_requests_per_step_max` peticiones por paso (dato de `data/`); las demandas que no caben empiezan su ronda en el paso siguiente, en su orden.
- **Valores revisados con SP-6b.** Las peticiones de coste de logística **no se tocan** (decidido por el usuario, 2026-12-07, R1): no se adoptan rondas más pequeñas ni el porteador elegido solo por la cota. `[asumida por el usuario al aprobar (2026-12-07) — se mantienen `path_cost_requests_per_round` = 4 y `path_cost_rounds_max` = 3 (provisionales en `data/`)]`: con ellos, sin tope por trabajo en la cola, todas las demandas se asignan, la cola no espera más de 7 pasos y la caducidad acota cada demanda a ≤ 12 peticiones (≈ 8 de media). Bajar las rondas a 2 recortaría peticiones a costa de más elecciones por caducidad (más tolerancia en la regla 7); subir el tamaño de ronda, al revés. Ninguna de las dos está medida. Lo que queda como **riesgo** es la espera de una demanda (100 pasos, ver «Riesgos»), hasta separar en la medida la cola de la falta de porteadores.

### D4. Peticiones de coste: por comando, con respuesta publicada
- Una petición de coste es el comando **`settler_transport.request_path_cost`** de ADR-0014 D11 (origen Sistema), con el solicitante (tipo y id de la demanda, o del colono que elige fuente), una etiqueta (el ordinal del candidato dentro de la comparación), el origen y el destino. **Ningún sistema de este ADR escribe en la cola de rutas.**
- **Latencia mínima:** emitida en el paso k, entra en la cola en la fase 1 de k + 1 y, si cabe en el lote, se responde en `settler_transport.step` de k + 1. `logistics.trips` corre después y la lee en ese mismo paso; `needs.step` corre antes y la lee en k + 2.
- **Las respuestas se copian.** La tabla de respuestas de colonos/transporte se borra al empezar su siguiente paso (ADR-0014 D11): el solicitante copia cada respuesta suya a su comparación en curso, que es estado propio.
- Las peticiones compiten con las rutas de los colonos por el presupuesto de la cola, detrás de ellas a igual paso de entrada (ADR-0014 D8).

### D5. Fuente de una necesidad (TR-nec-003, reparto)
`[asumida por el usuario al aprobar (2026-12-07) — sin estructura propia; índice de existencias, clave y la reserva por comando de la especificación (antes P10 de ADR-0015)]`
- **Candidatas:** del índice por clave de existencias libres por recurso (`resources.indexes`, ADR-0015 D2). Se descartan las de otra zona conectada que el colono.
- **Elección:** la de menor (coste de camino, id) (ADR-0015 D8). El coste se lee del campo si la fuente es de un tipo `shared_destination` y su campo es usable; si no, cota inferior y rondas como en D3, con la comparación en el estado de necesidades («eligiendo fuente») y sus propios valores de ronda en `data/`.
- **Reparto:** cuando muchos colonos piden lo mismo en un paso, cada uno elige sobre lo publicado al empezar la fase 2 y **reserva por comando** (ADR-0015 D3); recursos aplica los comandos en el orden total de ADR-0003 y el que llega sin existencias vuelve a elegir en el paso siguiente (necesidades, regla 12, sin cambios). El agua no se reserva (regla 13).
- No se declaran `shared_destination` todas las fuentes: cada campo cuesta 5 MB y 156 ms (ADR-0014 D11).

### D6. Estado, determinismo, procesos y presupuesto
- **Estado nuevo** (hash y guardado): en logística, por demanda «en asignación», el número de ronda y, por candidato pedido, su id, su etiqueta y su respuesta (coste, inalcanzable o pendiente); en necesidades, lo mismo por colono «eligiendo fuente». Lo que se puede recalcular (cotas, orden de candidatos) no se guarda.
- **Determinismo:** toda elección es el mínimo de una clave total que acaba en id (ADR-0015 D8), con costes y cotas en `long`. El resultado no depende de la caché de rutas ni de cuándo acabó un hilo (ADR-0014 D12). Guardar con comparaciones en curso y peticiones en la cola no cambia la partida.
- **Procesos:** este ADR **no añade procesos** a la lista dorada de ADR-0002 D4; usa los que hay.

| Proceso | Fase | Qué hace de este ADR | Lee | Emite |
|---|---|---|---|---|
| `work.assign` | 2 | «En el sitio» (D1) | Llegada (del paso anterior) | — |
| `needs.step` | 2 | Elige fuente (D5) | `resources.indexes`, `ZoneOf`, `IPathCost`, respuestas de coste | `settler_transport.request_path_cost`; comando de reserva de recursos |
| `logistics.trips` | 2, después de `settler_transport.step` (ya declarado) | Asigna porteadores (D2, D3) | Índice de demandas, `ZoneOf`, `IPathCost`, respuestas de coste del mismo paso | `settler_transport.request_path_cost` |

- **Presupuesto (provisional):** el trabajo de estos procesos entra en la parte de «índices, reservas y asignación» que comparte con ADR-0015 (1 ms por U3; 0,5 ms en el reparto provisional 3 + 0,5 + 0,5 de SP-6b, ver ADR-0015 D9); las búsquedas que provocan sus peticiones, en la parte de rutas (3 ms en ese reparto). **Medido en SP-6b:** índices y asignación juntos, p99 0,22–0,28 ms en el paso normal; las búsquedas de las peticiones de coste no se separan del p99 de rutas. En el cambio de turno y la frontera de franja, índices ≤ 5 ms (R9).

### Diagrama
```
paso k    logistics.trips: demanda sin coste leído ─► ordena por (cota, id)
             └─ emite N × settler_transport.request_path_cost      (demanda «en asignación», ronda 1)
paso k+1  fase 1: colonos/transporte aplica los comandos ─► cola (detrás de las rutas de colonos)
          settler_transport.step: lote ─► respuestas de coste (con RouteGridStep)
          logistics.trips: copia sus respuestas ─► ¿ronda completa?
             ├─ m.coste ≤ menor cota sin coste ─► asigna m
             ├─ quedan rondas ─► otra ronda
             └─ rondas agotadas ─► asigna m (tolerancia declarada)

work.assign (paso k+1) lee la llegada escrita por settler_transport.step (paso k)
```

### Interfaces
Internas de `Simulation` (no son `ModApi`). Nombres orientativos; los fija la historia. Los tipos de rutas son los de ADR-0014.
```csharp
namespace TheGrass.Simulation.Assignment;

// State of the requester (logistics demand or settler choosing a source). Hashed and saved.
public struct CostComparison
{
    public int Round;                       // 0 = not started
    // One entry per requested candidate, in request order (the tag is the index).
    public CandidateCost[] Requested;
}

public struct CandidateCost
{
    public long CandidateId;
    public long CostMs;
    public CostAnswerState State;           // Pending, Answered, Unreachable
    public long RouteGridStep;              // as published with the answer
}

public enum CostAnswerState : byte { Pending, Answered, Unreachable }

// Pure: decides the outcome of a closed round from costs and lower bounds.
public static class LeastCostSelection
{
    public static RoundOutcome Close(
        ReadOnlySpan<CandidateCost> answered, long leastUnrequestedBoundMs, bool hasUnrequested,
        int round, int roundsMax, out long winnerId);
}

public enum RoundOutcome : byte { Winner, AnotherRound, WinnerByExpiry, WaitForEvent }
```

### Pautas de implementación
- **Debe:** comprobarse la zona (`ZoneOf`) antes de leer o pedir cualquier coste.
- **Debe:** pedirse un coste que no se puede leer solo con el comando `settler_transport.request_path_cost`, y copiarse la respuesta al estado propio en el paso en que se publica.
- **Debe:** la selección por cota dar el mismo ganador que pedir el coste de todos los candidatos siempre que no caduque (test con casos aleatorios y empates).
- **Debe:** toda comparación en curso ser estado de su sistema y entrar en el hash y en el guardado.
- **Debe:** el tamaño de ronda, el número de rondas y el tope de peticiones por paso vivir en `data/`.
- **Debe:** trabajo decidir «en el sitio» solo con la llegada publicada.
- **No debe nunca:** pedir una ruta o un coste por cada pareja candidata.
- **No debe nunca:** escribir en la cola, en la llegada ni en las respuestas de colonos/transporte.
- **No debe nunca:** lanzar una búsqueda dentro de `work.assign`, `needs.step` o `logistics.trips`.
- **No debe nunca:** recalcular, corregir o comparar con tolerancia un coste devuelto por ADR-0014.
- **No debe nunca:** hacer una prueba espacial por colono y paso para saber si llegó.

## Alternativas consideradas
### «En el sitio» por prueba espacial en cada paso (D1)
- **Descripción:** trabajo comprueba cada paso si la celda del colono está en las celdas de acceso del puesto.
- **Pros:** no depende de que transporte marque la llegada; detecta a un colono desplazado.
- **Contras:** una consulta por colono y paso; dos definiciones de «llegar» (la de transporte y la de trabajo) que pueden discrepar.
- **Por qué no se recomienda:** la llegada ya la decide `colonos/transporte`, y un desplazado pierde la llegada (D1).

### Porteador por distancia en línea recta (D2)
- **Pros:** sin rutas ni espera; una consulta al índice espacial.
- **Contras:** contradice logística, regla 7 («menor coste de camino»): un porteador al otro lado del río sería «el más cercano». Exige `/propagate-design-change`.
- **Por qué no se recomienda:** cambia una especificación aprobada. Es la salida si la medida de SP-6b no cabe.

### Un campo de flujo por origen de demanda (D2)
- **Pros:** todos los costes son lecturas exactas.
- **Contras:** ~150 ms por campo de 1 km (SP-6) y 5 MB cada uno; los montones sueltos son muchos y efímeros.
- **Por qué no se recomienda:** no cabe.

### Pedir los costes de uno en uno (D3)
- **Pros:** el mínimo de peticiones.
- **Contras:** cada respuesta tarda al menos un paso; con cinco candidatos plausibles la demanda pasa cinco pasos o más comparando, mientras cambian los porteadores libres (revisión, I3.4).
- **Por qué no se recomienda:** la ronda fija acota la espera a cambio de alguna petición de más.

### Sin caducidad: rondas hasta asegurar el mínimo (D3)
- **Pros:** el resultado es siempre el de pedir todos los costes; no hace falta nota en logística.
- **Contras:** en terreno partido (río, muro largo) las cotas engañan y la comparación puede pedir casi todos los candidatos, ronda tras ronda.
- **Por qué no se recomienda:** el coste devuelto ya es casi óptimo, no óptimo (ADR-0014 D6): un mínimo exacto sobre costes aproximados no compra nada.

### Reiniciar la comparación con cada cambio de la rejilla (D3)
- **Pros:** todos los costes de una comparación son de la misma rejilla.
- **Contras:** con crecida la rejilla cambia en cada lectura de la lámina; la demanda no se asignaría.

### Petición de coste escribiendo en la cola desde el proceso del solicitante (D4)
Lo que decía el borrador anterior (`IPathCost.Query` devolvía `Pending` «por la cola»). **Descartada** (revisión, I3.3): es una escritura entre dueños fuera de comando, el mismo defecto que B1.

### Reservas de necesidades resueltas en lote (D5)
- **Pros:** sin oleadas de reelección a la hora de comer.
- **Contras:** cambia necesidades, regla 12, y la regla 14 de recursos; el usuario decidió que las reservas entre sistemas van por comando (U1).

## Consecuencias
### Positivas
- Ninguna asignación lanza rutas en su proceso ni escribe estado ajeno.
- El coste de comparar candidatos está acotado por demanda (rondas × tamaño) y por paso.
- Una sola definición de «llegar».
- ADR-0015 queda libre de ADR-0014.

### Negativas (costes aceptados)
- Una demanda sin campo tarda al menos un paso por ronda en asignarse; una necesidad, dos.
- Con la caducidad, el elegido puede no ser el de menor coste: nota en logística, regla 7.
- Trabajo ve la llegada un paso después.
- Estado nuevo que guardar y probar: las comparaciones en curso.
- Las peticiones de coste son muchas: ≈ 15.000 al día en la jornada sintética, más de la mitad del número de peticiones de ruta.

## Riesgos
- **ADR-0014 se sustituye** (si el criterio 4 falla con R1 aplicado) → este ADR se revisa; la salida con cambio de diseño es el porteador por línea recta.
- **Costes de dos mecanismos en una misma comparación:** un candidato con coste de campo (óptimo) y otro con coste de pasillo (hasta un 25 % por encima, tolerancia decidida en R2) → puede ganar el que no es el más cercano de verdad. Es determinista y no rompe la cota. Va con la tolerancia de ADR-0014 D6.
- **Muchos colonos eligen la misma fuente en el mismo paso** y todos menos los primeros reeligen al paso siguiente (regla 12) → oleadas de reelección a la hora de comer. Se mide en el soak. El desfase por colono de R1 (ADR-0014 D8) reparte el turno y el ocio (propagado a colonos/trabajo y colonos/ocio el 2026-12-07), pero no las franjas de servicio de comida.
- **Las peticiones de coste compiten con las rutas de los colonos** en una cola que no cumple en los picos sin las salidas de R1 → orden detrás de los colonos (ADR-0014 D8), tope por paso (D3) y sin tope por trabajo en la cola (con él, SP-6b vio demandas de 900–990 pasos). Medido: ≤ 7 pasos en la cola. Si el criterio 4 de ADR-0014 falla con R1, las salidas con cambio de diseño son rondas más pequeñas o el porteador por cota (logística, regla 7), que R1 no adoptó.
- **Una ronda no se completa** porque la cola va cargada, o la demanda espera mucho → **medido en SP-6b: espera máxima de una demanda 100 pasos** (frente a ≤ 10 propuestos), sin separar la cola de la falta de porteadores libres. Primero se separan las dos esperas en la medida (primera historia de `logistics.trips` o SimCli). Si la cola pesa: cerrar la ronda con lo recibido tras N pasos (otro dato de `data/`) o bajar `path_cost_rounds_max`, con decisión del usuario.
- **Las cifras son de carga sintética en el portátil** (equipo de referencia provisional, R3) → se repiten con la carga real en el soak.
- **El porteador ganador se ocupa entre el cierre y la asignación** → no puede: cierre y asignación ocurren en el mismo `logistics.trips`.

## Rendimiento
- **CPU:** por demanda, ordenar candidatos por cota (O(L log L) con L porteadores libres de la zona) y cerrar rondas (O(tamaño de ronda)). Dentro de la parte provisional compartida con ADR-0015 (0,5 ms en el reparto 3 + 0,5 + 0,5; medido junto con ADR-0015: p99 0,22–0,28 ms). Las búsquedas que provoca: como mucho rondas × tamaño por demanda (12), ≈ 8 de media en SP-6b; 15.350 peticiones de coste al día, en el presupuesto de rutas.
- **Memoria y guardado:** decenas de bytes por candidato pedido; decenas de demandas y colonos comparando a la vez.
- **Carga:** nada que reconstruir (todo es estado).

## Determinismo y mods
- Las comparaciones en curso entran en el hash; cotas y órdenes se recalculan. Todo en enteros: igual entre equipos.
- Mods: no ven comparaciones ni llegadas. Un mod de datos cambia los valores de ronda; un tipo de almacén o de fuente con `shared_destination` entra en D2 y D5 por sus datos (ADR-0021).

## Migración
No hay código que migrar. Documentos que conviene poner al día (sesión principal): registro TR (TR-ltrans-002, TR-trab-005 y el reparto de TR-nec-003 → este ADR), `vision-general.md` (fila 14 partida; fila nueva para este ADR), `README.md` de `docs/40-decisiones/`, el glosario de identificadores (`path_cost_requests_per_round`, `path_cost_rounds_max`, `path_cost_requests_per_step_max`) y, si se acepta la caducidad, una nota en logística, regla 7, por `/propagate-design-change`.

## Criterios de validación
1. **Selección exacta:** sin caducidad, rondas y cota dan el mismo porteador que calcular el coste de todos, en casos aleatorios con empates, con candidatos con campo y sin él.
2. **Caducidad:** con `path_cost_rounds_max` rondas agotadas gana el menor (coste, id) recibido, y una demanda nunca emite más de rondas × tamaño peticiones.
3. **Sin escrituras ajenas:** ningún proceso de este ADR escribe en estado de colonos/transporte (test de arquitectura, ADR-0003 D6); una petición emitida en k no tiene respuesta antes de k + 1.
4. **Continuidad:** N días seguidos = N/2 + exportar + importar + N/2 con demandas «en asignación», colonos «eligiendo fuente», peticiones en la cola y respuestas sin leer en el corte.
5. **«En el sitio»:** un colono que llega en k está en el sitio para trabajo en k + 1; uno recolocado deja de estarlo; dos puestos con la misma celda de acceso no se confunden.
6. **Coste:** en la jornada de SP-6b, la suma de estos procesos y de ADR-0015 cumple el reparto vigente (SP-6b: 0,25 ms p99, cumple); espera máxima de una demanda «en asignación» medida **separando la espera en la cola de la espera a un porteador libre**, con la parte de la cola ≤ 10 pasos (SP-6b: 100 pasos en total, sin separar; en la cola, ≤ 7).
7. **1 frente a N hilos:** mismo hash con 1, 4 y 24 hilos.

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Coherencia con la arquitectura:** no contradice ningún ADR aprobado; respeta ADR-0003 D6 (todo lo ajeno por comando) y ADR-0002 D4 (no añade procesos). Depende de dos borradores (0014 y 0015), dicho en Dependencias. Resultado propio: CONCERNS, por no estar medido y por la tolerancia de la caducidad. No sustituye a `/architecture-review`. Tras SP-6b (2026-12-07): sigue CONCERNS, ya no por falta de medida sino por la espera de una demanda (100 pasos, sin separar) y por el número de peticiones de coste.
- **Sincronía con ADR-0014:** usa sus nombres tal como quedaron el 2026-12-06 (`IPathCost.Query` con `NoField`, `LowerBoundMs`, `settler_transport.request_path_cost`, `PathCostAnswer`, `Arrival`, `RouteGridStep`).
- **Sincronía con las especificaciones:** logística regla 7 y necesidades reglas 12 y 13 leídas a través del borrador anterior de ADR-0015; NOT ASSESSED para el resto de cada especificación.

## Preguntas abiertas
- `[PREGUNTA]` **Espera de una demanda** (6; D3). SP-6b midió 100 pasos sin separar la cola de la falta de porteadores. ¿Medirlo separado antes de tocar los valores de ronda o bajar `path_cost_rounds_max`? Disparador: primera historia de `logistics.trips` (criterio 6).

## Preguntas resueltas
Asumidas por el usuario al aprobar (2026-12-07). La primera opción de cada una es la elegida.
1. `[asumida por el usuario al aprobar (2026-12-07) — llegada escrita por colonos/transporte]` **«En el sitio» (D1).** (a) trabajo lee la llegada; (b) prueba espacial por colono y paso.
2. `[asumida por el usuario al aprobar (2026-12-07) — campo si existe; si no, cota inferior y pocas peticiones]` **Porteador para un viaje (D2).** (a) lectura del campo, o cota inferior y peticiones de coste; (b) distancia en línea recta (cambia logística, regla 7); (c) un campo por origen (no cabe).
3. `[asumida por el usuario al aprobar (2026-12-07) — rondas de 4 y como mucho 3 rondas, valores provisionales en `data/`; revisados con SP-6b y mantenidos]` **Ritmo y caducidad de la selección por cota (D3).** (a) rondas de tamaño fijo con caducidad (tolerancia declarada y nota en logística, regla 7); (b) rondas sin caducidad (exacto, sin cota de espera); (c) de uno en uno. Las peticiones de logística no se reducen por cambio de diseño (R1, 2026-12-07).
4. `[asumida por el usuario al aprobar (2026-12-07) — no se reinicia]` **Cambio de la rejilla a mitad de una comparación (D3).** (a) las respuestas valen tal cual y se recomprueba la zona; (b) reiniciar con cualquier cambio; (c) reiniciar solo si algún paso dejó de poder darse.
5. `[asumida por el usuario al aprobar (2026-12-07) — sin estructura propia]` **Reparto de TR-nec-003 (D5).** (a) índice de existencias, elección por (coste, id), reserva por comando y reelección al paso siguiente; campo solo en las fuentes `shared_destination`; (b) reservas de necesidades en lote (cambia la regla 12; contra U1); (c) todas las fuentes `shared_destination` (5 MB por campo).

## Recomendación
Aprobar junto con ADR-0015 y ADR-0014 (SP-6b hecho), con los valores de ronda mantenidos y la espera de una demanda como criterio de la primera historia de `logistics.trips` (pregunta 6). Las preguntas 3 y 4 son las que cambian el resultado de la partida.

## Decisión del usuario
- **2026-12-06, U5:** partir ADR-0015; esta parte, a un ADR nuevo en borrador que depende de ADR-0014 y de ADR-0015.
- **2026-12-06, U1 y U3:** reservas entre sistemas por comando; reparto provisional 2 + 1 + 1 ms.
- **2026-12-07, R1:** las peticiones de coste de logística no se tocan (las salidas al pico son de ADR-0014).
- **2026-12-07, R3 y R9:** equipo de referencia provisional, el portátil; índices ≤ 5 ms en el cambio de turno y la frontera de franja.
- **2026-12-07, R11 y R12:** reparto 3 + 0,5 + 0,5 provisional; mediana del exceso de ruta ≤ 5 %.
- **2026-12-07: aprobado** («Aprobar los seis»), asumiendo las recomendadas aplicadas.

## Notas posteriores
- **2026-12-07 (admin; `revision-arquitectura-2026-12-07.md`, H3, H8 y M6, y decisión del usuario R19; no cambia ninguna decisión D# ni el texto anterior).**
  1. **H8 y R19 — «en el sitio» (D1).** La revisión señala dos casos que D1 no cubre (puestos de acarreo, donde `colonos/trabajo` dice «tener un viaje en curso», y desplazamientos dentro del propio puesto). **Decidido por el usuario: se deja para la historia de asignación; D1 queda como está.**
  2. **H3 — orden de la cola (D4).** «Detrás de ellas a igual paso de entrada» lo garantiza la clase de petición que añade la nota del 2026-12-07 de ADR-0014 (ruta = 0, coste = 1), también cuando el solicitante es un colono.
  3. **Preguntas abiertas que faltaban (M6):** `[PREGUNTA]` los valores de ronda de necesidades (D5) no tienen identificador, y `path_cost_requests_per_step_max` (D3) no tiene valor. Disparador: la primera historia de `needs.step` que elija fuente y la primera de `logistics.trips`.
