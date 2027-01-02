---
titulo: ADR-0012 — Guardado y carga
sistema: transversal
estado: aprobado
fecha: 2026-12-02
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/30-investigacion/spike-guardado.md, docs/10-sistemas/partida/guardado/README.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0007-datos-y-convenciones.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0009-generacion-del-mapa.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md]
sustituye: nada
origen: sesión en paralelo adr-guardado (sin usuario delante); fuente, el spike SP-9 (respondido)
---

# ADR-0012 — Guardado y carga

## Resumen
Una partida debe poder guardarse en una frontera de paso y, al cargarla, seguir con el mismo hash de estado que si no se hubiera guardado. Se propone un **contrato de estado exportable por sistema dueño** (obligatorio desde la primera historia de cada sistema) y un **archivo de cabecera más secciones en bloques comprimidos y verificados**, con el terreno como semilla más trozos editados, escrito en segundo plano a partir de una copia tomada en la frontera. **El usuario confirmó el 2026-12-02 todas las recomendadas (P1–P17); aprobado el 2026-12-02.**

## Fecha de la decisión
2026-12-02 (decisión del usuario).

## Última verificación
2026-12-02, frente al spike SP-9 (`docs/30-investigacion/spike-guardado.md`), a los ADR aprobados 0001–0011 y 0013 (por secciones) y a `partida/opciones-y-mods` y `partida/tiempo` (por secciones).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-guardado-001 | Semilla más ediciones, mods con sus versiones y hash de `data/`; valores deseados de la cámara en la parte de presentación | D3 (cabecera), D5 (terreno), D4 (sección `presentacion`, fuera del hash) |
| TR-guardado-002 | Guardado en frontera de paso con todo lo necesario para el mismo hash al cargar | D1 (contrato), D2 (frontera), D9 (carga), criterio 1 (continuidad) |
| TR-guardado-003 | Política común para un ID ausente al cargar | D11: alias de migración o rechazo antes de entrar. decisión del usuario (2026-12-02), P13 |
| TR-guardado-004 | Tamaño a 4 y 8 km y tiempo de guardar y cargar | «Rendimiento» (medido en SP-9) y presupuestos propuestos. decisión del usuario (2026-12-02), P8 |
| TR-guardado-005 | Partida Terminada con su resumen | D4: el resumen es estado del sistema de partida y se exporta como los demás; la cabecera lleva la marca «Terminada» |
| TR-mapa-005 | Mapa: semilla más ediciones | D5 (T-B: semilla normalizada + versión del generador + hash del valle + trozos editados) |
| TR-terra-009 | Referencia fija de F3: guardada o recalculada | D5: recalculada desde la semilla al cargar (ADR-0008 D10); solo se guarda en la instantánea de D6 |
| TR-agua-008 | Estado del agua (días sin lámina, nivel de crecida) | D4: sección de hidrología (estados diarios, diferido pendiente) y sección del solver (lámina, caudales por cara, R resúmenes, láminas pedidas pendientes, entradas acumuladas) |
| TR-tiempo-014 | Calendario y cola entera de órdenes y comandos con su orden; al cargar manda el guardado | D3 (`paso_mundo_s` en cabecera), D4 (sección de tiempo y sección de comandos con los códecs de ADR-0003 D11), D10 (manda el guardado) |
| TR-veg-006 | Plantas, herbácea y «flujo aleatorio» | D4: tabla de plantas y capa herbácea por su dueño; no hay estado de azar (ADR-0005) |
| TR-rec-001 | Estado de fruta por planta | D4: columna adjunta de recolección, exportada por recolección en orden de id de planta (ADR-0006 D2, D8) |
| TR-cult-005, TR-ocio-005, TR-ltrans-004, TR-nec-006, TR-trab-007, TR-obras-006, TR-cam-011, TR-clima-005, TR-avisos-004, TR-riego-002, TR-ciclo-006, TR-zonas-006 | Guardado del estado de cada sistema | D1 y D4: cada dueño exporta e importa su estado en orden de id o de celda; lo derivable (celdas de paseo, índices, foto del microclima si es derivable) se reconstruye y lleva su test |
| TR-alm-006, TR-zonas-003, TR-edif-007 | IDs estables en el guardado; tipo de un mod que desaparece | D4 (IDs de texto por lista delante, ADR-0006 D8), D11 (ID ausente), D12 (mods ausentes según la regla 20 de opciones y mods) |
| Premisa `CLAUDE.md`, Datos y mods | Un guardado registra los mods y sus versiones | D3 (cabecera) y D12 |
| Premisa `CLAUDE.md`, Arquitectura | `src/Simulation` sin Godot; simulación determinista | El guardado vive en `Simulation`, escribe sobre un `Stream` que le da el anfitrión y no lleva fecha ni reloj del sistema |

No cubre: lo que ve el jugador (ranuras, autoguardado, nombres, diálogos), que es de `partida/guardado`, **sin especificación** todavía (D14); la superficie del gancho de guardado de los mods (ADR-0021); el contenido del estado de avisos (ADR-0022) y de la foto del microclima (ADR-0023), que solo siguen el contrato de D1.

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica al núcleo (solo `Simulation`). `Game` solo abre el archivo y entrega un `Stream` |
| Ensamblado | Simulation (contrato, formato, coordinador); Game y SimCli (rutas y archivos); Presentation (contenido de la sección `presentacion`) |
| Capa | Base |
| APIs de Godot usadas | Ninguna en `Simulation`. En `Game`, la ruta de la carpeta de datos del jugador: sin verificar |
| Verificación | Sin consulta a Context7: no hay API del motor. La compresión es `System.IO.Compression` de la BCL (medida con .NET 8 en SP-9); xxHash64 es la implementación propia de ADR-0005 |
| Qué probar antes de dar por buena la decisión | Los criterios de validación 6 a 9 (estado real, lectura de la GPU, memoria a 8 km); ninguno bloquea el contrato de D1 |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (aprobado: estado del solver, D13 punto 5 y D16; R = 8), ADR-0002 (aprobado: frontera de paso, escritor canónico, contrato del hash D11), ADR-0003 (aprobado: códecs de comandos, cola y contadores, registro de órdenes), ADR-0004 (aprobado: `long`, restos de acumulador, `DetMath.Version`), ADR-0005 (aprobado: sin estado de azar; semilla y versión), ADR-0006 (aprobado: exportación en orden de id, lista de IDs delante), ADR-0007 (aprobado: IDs de texto, versiones de esquema, hash de `data/`), ADR-0008 (aprobado: D10, semilla + trozos editados), ADR-0009 (aprobado: semilla normalizada, versión del generador, hash del valle), ADR-0010 (aprobado: la publicación no se guarda; modelo de copia), ADR-0011 (aprobado: la cámara vive en `Presentation`), ADR-0013 (aprobado: D10, estado de humedad y acuífero; `subpasos_por_dia_natural`). Ninguno DESCONOCIDO |
| Permite | ADR-0021 (gancho de guardado del mod sobre la sección `mod:<id>` de D4), la especificación `partida/guardado`, el test de continuidad de ADR-0002 D11 |
| Bloquea | La épica de guardado; en cada sistema, la historia que añade su exportación e importación (D1 se cumple desde la primera historia de cada sistema) |
| Nota de orden | Último de la cadena de aprobación de `vision-general.md`. El contrato (D1, D2, D4) hace falta desde el principio; el formato del archivo (D3, D7, D8) puede implementarse en el vertical slice. Cierra P13 de ADR-0003, P7 de ADR-0006 y el respaldo de ADR-0008 D10, sin editar esos ADR |

## Contexto
### Problema
Los ADR aprobados han ido dejando a este qué se guarda y cómo: el agua con sus resúmenes pendientes (0001), la cola y el registro de órdenes (0003), los restos de acumulador (0004), las tablas en orden de id (0006), la cabecera de datos y mods (0007), el terreno como semilla más trozos editados y su respaldo (0008, 0009), la humedad (0013). Falta el contrato común, el formato, cómo se guarda sin parar la simulación, cómo se carga, qué pasa cuando cambian el juego, el generador o los mods, y cuánto ocupa y tarda.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0002:** se guarda en una frontera de paso; el guardado reutiliza el escritor canónico; entra en el hash todo lo que influye en el futuro (D11); la publicación, las cachés y los índices derivables no.
- **ADR-0001 y nota de R = 8:** el estado del solver se pide entero con lectura bloqueante (admitida al guardar) y se añaden los R = 8 resúmenes pendientes y las láminas pedidas pendientes; se guardan los caudales por cara.
- **ADR-0003:** cola pendiente con sus claves y contadores de secuencia; registro de órdenes con códec a mano por tipo; si se recorta, lo decide este ADR.
- **ADR-0004 y ADR-0013:** cantidades `long`, restos de acumulador y agua del suelo (`W_f` + resto por celda) son estado.
- **ADR-0005:** ningún estado de azar; se registran la semilla y la versión del azar.
- **ADR-0006:** exportación en orden de id, por columnas, con la lista de IDs de texto delante; importación con ids crecientes y menores que `siguiente_id`; el archivado de fallecidos lo decide este ADR.
- **ADR-0007:** el entero de carga nunca se guarda; en la cabecera, hash de `data/`, versiones de esquema y mods con versión.
- **ADR-0008 y ADR-0009:** base de la columna y referencia de F3 inmutables y regenerables; se guardan semilla normalizada, versión del generador, hash del valle, trozos editados enteros y capas dispersas como tablas ordenadas; la lista de trozos editados se guarda y no entra en el hash.
- **ADR-0010:** nada de la publicación se guarda; su copia por valor en la frontera es el modelo de la copia del guardado, pero son copias distintas.
- **`partida/tiempo`:** al cargar manda el calendario del guardado (caso 11); se entra En pausa a 1x (caso 10); la cola pendiente se aplica en el primer paso tras reanudar.
- **`partida/opciones-y-mods`, reglas 19 y 20:** el guardado registra ID, versión y orden de carga de cada mod; mod ausente o de otro mayor bloquea la carga; misma mayor con otra versión avisa y deja entrar.
- **`partida/guardado` no tiene especificación**: este ADR no decide ranuras, autoguardado ni textos.

### Spike
`docs/30-investigacion/spike-guardado.md` (SP-9, **respondido**). Con estado sintético en una máquina (i7-13700HX, 31,7 GB, SSD, .NET 8): semilla + trozos editados con Deflate rápido ocupa 39–134 MB a 4 km y 115–226 MB a 8 km (10⁶–10⁷ plantas), se guarda en 0,35–1,85 s y se carga en 1,3–1,4 s (4 km) y 5,3–5,8 s (8 km); el mismo hash al guardar, cargar y seguir en todos los casos (G5). La copia en frontera para la simulación 22 ms (4 km) y 122 ms (8 km) frente a 0,5 y 2,2 s congelando. Límites: estado y paso sintéticos, agua en CPU, una sola máquina.

## Decisión
**Decidida por el usuario el 2026-12-02:** todas las recomendadas de «Preguntas abiertas» (P1–P17) quedan confirmadas.

### D1. Contrato de estado exportable por dueño (desde la primera historia)
- Todo sistema con estado implementa `ISavableState` (amplía `IHashableState` de ADR-0002): **exporta** e **importa** su propio estado, y solo el suyo. Nadie serializa el estado de otro (ADR-0006 D2: las columnas adjuntas las exporta su sistema dueño).
- **Regla de contenido:** lo exportado más lo que se regenera desde la cabecera (semilla, datos) debe bastar para reconstruir exactamente lo que `WriteState` escribe en el hash. Por defecto, `ExportState` escribe lo mismo que `WriteState`. Un sistema solo se aparta cuando guarda algo que no entra en el hash (lista de trozos editados, registro de órdenes) o cuando no guarda algo que sí entra pero se regenera (altura de los trozos sin editar).
- **Orden:** el de ADR-0002 D11 y ADR-0006 D8: campos en orden fijo declarado, entidades en orden de id con `siguiente_id` delante, rejillas por índice de celda, tablas dispersas en orden de clave. Las referencias a contenido van como posición ordinal en una lista de IDs de texto escrita delante (ADR-0006 P4); nunca el entero de carga.
- **Versión de estado:** cada sistema declara `StateVersion` (entero). Sube cuando cambia lo que exporta. La importación recibe la versión guardada y lee los formatos anteriores que soporte (D10).
- **Importación:** valida (ids crecientes y menores que `siguiente_id`, rangos, sin NaN) y rechaza como corrupto lo que no cumple. No reconstruye nada derivado: eso es `RebuildDerived`, que corre cuando todos los sistemas han importado.
- **Lo derivable no se guarda** (índices, cachés, bloqueo de columna, referencia de F3, celdas de paseo de ocio, ocupación derivada de entidades) y tiene su test «reconstruido = incremental» (ADR-0002 D11). Regla para los casos dudosos (foto del microclima, TR-clima-005): si es función pura del estado guardado y de la semilla, no se guarda; si no, es estado y se guarda.
- **Test obligatorio por sistema** desde su primera historia: exportar → importar en un mundo nuevo → mismo hash del sistema; y el test de continuidad global (criterio 1).

### D2. Cuándo se guarda: frontera de paso
- Solo entre el final de la fase 7 del paso k y el inicio del paso k + 1, en el mismo punto en que el ejecutor sirve `HashState()` (ADR-0002). En pausa, la frontera es el último paso terminado.
- El guardado lleva el contador de paso k. Lo que la cola tenga pendiente para k + 1 (órdenes dadas en pausa incluidas) se guarda entero y se aplica en el primer paso tras cargar y reanudar (tiempo, regla 13).
- **Agua:** se exporta como dice ADR-0001 D13 punto 5: estado completo del solver (lámina y caudales por cara) con lectura bloqueante, más los R = 8 resúmenes pendientes, las láminas pedidas pendientes y las entradas acumuladas; la humedad, como dice ADR-0013 D10. Si la cola del agua tiene peticiones sin despachar, el coordinador espera a que se despachen antes de leer; esa espera forma parte de la parada (sin medir, criterio 7).
- No se guarda a mitad de un paso ni a mitad del cierre del día.
- Si se puede guardar en Detenido (asentamiento inicial) lo decide `partida/guardado`; el contrato lo admite igual. decisión del usuario (2026-12-02), P17.

### D3. Cabecera
Sin comprimir, escrita con el escritor canónico, con su xxHash64 al final. Se lee sin tocar el resto del archivo (menú de carga, diálogo de mods).

| Campo | Origen | Uso al cargar |
|---|---|---|
| Marca del archivo y `version_formato` (entero) | este ADR | Más nueva que el juego: se rechaza. Más antigua: lector de esa versión (D10) |
| Versión del juego (texto) | compilación | Informativo; historial de versiones por las que pasó la partida |
| Semilla: **texto normalizado** | ADR-0009 | Regenerar el valle |
| Versión del generador | ADR-0009 | Si difiere: D6 |
| Hash del valle | ADR-0009 | Se compara tras regenerar; si difiere: D6 |
| Lado del mapa en celdas y `lado_trozo_celdas` (16) | ADR-0008 | Dimensionar; un lado de trozo distinto se rechaza |
| Versión del azar y propósitos con versión en uso | ADR-0005 | Informativo: el estado se carga igual; lo que cambia es el futuro |
| `DetMath.Version` | ADR-0004 | Igual que la anterior |
| Hash de `data/` (SHA-256 del modelo tipado) | ADR-0007 | Si difiere con los mismos mods: aviso, no bloqueo (D12) |
| Versiones de esquema de `data/` | ADR-0007 | Diagnóstico |
| Mods activos: ID, versión, orden de carga, y la huella de contenido que fije ADR-0021 | opciones y mods, regla 19 | Diálogo de la regla 20 (D12) |
| `paso_mundo_s` | ADR-0002 P7 | **Manda el guardado** |
| `subpasos_por_dia_natural` | ADR-0013 | **Manda el guardado** |
| R (retardo del agua) | ADR-0001, nota de R = 8 | **Manda el guardado**: el número de resúmenes pendientes depende de R. decisión del usuario (2026-12-02), P14 |
| Contador de paso k y marca de partida Terminada | ADR-0002, inicio y fin | Menú de carga |
| Río encendido (sí/no) y sistemas ausentes (lista de ID) (nota admin 2027-01-02, decisión del usuario; guardado 021, `version_formato` 2) | composición de la partida (ADR-0029 D7) | La partida se monta con la misma composición; no entran en el hash |
| `terreno_autonomo` (sí/no) | D6 | Si es sí, el valle no se regenera: se lee de la instantánea |

- El calendario (`dias_por_estacion`, `duracion_dia_real_s`, `hora_inicio_h`, franjas, contador) es estado del sistema de tiempo y va en su sección; al cargar manda sobre `data/` (tiempo, caso 11). Las `velocidades` no se guardan.
- **La cabecera no lleva fecha ni hora reales** ni nada que cambie entre dos guardados del mismo estado: la fecha de un guardado es la del archivo. Los datos que el menú quiera mostrar (nombre, día de juego, población) van en un bloque `metadatos` sin comprimir tras la cabecera, cuyo contenido fija `partida/guardado` (sin especificación).

### D4. Secciones y orden canónico
El archivo es: cabecera · `metadatos` · secciones de estado · secciones fuera del hash · pie · índice · cola.

1. **Secciones de estado**, una por sistema, **en orden ordinal de `SystemId`** (el del hash de ADR-0002 D11). Cada una es la salida de `ExportState` de su dueño. Entre ellas:

| Dueño | Qué exporta (resumen) | TR |
|---|---|---|
| Rejilla del terreno | Lista de trozos editados, altura completa de cada uno, capas dispersas (pila con su lista de sustratos, subidas, canales) en orden de clave | TR-mapa-005, TR-terra-009 |
| Solver del agua | Lámina, caudales por cara, R resúmenes, láminas pedidas pendientes, entradas acumuladas | TR-agua-008, ADR-0001 D16 |
| Hidrología | Días sin lámina, nivel de crecida, diferido pendiente y su anuncio; `W_f` y resto por celda, lluvia y descarga pendientes, V por tramo, percolación en curso, capa dispersa de aportes, última foto de H con su paso | TR-agua-008, ADR-0013 D10 |
| Tiempo | Calendario y contador | TR-tiempo-014 |
| Comandos | Cola pendiente con sus claves y contadores de secuencia por emisor (códecs de ADR-0003 D11) | TR-tiempo-014, TR-guardado-002 |
| Colonos y ciclo de vida | Tablas de vivos y fallecidos (mismo espacio de ids), créditos de tiempo, gestaciones, árbol pendiente | TR-ciclo-006 |
| Necesidades, trabajo, ocio, transporte, riego | Sus columnas y tablas: niveles y plazas; fijaciones, cupos y exclusiones; estado del ocio; cargas en la mano, sitios apartados y viajes; agua llevada por colono | TR-nec-006, TR-trab-007, TR-ocio-005, TR-ltrans-004, TR-riego-002 |
| Vegetación y recolección | Tabla de plantas, capa herbácea; `cosechado_p` y ventana por planta | TR-veg-006, TR-rec-001 |
| Suelo, cultivos, zonas | Capas por celda y rotación por zona; asignaciones manuales y automáticas por separado | TR-cult-005, TR-zonas-003, TR-zonas-006 |
| Almacenamiento, edificios, obras, caminos | Tablas con IDs de texto por lista; red, uso, barro, estados y esperas | TR-alm-006, TR-edif-007, TR-obras-006, TR-cam-011 |
| Clima, avisos, partida | Estado del clima; lista, historial acotado y registro de inundaciones; estado y resumen de la partida Terminada | TR-clima-005, TR-avisos-004, TR-guardado-005 |
| `mod:<id>` | Bytes opacos del mod con su versión, por el gancho de ADR-0021 | TR-guardado-002 |

La tabla no es un esquema: el contenido exacto de cada sección lo declara su dueño en su historia y lo fija su `StateVersion`.

2. **Secciones fuera del hash** (su pérdida no cambia la simulación):
   - `registro-ordenes`: el registro de órdenes del jugador **entero** (ADR-0003 P13). Medido: 20 000 órdenes ≈ 0,5 MB, 0,25 MB comprimido. decisión del usuario (2026-12-02), P7.
   - `presentacion`: bytes opacos que entrega el anfitrión al pedir el guardado (valores deseados de la cámara, TR-guardado-001), con versión propia de `Presentation`. `Simulation` no los interpreta.
   - `terreno-instantanea` (opcional, D6).
3. **Pie:** hash total del estado en la frontera y hash por sistema (los de ADR-0002 D11), calculados en segundo plano sobre la copia.
4. **Índice y cola:** tabla de secciones (ID de texto, `StateVersion`, compresión, filtro, longitud cruda, y por bloque: longitud comprimida, longitud cruda y xxHash64) y una cola de tamaño fijo con la posición del índice y su xxHash64. El índice va al final para escribir en un solo pase; un archivo sin cola válida está truncado.

- **Fallecidos:** no se separan ni se archivan aparte (ADR-0006 P7). Medido: ≈ 0,28 KB por ficha; 10 000 fallecidos ≈ 3 MB. decisión del usuario (2026-12-02), P6.

### D5. Terreno: semilla + trozos editados enteros (T-B) con filtro F
- Se guarda lo que fija ADR-0008 D10 (a): la lista de trozos editados y, de cada uno, la altura completa (16 × 16 `int32`), más las capas dispersas. La base de la columna y la referencia de F3 no se guardan: se regeneran.
- La sección de altura lleva el **filtro F** (diferencia horizontal y separación de los cuatro planos de bytes antes de comprimir): ×2 en esa sección. decisión del usuario (2026-12-02), P1.
- No se guardan diferencias con el terreno generado (T-C): ahorra menos del 1 % del archivo y obliga a tener la altura generada al guardar.

### D6. Respaldo ante un cambio del generador: instantánea opcional
- Sección `terreno-instantanea` (T-A: altura, base de la columna y referencia de F3, 14 B por celda, con filtro F), **desactivada por defecto**. decisión del usuario (2026-12-02), P2.
- Se escribe en dos casos: (1) **versión de transición**: la última versión del juego anterior a un cambio del generador la activa en todos los guardados, para que la versión siguiente pueda cargarlos; (2) **partida autónoma**: una partida cargada desde su instantánea con un generador distinto queda con `terreno_autonomo = sí` y la lleva en todos sus guardados desde entonces (+12 MB a 4 km y +30 MB a 8 km).
- Al cargar: si la versión del generador coincide y el hash del valle regenerado coincide, la instantánea se ignora. Si algo difiere y hay instantánea, se carga de ella. Si difiere y no la hay, la carga se rechaza con el motivo («el valle de esta partida no se puede reconstruir con esta versión»).
- Un hash del valle distinto con la misma versión del generador (mod de datos que cambia la generación con otra versión menor, o un defecto) se trata igual.

### D7. Formato de bloques y verificación
- Cada sección se parte en **bloques de 4 MB** de bytes crudos, comprimidos por separado, cada uno con el **xxHash64 de su contenido crudo**. Permite comprimir y descomprimir con varios hilos, leer por partes y localizar un daño. decisión del usuario (2026-12-02), P3.
- Compresión y filtro se declaran **por sección** en el índice: una sección puede ir sin comprimir, y un filtro nuevo es un identificador nuevo sin cambiar `version_formato`.
- Dos guardados del mismo estado dan los mismos bytes crudos (criterio 2). Los bytes comprimidos solo se garantizan iguales con la misma versión del runtime de .NET.
- El archivo se escribe en un temporal junto al destino y se renombra al terminar: un fallo a mitad nunca daña el guardado anterior.
- El tamaño de bloque y los identificadores de filtro son constantes técnicas del formato, en el código y en la cabecera, no en `data/`.

### D8. Compresión
- **Deflate `Fastest` de la BCL con 4 hilos**, filtro F solo en rejillas de altura (pierde en agua y humedad). Sin dependencias nuevas. decisión del usuario (2026-12-02), P4.
- El número de hilos es un valor técnico interno; no debe quitar núcleos a la simulación durante un guardado en segundo plano.

### D9. Guardado en segundo plano: copia en la frontera (G-2)
- En la frontera, el hilo de simulación **copia** el estado a búferes del guardado (`CaptureForSave`): las tablas y rejillas grandes, array a array; los sistemas pequeños pueden serializarse directamente a un búfer. Después la simulación sigue. Un hilo en segundo plano serializa, calcula el hash del pie, comprime y escribe a partir de la copia. decisión del usuario (2026-12-02), P5 y P11.
- La copia **no es la publicación** de ADR-0010 ni comparte sus búferes: la publicación copia lo que la vista necesita en la fase 7 de cada paso; el guardado copia todo el estado, una vez, tras la fase 7 del paso k. Ninguna de las dos escribe estado, así que el hash no depende de que haya un guardado en curso (criterio 4).
- **Un guardado a la vez.** Una petición con otro en curso se rechaza o espera, según diga `partida/guardado`; nunca se solapan dos copias.
- **Sin memoria para la copia** o por petición del anfitrión (SimCli, tests, «guardar y salir»): se guarda **congelando** (G-1), con `ExportState` sobre el estado vivo. Un test comprueba que los dos caminos dan los mismos bytes crudos.
- Coste: durante el guardado, la memoria del estado se duplica (medido: pico de 2,2 GB a 4 km con 10⁶ plantas; 10,3 GB a 8 km con 10⁷, +3 GB sobre guardar congelando).
- En el juego, la lectura del solver de GPU (lámina, caudales, humedad) ocurre en la frontera y se suma a la parada (8–9 ms citados para la lámina; el total, sin medir).

### D10. Migración de versiones
- **`version_formato`:** el juego conserva un lector por versión de formato publicada. Un archivo más nuevo que el juego se rechaza con mensaje.
- **`StateVersion` por sección:** cada sistema lee sus versiones anteriores dentro de `ImportState` y convierte en memoria (como las migraciones de esquema de ADR-0007). Una sección con versión más nueva que la del sistema se rechaza. El archivo no se reescribe al cargar: el guardado siguiente sale con las versiones actuales.
- **Datos:** un ID renombrado entre versiones se resuelve con una tabla de alias de migración (D11).
- **Parámetros que manda el guardado** (`paso_mundo_s`, `subpasos_por_dia_natural`, R, calendario): solo una migración explícita los cambia.
- **Versión del azar o `DetMath.Version` distintas:** el estado se carga igual; la partida deja de ser reproducible paso a paso frente a la versión anterior, y queda anotado en el historial de versiones de la cabecera.
- **Antes del vertical slice no se promete compatibilidad:** un cambio de `StateVersion` puede invalidar los guardados de desarrollo. decisión del usuario (2026-12-02), P15.

### D11. ID de contenido ausente (TR-guardado-003)
- Al importar, cada lista de IDs de texto se resuelve contra el registro de contenido cargado con los mods **del guardado** (D12). Orden: (1) el ID existe; (2) existe un alias de migración (ID renombrado); (3) si no, **la carga se rechaza antes de entrar**, con la lista de IDs que faltan y el sistema que los usa. No se inventa un sustituto ni se borra nada. decisión del usuario (2026-12-02), P13.
- Es una sola política para almacenamiento, zonas, edificios, recolección, minería, recursos, cultivos, sustratos y ciclo de vida, aplicada por el lector común, no por cada sistema.
- Un ID nuevo que el guardado no conoce no es un problema: no hay filas que lo usen.

### D12. Mods al cargar
- La cabecera se lee primero y el anfitrión aplica la regla 20 de opciones y mods: mod ausente, de otro mayor o con error **bloquea**; misma mayor con otra versión **avisa y deja entrar**; los mods activos que la partida no usó se desactivan para esa partida; **el orden y el conjunto son los del guardado**.
- `data/` se carga con ese conjunto y ese orden. Si el hash de `data/` resultante difiere del guardado (versión menor distinta de un mod, o datos del juego actualizados), se entra igual: los valores nuevos rigen desde ese paso y el guardado siguiente anota el hash y las versiones nuevas.
- Dos efectos de una versión menor distinta que la regla 20 no nombra: un ID que ya no existe (D11: rechazo) y un valle que ya no se regenera igual (D6: instantánea o rechazo). Se proponen como casos nuevos del diálogo (ver «Propagaciones»).
- El estado propio de un mod va en su sección `mod:<id>`; entra en el hash. Su superficie es de ADR-0021.

### D13. Carga
1. Leer cola e índice; leer y verificar la cabecera. Fallo: «archivo dañado o truncado».
2. Comprobar `version_formato` y mods (D12). El jugador decide en el diálogo; cancelar no toca nada.
3. Cargar `data/` con los mods del guardado. Aplicar los parámetros que manda el guardado.
4. **Regenerar el valle** entero desde la semilla normalizada (o leer la instantánea si `terreno_autonomo`), a la vez que se leen y descomprimen las secciones. Comprobar el hash del valle (D6).
5. Importar las secciones en orden ordinal de `SystemId`; aplicar los trozos editados sobre el valle regenerado.
6. `RebuildDerived` de todos los sistemas; subir al solver el estado del agua y de la humedad.
7. Calcular el hash del estado y compararlo con el del pie. decisión del usuario (2026-12-02), P16.
8. Entrar **En pausa a 1x** con la fecha y hora guardadas (tiempo, caso 10); los avisos ya activos no cuentan como nuevos.

- La carga construye un mundo nuevo: hasta que termina bien, la partida en curso (si la hay) no se toca. No existe la carga parcial.
- Regenerar el valle es el 93 % de la carga medida (1,2 s a 4 km; 5,0 s a 8 km).

### D14. Corrupción y lo que queda para la especificación
- Bloque con xxHash64 distinto, índice o cabecera dañados, validación de importación fallida o hash del pie distinto: **la carga se rechaza** nombrando la sección. No se repara ni se carga a medias.
- Excepción: las secciones fuera del hash. Si `presentacion` está dañada se entra con la cámara por defecto; si lo está `registro-ordenes`, se entra con el registro vacío desde ese paso y se avisa.
- xxHash64 detecta daños accidentales, no manipulación; proteger el guardado contra trampas no es un objetivo.
- **Guardado automático** (frecuencia, número de ranuras, rotación) y ranuras: son de `partida/guardado`, con sus valores en `data/` o en los ajustes del jugador. Este ADR solo garantiza el mecanismo: en segundo plano, uno a la vez, escritura atómica. decisión del usuario (2026-12-02), P12.

### Diagrama
```
Archivo
┌ cabecera (sin comprimir, xxHash64) ── D3
├ metadatos (sin comprimir; contenido: partida/guardado)
├ secciones de estado, en orden ordinal de SystemId ── D4
│    sección = bloques de 4 MB [comprimido | xxHash64 del crudo] ── D7, D8
├ registro-ordenes · presentacion · terreno-instantanea (opcional)
├ pie: hash total y por sistema en la frontera
├ índice de secciones y bloques
└ cola: posición del índice + xxHash64

Guardar (G-2)
hilo de simulación                         hilo de guardado
  … fase 7 del paso k
  frontera: leer solver (bloqueante)
            CaptureForSave de cada sistema ─► serializar la copia (escritor canónico)
  paso k + 1 …  (la simulación sigue)         hash del pie · comprimir (4 hilos)
                                              escribir temporal · renombrar

Cargar
cabecera → mods (regla 20) → data/ → regenerar valle ║ leer y descomprimir
        → importar por SystemId → trozos editados → RebuildDerived → solver
        → hash = pie → En pausa a 1x
```

### Interfaces
Internas de `Simulation`. Nada de esto es API pública de `TheGrass.ModApi`; el gancho de guardado de los mods lo define ADR-0021 sobre la sección `mod:<id>`.

```csharp
// Every stateful system implements this from its first story.
public interface ISavableState : IHashableState
{
    int StateVersion { get; }

    // Live state, at a step boundary. Defaults to the same bytes as WriteState.
    void ExportState(ICanonicalWriter writer);

    // Simulation thread, at a step boundary: copies only, no serialization of large tables.
    ISaveSnapshot CaptureForSave(ISnapshotArena arena);

    // Validates and rejects corrupt input. Must not rebuild derived data.
    void ImportState(ICanonicalReader reader, int savedStateVersion, ILoadContext context);

    // Runs once every system has imported.
    void RebuildDerived(ILoadContext context);
}

// Read from the save thread; touches only the copy.
public interface ISaveSnapshot
{
    void WriteState(ICanonicalWriter writer);   // same bytes the live system would hash
    void ExportState(ICanonicalWriter writer);  // same bytes the live system would export
}

public interface ICanonicalReader
{
    long ReadInt64(); int ReadInt32(); byte ReadByte(); bool ReadBoolean();
    Int128 ReadInt128(); double ReadDouble();   // raw bits; NaN/infinity throw
    string ReadString(); void ReadBytes(Span<byte> destination);
    int ReadCount();
}

public interface ILoadContext
{
    SaveHeader Header { get; }
    // Maps a saved list of text IDs to this run's load integers; fails the load on a missing ID.
    int[] ResolveContentIds(string table, IReadOnlyList<string> savedTextIds);
}

public interface ISaveCoordinator
{
    // Served at the same point as ISimulationRunner.HashState(): between steps.
    SaveTicket RequestSave(Stream destination, ReadOnlyMemory<byte> presentationBlob, SaveMode mode);
    LoadResult Load(Stream source, ILoadDecisions decisions);
    SaveHeader ReadHeader(Stream source); // header only, no state is touched
}

public enum SaveMode { Background, Frozen }
```
`ISimulationRunner` (ADR-0002) no cambia: el coordinador se sirve en el mismo punto que `HashState()`.

### Pautas de implementación
- **Debe:** todo sistema con estado implementa `ISavableState` y su test de ida y vuelta en su primera historia.
- **Debe:** `ExportState` escribir con el escritor canónico de ADR-0002, en el orden de ADR-0002 D11 y ADR-0006 D8, con la lista de IDs de texto delante de cada columna que referencia contenido.
- **Debe:** todo lo que entra en `WriteState` poder reconstruirse desde `ExportState` más la cabecera; lo comprueba el test de continuidad.
- **Debe:** guardarse solo en una frontera de paso.
- **Debe:** `CaptureForSave` solo copiar; `ISaveSnapshot` leer solo la copia.
- **Debe:** el camino en segundo plano y el congelado dar los mismos bytes crudos (test).
- **Debe:** `ImportState` validar y rechazar; `RebuildDerived` reconstruir todos los índices derivados.
- **Debe:** la carga construir un mundo nuevo y sustituir el actual solo si termina bien.
- **Debe:** el archivo escribirse en un temporal y renombrarse al terminar.
- **Debe:** `Simulation` recibir un `Stream`; las rutas y carpetas son de `Game` y de SimCli.
- **No debe nunca:** escribirse en el guardado un entero de carga, una fila, un índice derivado, una caché ni nada de la publicación.
- **No debe nunca:** escribirse la fecha, la hora ni ningún dato del equipo en la cabecera ni en las secciones de estado.
- **No debe nunca:** un sistema exportar o importar estado de otro sistema.
- **No debe nunca:** cargarse una partida a medias ni sustituirse un ID ausente por otro.
- **No debe nunca:** una copia del guardado o el hilo de guardado escribir estado de la simulación.
- **No debe nunca:** guardarse estado de azar (ADR-0005).

## Alternativas consideradas
### Terreno
- **T-A, instantánea completa como formato único.** Carga sin generador en 0,12–0,62 s (4–14 veces más rápida) y no depende de la versión del generador. Contras: +32 MB a 4 km y +132 MB a 8 km con Deflate rápido (+12 y +30 MB con F). No recomendada como forma única: ADR-0008 D10 ya decidió (a); queda como respaldo en D6.
- **T-B, semilla + trozos editados enteros (recomendada).** 0,02–2,7 MB a 4 km y 0,07–10,6 MB a 8 km según lo editado (0–25 %); con F, la mitad. La carga la domina regenerar el valle.
- **T-C, semilla + diferencias por trozo.** La sección de terreno baja un 5–14 % (6 % con F), menos del 1 % del archivo (224,5 frente a 225,9 MB a 8 km con 10⁷ plantas y 25 % editado). Pide la altura generada al guardar y al cargar. No recomendada: complejidad sin ganancia. Era la recomendada de `vision-general.md` §9 punto 9 antes de medir.
- **Semilla + registro de comandos:** descartada en ADR-0003 y ADR-0008 (cargar exigiría repetir la partida).

### Respaldo ante cambio del generador
- **Instantánea opcional, desactivada por defecto (recomendada):** D6.
- **Instantánea siempre:** carga en 0,1–0,6 s y ningún guardado se pierde nunca; +12/+30 MB con F en todos los guardados.
- **Sin respaldo:** una partida de un generador anterior no se carga.
- **Conservar en el juego las versiones anteriores del generador:** exacto y sin peso en el archivo, pero obliga a mantener código viejo del generador y de sus datos técnicos indefinidamente. No medida.

### Formato
- **Cabecera + secciones en bloques de 4 MB con xxHash64 (recomendada):** D7.
- **Un solo flujo comprimido:** más simple; sin hilos, sin lectura por partes, y un daño invalida todo sin decir dónde.

### Compresión (medidas de G1; 8 km, terreno T-C con 25 % editado, 41,9 MB crudos, salvo que se diga)
| Opción | Tamaño | Tiempo | Nota |
|---|---|---|---|
| Sin comprimir | ×3–3,5 en disco | Guardar 0,16–0,95 s | La carga casi no cambia |
| **Deflate `Fastest` (recomendada)** | 9,1 MB; con F 5,0 MB | +0,2–1,1 s al guardar con 4 hilos | Archivo entero ×3–3,5 menor |
| Brotli calidad 1 | 8,8 MB; con F 4,8 MB | Comprime ~2× más rápido, descomprime ~2× más lento | −0…−20 % según la sección |
| Deflate `Optimal` / Brotli calidad 5 | −10…−35 % | 3–7× más lento (10⁷ plantas con Brotli 5: 6,8 s en un hilo) | Candidata a «guardar y salir» |
| Filtro F en todo | — | — | Pierde en agua (×24 → ×14) y en humedad: solo por sección |

Lo que no comprime: la humedad (×1,45 con ruido sintético en los bits bajos) y las plantas (×2,3–2,6).

### Guardado sin parar la simulación
- **G-1, congelar.** Parada de 0,49 s a 4 km y 2,19 s a 8 km. Simple y sin memoria extra. Queda como modo `Frozen` (SimCli, tests, falta de memoria, guardar y salir).
- **G-2, copia en la frontera + hilo (recomendada).** Parada de 22 ms (4 km) y 122 ms (8 km); el guardado dura 0,74 s y 3,5 s en segundo plano; el paso se frena un 12,6 % mientras dura a 8 km. Duplica la memoria del estado durante el guardado.
- **G-3, copia perezosa por trozo** (trozos inmutables compartidos; alternativa 3 de ADR-0010). Menos memoria: solo se copia lo que la simulación modifica mientras dura el guardado. Obliga a que toda escritura de estado pase por una comprobación de copia al escribir y cambia el almacenamiento por filas de ADR-0008 D5. **No medida** (fuera de la lista cerrada del spike).

### Fallecidos y registro de órdenes
- **Sin separar / entero (recomendadas):** 0,28 KB por ficha y 25 B por orden; ni el tamaño ni el tiempo lo piden.
- **Archivo aparte de fallecidos:** solo si otra razón lo pide (consultas, memoria viva): sería de la especificación de ciclo de vida.
- **Registro recortado a una ventana:** se pierde la repetición desde el inicio como prueba.

## Consecuencias
### Positivas
- Un solo camino de datos para el hash y el guardado: lo que olvida uno lo delata el otro (criterio 1 y el hash del pie).
- El guardado no para la partida de forma perceptible (22–122 ms) y cabe con holgura: 39–134 MB a 4 km.
- El terreno casi no pesa (0–7 % del archivo); una partida sin editar guarda 0,02 MB de terreno.
- Cada sistema migra lo suyo; el formato admite filtros y compresiones nuevas por sección sin cambiar de versión.
- Un daño se localiza por sección y nunca destruye el guardado anterior.
- Sin dependencias nuevas.

### Negativas (costes aceptados)
- Cada sistema escribe y mantiene exportación, copia, importación y reconstrucción, con sus versiones anteriores.
- Durante un guardado en segundo plano la memoria del estado se duplica.
- La carga depende del generador: 1,2 s a 4 km y 5 s a 8 km solo en regenerar, y un generador distinto sin instantánea deja la partida sin cargar.
- Dos caminos de exportación (vivo y copia) que deben dar los mismos bytes.
- Los bytes comprimidos no son reproducibles entre versiones del runtime (los crudos sí).
- Un ID ausente o un valle no reconstruible bloquean la carga en vez de degradarla.

## Riesgos
- **Estado olvidado en `ExportState` o en la copia** → test de ida y vuelta por sistema, test de continuidad, hash del pie comprobado al cargar, y el control negativo del spike (olvidar un resto de acumulador se detecta).
- **Pico de memoria a 8 km con 10⁷ plantas** (10,3 GB en el banco, que incluye el generador y sus propias estructuras) → medir en la simulación real (criterio 8); si no cabe, modo `Frozen` automático o G-3 (P11).
- **La compresión real difiere de la sintética** (agua, humedad, suelo, plantas) → repetir G1 con una partida real (criterio 6); los presupuestos de P8 se revisan entonces.
- **La parada real supera la medida** (lectura del solver de GPU y de la humedad, cola del agua con peticiones pendientes) → criterio 7; si pesa, guardar solo cuando la cola del agua está al día.
- **Cambio del generador sin versión de transición** → todos los guardados anteriores se pierden. Mitigación: la versión del generador se revisa en cada publicación; alternativa, instantánea siempre (P2).
- **Un mod con otra versión menor cambia el valle o quita un ID** → carga rechazada aunque la regla 20 deje entrar; se propone el caso en el diálogo (Propagaciones).
- **`string.Normalize` distinto entre plataformas** (ADR-0009) → el guardado lleva el texto ya normalizado y el hash del valle lo comprueba.
- **Disco lleno o fallo al escribir** → temporal + renombrado; el resultado del guardado llega al anfitrión, que lo muestra.
- **Lectores de formatos antiguos que se pudren** → un guardado de muestra por `version_formato` y por `StateVersion` publicada, en la suite de regresión.
- **Deflate de la BCL cambia de implementación entre versiones de .NET** → solo afecta a los bytes comprimidos; la verificación es sobre los crudos.

## Rendimiento
Medido en SP-9 (**M**; una máquina: i7-13700HX, 31,7 GB, SSD, .NET 8; estado y paso sintéticos; agua en CPU). Deflate rápido, 4 hilos, T-B.

| Caso | Archivo | Guardar | Parada (G-2) | Cargar | Pico de memoria (G-2) |
|---|---|---|---|---|---|
| 4 km, 10⁶ plantas, 5 % editado | 38,6 MB (134,5 crudos) | 0,40 s | 22 ms (máx. 26,5) | 1,26 s | 2,2 GB |
| 4 km, 10⁷ plantas, 5 % | 131,7 MB | 1,03 s | — | 1,43 s | — |
| 8 km, 10⁶ plantas, 5 % | 114,9 MB | 1,01 s | — | 5,30 s | — |
| 8 km, 10⁷ plantas, 25 % | 225,9 MB (711,9 crudos) | 1,80 s (3,5 s en segundo plano) | 122 ms (máx. 146) | 5,46 s | 10,3 GB |

- **CPU por paso:** 0 fuera de un guardado. Durante uno en segundo plano, el paso sintético se frenó un 12,6 % a 8 km.
- **Peso por sección** (4 km, comprimido): plantas 11,6 MB por 10⁶; humedad 15,8; suelo 7,5; agua 1,95; terreno 0,5; colonos (1000 vivos + 5000 fallecidos) 0,86; registro de órdenes y cola 0,25.
- **Sin medir (E):** cálculo y comprobación del hash del pie; lectura del solver de GPU en la frontera (8–9 ms citados para la lámina); humedad real.
- **Presupuestos propuestos** (TR-guardado-004; decisión del usuario (2026-12-02), P8), en la máquina de medición mientras el hardware objetivo siga abierto (R-04):

| | 4 km | 8 km |
|---|---|---|
| Archivo | ≤ 150 MB | ≤ 300 MB |
| Parada de la simulación | ≤ 50 ms | ≤ 250 ms |
| Guardado completo en segundo plano | ≤ 2 s | ≤ 6 s |
| Carga | ≤ 5 s | ≤ 15 s |

## Determinismo y mods
- Guardar no cambia el estado ni el hash; cargar reproduce el estado de la frontera bit a bit, en cualquier equipo (el estado son enteros y bits de `double` y `float32`). Lo que depende de la máquina es el futuro del agua (ADR-0001 D11), no la carga.
- La lista de trozos editados, el registro de órdenes y la sección de presentación se guardan y no entran en el hash.
- No hay estado de azar. La semilla va como texto normalizado.
- Mods: el guardado registra ID, versión y orden; el estado de un mod va en su sección por el gancho de ADR-0021; un mod no lee ni escribe el archivo ni las secciones de otros.

## Migración
No hay código que migrar: `src/` no tiene guardado. El banco del spike (`prototypes/spike-guardado/`) es desechable y no pasa a `src/`. Orden propuesto de implementación: (1) `ICanonicalReader`, `ISavableState` y el test de ida y vuelta, con la primera historia de cada sistema; (2) el test de continuidad de ADR-0002 D11 en modo `Frozen` sobre un flujo en memoria; (3) el formato de archivo, la compresión y el segundo plano, en el vertical slice.

## Criterios de validación
1. **Continuidad (G5):** N pasos seguidos dan el mismo hash que N/2 + guardar + cargar + N/2, con cola pendiente y órdenes en pausa (ADR-0003), en SimCli y en /soak-test.
2. **Bytes:** dos guardados del mismo estado dan los mismos bytes crudos; el modo en segundo plano y el congelado, también.
3. **Cargado = frontera:** el hash tras cargar es el del pie; por sistema, exportar → importar → mismo hash.
4. **Segundo plano:** el hash de la simulación es el mismo con y sin un guardado en curso; el archivo contiene el estado de la frontera aunque la simulación haya seguido.
5. **Corrupción:** cambiar un byte de cualquier bloque, truncar el archivo o desordenar ids hace rechazar la carga nombrando la sección, sin tocar la partida en curso; con `presentacion` dañada se entra.
6. **Tamaño y tiempo con una partida real** a 4 km dentro de los presupuestos de P8; a 8 km, como dato.
7. **Parada real en el juego** (agua y humedad en la GPU, cola del agua) dentro del presupuesto.
8. **Memoria real** durante un guardado en segundo plano a 4 km y a 8 km.
9. **Generador:** un guardado con instantánea carga con otra versión del generador y queda `terreno_autonomo`; sin instantánea se rechaza con su mensaje.
10. **Mods e IDs:** los casos de la regla 20, un ID renombrado con alias y un ID ausente dan el resultado de D11 y D12.
11. **Migración:** un guardado de muestra por cada `StateVersion` y `version_formato` publicadas carga en la versión actual.

## Propagaciones necesarias
Las aplica la sesión principal; este ADR no toca ningún otro documento.

| Destino | Qué |
|---|---|
| `requisitos-tecnicos.md` | Al aprobar: TR-guardado-003, TR-guardado-004, TR-alm-006, TR-zonas-003, TR-zonas-006 y TR-edif-007 dejan de estar en `[PREGUNTA]`; el punto 13 de sus pendientes (política de IDs ausentes) se cierra |
| `vision-general.md` §9, punto 9 | La recomendada (c), diferencias por trozo, pasa a T-B con filtro F según lo medido |
| ADR-0003 (P13), ADR-0006 (P7), ADR-0008 (D10, respaldo), ADR-0009 (tabla de ADR por escribir) | Cerradas por este ADR; nota posterior en admin si se quiere dejar constancia. No cambia ninguna decisión suya |
| `partida/opciones-y-mods`, reglas 19 y 20 (aprobada) | Con `/propagate-design-change`: la huella es el hash de `data/` más lo que fije ADR-0021; casos nuevos del diálogo de carga: guardado de una versión más nueva, archivo dañado, falta contenido (ID ausente) y valle que no se puede reconstruir |
| `partida/guardado` (sin especificación) | Escribirla: ranuras, autoguardado (frecuencia y número), contenido de `metadatos`, mensajes de rechazo, si se guarda en Detenido, qué pasa con una petición mientras hay un guardado en curso |
| `partida/tiempo`, dependencias | La fila de `partida/guardado` («decide si se puede guardar en Detenido») sigue abierta hasta esa especificación |
| ADR-0021 (por escribir) | Gancho de guardado del mod sobre la sección `mod:<id>`; huella de contenido por mod en la cabecera |
| ADR-0022 y ADR-0023 (por escribir) | Su estado sigue D1; la foto del microclima se guarda solo si no es derivable |
| `spike-guardado.md` | Sus cinco preguntas nuevas pasan a P8–P12 de este ADR |

## Revisión antes de escribir
Sin subagentes (regla de ahorro de la sesión): las dos revisiones de la skill las hace esta sesión.
- **Godot y C#:** nada del motor en `Simulation`; `Stream` como frontera con `Game`; solo BCL. Riesgo anotado: Deflate entre versiones de .NET.
- **Coherencia con la arquitectura:** no contradice ningún ADR aprobado; no cambia `ISimulationRunner`; cubre los TR de la fila 11 de `vision-general.md`. Dudas propias: el hash del pie y la espera de la cola del agua no están medidos (criterios 3 y 7); la tabla de D4 resume estados que cada dueño debe confirmar en su historia.
- **Sincronía con las especificaciones:** sin diferencias de nombre en `paso_mundo_s`, `subpasos_por_dia_natural`, `dias_por_estacion`, `duracion_dia_real_s`, `hora_inicio_h`, `cosechado_p`. Los nombres de las secciones (`registro-ordenes`, `presentacion`, `terreno-instantanea`, `mod:<id>`) y `terreno_autonomo` son nuevos de este ADR. Contenido de las secciones por sistema: NOT ASSESSED (las especificaciones se leyeron por sus filas TR, no enteras).

## Recomendación
Aprobar el contrato (D1, D2, D4) cuanto antes, porque condiciona la primera historia de cada sistema, y las decisiones de formato con las recomendadas del SP-9: **T-B con filtro F, instantánea opcional solo ante un cambio del generador, bloques de 4 MB con xxHash64, Deflate `Fastest` con 4 hilos, G-2 con G-1 como modo de reserva, fallecidos sin separar y registro de órdenes entero.** G-3 solo se estudia si la memoria real a 8 km no cabe. Los presupuestos de P8 se fijan ahora como provisionales y se revisan con la primera partida real.

## Decisión del usuario
**2026-12-02.** El usuario confirma P1–P7 (medidas en SP-9), los presupuestos provisionales de P8 y la memoria de P11, y el resto (P9, P10, P12–P17), todo con la recomendada. Aprobado el 2026-12-02. Quedan abiertas, sin bloquear, la especificación `partida/guardado` (ranuras, autoguardado, `metadatos`, mensajes) y el hardware objetivo (R-04).

## Preguntas abiertas
Las siete recomendadas del SP-9 (P1–P7), sus cinco preguntas nuevas (P8–P12) y cinco de este ADR (P13–P17).

- **P1.** `[decisión del usuario, 2026-12-02 — T-B, trozos editados enteros, con filtro F]` Terreno: T-B + F, T-C (diferencias) o T-A como formato único.
- **P2.** `[decisión del usuario, 2026-12-02 — instantánea opcional, desactivada por defecto; versión de transición y partida autónoma]` Respaldo ante un cambio del generador: opcional, siempre, ninguno, o conservar generadores antiguos.
- **P3.** `[decisión del usuario, 2026-12-02 — secciones en bloques de 4 MB con xxHash64 por bloque]` Formato: bloques o un solo flujo comprimido.
- **P4.** `[decisión del usuario, 2026-12-02 — Deflate Fastest con 4 hilos]` Compresión: Deflate rápido, Brotli 1, una más fuerte para «guardar y salir», o ninguna.
- **P5.** `[decisión del usuario, 2026-12-02 — G-2, copia en la frontera y escritura en otro hilo, con G-1 de reserva]` Guardado sin parar: G-2, G-1 o G-3.
- **P6.** `[decisión del usuario, 2026-12-02 — fallecidos sin separar]` Archivado de fallecidos (ADR-0006 P7).
- **P7.** `[decisión del usuario, 2026-12-02 — registro de órdenes entero]` Recorte del registro de órdenes (ADR-0003 P13).
- **P8.** `[decisión del usuario, 2026-12-02 — presupuestos provisionales de la tabla de «Rendimiento», en la máquina de medición]` Presupuestos de tamaño y de tiempo de TR-guardado-004.
- **P9.** `[decisión del usuario, 2026-12-02 — no cambiar la exportación de plantas de ADR-0006; si hace falta, un filtro por columna declarado en la sección, medido con una partida real]` Exportación más compacta de plantas (28 B por planta; 104–114 MB con 10⁷).
- **P10.** `[decisión del usuario, 2026-12-02 — no decidir ahora; la humedad se guarda exacta y se mide con la simulación de ADR-0013 cuando exista]` Humedad: el ruido sintético en los bits bajos impide comprimirla (×1,45); falta el dato real.
- **P11.** `[decisión del usuario, 2026-12-02 — aceptar duplicar la memoria; modo congelado si no hay memoria; G-3 solo si la medida real a 8 km no cabe]` Memoria durante un guardado en segundo plano.
- **P12.** `[decisión del usuario, 2026-12-02 — el guardado automático (frecuencia y ranuras) se decide en la especificación partida/guardado; este ADR solo da el mecanismo]` Dónde se decide el guardado automático.
- **P13.** `[decisión del usuario, 2026-12-02 — alias de migración y, si no lo hay, rechazar la carga antes de entrar con la lista de IDs]` Política de ID ausente (TR-guardado-003). Alternativas: retirar las entidades que lo usan con una limpieza determinista, o un tipo sustituto inerte.
- **P14.** `[decisión del usuario, 2026-12-02 — R manda el guardado, como paso_mundo_s y subpasos_por_dia_natural]` Si cambia R en `data/`, una partida guardada sigue con su R hasta una migración explícita.
- **P15.** `[decisión del usuario, 2026-12-02 — sin compatibilidad prometida antes del vertical slice]` Desde cuándo se garantiza que un guardado antiguo carga.
- **P16.** `[decisión del usuario, 2026-12-02 — comprobar el hash del pie en toda carga, también en el juego, salvo que la medida diga que pesa]` Coste sin medir.
- **P17.** `[decisión del usuario, 2026-12-02 — no se guarda en Detenido; lo confirma partida/guardado]` Guardar durante el asentamiento inicial (pendiente de `partida/tiempo`).
- `partida/guardado` no tiene especificación: el contenido de `metadatos`, las ranuras y los mensajes quedan abiertos hasta que exista.
- Hardware objetivo abierto (R-04): los presupuestos valen para la máquina de medición.

## Notas posteriores
- **2026-12-03 (admin, propagación de ADR-0022 y ADR-0023, aprobados el 2026-12-03; sin cambiar ninguna decisión ni texto anterior).** (1) Avisos (precisa la fila de D4 «lista, historial acotado»): la **lista y el historial** van en la sección `presentacion`, con versión propia y fuera del hash; si falta o no se puede leer, la lista se rehace con los avisos vivos, como visitados, y el historial empieza vacío. La sección de estado `avisos`, dentro del hash, lleva el siguiente identificador, los vivos, las huellas de islas en espera, el registro de inundaciones, sus etiquetas por trozo y la estación del registro (ADR-0022 D6 y D7). (2) La **foto diaria del microclima se guarda** y entra en el hash, en la sección de `clima`: no es derivable del estado guardado. La capa de relieve sí es derivada. La sección lleva además las tormentas de la estación con su paso de inicio y su duración (ADR-0023 D4, D6).
- **2026-12-03 (admin, choques del manifiesto y `partida/guardado`, aprobada el 2026-12-03; decisiones del usuario; sin cambiar el texto anterior).** (1) Lectura del agua al tomar la copia (precisa D2, D9 y el diagrama, «frontera: leer solver»): el hilo de simulación **nunca llama al solver**. En la frontera pide la lectura del agua al hilo principal por la cola del agua de ADR-0002 D7 y **espera** el resultado antes de seguir con la copia; todas las llamadas al solver de GPU siguen siendo del hilo principal. Esa espera forma parte de la parada (criterio 7). (2) La **lista y el historial de avisos** van en la sección `presentacion` (ADR-0022 D6), fuera del hash, y no en la sección de estado que nombra la fila de D4 (ver la nota anterior). (3) Orden de implementación: `partida/guardado` (P1) adelanta al **MVP** la parte mínima (guardar, cargar, borrar y guardado automático). Por tanto el MVP necesita escribir a disco y el paso (3) de «Migración» no puede esperar entero al vertical slice: en el MVP basta el guardado mínimo en modo congelado (D9); el guardado en segundo plano sin parada perceptible y la compresión siguen en el vertical slice. Qué parte exacta del formato (D3, D7, D8) se adelanta queda para la historia (guardado, «Pendiente de arquitectura»).
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** En el MVP, el guardado mínimo (`partida/guardado`, P1) es en **modo congelado** (D9) y **se acepta su parada** (~0,5 s a 4 km), con «Guardando…» visible **antes** de la parada. El presupuesto de parada de 50 ms y la copia en segundo plano (G-2) se exigen **desde el vertical slice**. El formato en disco puede cambiar **sin compatibilidad** hasta entonces (P15).
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Formato en el MVP (TR-guardado-006): entran D3 (todos los campos; por mod, ID, versión, orden y la huella de ADR-0021 D9, cuyo cálculo llega con el cargador; `terreno_autonomo` siempre «no», y un «sí» se rechaza), D4 (cabecera, `metadatos`, secciones de estado, `registro-ordenes`, `presentacion`, pie, índice y cola) y D7 (bloques de 4 MB con xxHash64, compresión y filtro declarados por sección con el único identificador «ninguno», temporal y renombrado). **Sin compresión en el MVP**: archivos 3–3,5 veces mayores, aceptado por el usuario; el presupuesto de tamaño (P8, 150 MB) se exige desde el vertical slice. Quedan para el vertical slice D8, el filtro F de D5, la instantánea de D6 (el rechazo por valle no reconstruible sí entra), G-2 de D9, los lectores de versiones anteriores de D10, la sección `mod:<id>` con contenido y P8. Marco de cabecera, igual en todas las versiones (TR-guardado-010): marca, `version_formato`, longitud, cabecera y xxHash64 de todo lo anterior; íntegra y con número menor es «versión anterior no admitida», y si el hash no cuadra es «dañado». `metadatos` (TR-guardado-008): `version_metadatos`, longitud, contenido y xxHash64; si el hash no cuadra o la versión no se conoce, «sin datos» y la carga sigue. El índice guarda la posición absoluta de cada sección.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Canales y obras hidráulicas (ADR-0020, aprobado el 2026-12-03; precisa D4). (1) Rejilla del terreno: la tabla de caras sigue siendo estado y cada fila guarda además el largo, la apertura y la marca de conducto (ADR-0020 D1). (2) Obras hidráulicas: la acequia guarda el trazo canónico, el tipo, la pendiente, las soleras fijadas y el estado de obra de sus tramos; su cadena de caras es derivada, se reconstruye al cargar y se comprueba contra la tabla de caras: si no cuadran, el guardado es corrupto (D2). (3) Solver del agua: los caudales de canal y del enlace de conducto se guardan y entran en el hash por sus bits (D9); los R resúmenes llevan `maxChannelDepth` y ya no `clippedExtraction` (D3, D4); las peticiones de extracción, traslado y depósito aún sin respuesta se guardan con las entradas acumuladas (D7). La estructura del archivo no cambia: son más campos en secciones que ya existen.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Estado de los mods y huella (ADR-0021 D9, aprobado el 2026-12-03; precisa D3, D4 y D12). (1) Gancho: la sección `mod:<id>` lleva la versión del mod, su `StateVersion` y los bytes que devuelve `Save`; un mod sin gancho no tiene sección. `Save` se llama en la frontera de paso, en el hilo de la simulación, también al calcular el hash, y debe ser pura y canónica; si falla, ese guardado se cancela y el anterior no se toca. Si `Load` falla o no conoce la versión de su estado, la carga se rechaza antes de entrar. (2) Huella por mod en la cabecera: SHA-256 sobre la lista, en orden ordinal de ruta relativa, de (ruta, longitud, SHA-256 de los bytes) de los archivos que el juego carga del mod (`mod.jsonc`, `data/**`, ensamblado y dependencias privadas, `.pck`). (3) Al cargar, mismo ID y misma versión con otra huella avisa y deja entrar; no bloquea por sí sola, y siguen rigiendo D6 y D11.
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin cambiar el texto anterior).** Nombres de sección y de campo del guardado en inglés (ADR-0026 R6 y su tabla): `registro-ordenes` → `command-log`, `terreno-instantanea` → `terrain-snapshot`, `version_formato` → `format_version`, `version_metadatos` → `metadata_version`, `terreno_autonomo` → `standalone_terrain`, `partida_id` → `game_id` y `user://partidas/` → `user://saves/` (ADR-0025 D1). `mod:<id>` no cambia. Las demás secciones citadas aquí (`metadatos`, `presentacion`, `avisos`, `clima`…) no están en la tabla: su nombre inglés se deriva con la convención y el glosario al implementarlas. Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.
- **2026-12-12 (admin; `production/informes/revisiones/codigo-montaje-2026-12-12.md`, M-2; D1 y D11 de este ADR no cambian).** Los códecs de recursos (montaje 002) escriben hoy el ID de texto en línea en cada comando, no el ordinal sobre una lista escrita delante (D1), y ante un ID desconocido fallan por el primero, sin alias ni la lista completa (D11). Cumplen lo esencial (nunca el entero de carga) y el formato puede cambiar sin compatibilidad hasta el vertical slice (nota del 2026-12-03). Antes de cerrarlo, montaje 011 y 015 deciden: (1) si la sección de la cola y `command-log` llevan la lista delante; (2) por dónde entran los alias y la lista de IDs que faltan.
- **2026-12-28 (admin, con permiso del usuario; sin cambiar ninguna decisión ni texto anterior).** La forma dibujada de cada excavación (ADR-0017, nota de la misma fecha) es estado: entra en el guardado y en el hash, y sube la versión de su sección. Las excavaciones de partidas anteriores no tienen forma y se siguen dibujando por casillas (hasta el vertical slice el formato puede cambiar sin compatibilidad).
