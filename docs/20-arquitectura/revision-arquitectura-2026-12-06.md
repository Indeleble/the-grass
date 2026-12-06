---
titulo: Revisión de arquitectura 2026-12-06
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados:
  - docs/20-arquitectura/trazabilidad.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/manifiesto-de-control.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md
  - docs/40-decisiones/adr-0017-render-del-terreno.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
  - docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md
  - docs/40-decisiones/adr-0025-archivos-de-guardado.md
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/40-decisiones/adr-0027-traduccion.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
---

# Revisión de arquitectura

Fecha: 2026-12-06 · Modo: `full`, con alcance en los ADR nuevos · Especificaciones: 35 `especificacion.md` · ADRs: 27 (22 `aprobado`, 5 `borrador`) · TR vigentes: 297 (299 filas, 2 sustituidas).

Sesión en paralelo `revision-arq`, sin ventana y sin usuario delante. Esta sesión no escribió ningún ADR. Donde la skill pide preguntar se ha aplicado la opción recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`. La pregunta de la fase 8 se da por respondida «escribir». No se edita ningún ADR: las correcciones van como notas posteriores propuestas.

**Límites de lo revisado (dicho antes que el veredicto):**
- **Leídos enteros:** ADR-0014, 0015, 0017, 0018, 0019, 0025, 0026 y 0027 (con sus notas posteriores), `rendimiento.md`, `capas.md` y el informe del 2026-12-02.
- **Leídos por secciones:** ADR-0002 (D2 a D4, Rendimiento, P9, notas), ADR-0003 (requisitos, D1, D2, D6, D10, pautas, por búsqueda), ADR-0011 (interfaces y pautas), ADR-0012 y ADR-0021 (carpetas de usuario y de mods, por búsqueda), el manifiesto de control 2026-12-06c (Globales completo; el resto, solo encabezados), `vision-general.md` (encabezados y filas 13 a 19), el registro TR (columna de estado de las 299 filas y las filas citadas) y `recursos-y-materiales` (regla 14 y casos límite de reservas).
- **De los ADR 0001, 0004 a 0010, 0013, 0016, 0020, 0022, 0023 y 0024** solo se leyó «Requisitos que cubre» (por programa, para la matriz) y «Depende de». Sus conflictos internos son los del informe del 2026-12-02: no se repiten aquí.
- **NOT ASSESSED:** el barrido de requisitos nuevos en las 35 especificaciones (fase 2); `mapa-de-sistemas.md`; la sincronía regla a regla de los cinco borradores con sus especificaciones (solo se contrastó `recursos-y-materiales`); las API de Godot no se volvieron a contrastar con Context7 (se toman las verificaciones que declara cada ADR).
- No hay cambios de comprobación previa que aprovechar: desde el informe del 2026-12-02 hay 14 ADR nuevos y cambiaron el registro, la visión general y el manifiesto. La skill no ha cambiado (mismas huellas).

## Trazabilidad: ✅ 220 · 🟡 53 · ⚠️ 18 · ❌ 6 · ❓ 0

Matriz completa en [`trazabilidad.md`](trazabilidad.md). Regla aplicada: ✅ = el TR-ID está en «Requisitos que cubre» de un ADR aprobado (o lo cierra una nota posterior de un ADR aprobado) y el registro lo da por `resuelto`; 🟡 = solo lo cubre un ADR en borrador; ⚠️ = `parcial` en el registro; ❌ = ningún ADR lo cubre.

| ADR en borrador | TR que cubre (🟡) | Además completa (hoy ⚠️) |
|---|---|---|
| 0014 | cam-001, 002, 003, 005; ctrans-001, 002, 003; ocio-002, 003; nec-003 (coste) — 10 | cam-007, cam-008 |
| 0015 | alm-003; ltrans-001, 002; rec-002, 003, 004, 007; min-002, 003, 004; proc-006; cam-006; trab-001, 005, 006; obras-002; ciclo-004, 008; zonas-002, 005; riego-001; ocio-001, 008 — 23 (y el reparto de nec-003) | veg-001, zonas-001, zonas-004, edif-004 |
| 0017 | render-001, 003; cam-004; min-007; trazado-007; camara-006 — 6 | terra-001 |
| 0018 | veg-007; rec-006; alm-005; recur-007; edif-006; zonas-009; avisos-008; capas-002 — 8 | — |
| 0019 | luz-001 a 005; clima-006 — 6 | — |

- **Al aprobar los cinco:** ✅ 266 · ⚠️ 25 · ❌ 6. Siguen parciales hasta SP-8, por declaración de los propios ADR: render-001, render-003, veg-007, avisos-008, luz-003, luz-005 y clima-006.
- **Diferencia con el registro:** TR-avisos-007 figura `activo` y está en «Requisitos que cubre» de ADR-0027 (D4, D6), aprobado. Aquí cuenta ✅.
- **Cierres por nota posterior, sin fila en «Requisitos que cubre»** (cuentan ✅; conviene que la próxima nota de cada ADR añada la fila): agua-023, agua-024 (ADR-0001), ohid-003 (ADR-0020), guardado-006, 008, 010 y 012 (ADR-0012, ADR-0021).

### Huecos (❌ 6): ninguno pide ADR nuevo
| TR | Capa | Qué falta | Dónde se cierra |
|---|---|---|---|
| guardado-009 (`game_id`) | Presentación (`Game`) | Quién lo genera y con qué | Historia de guardado visible; ADR-0025 lo excluye expresamente |
| guardado-011 (causa del fallo) | Base (`Content`) y Presentación | Traducir la excepción a causa | Historia 009 de guardado: ADR-0025 D3.5 ya propaga la excepción original |
| agua-022 (ajustes del adaptador de GPU) | Núcleo | Valores del proyecto y comprobación al arrancar | Primera historia del agua |
| edif-005 (planta libre) | Funcionalidad | Aplazada | Su historia; ADR-0018 D5 la deja fuera |
| ltrans-005 (modos posteriores) | Funcionalidad | Fuera del MVP | — |
| recur-006 (cuenta de F4 para tests) | Base (pruebas) | — | Historia de recursos |

**Hueco sin TR:** el **render de los colonos** (500 vivos con margen ×2, animación, niveles, sombras) no tiene requisito ni ADR. ADR-0014 dice que «permite ADR-0017 (dibujo del colono sobre tablero)», ADR-0017 no trata colonos, ADR-0018 los excluye y pide un TR nuevo, y ADR-0017 D11 ya les reserva sitio en los 3 ms de instancias. Ver «Cambios propuestos en el registro TR».

## Hallazgos por gravedad

### Bloquean la aprobación del ADR tal como está escrito

**B1. ADR-0015 D3 (P3b): las reservas entre sistemas por «peticiones publicadas resueltas en lote» contradicen una especificación aprobada, ADR-0003 D6 y una historia Lista.** (Punto 1 del encargo.)
- **Qué dice ADR-0015 D3:** el consumidor publica su petición en la fase 2 y el dueño las resuelve juntas en su proceso, ordenadas por (prioridad, antigüedad, id). Sin comando.
- **Qué dice lo aprobado:**
  - `recursos-y-materiales`, regla 14: «Las existencias cambian por comando: lo que piden los comandos emitidos en el paso k se aplica en la fase 1 del paso k + 1, en el orden total de los comandos […], **nunca dentro de la fase del sistema que causa el cambio**». Casos límite: dos consumidores que reservan lo mismo en el mismo paso «se atienden en el orden determinista de la regla 14». CA-16 lo prueba («por el orden de la cola»).
  - ADR-0003 D6 y fila de requisitos: «única vía de escritura entre dueños: la cola de comandos»; recursos es dueño único y cada operación es un comando.
  - Historia `recursos-y-materiales` 008 (Reservas, **Lista**, con ADR-0003 D6): reserva por comando; «quién va primero […] lo decide el consumidor».
- **¿Rompe «solo un sistema escribe cada estado»?** A la letra, no: quien escribe la tabla de reservas es su dueño, en su propio proceso, leyendo un dato publicado. Es la forma de «obras y logística publican puestos → trabajo asigna» (ADR-0002 D4).
- **¿Rompe el orden de fases de ADR-0002?** No lo rompe, pero lo cambia: añade procesos nuevos de la fase 2 («refrescar índices», «dueños de reservas resuelven») que no están en la lista dorada de 31 ni tienen identificador. Y coloca la resolución al final de la fase 2, así que la reserva se ve en k + 1, igual que con un comando: **la ventaja de latencia que alega la alternativa 7 no existe**; solo queda la del orden por prioridad.
- **Lo que sí rompe:**
  1. La regla 14 y CA-16 de una especificación aprobada (cambia cuándo y en qué orden cambian las existencias reservadas).
  2. La unicidad del canal de ADR-0003: habría dos caminos para reservar lo mismo (los mods y necesidades, regla 12, por comando en orden de cola; las obras por lote en orden de prioridad), con resultados distintos según el camino. Es el tipo de conflicto «patrones distintos para la misma comunicación».
  3. La «antigüedad» de la clave exige que la petición viva entre pasos, pero D9 dice que las peticiones publicadas son memoria de trabajo que no se guarda ni entra en el hash.
- **La prioridad entre obras (TR-cam-006) se puede expresar sin mecanismo nuevo:** la clave de orden de ADR-0003 acaba en (emisor, secuencia). Si las reservas de todas las obras las emite un solo sistema (obras), su orden de emisión dentro del paso **es** su orden de prioridad. Es lo que ya dice la historia 008.
- **Decisión del usuario: U1.**

**B2. ADR-0014 D7 y D11: la caché y los campos solo se invalidan por cambios de transitabilidad; un cambio de coste a mitad del día rompe las reglas 1 y 3 de D12 al guardar y cargar.** (Punto 2.)
- D3 dice que los cambios de solo coste «son diarios» (barro, sendero, vegetación), y D7 vacía la caché con cada cambio de transitabilidad y en el cierre del día. Pero la rejilla de rutas cambia de coste **dentro del día** sin cambiar de transitabilidad: una celda que cambia de banda de agua (cada `road_sheet_cadence_steps`; D9 cita el «vado más lento»), un camino que se termina (bit de camino y `slowness`), una tala o un despeje.
- **Caché:** una entrada calculada antes del cambio ya no es «exactamente lo que devolvería una búsqueda nueva». Tras guardar y cargar la caché empieza vacía y la búsqueda da otra ruta: el hash diverge. El criterio 6 lo detectaría solo si el corte cae entre un cambio de coste y el siguiente vaciado.
- **Campos:** D11 solo invalida por «un cambio de transitabilidad dentro de la ventana» y no dice nada del cierre del día. «Al cargar, los campos usables se reconstruyen» con la rejilla vigente: si el campo se construyó antes de un cambio de coste, el reconstruido es distinto del que estaba en uso. Divergencia segura en la primera partida con barro.
- **Además:** el campo se construye «fuera del paso, en un hilo de trabajo», pero la rejilla de rutas se escribe en la fase 2 de cada paso. No se dice de qué instantánea lee el hilo: hace falta una copia inmutable de la ventana en el paso p (o que un cambio en la ventana antes de p + retraso reinicie la construcción).
- **Corrección propuesta (nota o reescritura de D3, D7 y D11):** la caché se vacía y los campos de la ventana vuelven a pendiente con **cualquier cambio de un byte de la rejilla de rutas** (coste o transitabilidad), incluido el cierre del día; el campo se construye desde una copia de la ventana tomada en el paso de la petición. Coste a medir: tras cada cierre del día y tras cada lectura de la lámina con crecida, los campos tocados se rehacen (156 ms cada uno fuera del paso) y mientras tanto todo va por búsqueda. No requiere decisión de diseño; sí medida (SP-6b). **U2** la recoge.

### Importantes (se resuelven con una nota y una decisión; no impiden seguir con lo demás)

**I1. Presupuesto del paso: la suma de ADR-0014 y ADR-0015 no cabe en los 4 ms de ADR-0002 P9, y ADR-0014 añade dos excepciones que P9 no tiene.** (Punto 3.)

| Concepto | Cifra | Fuente | Estado |
|---|---|---|---|
| Paso normal, total | p99 ≤ 4 ms sin el agua, 1.000 colonos | ADR-0002 P9 | Aprobado |
| Rutas | p99 ≤ 2 ms | ADR-0014 D8 (P8) | Borrador; SP-6 midió 4,8–7,8 ms con 24 hilos y 50–80 ms con uno en los picos |
| Índices, reservas y asignación | ≤ 1 ms p99; **≤ 3 ms** en pasos de franja o de turno | ADR-0015 D9 (P9) | Borrador; sin medir |
| Resto (necesidades, colonos…) | ≤ 0,4 ms p99 | SP-2, carga sintética | Medido |
| Mods (fase 4) | hasta ≈ 3,5 ms por llamada en el peor caso | ADR-0021, extrapolado | Sin reparto dentro de los 4 ms |
| **Suma, paso normal** | 2 + 1 + 0,4 = **3,4 ms** (sin mods) | | Cabe, con 0,6 ms para mods |
| **Suma, paso de turno o franja** | 2 + 3 + 0,4 = **5,4 ms** | | **No cabe.** Los picos coinciden (06:00, 14:00), como admite ADR-0015 en «Riesgos» |
| Crecida general (conectividad) | 20–30 ms en un paso, «fuera de los 4 ms» | ADR-0014 D5 (P5) | Excepción nueva a P9; hasta una cada 15 pasos con crecida |
| Espera a un campo que no terminó | sin cota | ADR-0014 D11 | La simulación se bloquea; sin presupuesto |

A 50x un paso dura 8,3 ms reales: un paso de 5,4 ms no pierde tiempo real por sí solo, pero un p99 de 4 ms no puede tener una clase de pasos que llegue a 5,4 varias veces al día y además una excepción de 20–30 ms. Hace falta que alguien sea dueño de la suma (mismo defecto que el conflicto 3 del 2026-12-02 con el cierre del día). **U3.**

**I2. Presupuesto del fotograma (ADR-0017 D11 con ADR-0018 y ADR-0019): la tabla suma bien, pero no cuadra con lo medido ni en tormenta.** (Puntos 3 y 4.)
- **Suma de GPU:** 4 + 2 + 3 + 2,5 + 1 + 1 + 3,1 de margen = 16,6 ms. Correcta. **CPU del hilo principal:** 2 + 1,5 + 3 + 3 + 7,1 = 16,6 ms. Correcta. ADR-0018 (3 ms de GPU, 1 + 0,5 ms de CPU) y ADR-0019 (2,5 ms de sombras, 1 ms de cielo) usan las mismas cifras.
- **(a) El agua no son 4 ms a 50x.** `rendimiento.md` (SP-7b): agua + humedad por fotograma a 50x en estiaje, ≤ 5,6 ms (p99 5,2), y ADR-0013 dice que la humedad «cuenta en el presupuesto de agua del fotograma». La fila «Agua: 4» se queda corta en 1,6 ms.
- **(b) El clima sale del margen y no está en la tabla.** ADR-0019 D9 toma 1 ms del margen para lluvia, nubes y polvo. Margen real a 50x con lluvia: 3,1 − 1 − 1,6 = **0,5 ms**.
- **(c) En tormenta no cabe ni sin sombras.** Agua 10 ms; quedan 6,6. Terreno 2 + instancias 3 + cielo 1 + interfaz 1 = 7 ms **con el escalón 6 de ADR-0019 D6 ya aplicado (sin sombras)**, y la tormenta es justo cuando llueve (+0,5 a 1 ms). La escalera de D6 solo degrada sombras y partículas: faltan 0,4–1,4 ms que solo pueden salir del terreno o de las instancias, y ni ADR-0017 ni ADR-0018 definen qué degradan.
- **(d) CPU:** la tabla no lista los 0,5 ms de la simulación en el hilo principal (ADR-0002) ni los 0,5 ms de la captura de vista previa (ADR-0016), ni el coste de CPU del propio motor al dibujar. Caben en el margen de 7,1 ms, pero hay que nombrarlos.
- **(e)** La escalera decide con «ms de GPU del último fotograma» (`ShadowPolicy.Plan(…, lastFrameGpuMs)`). Ningún ADR dice cómo mide `Game` ese tiempo ni está en las listas de «sin verificar».
- Nada de esto bloquea: D11 se declara hipótesis para SP-8. Pero SP-8 debe medir contra una tabla corregida. **U4.**

**I3. Coherencia ADR-0014 ↔ ADR-0015: cuatro piezas que 0015 usa y 0014 no ofrece o no define.** (Punto 2.)
1. **Cota inferior del coste** (0015 D6). No está en `IPathCost`. Es correcta como criterio de parada (todo coste devuelto, óptimo o de pasillo, es ≥ la cota), pero debe definirse en 0014 como función pura de los datos cargados: el mínimo teórico por milímetro tiene que contar el mejor factor de superficie de `data/` (también de mods), el máximo de Tobler y los tableros.
2. **Llegada como dato legible** (0015 D5). 0014 D10 calcula la llegada y no la guarda. Hace falta una columna de colonos/transporte (destino como (tipo, id) y paso de llegada), en el hash. `RouteRequest` lleva `NodeId To`, no la entidad de destino: la intención tiene que transportarla.
3. **Canal de las peticiones de coste.** `IPathCost.Query` se declara «pura» y a la vez devuelve `Pending` «por la cola». Encolar es escribir en la cola de colonos/transporte (estado, en el hash) desde el proceso de logística, trabajo o necesidades: una escritura entre dueños fuera de comando, el mismo problema que B1. Además la cola se ordena por (paso de entrada, **id de colono**) y una petición de coste de logística no tiene colono; y la respuesta «en un paso posterior» tiene que ser estado de alguien y decir qué pasa si la rejilla cambió entretanto. Propuesta: la petición de coste es un comando de origen Sistema a colonos/transporte, con clave de orden (paso de entrada, ordinal del tipo de solicitante, id), y la respuesta se publica con el paso de la rejilla con que se calculó.
4. **Ritmo de la selección por cota.** 0015 D6 «pide costes en ese orden» y cada respuesta llega en un paso posterior: candidato a candidato son varios pasos por demanda, durante los cuales cambian los porteadores libres. Hay que fijar cuántos se piden a la vez y cuándo caduca la comparación.
- **Orden de aprobación:** ADR-0015 declara bien la dependencia (no puede aprobarse entero antes que 0014). Ver «Orden recomendado» y **U5**.
- **Trabajo nominal (regla 2 de D12):** correcto como regla. Dos precisiones para 0014 D8: si el trabajo nominal son «las celdas del pasillo», hay que calcular el pasillo en la fase secuencial también para los aciertos de caché (coste a medir); y debe decirse cuánto cargan los duplicados de un mismo lote.

**I4. ADR-0019 ↔ ADR-0017 ↔ ADR-0018 ↔ ADR-0011.** (Punto 4.)
- **Consistentes:** las cifras de sombras (2,5 ms), cielo (1 ms) y la remisión de 0017 D11 a «lo que ADR-0019 D6 permite degradar»; el reparto de ADR-0011 (toda la lógica de luz en `Presentation`, `Game` aplica); marcas sin sombreado (0017 D9, 0018 D7, 0019 D7); `LightState` con tipos de `System.Numerics`.
- **ADR-0011 solo nombra `LightState`**, sin campos: 0019 D1 no lo contradice, lo define. Pero `IPresentationView` (ADR-0011) expone hoy `Preview`, `Camera` y `Light`, y los tres borradores le añaden `ShadowPlan`, `motion_scale` y estado del clima (0019), `ClipPlanes` y marcas por celda (0017), y listas de instancias, iconos y capas (0018). Hace falta **una sola nota posterior en ADR-0011** con la superficie ampliada, no tres.
- **Referencia rota:** 0019 D6 remite a «D8 de ADR-0017 para el patrón» de histéresis; el D8 de ADR-0017 es «Tajos de minería». El patrón no existe en ningún ADR.
- **Escalón sin lista:** 0019 D9 cita un «escalón 0: partículas a la mitad» que no está en la escalera de D6 (1 a 6).
- **Dependencias en los dos sentidos sin declarar:** 0017 cita a 0019 en D6 (color de niebla), D9 (material de marcas) y D11 (degradación), y 0018 en D6, D7 y D10, pero ninguno lo lista en «Depende de»; 0019 sí depende de los dos y además «bloquea la aprobación de ADR-0017 D11». No es un ciclo declarado, pero en la práctica **los tres se aprueban juntos**.
- **0018 dice que ADR-0014 está «sin escribir»** (Dependencias, D6, Riesgos, Revisión previa): ya existe en borrador. Y D6 espera una «etiqueta de zona conectada por sitio que publique caminos», que ADR-0014 D5 **no publica** (la conectividad es derivada e interna; lo que entrega es la huella de la isla por tramos de fila, a avisos, en el `End`). El contorno de islas debe dibujarse con esa huella publicada por avisos (ADR-0022 D4), o ADR-0014 tiene que publicar la etiqueta.
- **Diferencia con una especificación aprobada:** 0018 D2 (P4) quita las «escenas reales cerca» que apunta vegetación. Ya lo declara; va por `/propagate-design-change` si se aprueba.

**I5. Procesos nuevos sin identificador ni sitio en el orden de ADR-0002 D4.** ADR-0014 D3 añade un proceso de caminos en la fase 2 («después de `agua.publicacion` y antes de trabajo»), la invalidación y el lote de colonos/transporte; ADR-0015 D2 y D3 añaden «refrescar índices» y «resolver reservas». Ninguno tiene ID `<system>.<name>` ni aristas, y la lista dorada de 31 procesos cambia. Además ADR-0014 cita `agua.publicacion` en español: desde ADR-0026 (R10) se cita `water.publish`. Cada ADR debe traer su tabla de procesos (ID en inglés, fase, «después de», «antes de») antes de aprobarse.

### Menores (texto y propagaciones; los aplica la principal)

**M1. Texto residual de «borrador» en tres ADR aprobados** (cabecera `estado: aprobado`):
| ADR | Dónde | Dice |
|---|---|---|
| 0025 | Resumen; «Fecha de la decisión»; «Decisión del usuario»; «Pautas» («obligan cuando el ADR se apruebe») | «Sigue en borrador», «Aprobación pendiente» |
| 0026 | «Fecha de la decisión»; primera línea de «Decisión»; fila `user://partidas/` («ADR-0025 D1 (borrador…)»); «Documentos» | «El ADR sigue en borrador» |
| 0027 | «Fecha de la decisión»; «Dependencias» («ADR-0026 […] en borrador»); «Especificación que falta» («N12, abierta»); «Preguntas abiertas» encabeza con «Abierta» una pregunta cerrada | «sigue en borrador» |

Ninguno cambia una decisión. ADR-0025 y ADR-0026 **no tienen sección «Notas posteriores»**: se propone abrirla con una nota «Aprobado el 2026-12-06; las menciones a borrador del cuerpo quedan sin efecto».

**M2. ADR-0026 y ADR-0027 contra el manifiesto y entre sí.** (Punto 5.) **Sin conflictos.**
- Nombres: `Content` lee PO (`src/Content/Locale/`), `Presentation` valida y compone y es el único con la librería ICU, `Game` entrega a `TranslationServer`, `Simulation` y `ModApi` sin textos. Lo dicen igual ADR-0027 D7, `capas.md` (tabla de ensamblados) y el manifiesto («Referencias entre ensamblados», «Textos traducibles»). `Presentation` sigue sin Godot ni `Content`.
- La excepción «PO sin JSON Schema» está anotada en el manifiesto. **Falta donde ADR-0027 D9 (N10) dijo que iría:** ni `CLAUDE.md` («Datos y mods») ni `.claude/rules/data.md` la recogen, y `data.md` sigue diciendo «un test valida todos los archivos de esta carpeta contra su esquema».
- ADR-0026 R2 (valores de `data/` en inglés) frente a `data/locale/es/` y las listas de nombres propios: las dos excepciones están declaradas (ADR-0026 «Riesgos», ADR-0027 D1). Coherente.
- **El manifiesto se contradice a sí mismo:** «Librerías aprobadas» da MessageFormat por «verificada por spike» y «APIs sin verificar» sigue listando como pendientes la traducción automática con un `Translation` creado en código, los nombres en C#, `CultureInfo`, la tipografía y la ejecución de MessageFormat, que las dos notas del 2026-12-06 de ADR-0027 dan por comprobadas. Y no recoge los tres hechos nuevos de esas notas que obligan al código: `RemoveTranslation` antes de `AddTranslation`, `PropagateNotification(NotificationTranslationChanged)` tras recomponer, y `pt_BR` → `pt-BR` antes de crear el `CultureInfo`. Regenerar.
- **Roce futuro:** el test de restos de M-6 (ADR-0026) falla con literales no ASCII en `src/`, y ADR-0027 D3 fija la marca `⟦clave⟧`, que será un literal de `src/Presentation`. Hoy no hay ninguno en `src/`; la historia que lo introduzca necesita la excepción o escribirlo con escapes.
- ADR-0027 marca TR-datos-007 «solo en parte» (los textos no comparten formato ni validador) y el registro lo tiene `resuelto` sin anotación.
- `capas.md`: el diagrama de ensamblados no muestra la librería ICU en `Presentation` (la tabla sí).

**M3. ADR-0025 contra ADR-0012 y ADR-0021.** (Punto 6.) **Sin conflictos.**
- ADR-0012: respeta D7 (temporal junto al destino y renombrado), D9 y la frontera `Stream`; la nota del 2026-12-06 de ADR-0012 ya recoge `user://saves/`. La «ruta de la carpeta de datos del jugador: sin verificar» de ADR-0012 queda decidida (falta verificarla en el exportado, como dice ADR-0025).
- ADR-0021: `user://mods/` no cambia de forma, pero **cambia de sitio físico** a `%APPDATA%\The Grass\mods\`, y con él la caché de huellas de `user://`. ADR-0021 no tiene nota que lo diga (su nota del 2026-12-06 es solo de nombres). Proponer nota.
- `src/Game/project.godot` aún no activa `use_custom_user_dir`: correcto, lo hace la historia; ADR-0025 avisa de que conviene antes de que exista una instalación con datos.
- TR-opciones-002 sigue `parcial`: ADR-0025 D1 fija la carpeta del usuario pero no el nombre del archivo de ajustes.
- ADR-0025 lista «Capa: Base» con `Content`; `capas.md` y el manifiesto ya lo recogen.

**M4. `vision-general.md` desfasada:** dice «Pendientes: ADR-0014, 0015 y 0017 a 0019» sin decir que están escritos, no menciona ADR-0025 a 0027 y SP-8 no tiene los 22 puntos de medida que le piden ADR-0017 (7), ADR-0018 (7) y ADR-0019 (8).

**M5. Épicas con «ADR-0014/0015/0017/0018 sin escribir»:** `ciclo-de-vida`, `entidades`, `estado-de-la-partida`, `geometria-compartida`, `publicacion-a-la-vista`, `recursos-y-materiales` e historias `ciclo-de-vida` 018 a 021 y `recursos-y-materiales` 013. Ahora están escritos y en borrador.

## Conflictos entre ADRs

### Conflicto 1: ADR-0015 D3 frente a ADR-0003 D6 (y `recursos-y-materiales`, regla 14)
Tipo: patrones distintos para la misma comunicación · Detalle y opciones en **B1** y **U1**. Bloquea la aprobación de ADR-0015 D3 tal como está; no afecta a D1, D2, D4, D5, D7, D8 ni D9.

### Conflicto 2: ADR-0014 D8 y ADR-0015 D9 frente a ADR-0002 P9
Tipo: presupuestos que superan el total · **I1**, **U3**.

### Conflicto 3: ADR-0017 D11 y ADR-0019 D9 frente a ADR-0001 D14, ADR-0013 y lo medido en SP-7b
Tipo: presupuestos que superan el total · **I2**, **U4**. Entre borradores y con cifras provisionales.

### Conflicto 4: ADR-0014 D7 y D11 frente a su propia D12 y a ADR-0012 (continuidad tras cargar)
Tipo: supuestos de determinismo incompatibles · **B2**, **U2**.

### Sin conflicto (comprobado)
- **Dueños del estado:** ADR-0014 D1 (caminos: rejilla de rutas, tableros, conectividad; colonos/transporte: búsqueda, caché, campos, cola, ruta) coincide con las filas de `capas.md`. ADR-0015 pone cada tabla de reservas en su dueño. La marca de llegada la escribe su dueño.
- **Derivado fuera del hash, estado dentro:** los dos ADR siguen ADR-0002 D11, ADR-0006 y ADR-0012 (rejilla de rutas, conectividad, caché, índices: derivados con test «reconstruido = incremental»; cola, ruta en curso, reservas, demandas en asignación, rejilla de paseo: estado). Salvo B2.
- **Unidad espacial:** sector de rutas = trozo de índices = trozo de 16 × 16 de ADR-0008. El bloque de instancias de 64 m (ADR-0018) es múltiplo.
- **Hilos:** lote de rutas en bloques de tamaño fijo (ADR-0002 D6); procesos de ADR-0015 en serie. `Presentation` no añade hilos.
- **ADR-0025, 0026 y 0027 entre sí y con el manifiesto:** M2 y M3.
- **Terrain3D:** el manifiesto dice bien que «no tiene ADR que lo apruebe (pendiente A-0017)»; ADR-0017 D1 recuerda que es dependencia nueva y la aprueba el usuario con el ADR.

## Orden de dependencias
Aristas nuevas («A depende de B»), de las tablas «Dependencias entre ADRs». Las de 0001 a 0013 son las del informe del 2026-12-02.
- 0014 → 0002, 0003, 0004, 0006, 0007, 0008, 0010, 0012, 0016, 0026
- 0015 → 0002, 0003, 0004, 0006, 0008, 0012, 0016, **0014 (borrador)**
- 0016 → 0002, 0003, 0004, 0006, 0007, 0008, 0010, 0011
- 0017 → 0001, 0008, 0010, 0011, 0016, 0020
- 0018 → 0010, 0011, **0017 (borrador)**, 0021, 0022; **0014 (borrador)** solo para el contorno de islas
- 0019 → 0010, 0011, **0017 (borrador)**, **0018 (borrador)**, 0022, 0023
- 0020 → 0001, 0002, 0003, 0004, 0006, 0008, 0012, 0013, 0016
- 0021 → 0002, 0003, 0004, 0005, 0007, 0010, 0011, 0012, 0022
- 0022 → no leída esta vez (línea larga); D4 y D5 esperan a 0014 para implementarse
- 0023 → 0001, 0002, 0004, 0005, 0006, 0008, 0010, 0012, 0013
- 0024 → 0001, 0002, 0003, 0005, 0009, 0010, 0021
- 0025 → 0007, 0011, 0012, 0021
- 0026 → 0002, 0003, 0005, 0007, 0021
- 0027 → 0007, 0011, 0012, 0021, 0022, 0026

- **Dependencias desconocidas:** ninguna tabla dice DESCONOCIDO. La de ADR-0022 queda ❓ en este informe por no haberse leído.
- **Ciclos declarados:** ninguno. **Referencias cruzadas sin declarar:** 0017 → 0019 y 0018 → 0019 (I4).
- **Dependencias no aprobadas:** 0015 → 0014; 0018 → 0017 (y 0014); 0019 → 0017 y 0018. Todas entre borradores.
- **Orden de implementación** de lo nuevo: 0026 (hecho) → 0027 (en curso) y 0025 (historia 009) → 0015 D1 a D4 → 0014 → 0015 D5 y D6 → 0017 → 0018 → 0019.

## Premisas
Ninguna violada por los ocho ADR.
- **Godot en `Simulation` o `ModApi`:** no. ADR-0014 y 0015 son solo `Simulation`. En 0017 a 0019, `Presentation` usa `float` y `System.Numerics`, permitidos allí.
- **Valores de diseño fuera de `data/`:** no. Los topes y radios van a `data/` o a datos de presentación; las constantes en código se declaran técnicas. Dos a vigilar: los coeficientes de Tobler «constantes universales» (0014 D2; los da la especificación) y la relación lejano/cercano (0017 D6).
- **Escritura de estado sin comandos:** B1 (reservas) e I3.3 (peticiones de coste). Son el único punto de premisa en discusión y están en borradores.
- **Mods con acceso a lo interno:** no; los ocho dicen «nada es `ModApi`».
- **Agua solo cerca de la cámara:** no. ADR-0019 D9 ancla a la cámara las **partículas** de lluvia, no la lluvia simulada.
- **Carpetas y dependencias nuevas:** `src/Content/Saves/`, `src/Content/Locale/`, `src/Presentation/Text/` y MessageFormat, autorizadas por el usuario. Pendientes de autorización con su ADR: Terrain3D (0017 D1), el espacio de nombres `Simulation.Routing` (0014 D1, P17), `TheGrass.Simulation.Indexing` (0015) y la carpeta del catálogo de aspectos en `data/` (0018 D9).

## Motor y C#
Sin contraste nuevo con Context7 en esta sesión: la columna «Fuente» es la verificación que declara cada ADR.

| # | ADR | Hallazgo | Fuente |
|---|---|---|---|
| G1 | 0017, 0018, 0019 | Los tres piden SP-8 antes de aprobarse y entre los tres suman 22 puntos de medida. Sin SP-8, toda cifra de render es hipótesis: **NOT ASSESSED** para sus presupuestos | Los propios ADR |
| G2 | 0017 D1, D7 | La pieza de más riesgo es que el sombreador de Terrain3D lea una textura propia (campo de distancias de caminos) y que `UpdateMaps(.., false)` actualice la pantalla. Si falla, cambia D7 entero (malla con borde). Debe ser lo primero que mida SP-8 | Sin verificar (ADR-0017) |
| G3 | 0017 D2 | Terrain3D 1.1.0 «con enlaces de C#»: el informe del 2026-12-02 (M4) decía que desde C# se usa por `Call` con `Variant`. El spike midió 4 trozos ≈ 1,75 ms; el tope de 4 trozos por fotograma depende de ese cruce. Confirmar en SP-8 qué enlaces son | Spike del terreno; sin verificar |
| G4 | 0017 D3 | Subida de trozos y generación de teselas en el hilo principal, con tope por número: correcto según la lente (medido y acotado). A 50x una terraformación grande llega en varios fotogramas; el criterio 2 lo acota a 2 s | ADR-0017 |
| G5 | 0018 D1 | `MultiMesh` por bloque con rango de visibilidad y `RenderingServer` directo: es lo que pide la lente. Sin verificar: subir el búfer entero desde C# sin copias y el recorte de un lote con `custom_aabb` | Context7 (ADR-0018); resto sin verificar |
| G6 | 0019 D5, D6 | No se ha encontrado API para reutilizar sombras con el sol quieto: el coste se paga también en pausa y en luz fija. La medida de ms de GPU que necesita `ShadowPolicy` no tiene API citada | Sin verificar |
| G7 | 0014 D6, D8 | Sin antipatrones: buscador por hilo, páginas de 16 × 16, sin `Dictionary` recorrido, sin `float`. Riesgo de memoria: 7–13 MB por buscador × hilos (24 hilos ≈ 300 MB), fuera de los 256 MB del criterio 8 si los buscadores cuentan | SP-6 |
| G8 | 0014 D11 | «Si no ha terminado, la simulación lo espera»: bloqueo del hilo de simulación por un hilo de trabajo, sin cota. Es el patrón del agua, pero el agua tiene R = 8 medido; aquí `flow_field_delay_steps` está sin medir | Sin medir |
| G9 | 0015 D9 | 0 bytes gestionados por paso con búferes por proceso: correcto. La caché de idoneidad compara `double` «tal como sale»: válido solo si F1 usa `DetMath` (ADR-0004); decirlo en la pauta | ADR-0004 |
| G10 | 0025 D3 | `File.Move(overwrite)` en Windows y `Flush(flushToDisk: true)`: sin verificar, y el volcado de 135–460 MB dentro de la parada del modo congelado, sin medir. Es la única plataforma que se comprueba | Sin verificar (ADR-0025) |
| G11 | 0027 | Las dos notas del 2026-12-06 cierran por ejecución casi todo lo «sin verificar». Quedan: uso desde varios hilos, coste de `PropagateNotification` con una interfaz grande y la jerarquía de excepciones | Spikes `traduccion-motor` e `icu-messageformat` |

Presupuestos: sigue **sin presupuesto aprobado del fotograma completo, de memoria total ni de GPU** (TR-render-003). Memoria de CPU sumada de lo nuevo a 4 km, sin dueño de la suma: rutas ≈ 96 MB más buscadores; Terrain3D sin medir a 2 m; instancias 6,4–64 MB; atlas de sombras 32 MB; teselas de camino ≈ 26 MB.

## Avisos hacia las especificaciones
| Especificación | Supone | Realidad (ADR) | Acción |
|---|---|---|---|
| `recursos-y-materiales`, regla 14, casos de reservas y CA-16 | Reservas por comando, en el orden de la cola | ADR-0015 D3 (P3b): lote por prioridad | **U1.** Con la recomendada no cambia nada; con (b), `/propagate-design-change` y reescribir la historia 008 |
| `colonos/transporte`, regla 3 | «Ruta de menor tiempo» | ADR-0014 D6: casi óptima (mediana ≤ 5 %, máximo ≤ 15 %) | `/propagate-design-change` al aprobar P2 |
| `colonos/transporte`, regla 15 | Un tope, `rutas_max_por_paso` | ADR-0014 D8: dos topes | `/propagate-design-change` al aprobar P7 |
| `logistica/transporte`, regla 7 | «Menor coste de camino» | ADR-0015 D6 compara costes óptimos (campo) con casi óptimos (pasillo) | Va con la tolerancia anterior |
| `ecologia/vegetacion`, presupuesto visual | Escenas reales cerca | ADR-0018 D2 (P4): todo en lotes | `/propagate-design-change` al aprobar P4 |
| `colonos/trabajo` | Aforo y capacidad «al leerse» | ADR-0015 D5 afirma que nada decide con la capacidad a media franja; no lo comprobó regla por regla, y esta revisión tampoco | Comprobar antes de aprobar D5 (**NOT ASSESSED**) |
| `logistica/caminos` y `construccion/obras` | Prioridad entre obras, sin fijar (TR-cam-006) | ADR-0015 la deja a esas especificaciones | Fijarla al decidir U1 |

## Cobertura de los documentos de arquitectura
- **`capas.md`:** al día con ADR-0025 a 0027. Falta la librería ICU en el diagrama de ensamblados. Las filas de caminos y de colonos/transporte ya reparten como ADR-0014 D1. No contrastado con `mapa-de-sistemas.md` (**NOT ASSESSED**).
- **`rendimiento.md`:** no recoge ninguna cifra de los cinco borradores (correcto mientras no se aprueben), ni las de SP-6 (mismo desfase que señala ADR-0014 en «Propagaciones»).
- **`vision-general.md`:** M4.
- **Manifiesto 2026-12-06c:** correcto en no llevar reglas de 0014, 0015 y 0017 a 0019. Incoherencia interna sobre ADR-0027 (M2).
- **Arquitectura huérfana:** ninguna nueva. `interfaz/idioma-y-textos` ya existe como especificación.

## Cambios propuestos en el registro TR
El registro está en borrador; los aplica la principal.
| TR | Cambio |
|---|---|
| avisos-007 | `activo` → `resuelto` (ADR-0027 D4 y D6) |
| datos-007 | Anotar: los textos van en PO con validador propio (ADR-0027 D9, excepción N10) |
| guardado-009, guardado-011, agua-022, recur-006 | Anotar «se cierra en su historia, sin ADR» (como suelo-002, 004 y 007) |
| opciones-002 | Anotar: carpeta de usuario fijada por ADR-0025 D1; falta el nombre del archivo de ajustes |
| **Nuevo: TR-render-004** `[PREGUNTA: aplicada la recomendada — alta con el siguiente número libre de `render`]` | Render de los colonos: 500 vivos con margen ×2, animación, niveles por distancia, sombras, altura sobre tablero (bit `OnDeck`). Sin ADR; candidato a una decisión añadida a ADR-0018 antes de aprobarlo |
| cam-001 a 003, ctrans-001 a 003, ocio-002 | Quitar «decide ADR-0014/0015»: los cubre ADR-0014 (borrador) |
| Cabecera | La cuenta sigue en 219 / 18 / 60; con avisos-007 pasa a 220 / 18 / 59 |

Requisitos muertos: ninguno detectado. Barrido de requisitos nuevos en las especificaciones: no hecho.

## Verdict: CONCERNS

- **Por la regla de la skill:** 53 TR dependen de ADR en borrador, hay dependencias entre borradores y cuatro conflictos, ninguno entre dos ADR aprobados. Los 6 huecos son de historia o están fuera del MVP; ninguno de la Base ni del Núcleo pide un ADR que no exista. Por eso no es FAIL, como sí lo fue el del 2026-12-02.
- **Por ADR:**

| ADR | Veredicto | Motivo |
|---|---|---|
| 0014 | **CONCERNS** | B2 (invalidación por cambios de coste), I1, I3, I5; D7, D8 y D11 sin medir |
| 0015 | **FAIL en D3 (P3b)**; CONCERNS en el resto | B1; I1; presupuesto sin medir; depende de 0014 en D5 (llegada) y D6 |
| 0017 | **NOT ASSESSED** en cifras; CONCERNS en diseño | SP-8 sin hacer; I2 |
| 0018 | **NOT ASSESSED** en cifras; CONCERNS en diseño | SP-8; contorno de islas (I4); colonos sin decidir |
| 0019 | **NOT ASSESSED** en cifras; CONCERNS en diseño | SP-8; I2 (tormenta), I4 |
| 0025 | **PASS** | Solo texto residual (M1) y nota en ADR-0021 (M3) |
| 0026 | **PASS** | Solo texto residual (M1) |
| 0027 | **PASS** | Texto residual (M1); anotar la excepción de PO donde dijo N10 (M2) |

Los tres ADR aprobados sin revisión quedan revisados: **no hay que reabrir ninguno**.

## Decisiones que necesita el usuario
La primera opción de cada una es la recomendada.

**U1. Reservas entre sistemas (ADR-0015 D3, P3b).**
- **(a) Recomendada: por comando, como dice la especificación aprobada.** El sistema consumidor emite sus comandos de reserva en orden de prioridad (su secuencia de emisión es la clave); recursos los aplica en la fase 1 del paso siguiente. La prioridad entre obras la fija la especificación de obras como orden de emisión. No toca `recursos-y-materiales`, CA-16, ADR-0003 ni la historia 008. Límite: entre **sistemas** emisores distintos manda el orden fijo de emisores de ADR-0003, no una prioridad de diseño.
- (b) Lote publicado, como propone ADR-0015. Exige: `/propagate-design-change` en `recursos-y-materiales` (regla 14, casos límite, CA-16), nota posterior en ADR-0003 (D6) que admita el patrón, reescribir la historia 008, que los comandos de reserva de mods y de necesidades entren en el mismo lote, y que la petición con su antigüedad sea estado del consumidor.
- (c) Comando que solo anota la petición y lote del dueño en la fase 2. Respeta ADR-0003 y da prioridad entre sistemas; cuesta un paso más y también cambia la regla 14.

**U2. Invalidación de caché y campos (ADR-0014 D7 y D11).**
- **(a) Recomendada: vaciar la caché y devolver a pendiente los campos de la ventana con cualquier cambio de la rejilla de rutas, también de coste y en el cierre del día; campo construido desde una copia de la ventana.** Correcto por construcción; coste a medir en SP-6b.
- (b) Mantener la invalidación solo por transitabilidad y meter en el hash y en el guardado el paso de construcción de cada entrada, reconstruyendo al cargar con la rejilla de aquel paso: exige guardar rejillas pasadas. No viable.
- (c) Aplazar todos los cambios de coste al cierre del día (también banda de agua y caminos terminados): cambia `logistica/caminos` y deja colonos andando a la velocidad vieja sobre un vado crecido.

**U3. Reparto de los 4 ms del paso (ADR-0002 P9).**
- **(a) Recomendada: no fijar el reparto todavía; SP-6b mide rutas, índices y asignación juntos, en el equipo de referencia, y entonces se decide.** Mientras, queda escrito como provisional 2 ms (rutas) + 1 ms (índices y asignación) + 1 ms (resto y mods), y los «pasos de frontera» (turno, franja, crecida general) se tratan como el cierre del día: tope propio, con número máximo por día, anotado en `rendimiento.md` con nota posterior en ADR-0002.
- (b) Fijar ya 2 + 1 + 1 y exigir a ADR-0015 ≤ 2 ms en pasos de recuento (5 → 4,4 ms: sigue sin caber del todo).
- (c) Subir P9 a 6 ms: a 50x deja 2,3 ms de margen por paso.

**U4. Tabla del fotograma (ADR-0017 D11).**
- **(a) Recomendada: corregir la tabla antes de SP-8** con: agua 5,6 ms a 50x (agua + humedad), fila propia de clima (1 ms), filas de CPU de simulación (0,5 ms) y captura (0,5 ms), y una columna «tormenta» que diga qué degradan terreno e instancias además de las sombras. Sigue siendo hipótesis; SP-8 mide contra ella.
- (b) Dejarla como está y que SP-8 la rehaga entera.

**U5. Orden de aprobación de ADR-0014 y ADR-0015 (P11 de ADR-0015).**
- **(a) Recomendada: partir ADR-0015.** Aprobar ya D1, D2, D3 (con U1 resuelta), D4, D5 sin la marca de llegada, D7, D8 y D9; dejar D6 y la llegada de D5 para después de ADR-0014. Desbloquea `entidades` 011 y deja de ser el bloqueo de ADR de `ciclo-de-vida` 018 a 021 y `recursos-y-materiales` 013.
- (b) Orden estricto: SP-6b → ADR-0014 → ADR-0015 entero. Más limpio; las seis historias esperan a la medida de rutas.

**U6. SP-6b (segunda iteración del spike de rutas) antes de aprobar ADR-0014.**
- **(a) Recomendada: hacerla**, con lista cerrada: criterios 3 a 6 de ADR-0014 con la invalidación de U2, tope por trabajo nominal, pasillo mejorado, campos con retraso fijo, y la carga de ADR-0015 D5 y D6 (cobertura por clases y peticiones de coste) en la misma jornada, en el equipo de referencia.
- (b) Aprobar ADR-0014 a condición y medir en la primera historia (lo que recomienda el propio ADR): riesgo de rehacer D7, D8 o D11 con código hecho.

**U7. SP-8 antes de aprobar ADR-0017, 0018 y 0019.** Los tres lo recomiendan y esta revisión coincide: **(a) hacer SP-8 primero**, empezando por G2 (sombreador de Terrain3D con textura propia y actualización visual) / (b) aprobar y medir en la primera historia.

**U8. Render de los colonos.** **(a) Recomendada: alta de TR-render-004 y una decisión nueva en ADR-0018 antes de aprobarlo** / (b) ADR aparte tras SP-8.

## Notas posteriores propuestas (no aplicadas)
| Documento | Nota |
|---|---|
| ADR-0025, ADR-0026 | Abrir «Notas posteriores»: aprobado el 2026-12-06; las menciones a borrador quedan sin efecto |
| ADR-0027 | Tercera nota: lo mismo; N12 cerrada también en «Especificación que falta»; `⟦clave⟧` y el test de restos de ADR-0026 |
| ADR-0021 | `user://mods/` y la caché de huellas pasan físicamente a `%APPDATA%\The Grass\` (ADR-0025 D1) |
| ADR-0011 | Superficie ampliada de `IPresentationView` (una nota para 0017, 0018 y 0019), al aprobarlos |
| ADR-0003 y ADR-0002 | Solo si U1 = (b): patrón «petición publicada» y sus límites. Con U3 (a): tope propio de los pasos de frontera |
| ADR-0014 (borrador; lo corrige quien lo reclame) | B2; I3.1 a I3.3; tabla de procesos (I5); `water.publish`; canal de las peticiones de coste; snapshot del campo; quitar «permite ADR-0017 (dibujo del colono)» o remitirlo a TR-render-004 |
| ADR-0015 (borrador) | D3 según U1; tabla de procesos (I5); ritmo de la selección por cota (I3.4); pauta de `DetMath` para la idoneidad (G9) |
| ADR-0017 (borrador) | D11 según U4; «Depende de» con ADR-0019 |
| ADR-0018 (borrador) | ADR-0014 ya escrito; contorno de islas con la huella de ADR-0022 D4; colonos (U8); «Depende de» con ADR-0019 |
| ADR-0019 (borrador) | Referencia a «D8 de ADR-0017»; «escalón 0»; cómo se mide el ms de GPU; D9 dentro de la tabla de D11 |
| `CLAUDE.md` o `.claude/rules/data.md` | Excepción de los PO (ADR-0027 N10); requiere aprobación |

## Orden de aprobación recomendado
1. **Ya, sin spike:** notas de M1 a M3 y regenerar el manifiesto (ADR-0025, 0026 y 0027 no se reabren).
2. **ADR-0015, parte independiente** (U5 a), tras decidir U1 y añadir su tabla de procesos → desbloquea `entidades` 011; quita el bloqueo de ADR a `ciclo-de-vida` 018 a 021 (siguen esperando a vegetación y zonas) y a `recursos-y-materiales` 013 (sigue esperando a rejilla y agua).
3. **SP-6b → ADR-0014** con B2, I3 e I5 corregidos → desbloquea las primitivas del paso (`geometria-compartida`), el contenido de las rutas publicadas (`publicacion-a-la-vista`), la colocación de fundadores (`estado-de-la-partida`), ADR-0022 D4 y D5, y toda la épica de rutas y movimiento.
4. **ADR-0015, D6 y llegada de D5** → trabajo, logística y necesidades (asignación).
5. **SP-8 → ADR-0017 → ADR-0018 → ADR-0019**, aprobados en la misma tanda → tope de subidas (`publicacion-a-la-vista`), dibujo del fantasma y de caminos (`geometria-compartida`), aspecto de montones (`recursos-y-materiales`) y la primera épica de Presentación con terreno. ADR-0019 no tiene historias esperándolo; `LightCycleModel` en `Presentation` puede empezar antes porque no depende del motor.

## Siguiente paso
- Decidir U1 y U5: son las que desbloquean historias sin esperar a ningún spike.
- Lanzar SP-6b y SP-8 (los dos piden permiso del usuario).
- `/create-control-manifest actualizar` tras las notas.
- Repetir `/architecture-review` en modo `consistencia` cuando ADR-0014 y ADR-0015 estén corregidos, y en modo `full` tras SP-8.
- `/gate-check` de arquitectura a producción: todavía no (Núcleo de colonia y Presentación dependen de borradores).

## Huellas
`git hash-object`, primeros 10 caracteres, tomadas al escribir. `HEAD` = cfdde17.

| Archivo | Huella |
|---|---|
| adr-0014 | c02f1a0d4e |
| adr-0015 | 5b11c8c830 |
| adr-0017 | 0d0dce4cc7 |
| adr-0018 | b65b9eeb7a |
| adr-0019 | 0a61b2e008 |
| adr-0025 | 30d75bcc41 |
| adr-0026 | 46b608f09f |
| adr-0027 | fdcee5b01c |
| adr-0002 | 02524df420 |
| adr-0003 | 31eff8e5a8 |
| adr-0011 | 27442da876 |
| adr-0012 | 3ab1185717 |
| adr-0021 | 703a00a96f |
| requisitos-tecnicos.md | b5c71becef |
| vision-general.md | 250a4a189b |
| capas.md | 0cdb43eab4 |
| rendimiento.md | 6e9409dd41 |
| manifiesto-de-control.md | 1d28491671 |
| skill `SKILL.md` | 3d303add07 |
| skill `references/lente-motor.md` | 1b1e54288a |

Los demás ADR y las especificaciones no llevan huella: se leyeron por secciones o por búsqueda.

## Preguntas abiertas
1. [PREGUNTA: aplicada la recomendada — por comando] U1, reservas entre sistemas.
2. [PREGUNTA: aplicada la recomendada — invalidar con cualquier cambio de la rejilla de rutas] U2.
3. [PREGUNTA: aplicada la recomendada — reparto provisional y decisión tras SP-6b] U3.
4. [PREGUNTA: aplicada la recomendada — corregir la tabla antes de SP-8] U4.
5. [PREGUNTA: aplicada la recomendada — partir ADR-0015] U5.
6. [PREGUNTA: aplicada la recomendada — hacer SP-6b] U6.
7. [PREGUNTA: aplicada la recomendada — SP-8 antes de aprobar] U7.
8. [PREGUNTA: aplicada la recomendada — alta de TR-render-004 y decisión en ADR-0018] U8.
