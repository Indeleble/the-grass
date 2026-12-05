---
titulo: ADR-0006 — Almacenamiento de entidades
sistema: transversal
estado: aprobado
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/rendimiento.md, docs/20-arquitectura/capas.md, docs/30-investigacion/spike-bucle-entidades.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md]
sustituye:
---

# ADR-0006 — Almacenamiento de entidades

## Resumen
Colonos, plantas (10⁵–10⁷), montones, edificios y puestos necesitan un almacenamiento con identidad estable, orden de recorrido fijo y exportación canónica para el hash y el guardado. Se decide guardarlos en **tablas propias de `Simulation`** (columnas de structs en arrays, filas siempre en orden de id), sin Arch ni Friflo, con la lógica escrita sobre `ref` de structs detrás de un adaptador por almacenamiento.

## Fecha de la decisión
2026-11-30 (elección del usuario a partir de SP-3). Redacción: 2026-12-01.

## Última verificación
2026-12-01: contrastado con SP-3 (`spike-bucle-entidades.md`) y con ADR-0002, 0003, 0004, 0005 y 0007 aprobados. No usa APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-veg-001 | Representación de las plantas en `Simulation` (almacenamiento e índice espacial) | Tabla de plantas en columnas estrechas (D4), medida con 10⁵–10⁷. El índice espacial es un índice derivado (D3) cuya forma fija ADR-0015 |
| TR-trab-004 | Puestos: retirada, identidad estable entre pasos, numeración; asignación y horas de hoy; guardado | Tabla de puestos con id que no se reutiliza (D1), bajas con marca y compactación (D5), asignación y horas como columnas del sistema trabajo (D2), exportación en orden de id (D8). Los mods que cambian puestos son de ADR-0021 |
| TR-atrib-003 | Cientos de colonos × 10 atributos × N categorías; valor efectivo al leer; fallecidos fuera del paso diario | Columna ancha de atributos alineada con la tabla de colonos vivos (D4); ninguna caché entra en el estado (D3); los fallecidos están en otra tabla (D4) |
| TR-ciclo-003 | Fichas: cientos de vivos y miles de fallecidos | Dos tablas con el mismo espacio de ids: vivos y fallecidos; morir mueve la ficha (D4). El archivado de los antiguos es de ADR-0012 |
| TR-colonos-001 | Cientos de colonos como individuos, viabilidad técnica | Medido con 100, 500 y 1.000 colonos (SP-2/SP-3): decenas de µs por paso |
| TR-alm-001 | Estado de cada almacenamiento y su coordinación con las cantidades | Tablas con un único dueño que escribe; los demás sistemas referencian por id y piden cambios por comando (D2, ADR-0003) |
| TR-cult-001 | Estado disperso de celdas con cultivo anual, miles de celdas | Tabla de clave natural (índice de celda) con el mismo mecanismo y orden de clave (D4) |
| TR-proc-001 | Ciclos y lotes en maduración, y su guardado | Lotes como entidades con id propio; exportación en orden de id (D8) |
| TR-rec-001 | Estado de fruta por planta en el guardado | Columna adjunta del sistema recolección sobre la tabla de plantas (D2) |
| TR-determinismo-005 (orden de colecciones) | Colecciones de orden estable; mismo resultado con 1 y con N hilos | Recorrido siempre en orden de id (D6); particiones por bloques fijos de filas compactas (D7). Lo numérico es de ADR-0004 D9 y el bucle, de ADR-0002 D6 |
| ADR-0005 (pauta) | Identificadores de entidad que no se reutilizan | D1 |
| Premisa: `Simulation` en C# puro | Sin Godot ni dependencias que lo arrastren | Solo arrays y structs de la BCL; ninguna dependencia nueva |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo Simulation) |
| Ensamblado | Simulation |
| Capa | Base (mecanismo de tablas); cada sistema define sus tablas en su capa |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica. .NET 8: `Span<T>`, `MemoryMarshal`, structs `unmanaged` |
| Qué probar antes de dar por buena la decisión | Los criterios de validación 1 a 9 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (aprobado), ADR-0004 (aprobado), ADR-0005 (aprobado), ADR-0007 (aprobado). Coherente con ADR-0003 (aprobado): el dueño valida y aplica |
| Permite | ADR-0012 (guardado: reutiliza la exportación en orden de id), ADR-0013 (humedad: lee consumo y cobertura de la tabla de plantas), ADR-0015 (índices espaciales y reservas, como índices derivados de estas tablas) |
| Bloquea | Las historias de colonos, plantas, montones, edificios y puestos. No bloquea la Base (reloj, comandos, azar, números, contenido, hash) |
| Nota de orden | ADR-0002 D6 y D11 ya dan por hechas las tablas propias y el orden de id; este ADR las formaliza |

## Contexto
### Problema
La simulación tiene pocos tipos de entidad, conocidos de antemano, con escalas muy distintas: hasta 1.000 colonos vivos (500 con margen ×2), miles de fallecidos, miles de montones y puestos, cientos de edificios y entre 10⁵ y 10⁷ plantas. Hay que decidir dónde viven, cómo se identifican, en qué orden se recorren y cómo se exportan, de modo que el hash sea el mismo con la misma semilla, con 1 y con N hilos, y tras guardar y cargar.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0002:** fases del paso; hash con entidades en orden de id (D11); simulación en hilo propio; cierre del día en paralelo con particiones definidas por los datos, «tablas de entidades por bloques de tamaño fijo de filas en orden de id» (D6); ningún conflicto se resuelve por orden de llegada o de recorrido.
- **ADR-0003:** cada sistema escribe solo su estado; lo ajeno se pide por comando, que el dueño valida y aplica.
- **ADR-0004:** cantidades en `long` (cm³, g, ms), reales en `double` con `DetMath`; un NaN o infinito en el estado es un error; reducciones de `double` en orden de partición (D9).
- **ADR-0005:** una entidad entra en la clave de azar por su identificador numérico, que no se reutiliza nunca; no entra su posición en el almacenamiento.
- **ADR-0007:** el contenido se referencia en ejecución por enteros obtenidos de IDs de texto; el entero depende de la carga, el texto es lo estable.
- Presupuestos (ADR-0002 P9): paso normal p99 ≤ 4 ms; cierre del día con 10⁵ plantas ≤ 50 ms.

### Spike
`docs/30-investigacion/spike-bucle-entidades.md` (SP-3, concluyente; una máquina, i7-13700HX de 24 hilos; carga sintética). Opciones: S (tablas propias), A (Arch 3.0.0), F (Friflo.Engine.ECS 3.6.0), con el mismo trabajo y el mismo hash en las 42 configuraciones.

| Medida (10⁶ plantas salvo indicación) | S | F | A |
|---|---|---|---|
| Crear, ns | 8,4 | 34,4 | 52,2 |
| Destruir el 50 %, ns | 28,6 (marca + compactación) | 111,1 | 53,2 |
| Recrear, ns | 1,6 | 19,9 | 42,1 |
| Recorrer 2 componentes, ns | 1,2 | 1,5 | 2,2 |
| Bytes gestionados por planta | 33,6 | 62,9 | 68,7 |
| Memoria del proceso con 10⁷ plantas, MB | 937 | 1.299 | 1.123 |
| Exportar / importar 10⁶, ms | 61–63 / 45–46 | 105–108 / 75 | 108–109 / 89–93 |
| Exportar / importar 10⁷, ms | 411 / 277 | 966 / 713 | 949 / 1.446 |
| Rupturas del orden de id al recorrer (seguido / tras cargar) | 0 / 0 | 1.086 / 545 | 998.563 / 999.105 |
| Vegetación en el cierre, ms (1 hilo) | 85,5 | 70,0 | 91,4 |

- Recorrido y trabajo de SP-2: empate dentro del ruido (±10 %). Separan las opciones crear, destruir, memoria, exportar y el orden.
- Solo S recorre en orden de id. Arch recorre cada chunk al revés; en Friflo el orden depende del historial de altas y bajas y cambia al guardar y cargar.
- Cierre de S con 24 hilos y particiones fijas: 21,8 ms (10⁶) y 106,3 ms (10⁷), con el mismo hash que con 1 hilo.
- Sesgos anotados en el spike: el acceso aleatorio de S se midió por fila (2,6 ns), no por id; el paralelismo solo se midió en S.

## Decisión
Tablas propias en `Simulation`, sin librería de ECS.

### D1. Identidad
- Cada tabla de entidades tiene un **contador propio** `siguiente_id` (`long`, empieza en 1; 0 significa «ninguna»). Un alta toma el valor y lo incrementa. Un id **no se reutiliza nunca**, ni tras la baja ni tras cargar: el contador es estado, entra en el hash y en el guardado.
- No hay versión ni generación en el id: como no se reutiliza, un id de una entidad que ya no existe simplemente no se encuentra.
- El id es **por tabla**, no global: cada tipo tiene su struct (`ColonistId`, `PlantId`, `HeapId`…), y una referencia a «cualquier entidad» es el par (tipo, id). Motivo: con un contador global, un mod o un sistema que crea entidades desplazaría los ids de todas las demás y, con ellos, sus tiradas (ADR-0005: un mod no desplaza las tiradas). En la clave de azar el propósito ya distingue el tipo. (decisión del usuario, 2026-12-01; ver P1)
- Colonos vivos y fallecidos comparten espacio de ids: la ficha conserva su id al morir.
- Las altas de una sección en paralelo se numeran después de combinar los búferes en orden de partición (D7): el id no depende del número de hilos.
- El id es interno. La «numeración» visible de puestos o colonos (TR-trab-004) es un dato de su especificación, no el id.

### D2. Tablas, columnas y dueños
- Una **tabla** es un conjunto de columnas paralelas con el mismo número de filas. La columna `Id` es obligatoria y está **estrictamente creciente**.
- La tabla tiene un **dueño de la identidad**: el único sistema que da altas y bajas (ciclo de vida para colonos, vegetación para plantas, recursos para montones…). Crear o destruir una entidad ajena se pide por comando (ADR-0003).
- Otros sistemas pueden tener **columnas adjuntas** a una tabla ajena, alineadas fila a fila (necesidades y atributos sobre colonos; fruta de recolección sobre plantas). Cada columna tiene un único sistema que la escribe. La tabla avisa a las columnas adjuntas de altas, bajas y compactación para que sigan alineadas; el valor inicial de una fila nueva lo pone el dueño de la columna.
- Cada sistema exporta en su `IHashableState` **sus** columnas (ADR-0002 D11), en orden de id.
- Las rejillas (terreno, humedad, suelo, clima) no son tablas de entidades: son arrays por índice de celda (ADR-0008).

### D3. Fila, búsqueda por id e índices derivados
- La **fila** (`int`) es la posición actual en las columnas. No es una identidad: no se guarda entre pasos ni a través de un cambio estructural. Lo que se guarda en otra entidad, en un comando o en un aviso es siempre el id.
- Búsqueda id → fila: **búsqueda binaria** sobre la columna `Id` (siempre correcta, sin estado extra). Las tablas con acceso frecuente por id (colonos, montones, edificios, puestos) añaden un índice id → fila. La tabla de plantas no lo lleva por defecto (10⁷ entradas costarían más memoria que la propia tabla).
- Todo índice (id → fila, espacial, por zona, por dueño) es **derivado**: no entra en el hash ni en el guardado, se reconstruye al cargar y tiene un test «reconstruido = incremental» (ADR-0002 D11). Un índice basado en `Dictionary` solo se consulta; nunca se recorre.

### D4. Layout por tipo
El elemento de una columna es un struct. Las tablas masivas usan muchas columnas estrechas (SoA); las pequeñas, un struct por sistema dueño (AoS por dueño). Es el mismo mecanismo.

| Tabla | Filas | Layout | Notas |
|---|---|---|---|
| Plantas | 10⁵ de diseño; 10⁶–10⁷ medidas | SoA estricto: una columna por campo o por grupo de campos que se leen juntos; separadas las calientes (crecimiento diario) de las frías. Solo tipos `unmanaged` | Sin índice id → fila. Especie como entero de contenido (ADR-0007). Columnas adjuntas de otros sistemas (fruta) |
| Colonos vivos | ≤ 1.000 (500 × 2) | Un struct por sistema dueño (ficha, necesidades, actividad, posición…) como columnas adjuntas. Atributos: **columna ancha** de `filas × (atributos × categorías)` valores, con el ancho fijado al cargar el contenido | Índice id → fila. El valor efectivo se calcula al leer; no se almacena |
| Fallecidos | Miles | Tabla aparte con la ficha fría; mismo espacio de ids | Fuera de todo recorrido por paso y diario. Morir = baja en vivos + alta en fallecidos en el mismo proceso |
| Montones | Miles; altas y bajas en cada paso | Pocas columnas (celda, recurso, cantidad en `long`, deterioro) | Índice id → fila e índice por celda (derivado) |
| Edificios | Cientos | Un struct por sistema dueño | Índice id → fila |
| Puestos | Miles | Columnas de trabajo (definición, asignación, horas de hoy) | Índice id → fila y por edificio (derivado) |
| Lotes en proceso | Cientos | Un struct | TR-proc-001 |
| Cultivos anuales | Miles de celdas | **Tabla de clave natural**: la clave es el índice de celda, no un id; filas en orden de clave; el alta inserta en su sitio | TR-cult-001 |

- Datos de longitud variable de una entidad (existencias de un edificio, colas): **tabla hija** ordenada por (id del padre, orden), nunca una lista gestionada por fila.
- Textos (nombres): columna gestionada (`string[]`) solo en tablas pequeñas; nunca en plantas ni montones.
- Referencias a contenido: el entero de ADR-0007 en memoria; en la exportación, nunca ese entero tal cual (D8).

### D5. Altas y bajas
- **Alta:** al final de la tabla con el id siguiente. Como el id crece, el orden de id se conserva sin ordenar. Una importación añade las filas en el orden en que llegan, que es el de id.
- **Baja:** se **marca** la fila; el dueño **compacta en orden** (desplaza los supervivientes hacia el inicio sin cambiar su orden relativo) antes de terminar el proceso que la marcó. Entre la marca y la compactación, el recorrido salta las filas marcadas.
- **Invariante de frontera de paso:** al terminar cada paso no hay filas marcadas, y la fila de una entidad es su posición entre las vivas ordenadas por id. Una tabla recién cargada cumple el mismo invariante, así que las filas, los bloques de D7 y las sumas de `double` por partición son idénticos en una partida seguida y en una cargada.
- No hay intercambio con la última fila (*swap-remove*) ni lista de huecos reutilizables: los dos rompen el orden de id.
- No hay cambios estructurales durante un recorrido: se acumulan y se aplican al acabar (en serie, directamente; en paralelo, por los búferes de D7).
- En las tablas de clave natural el alta inserta en su posición (coste lineal, aceptable con miles de filas).
- **Capacidad:** arrays contiguos por columna que crecen por duplicación; la capacidad no es estado. La tabla de plantas reserva capacidad al crear o cargar el mundo para no copiar cientos de MB al crecer. (decisión del usuario, 2026-12-01; ver P3)

### D6. Recorrido
- El recorrido de una tabla es **siempre por fila ascendente, que es id ascendente**. No existe otra forma de recorrerla entera.
- Los procesos recorren `Span<T>` de las columnas de 0 a `Count`. Un índice derivado puede seleccionar un subconjunto, pero si el resultado depende del orden, los candidatos se recorren en orden de id o de clave (ADR-0002, ADR-0005).
- Ninguna regla usa «el primero que llega»: los conflictos se resuelven por clave (la menor gana).

### D7. Paralelismo: particiones fijas
- Una tabla se parte en **bloques consecutivos de `B` filas** (constante técnica por tabla, fijada en su primera historia; no depende del número de hilos). Por el invariante de D5, los bloques dependen solo de los datos.
- Dentro de una sección en paralelo, cada partición escribe solo en sus filas y solo en columnas de su sistema. No hay altas, bajas ni compactación.
- Altas, bajas y todo lo que cruza particiones (dispersión, hojarasca, comandos, avisos) van a un búfer por partición. Al terminar, se combinan **en orden de partición** y, dentro de cada una, en orden de fila; después se aplican las bajas, se compacta y se dan las altas con sus ids.
- Las reducciones de `double` combinan los parciales en orden de partición (ADR-0004 D9). Con 1 hilo se ejecutan las mismas particiones en el mismo orden (ADR-0002 D6).
- La compactación puede hacerse por bloques en paralelo (contar supervivientes por bloque, sumas prefijas, mover): el resultado es único y no depende de los hilos.

### D8. Exportación canónica y guardado
- `WriteState` de cada sistema escribe, con el `ICanonicalWriter` de ADR-0002: `siguiente_id` (si es dueño de la identidad), el número de filas y sus columnas **en orden de fila (= id)**, con los campos en orden fijo declarado. Los ids se escriben siempre.
- Las tablas masivas se exportan **por columnas** (una columna entera tras otra); las pequeñas pueden hacerlo por filas. El formato de cada tabla es fijo y declarado.
- Una columna de primitivos puede escribirse en bloque como bytes en máquinas little-endian; un struct solo si no tiene relleno (comprobado por test). Las columnas de `double` se validan (sin NaN ni infinito, ADR-0004 D10) antes de escribirse en bloque.
- No se exporta: capacidad, marcas, índices derivados ni cachés.
- **Referencias a contenido:** no se exporta el entero de carga. Se exporta la posición ordinal del ID de texto dentro de una lista de textos que el sistema escribe delante de la columna. (decisión del usuario, 2026-12-01; ver P4)
- **Importación:** exige ids estrictamente crecientes y menores que `siguiente_id`; si no, el guardado se rechaza como corrupto. Reconstruye los índices derivados. ADR-0012 reutiliza este mismo orden y este mismo escritor; el formato del archivo es suyo.

### D9. Lógica sobre `ref` y adaptador por almacenamiento
- Las reglas de las especificaciones se escriben como **funciones puras sobre `ref`/`in` de structs** y parámetros de contenido; no conocen tablas, filas ni índices. Se prueban con structs sueltos.
- El **adaptador** es el código del proceso que recorre las columnas, llama a esas funciones y acumula altas, bajas y comandos. Es lo único que cambiaría si un día se sustituyera el almacenamiento (en SP-3: 124–165 líneas para tres tablas).
- No hay interfaz genérica de «mundo ECS», consultas por componentes ni componentes que se añaden o quitan en caliente: los tipos de entidad son fijos y cada uno tiene su tabla.

### D10. Memoria y límites
| Qué | Estimación | Fuente |
|---|---|---|
| Plantas, 10⁵ / 10⁶ / 10⁷ | ~3,4 / 34 / 340 MB de columnas (33,6 B por planta en el banco) | SP-3 M6 |
| Proceso completo con 10⁷ plantas (rejillas incluidas) | 937 MB | SP-3 M6 |
| Colonos vivos (1.000) + fallecidos (5.000) | Pocos MB | Estimación: fichas de centenares de bytes |
| Montones, puestos, edificios | < 1 MB cada una | Estimación |
| Exportación | ~26–30 B por planta: ~30 MB (10⁶), ~265 MB (10⁷) | SP-3 M7 (descontadas las rejillas) |

- La planta real tendrá más campos que la sintética: la cifra por planta se vuelve a medir en la primera historia de vegetación (criterio 8).
- Límites técnicos: fila `int` (2³¹ filas por tabla); id `long` (no se agota). El almacenamiento no impone tope de plantas; la escala de diseño es 10⁵ (`rendimiento.md`), 10⁶ está medida dentro de presupuesto con hilos y 10⁷ funciona pero su cierre (106 ms con 24 hilos) supera los 50 ms: es un límite del cierre del día, no de las tablas.

### Diagrama
```
Tabla «plantas» (dueño de la identidad: vegetación)          siguiente_id = 9
fila:        0     1     2     3     4      Count = 5   (capacidad: no es estado)
Id         [ 2 ] [ 3 ] [ 5 ] [ 6 ] [ 8 ]   ← estrictamente creciente
Especie    [ . ] [ . ] [ . ] [ . ] [ . ]   columnas de vegetación
Crecim.    [ . ] [ . ] [ . ] [ . ] [ . ]
Fruta      [ . ] [ . ] [ . ] [ . ] [ . ]   columna adjunta (dueño: recolección)
           └── bloque 0 (B filas) ──┘└─ bloque 1 …      particiones fijas

baja de 5:   marcar fila 2 ─► compactar en orden ─► [2][3][6][8]
alta:        añadir al final con id 9             ─► [2][3][6][8][9]

regla (función sobre ref structs) ◄── adaptador (proceso: recorre Span, búferes) ◄── tabla
índices derivados (id→fila, espacial): fuera del hash, se reconstruyen
```

### Interfaces
Internas de `Simulation` (no son ModApi). Nombres provisionales hasta la primera historia.
```csharp
namespace TheGrass.Simulation.Entities;

// One id type per table; 0 = none. Never reused, never recycled.
public readonly record struct PlantId(long Value);

// Rows are always sorted by ascending id. A row index is only valid until the next structural change.
public sealed class EntityTable<TId> where TId : unmanaged
{
    public int Count { get; }
    public long NextId { get; }                 // state: hashed and saved
    public ReadOnlySpan<TId> Ids { get; }
    public Column<T> AddColumn<T>(string ownerSystemId) where T : struct;
    public TId Add();                           // appends; attached columns get a default row
    public bool TryGetRow(TId id, out int row); // binary search or derived index
    public void MarkRemoved(int row);
    public void Compact();                      // stable; must run before the marking process ends
    public int PartitionCount { get; }          // ceil(Count / BlockRows), data-defined
    public (int Start, int End) PartitionRows(int partition);
}

// Parallel array owned by exactly one system.
public sealed class Column<T> where T : struct
{
    public Span<T> Rows { get; }
    public ref T this[int row] { get; }
}

// Rules know nothing about tables: pure functions over structs.
public static class PlantRules
{
    public static GrowthOutcome GrowOneDay(ref PlantGrowth growth, in PlantSite site, in SpeciesParams species);
}
```
ModApi no expone tablas, filas ni columnas. Lo que un mod lee o crea (y si puede adjuntar columnas) es de ADR-0021; desde un mod, toda alta o baja es un comando.

### Pautas de implementación
- **Debe:** toda entidad vive en una tabla propia de `Simulation` con columna `Id` estrictamente creciente.
- **Debe:** el id sale del contador de su tabla, que se exporta y se guarda; las altas van al final.
- **Debe:** toda referencia guardada a una entidad (en otra tabla, en un comando, en un aviso, en una clave de azar) es su id.
- **Debe:** las bajas se marcan y se compactan en orden antes de que termine el proceso que las marcó; al final de cada paso no queda ninguna fila marcada.
- **Debe:** recorrer las tablas por fila ascendente; si un subconjunto sale de un índice y el resultado depende del orden, ordenarlo por id.
- **Debe:** las reglas se escriben como funciones sobre `ref`/`in` de structs, sin acceso a tablas; el proceso es el adaptador.
- **Debe:** las secciones en paralelo parten por bloques fijos de filas, escriben solo sus filas y sacan altas, bajas y efectos cruzados a búferes por partición combinados en orden de partición.
- **Debe:** cada sistema exporta sus columnas en orden de id con campos en orden fijo; la importación valida ids crecientes y menores que el contador.
- **Debe:** todo índice es derivado, queda fuera del hash y del guardado y tiene su test «reconstruido = incremental».
- **Debe:** las columnas de plantas y montones contienen solo tipos `unmanaged`.
- **No debe nunca:** referenciar Arch, Friflo ni otra librería de ECS desde `Simulation` o `ModApi`.
- **No debe nunca:** reutilizar un id ni derivarlo de la fila, de una posición o de una dirección de memoria.
- **No debe nunca:** guardar una fila entre pasos, en un comando o en otra entidad.
- **No debe nunca:** borrar por intercambio con la última fila ni rellenar huecos con altas.
- **No debe nunca:** dar altas, bajas o compactar durante un recorrido o dentro de una partición en paralelo.
- **No debe nunca:** escribir una columna de otro sistema ni dar altas o bajas en una tabla de la que no es dueño de la identidad (se pide por comando).
- **No debe nunca:** recorrer un `Dictionary` o `HashSet` de entidades, ni exportar el entero de carga de un ID de contenido.

## Alternativas consideradas
### Alternativa 1: Friflo.Engine.ECS 3.6.0 (MIT)
- **Descripción:** arquetipos, consultas por chunks, `CommandBuffer`; id propio en un componente.
- **Pros:** consultas genéricas, componentes en caliente, comunidad; en vegetación y recorrido empata con S (70,0 frente a 85,5 ms; 1,5 frente a 1,2 ns, dentro del ruido).
- **Contras (medidos):** crear 34 ns (4x), destruir 111 ns (4x), 63 B por planta (casi el doble), exportar/importar 10⁷ en 966 / 713 ms (frente a 411 / 277). El orden de recorrido depende del historial de altas y bajas (1.086 rupturas del orden de id; 545 tras cargar): toda regla dependiente del orden y toda exportación tendrían que ordenar, y el resultado quedaría atado a la versión de la librería.
- **Por qué no se eligió:** decisión del usuario; el orden no es estable y no gana en nada que supere el ruido.

### Alternativa 2: Arch 3.0.0 (Apache-2.0)
- **Descripción:** arquetipos y chunks, consultas con lambdas, `Entity` reciclado con versión.
- **Pros:** la más corta de escribir (124 líneas); consulta cómoda.
- **Contras (medidos):** crear 52 ns (6x), destruir 53 ns, 69 B por planta, importar 10⁷ en 1.446 ms; recorre cada chunk al revés (998.563 rupturas del orden de id) y en la prueba de humo dio otro hash; con la regla de control «primero que llega» su resultado difiere del de S y F. Arrastra cinco dependencias.
- **Por qué no se eligió:** decisión del usuario; las mismas exigencias que Friflo más el recorrido inverso, y es la más lenta en altas, importación y memoria.

### Alternativa 3: mixta (tablas para plantas y montones, ECS para colonos y edificios)
- **Descripción:** variante apuntada por el spike.
- **Pros:** flexibilidad del ECS donde hay pocos individuos con muchos datos.
- **Contras:** dos mecanismos, dos formas de exportar y de identificar; los problemas de orden siguen en la parte del ECS; los colonos cuestan decenas de µs con cualquier opción, así que no hay nada que ganar.
- **Por qué no se eligió:** los datos no la piden y duplica lo que hay que mantener y probar.

## Consecuencias
### Positivas
- El orden de id sale gratis: hash, guardado, particiones y reglas con orden no necesitan ordenar.
- Menos memoria y altas, bajas y exportación más rápidas que con cualquier ECS medido.
- Ninguna dependencia nueva en `Simulation`; el resultado no depende de la versión de una librería.
- Reglas probables con TDD sobre structs sueltos; el almacenamiento se puede sustituir cambiando adaptadores.
- Una tabla cargada es indistinguible de una que ha vivido la partida entera.

### Negativas (costes aceptados)
- Hay que escribir, probar y mantener el mecanismo de tablas (columnas, compactación, índices, exportación).
- Sin consultas genéricas ni componentes en caliente: un dato nuevo es una columna nueva y un tipo nuevo es una tabla nueva.
- La compactación en orden cuesta una pasada lineal por las columnas cuando hay bajas.
- La búsqueda por id cuesta más que un acceso por fila (búsqueda binaria o índice).
- Las columnas adjuntas obligan a mantener alineadas columnas de varios sistemas.

## Riesgos
- **Compactación diaria con 10⁷ plantas** (mover hasta ~340 MB) → por bloques y en paralelo (D7); medir en el criterio 8. Con 10⁵ plantas son 3,4 MB: irrelevante.
- **Crecimiento por duplicación de columnas grandes** (copia y pico de memoria) → reserva de capacidad en la tabla de plantas; si no basta, columnas en bloques fijos detrás de la misma interfaz (P3).
- **Columna adjunta desalineada** → la tabla es la única que añade, quita y compacta filas; test que compara longitudes e ids tras altas y bajas aleatorias.
- **Fila usada tras un cambio estructural** → la pauta lo prohíbe; en depuración, la tabla lleva un contador de cambios y las vistas lo comprueban.
- **Escritura en bloque con relleno o NaN** → test de tamaño de struct y validación de `double` antes de escribir (D8).
- **Búsqueda binaria de plantas en un camino caliente** → los procesos recorren, no buscan; el acceso por posición es del índice espacial (ADR-0015). Si aparece, se añade un índice derivado.
- **Mods que piden datos por entidad** → columnas adjuntas registradas por ModApi; se decide en ADR-0021, sin cambiar este ADR.
- **Cifras de una sola máquina de gama alta y carga sintética** → repetir en el equipo de referencia con la planta real (criterio 8).

## Rendimiento
- **CPU:** recorrido 1,0–1,2 ns por fila y 2 columnas; alta 8,4 ns; baja 28,6 ns con compactación; vegetación ~85 ns por planta y día en un hilo, 12,1 ms (10⁶) y 97,7 ms (10⁷) con 24 hilos. Colonos: 22–38 µs por paso con 1.000.
- **Memoria:** D10.
- **Carga:** importar 45 ms (10⁶) y 277 ms (10⁷), más la reconstrucción de índices (sin medir; criterio 8).
- **Tamaño del guardado:** ~26–30 B por planta antes de comprimir; el formato y la compresión son de ADR-0012.

## Determinismo y mods
- El orden de recorrido, de exportación y de partición es el de id y no depende de la historia de altas y bajas, de los hilos ni de haber cargado.
- Los ids no se reutilizan (ADR-0005) y son por tabla: un mod que crea entidades de un tipo no desplaza los ids ni las tiradas de los demás tipos.
- Los mods no ven el almacenamiento: leen por la API y crean o destruyen por comandos (ADR-0003). ADR-0021 decide la superficie.

## Migración
No hay código que migrar (`src/Simulation` aún no tiene entidades). El adaptador S del spike (`prototypes/spike-bucle-entidades`) sirve de referencia y no pasa a `src/`. Documentos que conviene poner al día (los hace la sesión principal): `vision-general.md` (decisión 1 y fila de ADR-0006: «ya escrito»), `rendimiento.md` (memoria de D10) y `capas.md` (dueños de la identidad de cada tabla).

## Criterios de validación
1. **Orden:** tras secuencias aleatorias de altas y bajas por clave, la columna `Id` es estrictamente creciente y el recorrido coincide con la lista de ids vivos ordenada.
2. **Ids:** ningún id se repite en toda una partida de prueba, tampoco tras bajas ni tras guardar y cargar; `siguiente_id` se conserva.
3. **Invariante de frontera:** al final de cada paso ninguna tabla tiene filas marcadas; una tabla exportada e importada tiene las mismas filas, columna a columna, que la original.
4. **1 frente a N hilos:** mismo hash con 1, 4 y 24 hilos en el cierre del día (plantas 10⁵ y 10⁶), con altas y bajas en la sección en paralelo.
5. **Guardar y cargar:** N días seguidos = N/2 + exportar + importar + N/2, con el mismo hash (ADR-0002 D11), incluida una partida con muchas bajas antes del corte.
6. **Índices:** cada índice derivado reconstruido es igual al mantenido de forma incremental.
7. **Columnas adjuntas:** tras altas, bajas y compactación, todas las columnas de una tabla tienen la misma longitud y cada fila sigue con su id.
8. **Coste y memoria** en el equipo de referencia con la planta real: cierre del día con 10⁵ plantas ≤ 50 ms (ADR-0002 P9), bytes por planta, compactación e importación con 10⁶ y 10⁷, reconstrucción de índices.
9. **Arquitectura:** un test impide referencias a Arch o Friflo desde `Simulation`; las reglas se prueban sin tablas.
10. **Soak:** /soak-test con semilla fija sin cambio de hash ni crecimiento de memoria por altas y bajas repetidas.

## Revisión previa a la escritura
Sin agentes (sesión sin ventana y sin subagentes); las revisiones las hace esta sesión.
- **C# y separación Simulation/Game:** solo arrays, `Span<T>` y structs de .NET 8; nada de Godot. Sin bloqueos. Riesgos anotados: escritura en bloque de structs, crecimiento de arrays grandes.
- **Coherencia con la arquitectura:** cubre la fila 5 de `vision-general.md` con todos sus TR. No contradice ADR-0002 (D6 y D11 ya suponen tablas y orden de id; el invariante de D5 es lo que hace fijas sus particiones), ADR-0003 (dueño único por tabla y por columna), ADR-0004, ADR-0005 (ids sin reutilizar) ni ADR-0007 (enteros de contenido fuera de la exportación). Resultado propio: sin bloqueos. La revisión independiente es de `/architecture-review` en otra sesión.
- **Sincronía con las especificaciones:** no cambia nombres de las especificaciones; «identificador» de ciclo de vida es el id de D1 y sus reglas «el de menor identificador» se apoyan en él. Sin diferencias detectadas en las secciones leídas; las especificaciones no se leyeron enteras (NOT ASSESSED para el resto).

## Preguntas abiertas
- **P1.** Cerrada (decisión del usuario, 2026-12-01): Contador de ids **por tabla** (recomendada) o global. Por tabla: un tipo no desplaza los ids de otro y los mods no desplazan tiradas; una referencia genérica es (tipo, id). Global: una sola palabra identifica cualquier entidad, pero toda alta desplaza las siguientes.
- **P2.** Cerrada (decisión del usuario, 2026-12-01): Momento de la compactación: **antes de terminar el proceso que marcó la baja** (recomendada; filas compactas en toda frontera de paso) o diferida al cierre del día (menos pasadas, pero las particiones dependerían de los huecos y habría que guardarlos).
- **P3.** Cerrada (decisión del usuario, 2026-12-01): Columnas como **arrays contiguos con reserva de capacidad** (recomendada; lo medido en SP-3) o en bloques fijos de filas (sin copias al crecer, acceso algo más caro). Se revisa con el criterio 8.
- **P4.** Cerrada (decisión del usuario, 2026-12-01): Referencias a contenido en la exportación: **posición ordinal del ID de texto con la lista de textos delante** (recomendada) o el texto en cada fila. Lo cierra ADR-0012.
- **P5.** Cerrada (decisión del usuario, 2026-12-01): Índice id → fila de plantas: **ninguno, búsqueda binaria** (recomendada) hasta que ADR-0015 o una medida pidan otro.
- **P6.** Cerrada (decisión del usuario, 2026-12-01): Columnas adjuntas de mods: **posibles por diseño, decididas en ADR-0021** (recomendada); este ADR no las expone.
- **P7.** Fuera de este ADR (decisión del usuario, 2026-12-01): el archivado de fallecidos antiguos (TR-ciclo-003) lo decide ADR-0012 con la especificación de ciclo de vida.

## Recomendación
Aprobar tras confirmar P1 a P6. Ninguna cambia la elección del usuario; P1 y P2 son las que más condicionan el código de la primera historia.

## Decisión del usuario
**Decidido (2026-11-30, a partir de SP-3):** entidades en **tablas propias (structs en arrays)**; ni Arch ni Friflo. El bucle y el hash no dependen del orden de recorrido de ninguna librería; recorrido, exportación y hash en orden de id (recogido también en ADR-0002, decisión 4).
**Decidido (2026-12-01):** P1 a P6 con la recomendada; P7 pasa a ADR-0012. Aprobado el 2026-12-01.

**Pendiente de confirmar:** P1 a P6 (aplicadas con la recomendada) y P7.

## Notas posteriores
- **2026-12-05 (admin, decisión del usuario; TD-082 y TD-103; sin cambiar ninguna decisión ni texto anterior).** Precisa D5 y D6. (1) Entre una baja y la compactación, un recorrido salta las filas marcadas; recorrer un `Span` de 0 a `Count` solo vale sin filas marcadas. (2) Un `Span` o un `ref` obtenido antes de un alta, una inserción, una baja o una compactación queda desfasado y no se vuelve a usar; vale también para las tablas hijas y sus vistas de solo lectura. El código no lo detecta: es una regla de programación que se comprueba en la revisión, y se acepta ese límite para no añadir coste a cada acceso.
