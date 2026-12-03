---
titulo: Guardado y carga
sistema: partida/guardado
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/10-sistemas/partida/opciones-y-mods/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/pantallas.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/interfaz/avisos/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md]
---

# Guardado y carga

## Resumen
Define lo que el jugador ve y puede hacer para conservar una partida: guardar a mano con nombre, guardar y salir, el guardado automático con ranuras rotativas, la lista de partidas guardadas, cargar, borrar, el menú de pausa y qué pasa cuando algo falla. Una partida cargada sigue exactamente como si no se hubiera guardado (ADR-0012). El formato del archivo, el contrato de estado y la verificación son de ADR-0012 y no se repiten; los diálogos de carga con mods distintos o rechazada son de `partida/opciones-y-mods` (reglas 19 y 20).

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `Vertical slice (parte MVP: guardar, cargar, borrar y guardado automático)` · Depende de: `partida/tiempo, partida/inicio-y-fin, partida/opciones-y-mods, interfaz/camara-y-controles; débil: interfaz/capas-de-informacion, interfaz/avisos, interfaz/ciclo-de-luz` · Pilares: `Condiciones, no órdenes; Una comunidad de generaciones`

`[decisión del usuario, 2026-12-03: el mapa de sistemas lo pone en Vertical slice; se adelanta al MVP la parte mínima para jugar y probar partidas largas (guardar, cargar, borrar, guardado automático) y el resto queda en Vertical slice o aplazado (P1)]`

## Origen en la descripción
- §4 «Transversal técnico»: mundo determinista por semilla, guardado, contenido en `data/` y mods.
- Pedida como especificación por el usuario el 2026-11-21 (`README.md` de la carpeta).
- CLAUDE.md, «Datos y mods»: un guardado registra los mods y sus versiones.

## Visión general
Este sistema no simula nada ni cambia el mundo. Pide a `Simulation`, a través del coordinador de ADR-0012, que guarde o cargue, y decide **cuándo**, **con qué nombre**, **qué se ve en la lista** y **qué se le dice al jugador**. Guardar nunca cambia el resultado de la partida: con y sin guardados, la misma semilla y las mismas órdenes dan el mismo mundo.

El criterio de trato es no molestar: el juego pregunta solo cuando de verdad se va a perder algo (descartar una partida con cambios, sobrescribir otra partida guardada, borrar). No pregunta lo que ya se sabe por la acción.

## Fantasía del jugador
La colonia lleva generaciones y el jugador quiere saber que sigue ahí cuando vuelva. Guarda con una tecla sin que el valle se detenga más de un instante, deja un nombre antes de probar algo arriesgado y, si olvidó guardar, hay una copia de hace poco. Cuando vuelve, encuentra el valle como lo dejó, en pausa, esperándole.

## Diseño detallado
### Reglas
**Menús**

1. **Menú de pausa** (se abre con Esc sin nada que soltar; `camara-y-controles`, regla 15, que lo deja aquí para detallarlo). Es un panel modal. Al abrirlo se pide Pausar al tiempo; cerrarlo no reanuda (opciones y mods, regla 2). Contiene, en este orden: **Continuar** (foco inicial), **Guardar**, **Guardar como…**, **Cargar partida**, **Opciones**, **Guardar y salir al menú**, **Salir al menú**, **Salir del juego**. `[decisión del usuario, 2026-12-03: esas ocho entradas en ese orden (P2)]`
2. **Menú principal.** Este sistema aporta «Cargar partida», junto a «Nueva partida», «Opciones» y «Salir» (inicio-y-fin, pantallas; opciones y mods, regla 1). Sin partidas guardadas, «Cargar partida» abre la lista vacía con el texto «No hay partidas guardadas».

**Qué es una partida guardada**

3. **Una entrada, un archivo.** Cada guardado es un archivo en la carpeta de partidas del jugador (la ruta es de arquitectura). No hay un número fijo de ranuras manuales: se guardan las que el jugador quiera mientras quepan en el disco. `[decisión del usuario, 2026-12-03: lista libre de guardados con nombre, sin ranuras fijas (P3)]`
4. **Dos tipos:** **manual** (lo escribe una acción del jugador) y **automático** (lo escribe el juego, regla 13). Se ven en la misma lista; los automáticos llevan la marca «Automático». Un guardado manual nunca sustituye a uno automático, ni al revés.
5. **Partida e hilo.** Cada partida creada recibe un identificador propio que heredan todos sus guardados y que una carga recupera (si el guardado no lo da, caso 14, la partida cargada recibe uno nuevo); sirve para saber qué automáticos son suyos. No entra en la simulación ni en su azar. `[decisión del usuario, 2026-12-03: identificador por partida, guardado en los metadatos (P4)]`

**Guardar a mano**

6. **Guardado actual.** Es el último guardado manual que la partida ha escrito o del que se ha cargado. Una partida nueva, o cargada desde un automático, no tiene guardado actual.
7. **Guardar** (menú de pausa o `guardar_rapido`, por defecto Ctrl+S): sobrescribe el guardado actual **sin preguntar**. Si no hay guardado actual, abre «Guardar como…». `[decisión del usuario, 2026-12-03: Ctrl+S sobrescribe el guardado actual sin confirmación; no hay tecla de carga rápida (P5)]`
8. **Guardar como…:** diálogo con un campo de nombre ya escrito y seleccionado, la lista de guardados manuales (pulsar uno copia su nombre) y los botones «Guardar» y «Cancelar». Intro = «Guardar»; Esc = «Cancelar».
   - **Nombre propuesto:** F1.
   - **Longitud:** hasta `nombre_guardado_max_caracteres`; el campo deja de aceptar al llegar. Admite cualquier texto; el nombre del archivo en disco es asunto de arquitectura.
   - **Vacío o solo espacios:** «Guardar» no guarda; repone el nombre propuesto con el foco en el campo.
   - **Nombre repetido** (sin distinguir mayúsculas y sin espacios en los extremos) de **otro** guardado manual: una confirmación, «Sustituir "nombre"», con «Cancelar» (foco) y «Sustituir». Si el nombre es el del guardado actual, no se pregunta.
9. **Dónde se toma el estado.** En la siguiente frontera de paso tras aceptar la acción (ADR-0012, D2); en pausa, el último paso terminado. Guardar con el tiempo corriendo no pide pausa. Las órdenes en cola, incluidas las dadas en pausa, se guardan y se aplican en el primer paso tras cargar y reanudar (tiempo, regla 8). Lo que aún no es una orden (un plano a medio trazar, un gesto armado, un texto sin aplicar) no se guarda y no se avisa.
   - **«Guardar y …»** (salir, crear, cargar) guarda como «Guardar» (reglas 7 y 22): si eso abre «Guardar como…», cancelar el diálogo cancela también la acción que dependía de él. La acción solo continúa si el guardado termina bien.
10. **Resultado.** Mientras se escribe, un indicador discreto dice «Guardando…»; al terminar, «Partida guardada» durante `confirmacion_guardado_s`. No hay diálogo de éxito. Si falla, regla 24.
11. **Un guardado a la vez** (ADR-0012, D9). Una acción manual con un guardado en curso espera y se ejecuta al terminar (como mucho una en espera; otra posterior la sustituye). Un automático que coincida con otro guardado se salta. Cargar, salir o cerrar la ventana esperan a que termine el guardado en curso y después miran otra vez si la partida tiene cambios (regla 17); si el que se esperaba era manual y falla, sale su mensaje (regla 24) y la acción no ocurre. `[decisión del usuario, 2026-12-03: la petición manual espera, la automática se salta (P6)]`
12. **Guardar y salir al menú:** guarda como la regla 7 (si no hay guardado actual, pide el nombre) y, **solo si el guardado termina bien**, vuelve al menú. Sin más confirmaciones. Cancelar el diálogo de nombre deja la partida abierta.

**Guardado automático**

13. **Cuándo** (F2). Al terminar el paso en que cambia el día de juego, si han pasado al menos `autoguardado_intervalo_dias` días de juego desde el último automático intentado (haya salido bien o no; uno saltado por la regla 11 no cuenta) o desde que se creó o cargó la partida, y al menos `autoguardado_min_s_reales` segundos reales desde ese mismo momento. Si falta lo segundo, se vuelve a mirar en el siguiente cambio de día. No pausa ni pregunta. `[decisión del usuario, 2026-12-03: cada 1 día de juego con un mínimo de 300 s reales entre dos, para que a 50x no se encadenen (P7)]`
14. **Ranuras rotativas** (F3). Cada partida conserva como mucho `autoguardado_ranuras` automáticos. Al escribir uno con las ranuras llenas, se sustituye el escrito hace más tiempo, y solo cuando el nuevo ya está completo. Los de otras partidas no se tocan. Se nombran «Automático — <semilla>» (con el recorte de F1) y se distinguen en la lista por la fecha de juego. `[decisión del usuario, 2026-12-03: 3 ranuras por partida (P8)]`
15. **Desactivable.** Opción del jugador «Guardado automático», activada por defecto, en el menú de opciones, sección Juego. Es una opción del jugador (no se guarda con la partida). Desactivarla no borra los automáticos que ya existen. En el MVP el intervalo y el número de ranuras no los elige el jugador. `[decisión del usuario, 2026-12-03: solo activar y desactivar; intervalo y ranuras en data/ (P9)]`
16. **No hay automáticos** con el tiempo en pausa (no cambia el día), en Detenido, mientras se carga, ni una vez la partida está Terminada: los automáticos anteriores a la extinción se conservan.

**Cambios sin guardar y confirmaciones**

17. **Partida sin cambios:** desde la frontera de su último guardado manual correcto, o desde que se cargó, no se ha ejecutado ningún paso ni se ha aceptado ninguna orden para la simulación, y ese archivo sigue existiendo. Una partida recién creada y nunca guardada tiene cambios. La pausa, la velocidad (no se guardan, regla 20), la cámara, las capas y las opciones no cuentan: abrir el menú de pausa no cambia nada. Un automático no deja la partida «sin cambios», porque su ranura rota. `[decisión del usuario, 2026-12-03: solo cuentan los guardados manuales y la carga (P10)]`
18. **Salir al menú, salir del juego o cerrar la ventana:** sin cambios, sale sin preguntar. Con cambios (salvo «Salir al menú» en una partida Terminada, desde el panel o desde el menú de pausa, que usa el diálogo de la regla 19), un diálogo «La partida tiene cambios sin guardar» con «Cancelar» (foco), «Guardar y salir» y «Salir sin guardar». Durante la creación o una carga no hay partida que guardar: se cierra sin preguntar.
19. **Descartar la partida actual** (crear otra; cargar otra): misma condición. Los diálogos de inicio-y-fin (pantallas, reglas 9 y 14) ganan «Guardar y crear» o «Guardar y salir» y no aparecen si la partida no tiene cambios (inicio-y-fin, caso 13). Conservan su texto, su botón de descartar y «Cancelar» con el foco; es un solo diálogo, no se suma el de la regla 18. «Guardar y …» sigue la regla 9.

**Pausa y final**

20. **En pausa** (manual o automática) se guarda como siempre; la pausa y la velocidad no se guardan: al cargar se entra En pausa a 1x (tiempo, caso 10).
21. **En Detenido** (creación y asentamiento) no se guarda (ADR-0012, P17; confirmado aquí). No hay ninguna entrada que lo pida.
22. **Partida Terminada.** Con el panel de final cerrado («Seguir observando»), el menú de pausa permite guardar. Un guardado Terminado lleva la marca «Terminada», y al cargarlo se entra en pausa con el panel de final; el estado «observando» no se guarda (pantallas, caso 13). En una partida Terminada, **Guardar** abre «Guardar como…» si el guardado actual es de antes del final, para no sustituirlo sin querer. `[decisión del usuario, 2026-12-03: no sobrescribir en silencio un guardado anterior a la extinción (P11)]`

**Cargar y borrar**

23. **Lista de partidas.** La misma desde el menú principal y desde el de pausa, ordenada del archivo más reciente al más antiguo. Cada entrada muestra:
    - nombre, y las marcas «Automático» y «Terminada» cuando corresponda;
    - semilla y tamaño del mapa;
    - fecha de juego (año, estación, día y hora);
    - población (colonos vivos);
    - fecha y hora reales del archivo;
    - versión del juego con la que se guardó;
    - mods: cuántos, y en el detalle de la entrada su nombre (o su ID si no está instalado), versión y orden.

    La lista se lee sin cargar ninguna partida y no valora nada (ni «recomendada» ni «puede fallar»). Un archivo cuya cabecera no se puede leer aparece como «Archivo dañado» con su nombre de archivo, y solo se puede borrar o intentar cargar (para ver el motivo). Uno cuyo formato se reconoce como de una versión que no se puede leer (más nueva, o anterior no admitida) no se llama dañado: muestra su nombre de archivo y «sin datos», y al cargarlo sale su mensaje (regla 25). Sin miniatura en el MVP.
    - **Cargar** (botón, doble clic o Intro). Si hay una partida con cambios, primero: «Cargar descartará la partida actual», con «Cancelar» (foco), «Guardar y cargar» y «Cargar sin guardar». «Guardar y cargar» no se ofrece cuando la entrada elegida es el propio guardado actual (lo sustituiría).
    - Después, los casos de mods y de rechazo de `opciones-y-mods`, regla 20. Mientras la carga no termine bien, la partida en curso no se toca.
    - **Cargando:** pantalla con una sola línea de fase («Leyendo el archivo», «Reconstruyendo el valle», «Restaurando la partida»), sin porcentaje, estimación ni cancelar.
    - **Resultado:** En pausa a 1x, con la fecha guardada y la cámara en la posición guardada (cámara, regla 6). La lista y el historial de avisos se ven como al guardar (avisos, regla 20) y los avisos ya activos no son nuevos (tiempo). La capa activa no se guarda.
    - **Borrar** (botón o Supr): una confirmación con el nombre; «Cancelar» tiene el foco. Es definitivo.

**Fallos**

24. **Si un guardado falla** (disco lleno, carpeta sin permiso de escritura, error de disco o cualquier otro), ningún guardado anterior se daña ni se borra (ADR-0012, D7), la partida sigue abierta y en memoria, y no cuenta como guardada. El juego no borra archivos para hacer sitio.
    - **Manual** (incluido «Guardar y …»): diálogo «No se pudo guardar la partida», con la causa en una frase («No hay espacio en el disco», «No se puede escribir en la carpeta de partidas», «Error al escribir el archivo») y el detalle técnico plegado; botones «Cerrar» (foco) y «Reintentar». La salida, creación o carga que dependía de él no ocurre.
    - **Automático:** sin diálogo y sin pausa; un mensaje fijo en el indicador de guardado, «No se pudo hacer el guardado automático» más la causa, que se queda hasta que el jugador lo cierre o un guardado posterior termine bien. Se reintenta cuando vuelva a tocar. `[decisión del usuario, 2026-12-03: indicador propio de guardado, no un aviso de interfaz/avisos, porque no es un hecho del mundo (P12)]`
25. **Mensajes de rechazo al cargar.** Son los cuatro casos de `opciones-y-mods`, regla 20 (versión más nueva; archivo dañado o truncado; falta contenido; valle no reconstruible), con su frase, su detalle plegado y «Cancelar»; no se redefinen aquí. Tras cancelar se vuelve a la lista. Este sistema añade dos:
    - **El archivo ya no está o no se puede leer** (borrado o movido desde fuera, sin permiso): «No se puede leer este archivo», con la causa plegada; la lista se actualiza.
    - **Guardado de una versión anterior que ya no se admite** (antes del vertical slice no se promete compatibilidad; ADR-0012, D10, P15): «Esta partida se guardó con una versión anterior que ya no se puede cargar», con la versión plegada. `[decisión del usuario, 2026-12-03: caso propio, no «archivo dañado», y propuesta a opciones-y-mods (P13)]`

### Estados y transiciones
Estados del guardado (son de la presentación; no se guardan ni entran en el hash):

| Estado | Qué significa | Entra por | Sale por |
|---|---|---|---|
| En reposo | Nada en marcha | Arranque; fin de un guardado o de una carga | Guardar; automático; cargar |
| Guardando | Un guardado en curso (con como mucho uno manual en espera) | Acción de guardar o automático | Éxito → En reposo; fallo → Con fallo |
| Con fallo | Hay un mensaje de fallo visible | Guardado fallido | Cerrar el mensaje → En reposo; reintentar u otro guardado → Guardando |
| Cargando | Carga en curso, pantalla propia | «Cargar» y decisiones aceptadas | Éxito → partida En curso o Terminada; rechazo → lista, partida previa intacta |

Estado de la partida respecto al disco: **Con cambios** ↔ **Sin cambios** (regla 17).

### Interacción con otros sistemas
| Sistema | Qué lee de aquí | Qué da aquí |
|---|---|---|
| partida/tiempo | Petición de Pausar (menú de pausa); estado En pausa a 1x al cargar | Frontera de paso, cambio de día, calendario y cola |
| partida/inicio-y-fin | Guardado de la partida Terminada; «Guardar y crear» y «Guardar y salir»; marca «sin cambios» | Estados de la partida y resumen; semilla y tamaño |
| partida/opciones-y-mods | Opción «Guardado automático»; momento en que se abren sus diálogos de carga | Mods, versiones y orden; casos de la regla 20; menú de opciones |
| interfaz/camara-y-controles | Menú de pausa, acción `guardar_rapido` | Valores deseados de la cámara; Esc y contextos exclusivos |
| interfaz/capas-de-informacion | — | Reglas comunes de texto y accesibilidad (regla 11) |
| interfaz/avisos | — | Qué se conserva (avisos, regla 20): avisos vivos e inundaciones en la sección de estado; lista e historial en la sección `presentacion`, fuera del hash (ADR-0022, D6 y D7) |

## Fórmulas
### F1. Nombre propuesto
`nombre = recortar(semilla, máx(0, nombre_guardado_max_caracteres − longitud(sufijo))) + sufijo`, recortado a su vez a `nombre_guardado_max_caracteres` si el sufijo solo ya no cabe, con `sufijo = " — año N, estación, día D"` en el idioma del jugador.

| Variable | Significado | Unidad | Rango | Fuente |
|---|---|---|---|---|
| `semilla` | Texto de la semilla de la partida | texto | 1 a `semilla_max_caracteres` | inicio-y-fin |
| `nombre_guardado_max_caracteres` | Límite del nombre | caracteres | 32–128 | este sistema (64) |
| `sufijo` | Fecha de juego al abrir el diálogo | texto | — | tiempo |

Ejemplo: semilla «k7Fp2mQx», año 3, verano, día 4 → «k7Fp2mQx — año 3, verano, día 4». Con una semilla de 64 caracteres, se recorta la semilla, nunca el sufijo.

### F2. Toca guardado automático
`toca = activo ∧ en_curso ∧ cambio_de_dia ∧ (dia − dia_ref ≥ autoguardado_intervalo_dias) ∧ (t − t_ref ≥ autoguardado_min_s_reales)`

| Variable | Significado | Unidad | Rango | Fuente |
|---|---|---|---|---|
| `activo` | Opción del jugador | bool | — | opciones |
| `en_curso` | Partida En curso (no Terminada) y sin otro guardado en curso | bool | — | inicio-y-fin; regla 11 |
| `dia` | Contador de días de la partida tras el cambio de día | días | ≥ 0 | tiempo |
| `dia_ref` | Contador al último automático intentado (regla 13), o al crear o cargar | días | ≥ 0 | este sistema |
| `t`, `t_ref` | Reloj real monótono de la presentación (cuenta también las pausas), ahora y en ese mismo momento de referencia | s | ≥ 0 | `Game` |

Ejemplo (1 día, 300 s, día de 600 s reales a 1x): a 1x toca en cada cambio de día (cada 10 minutos). A 50x un día dura unos 12 s: toca en el primer cambio de día tras 300 s, unos 25 días de juego. El reloj real solo decide cuándo se escribe un archivo; no entra en la simulación.

### F3. Rotación
Con `n` automáticos de la partida y `R = autoguardado_ranuras`: si `n < R`, se crea uno nuevo; si `n ≥ R`, se escribe el nuevo y después se borran los más antiguos hasta que queden `R`.

| Variable | Significado | Unidad | Rango | Fuente |
|---|---|---|---|---|
| `n` | Automáticos de la partida en el disco | archivos | ≥ 0 | carpeta de partidas |
| `R` | Ranuras rotativas | archivos | 1–10 | este sistema (3) |

Ejemplo: R = 3 con automáticos de los días 4, 5 y 6; el del día 7 deja 5, 6 y 7. Espacio orientativo a 4 km con compresión (vertical slice): 39–134 MB por guardado (ADR-0012), hasta unos 400 MB de automáticos por partida. En el MVP, sin compresión, los archivos son 3 a 3,5 veces mayores (unos 135 MB con 10⁶ plantas y 400–460 MB, estimado, con 10⁷).

## Casos límite
1. **Guardar en pausa con órdenes en cola:** se guardan; tras cargar, el indicador de tiempo dice cuántas hay (tiempo, requisitos de interfaz).
2. **Guardar a 50x:** se toma en la siguiente frontera; el archivo contiene ese paso aunque la partida haya seguido (ADR-0012, D9).
3. **El día cambia en el paso de la extinción:** la partida queda Terminada y no se hace automático (regla 16).
4. **Extinción con un guardado en curso:** el archivo contiene el estado de su frontera, anterior al final.
5. **Pausa automática y automático en el mismo paso:** se hacen los dos; el automático no cierra ni tapa nada.
6. **Cargar un automático y pulsar Guardar:** no hay guardado actual; se abre «Guardar como…».
7. **Cargar un guardado antiguo y seguir:** los automáticos de esa partida rotan igual que antes, y pueden sustituir a los escritos desde un punto posterior; los manuales no se tocan.
8. **Borrar el guardado actual desde la lista:** la partida pasa a Con cambios; «Guardar» vuelve a crearlo con el mismo nombre sin preguntar.
9. **Dos instalaciones o copias externas con el mismo nombre visible:** la lista muestra las dos; «Sustituir» actúa solo sobre la que se muestra con la fecha más reciente. `[decisión del usuario, 2026-12-03 (P14)]`
10. **El juego se cierra a la fuerza o se va la luz mientras guarda:** queda el guardado anterior intacto; el archivo a medias no aparece en la lista.
11. **Disco lleno con las ranuras de automático llenas:** el nuevo no se puede escribir; los tres anteriores siguen.
12. **Sin memoria para guardar en segundo plano:** se guarda congelando la imagen un momento, sin preguntar (ADR-0012, D9).
13. **Datos de presentación dañados en el archivo:** se entra con la cámara por defecto, la lista de avisos se rehace con los vivos (como visitados) y el historial empieza vacío (ADR-0022, D6); la simulación no cambia. Registro de órdenes dañado: se entra y se dice (opciones y mods, regla 20).
14. **Metadatos dañados con cabecera y secciones sanas:** la entrada muestra el nombre del archivo y «sin datos» en lo que falte; se puede cargar. Como no se sabe su tipo ni su partida, no cuenta en ninguna rotación (F3), la partida cargada no tiene guardado actual y recibe un identificador nuevo. `[decisión del usuario, 2026-12-03: los metadatos no bloquean la carga (P15)]`
15. **Cargar con el guardado automático activo:** `dia_ref` y `t_ref` empiezan de nuevo en la carga.
16. **Una herramienta de trazado con un plano sin confirmar al guardar:** el plano no se guarda; la herramienta sigue abierta. Al cargar no hay herramienta activa.
17. **Esc con el tiempo Detenido:** no abre el menú de pausa (cámara, casos límite).

## Dependencias
| Sistema | Tipo | Qué usa este sistema | Qué le da | Estado |
|---|---|---|---|---|
| partida/tiempo | Fuerte | Frontera de paso, cambio de día, En pausa a 1x al cargar, Detenido | Respuesta: no se guarda en Detenido | Aprobada |
| partida/inicio-y-fin (con pantallas) | Fuerte | Estados de partida, confirmaciones, panel de final | «Guardar y …», marca «sin cambios», carga de Terminada | Aprobada |
| partida/opciones-y-mods | Fuerte | Reglas 19 y 20; menú de opciones; ajustes del jugador | Metadatos, lista y opción «Guardado automático» | Aprobada |
| interfaz/camara-y-controles | Fuerte | Esc, contextos, valores de la cámara | Detalle del menú de pausa; `guardar_rapido` | Aprobada |
| interfaz/capas-de-informacion | Débil | Regla 11 (texto y accesibilidad) | — | Aprobada |
| interfaz/avisos (y ADR-0022) | Débil | Regla 20: qué se conserva de los avisos | Nada nuevo en su catálogo (regla 24) | Aprobada |
| interfaz/ciclo-de-luz | Débil | Mensaje al cargar (a través de opciones, regla 9) | — | Aprobada |
| ADR-0012 | Técnica | Mecanismo, cabecera, verificación y rechazo | Contenido de `metadatos` | Aprobado |

## Parámetros (van a data/)
| Parámetro | Valor inicial | Rango | Si es alto | Si es bajo | Se usa en |
|---|---|---|---|---|---|
| `autoguardado_activo_defecto` | verdadero | bool | — | — | Regla 15 |
| `autoguardado_intervalo_dias` | 1 | 1–60 | Se pierde más al fallar algo | Más escrituras | Regla 13; F2 |
| `autoguardado_min_s_reales` | 300 | 0–3.600 | A 50x se guarda poco | Escrituras seguidas a 50x | Regla 13; F2 |
| `autoguardado_ranuras` | 3 | 1–10 | Más disco | Menos margen para volver atrás | Regla 14; F3 |
| `nombre_guardado_max_caracteres` | 64 | 32–128 | La lista se parte en varias líneas | Nombres cortos | Regla 8; F1 |
| `confirmacion_guardado_s` | 3 | 1–10 | El indicador estorba | No se llega a leer | Regla 10 |

Validación: enteros dentro de rango; `autoguardado_ranuras` ≥ 1 (para quitar el automático está la opción). Provisionales hasta probarlos.

**Contenido de `metadatos`** (bloque sin comprimir de ADR-0012, D3). Solo lo que la lista necesita y la cabecera no tiene:

| Campo | Contenido |
|---|---|
| `version_metadatos` | Entero |
| `nombre` | Nombre visible |
| `tipo` | `manual` o `automatico` |
| `partida_id` | Identificador de la partida (regla 5) |
| `anio`, `estacion`, `dia`, `hora` | Fecha de juego de la frontera guardada (`estacion` como ID estable) |
| `poblacion` | Colonos vivos |
| `miniatura` | Opcional; ausente en el MVP |

De la cabecera salen semilla, tamaño, versión del juego, mods (ID, versión, orden) y la marca «Terminada». La fecha real es la del archivo y no se escribe dentro.

## Requisitos visuales y sonoros
- Indicador de guardado discreto en una esquina, sin tapar el centro ni el indicador de tiempo; con «Reducir movimiento», sin animación.
- Guardar no oscurece ni mueve la cámara. En el MVP puede notarse una parada breve de la imagen.
- Sin sonidos propios en el MVP; el fallo de un guardado automático no usa el sonido de los avisos. `[decisión del usuario, 2026-12-03: sin sonido (P16)]`

## Requisitos de interfaz
📌 El ux-designer debe especificar en `docs/10-sistemas/interfaz/`:
- Menú de pausa (regla 1) y entrada «Cargar partida» del menú principal.
- Diálogo «Guardar como…», confirmaciones de sustituir, borrar, salir y cargar.
- Lista de partidas con detalle de mods; pantalla de carga; indicador de guardado y mensajes de fallo.
- Todo operable con teclado y ratón, foco visible, texto de al menos `texto_min_px` y contraste WCAG AA, con alto contraste; nada se dice solo con color; todo traducible (el nombre, la semilla y los nombres de mods no se traducen).
- Los diálogos son modales (cámara, contexto exclusivo): no actúan los atajos de la partida.

## Referencias cruzadas
- ADR-0012: D2, D3, D7, D9, D10, D13, D14, P12, P15 y P17.
- opciones-y-mods: reglas 1, 2, 3, 16, 19 y 20; casos 8 y 9.
- inicio-y-fin: reglas 11 a 13 y caso 13; pantallas: reglas 9, 14, 15 y 18 y caso 13.
- tiempo: reglas 8 y 9, caso 10, caso 11 y requisitos de interfaz (carga).
- camara-y-controles: reglas 6, 15 y 19. avisos: reglas 20 y 21. capas-de-informacion: reglas 1 y 11.

## Partes aplazadas
- **Vertical slice:** guardado en segundo plano sin parada perceptible y compresión (ADR-0012, orden de implementación); miniatura en la lista; selector del intervalo y del número de ranuras en opciones; «Continuar» (cargar el más reciente) en el menú principal.
- **Sin fecha:** renombrar, ordenar y filtrar la lista, agrupar por partida; abrir la carpeta de partidas; exportar o compartir; copia en la nube; carga rápida por tecla; mando; instantánea de terreno de la versión de transición (decisión de cada publicación, ADR-0012, D6).

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)
1. **opciones-y-mods:** opción «Guardado automático» en la sección Juego (regla 15 de aquí); quinto caso de rechazo, «versión anterior que ya no se admite», y «no se puede leer el archivo» (regla 25); marcar `partida/guardado` como especificado.
2. **camara-y-controles:** el menú de pausa se detalla aquí (reglas 1 y 18); acción `guardar_rapido` (Ctrl+S, contexto Global, por letra); la cámara guardada deja de ser provisional.
3. **inicio-y-fin y pantallas:** «Guardar y crear» y «Guardar y salir» en las confirmaciones (reglas 18 y 19); «sin cambios» según la regla 17.
4. **tiempo:** cerrar la fila de `partida/guardado` en dependencias: no se guarda en Detenido.
5. **mapa-de-sistemas:** prioridad con parte MVP (P1).
6. **ADR-0012 (arquitectura):** orden de implementación si el formato en disco pasa al MVP.
7. **opciones-y-mods, regla 20:** con la presentación dañada, además de la cámara por defecto, la lista de avisos se rehace y el historial empieza vacío (caso 13).
8. **camara-y-controles, regla 15:** el diálogo «Guardar como…» y la lista de partidas son paneles modales con acciones propias (Intro y doble clic: cargar; Supr: borrar), con nombre en `data/`.
9. **interfaz/avisos, dependencias:** cerrar la fila «partida/guardado (sin especificación)».
10. **inicio-y-fin, pantallas, reglas 9, 14, 15 y 19 y sus pruebas:** además de la propuesta 3, el menú de pausa de una Terminada tiene las ocho entradas de aquí.
11. **ADR-0022 (nota posterior):** su pendiente sobre `partida/guardado` (lista sin sección `presentacion`) queda respondido en el caso 13.

## Pendiente de arquitectura (→ ADR)
- Con P1: el MVP necesita escribir a disco; basta el modo congelado de ADR-0012 (D9). **Cerrado (decisión del usuario, 2026-12-03; nota de ADR-0012):** en el MVP el formato lleva D3, D4 y D7 **sin compresión**; los archivos son mayores (3 a 3,5 veces) y se acepta. D8 (compresión) y el presupuesto de tamaño de ADR-0012 (su P8, 150 MB a 4 km; no la P8 de esta especificación) se exigen **desde el vertical slice**.
- Ruta de la carpeta de partidas, nombre de archivo a partir del nombre visible y limpieza de temporales.
- Verificación propia del bloque `metadatos` (la cabecera tiene la suya) y su evolución con `version_metadatos`. **Cerrado (2026-12-03; nota de ADR-0012):** marco `version_metadatos`, longitud, contenido y xxHash64; si el hash no cuadra o la versión no se conoce, «sin datos» y la carga sigue (caso 14).
- Generación de `partida_id` en `Game`, fuera de la simulación.
- Distinguir al cargar «versión anterior no admitida» de «archivo dañado». **Cerrado (2026-12-03; nota de ADR-0012):** marco de cabecera igual en todas las versiones (marca, `version_formato`, longitud, cabecera y xxHash64 de todo lo anterior); íntegra y con número menor es «versión anterior no admitida», y si el hash no cuadra es «dañado» (reglas 23 y 25).
- Detección de la causa de un fallo de escritura (disco lleno, permisos).
- Recarga de datos y de mods de código al cargar desde una partida en curso con otro conjunto de mods.

## Preguntas abiertas
Ninguna. El usuario confirmó las dieciséis el 2026-12-03; se conservan como registro.

- **P1.** `[decisión del usuario, 2026-12-03: parte mínima en el MVP]` Prioridad: MVP mínimo o todo en Vertical slice.
- **P2.** `[decisión del usuario, 2026-12-03: ocho entradas]` Contenido del menú de pausa.
- **P3.** `[decisión del usuario, 2026-12-03: lista libre con nombre]` Ranuras manuales: lista libre o número fijo.
- **P4.** `[decisión del usuario, 2026-12-03: identificador por partida]` Automáticos por partida o comunes a todas.
- **P5.** `[decisión del usuario, 2026-12-03: Ctrl+S sin confirmar, sin carga rápida]` Guardado rápido.
- **P6.** `[decisión del usuario, 2026-12-03: la manual espera, la automática se salta]` Petición con otro guardado en curso.
- **P7.** `[decisión del usuario, 2026-12-03: cada día de juego, mínimo 300 s reales]` Frecuencia del automático.
- **P8.** `[decisión del usuario, 2026-12-03: 3]` Ranuras rotativas por partida.
- **P9.** `[decisión del usuario, 2026-12-03: solo activar o desactivar]` Qué ajusta el jugador del automático.
- **P10.** `[decisión del usuario, 2026-12-03: solo manuales y carga]` Si un automático evita la confirmación al salir.
- **P11.** `[decisión del usuario, 2026-12-03: pedir nombre]` Guardar una partida Terminada sobre un guardado anterior al final.
- **P12.** `[decisión del usuario, 2026-12-03: indicador propio]` Fallo del automático: indicador propio o aviso.
- **P13.** `[decisión del usuario, 2026-12-03: caso propio]` Mensaje de un guardado antiguo no admitido.
- **P14.** `[decisión del usuario, 2026-12-03: actúa sobre la más reciente]` Nombres visibles repetidos por copias externas.
- **P15.** `[decisión del usuario, 2026-12-03: no bloquean]` Metadatos dañados.
- **P16.** `[decisión del usuario, 2026-12-03: sin sonido]` Sonido del guardado.
