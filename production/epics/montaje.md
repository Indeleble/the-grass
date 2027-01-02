# Épica: Montaje de la partida
> **Capa**: Base · **Estado**: Lista · **Historias**: 67 filas (46 hechas, 6 listas, 9 bloqueadas y 6 partidas; contadas en la tabla el 2027-01-02, tras partir la 049) · **Manifiesto**: 2026-12-12b · **Orden**: [PREGUNTA: aplicada la recomendada: la pone la principal al indexar]
> **Especificación**: transversal; `partida/tiempo` (regla 6), `colonos/ciclo-de-vida`, `colonos/necesidades`, `produccion/recursos-y-materiales` y `partida/guardado` (aprobadas) · **Módulo**: raíz de composición (`TheGrass.Simulation.Session`, carpeta `src/Simulation/Session/`, autorizada en ADR-0029 D1) y lista del juego base (`TheGrass.Content`)

## Visión general
Una sola raíz en `Simulation` que recibe el contenido ya cargado y devuelve el mundo montado, y una sola lista del juego base en `Content`. SimCli, `Game` y los tests de integración la usan; ninguno construye colas, registros, pasos o mundos por su cuenta. Incluye lo que hoy impide montar (códecs, procesos que faltan, varios suscriptores de muertes y nacimientos, puertos neutros, franjas en `data/`, hilos) y lo que la revisión del cableado deja sin dueño (registro de órdenes guardado, auditoría de conservación, primera línea base del soak).

Fuera de esta épica: los sistemas que aún no tienen código (trabajo, transporte, logística, clima, atributos); cada uno sustituye su neutro en la raíz con su épica. El paso `fundadores` (A6, TD-325) es de ADR-0024 y espera a que fuentes, agua y movimiento sean reales (ADR-0029 D7).

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0029 | Raíz de composición: D1–D10 | aprobado |
| ADR-0002 D2, D4, D5, D7 | Fases, orden de procesos (error ante identificador inexistente), ejecutores, hash | aprobado |
| ADR-0003 D5, D11, P13 | Registro de órdenes; códecs escritos a mano | aprobado |
| ADR-0005 | Azar con semilla y propósitos | aprobado |
| ADR-0007 punto 11 | Presentación lee simulación para validar, nunca al revés | aprobado |
| ADR-0010 | Publicación en orden ordinal | aprobado |
| ADR-0012 D2, D4, D9, D13, P7 | Guardado en frontera; secciones fuera del hash (`command-log`); el registro de órdenes entero | aprobado |
| ADR-0021 D2, D12 | Un anfitrión de mods; MVP sin mods | aprobado |
| ADR-0024 D1–D5 | Creación de la partida por pasos sobre un mundo nuevo | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-tiempo-006 | Quién ejecuta los pasos y la pausa | ✅ ADR-0029 D1, D9 |
| TR-partida-002 | Creación como operación determinista en `Simulation` | ✅ ADR-0029 D2, ADR-0024 |
| TR-ciclo-005 | Orden diario trabajo → atributos → ciclo de vida → necesidades | ✅ ADR-0029 D4, D5 |
| TR-nec-004, TR-datos-003 | Validación cruzada horario–franjas | ✅ ADR-0029 D8 |
| TR-mods-002, TR-mods-005 | Mods solo por comandos; fallo aislado | ✅ ADR-0029 D6 |
| TR-guardado-002 | Guardar en frontera con el mismo hash al cargar | ✅ ADR-0029 D3, D9; ADR-0012 |

## Historias
| # | Historia | Tipo | Estado | Sesión | Depende de |
|---|---|---|---|---|---|
| 001 | [Códecs de ciclo de vida y necesidades](../stories/montaje/historia-001-codecs-de-ciclo-de-vida-y-necesidades.md) | Lógica | Hecha | normal | — |
| 002 | [Códecs de recursos, reservas y transferencias](../stories/montaje/historia-002-codecs-de-recursos-reservas-y-transferencias.md) | Lógica | Hecha | normal | — |
| 003 | [Franjas horarias en `data/` y su validador](../stories/montaje/historia-003-franjas-horarias-en-datos.md) | Datos | Hecha | **admin** (SimCli) | — |
| 004 | [Lista única del juego base](../stories/montaje/historia-004-lista-unica-del-juego-base.md) | Integración | Hecha | **admin** (SimCli) | 003 |
| 005 | [Operación «entre pasos» en los ejecutores](../stories/montaje/historia-005-operacion-entre-pasos.md) | Lógica | Hecha | normal | — |
| 006 | [Muertes y nacimientos a varios suscriptores](../stories/montaje/historia-006-muertes-y-nacimientos-a-varios-suscriptores.md) | Lógica | Hecha | normal | — |
| 007 | [`lifecycle.daily` como proceso](../stories/montaje/historia-007-paso-diario-del-ciclo-de-vida.md) | Lógica | Hecha | normal | 006 |
| 008a | [`needs.step` como proceso](../stories/montaje/historia-008a-proceso-de-necesidades.md) | Lógica | Hecha | normal | 006 |
| 008b | [`needs.shelter` y cambio de jornada como proceso](../stories/montaje/historia-008b-refugio-y-cambio-de-jornada.md) | Lógica | Hecha | normal | 007 |
| 009 | [Puertos neutros y procesos neutros](../stories/montaje/historia-009-puertos-y-procesos-neutros.md) | Lógica | Hecha | normal | — |
| 021 | [La forma de los comandos de recursos valida el contenido](../stories/montaje/historia-021-forma-de-los-comandos-contra-el-contenido.md) | Lógica | Hecha | normal | 002 |
| 010a | [La raíz](../stories/montaje/historia-010a-la-raiz.md) | Integración | Hecha | normal | 001, 002, 006, 007, 008a, 008b, 009, 016, 021 |
| 010b | [SimCli monta con la raíz](../stories/montaje/historia-010b-simcli-monta-con-la-raiz.md) | Integración | Hecha | **admin** (SimCli) | 004, 010a, 023 |
| 011 | [Cargar por la raíz](../stories/montaje/historia-011-crear-y-cargar-por-la-raiz.md) | Integración | Hecha | normal | 005, 010a, 024, 025, 026 |
| 011b | [Crear por la raíz: entrega, registro de órdenes y auditoría](../stories/montaje/historia-011b-crear-por-la-raiz.md) | Integración | **Bloqueada** (023) | normal | 005, 010a, 011, 015, 023 |
| 012 | [Puente necesidades–recursos](../stories/montaje/historia-012-puente-necesidades-recursos.md) | Integración | **Bloqueada** (ADR propio sin escribir) | normal | ADR del puente; 008a, 010a |
| 013 | [`Game` monta con el ejecutor con hilo](../stories/montaje/historia-013-game-monta-con-hilo.md) | Integración/Visual | Hecha | normal | 004, 005, 010a, 010b, 023 |
| 014 | [Retirar `SubscriberPhase`](../stories/montaje/historia-014-retirar-subscriberphase.md) | Refactor | Lista | normal | 010a |
| 015 | [Registro de órdenes en el guardado](../stories/montaje/historia-015-registro-de-ordenes-en-el-guardado.md) | Lógica | Lista | normal | 001, 002, 005 |
| 016 | [Auditoría de conservación en la partida](../stories/montaje/historia-016-auditoria-de-conservacion.md) | Lógica | Hecha | normal | — |
| 017 | [Primera línea base del soak](../stories/montaje/historia-017-primera-linea-base-del-soak.md) | Integración | Hecha | normal | 010b, 011 |
| 018 | [El agua en la raíz](../stories/montaje/historia-018-agua-en-la-raiz.md) | Integración | Hecha | normal | 004, 010a; hidrologia 008, 011, 012, 014, 015, 016; render 021 |
| 019 | [Los caminos en la raíz](../stories/montaje/historia-019-caminos-en-la-raiz.md) (partida en 019p, 019a, 019b y 019c) | — | Partida | — | — |
| 019p | [Los parámetros de caminos, visibles para la raíz](../stories/montaje/historia-019p-parametros-de-caminos-visibles-para-la-raiz.md) | Refactor | Hecha | normal | — |
| 019a | [La red de caminos y sus comandos en la raíz](../stories/montaje/historia-019a-red-y-comandos-de-caminos-en-la-raiz.md) (partida en 019a-1 y 019a-2) | — | Partida | — | — |
| 019a-1 | [La red de caminos y sus reglas en la raíz](../stories/montaje/historia-019a-1-red-de-caminos-en-la-raiz.md) | Integración | Hecha | normal | 019p, 020a, 032; caminos 021a |
| 019a-2 | [Los comandos de caminos y sus huellas en la raíz](../stories/montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) | Integración | Hecha | normal | 019a-1, 020b; terraformación 041 |
| 019b | [La obra de un camino llega a construido](../stories/montaje/historia-019b-obra-de-caminos-hasta-construido.md) | Integración | Hecha | normal | 019a-2, 033 |
| 019c | [Uso, barro, rejilla de rutas, agua de sitio y rescate](../stories/montaje/historia-019c-uso-barro-rejilla-y-rescate-en-la-raiz.md) (partida en 019c-1 y 019c-2; la 019c-1, a su vez, en 019c-1a y 019c-1b) | — | Partida | — | — |
| 019c-1 | [Uso, barro, agua de sitio y rejilla de rutas en la raíz](../stories/montaje/historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md) (partida en 019c-1a y 019c-1b el 2026-12-18) | — | Partida | — | — |
| 019c-1a | [El uso y el barro del suelo, en la raíz](../stories/montaje/historia-019c-1a-uso-y-barro-en-la-raiz.md) | Integración | Lista | normal | caminos 021b; 019a-2 |
| 019c-1b | [Agua de sitio, rejilla y cierre del día de los caminos, en la raíz](../stories/montaje/historia-019c-1b-agua-de-sitio-rejilla-y-dia-en-la-raiz.md) | Integración | Bloqueada (019c-1a, 019b, 035) | normal | 019c-1a; 019b; 035 |
| 019c-2 | [El rescate de caminos en la raíz](../stories/montaje/historia-019c-2-rescate-en-la-raiz.md) | Integración | Bloqueada (019c-1b; caminos 020 Lista) | normal | 019c-1b; caminos 020 |
| 020 | [La terraformación en la raíz](../stories/montaje/historia-020-terraformacion-en-la-raiz.md) (partida en 020a y 020b) | — | Partida | — | — |
| 020a | [Adaptadores de los puertos de terraformación](../stories/montaje/historia-020a-adaptadores-de-terraformacion.md) | Integración | Hecha | normal | 010a, 018 |
| 020b | [La terraformación montada en la raíz](../stories/montaje/historia-020b-terraformacion-montada.md) | Integración | Hecha | normal | 020a; terraformación 022a, 022b, 040 |
| 022 | [El valle a partir del contenido](../stories/montaje/historia-022-valle-desde-el-contenido.md) | Integración | Hecha | normal | 004, 010a; terraformación 001 |
| 023 | [Crear una partida: el orquestador sobre la raíz](../stories/montaje/historia-023-creacion-por-el-orquestador-y-la-raiz.md) | Integración | Hecha | normal | 010a, 022; estado-de-la-partida 002, 004 |
| 024 | [La raíz admite cargar](../stories/montaje/historia-024-raiz-apta-para-cargar.md) | Integración | Hecha | **admin** | 010a |
| 025 | [Neutros de salud y suministro](../stories/montaje/historia-025-neutros-de-salud-y-suministro.md) | Integración | Hecha | **admin** (ADR) | 010a, 024 |
| 026 | [Privación en el cierre del día](../stories/montaje/historia-026-muerte-por-privacion-en-el-cierre-del-dia.md) | Lógica | Hecha | **admin** | 025 |
| 027 | [La carga compara los mods y los lados del mapa con la cabecera](../stories/montaje/historia-027-la-carga-compara-mods-y-lados.md) | Integración | Hecha | — | — |
| 028 | [Al cargar mandan el paso del mundo y el calendario guardados](../stories/montaje/historia-028-mandan-el-paso-y-el-calendario-guardados.md) | Integración | Hecha | — | — |
| 029 | [Parámetros del solver de agua](../stories/montaje/historia-029-parametros-del-solver-de-agua.md) | Datos | Hecha | normal | — |
| 030 | [Celdas del río en el terreno inicial](../stories/montaje/historia-030-celdas-del-rio-en-el-terreno-inicial.md) | Integración | Hecha | normal | — |
| 031a | [Las reglas y los obstáculos de la pasarela en la raíz](../stories/montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md) | Integración | Hecha | normal | caminos 010d-1 |
| 031b | [La rejilla, el corte por agua y el rescate de la pasarela en la raíz](../stories/montaje/historia-031b-las-rutas-de-la-pasarela-en-la-raiz.md) | Integración | Bloqueada (después del MVP) | normal | 031a |
| 032 | [La longitud de suavizado de los caminos, en `data/`](../stories/montaje/historia-032-longitud-de-suavizado-en-datos.md) | Datos | Hecha | normal | — |
| 033 | [Las horas de retirar una planta, en `data/`](../stories/montaje/historia-033-horas-de-retirar-planta-en-datos.md) | Datos | Hecha | normal | — |
| 034 | [El radio de rescate de los caminos, en `data/`](../stories/montaje/historia-034-radio-de-rescate-en-datos.md) | Datos | Hecha | normal | 032 |
| 035 | [La cadencia de lectura de la lámina de los caminos, en `data/`](../stories/montaje/historia-035-cadencia-de-la-lamina-de-caminos-en-datos.md) | Datos | Hecha | normal | — |
| 036 | [Cargar con otro `data/` pregunta o rechaza (M1 de la revisión r396)](../stories/montaje/historia-036-cargar-con-otros-datos-pregunta.md) | Integración | Hecha | normal | 027 |
| 038 | [La partida sin río no pierde las zanjas](../stories/montaje/historia-038-partida-sin-rio-conserva-las-zanjas.md) | Lógica | Descartada | normal | — |
| 037 | [Limpieza de la raíz: carga dañada, manejadores exigidos y puertos (m1-m4 de r396)](../stories/montaje/historia-037-limpieza-de-la-raiz-de-composicion.md) | Lógica | Lista | normal | — |
| 039 | [Una partida cargada en el juego calcula el agua con el solver de GPU](../stories/montaje/historia-039-la-carga-en-game-usa-el-solver-de-gpu.md) | Integración | Bloqueada (`Game` no carga partidas) | normal | — |
| 040 | [La partida recibe lo que la generación produce además del terreno](../stories/montaje/historia-040-la-partida-recibe-el-mapa-generado.md) | Integración | Bloqueada (sin consumidor) | normal | — |
| 041 | [Los sistemas del terreno salen del constructor de la raíz](../stories/montaje/historia-041-los-sistemas-del-terreno-salen-del-constructor.md) | Lógica | Hecha | — | vegetacion 029 |
| 042 | [Los neutros de los colonos y el constructor de terraformación](../stories/montaje/historia-042-neutros-de-colonos-y-constructor-de-terraformacion.md) | Lógica | Hecha | — | 041 |
| 043 | [Un mod lee por qué se rechazó su comando](../stories/montaje/historia-043-motivos-de-rechazo-con-id-de-texto.md) | Integración | Bloqueada (tanda B5 e ids por aprobar) | normal | — |
| 044 | [Archivo de grabación de partida](../stories/montaje/historia-044-archivo-de-grabacion-de-partida.md) | Integración | Hecha | — | — |
| 045 | [SimCli repite una grabación](../stories/montaje/historia-045-simcli-repite-una-grabacion.md) | Integración | Hecha | — | 044 |
| 046 | [El juego graba cada partida](../stories/montaje/historia-046-el-juego-graba-cada-partida.md) | Integración | Hecha | — | 044 |
| 047 | [Diagnóstico del agua junto a la grabación](../stories/montaje/historia-047-diagnostico-del-agua-junto-a-la-grabacion.md) | Integración | Hecha | — | 044 |
| 048 | [No se pone un acopio bajo una pasarela hecha](../stories/montaje/historia-048-no-se-pone-un-acopio-bajo-una-pasarela.md) | Integración | Hecha | 0029 | 031a |
| 049 | [Arrancar y cerrar con fallos](../stories/montaje/historia-049-arrancar-y-cerrar-con-fallos.md) (partida en 049a, 049b y 049c el 2027-01-02) | — | Partida | — | — |
| 049a | [El aviso de fallo, traducido](../stories/montaje/historia-049a-aviso-de-fallo-traducido.md) | UI | Lista | normal | — |
| 049b | [El agua pasa al procesador si falla la GPU](../stories/montaje/historia-049b-el-agua-pasa-al-procesador-si-falla-la-gpu.md) | Integración | Lista | normal | — |
| 049c | [Fallo del valle y cierre durante la creación](../stories/montaje/historia-049c-fallo-del-valle-y-cierre-durante-la-creacion.md) | Integración | Bloqueada (049a) | normal | 049a |

001–014 son las de ADR-0029 D10 (la 8 y la 10 se parten por tamaño); 015–017 cubren lo que la [revisión del cableado](../../production/informes/revisiones/cableado-2026-12-12.md) y el [plan de corrección](../../production/informes/plan-correccion-2026-12-12.md) dejan sin historia (M1, M3, fase 3 punto 4). 018, 019 y 020 conectan el agua, los caminos y la terraformación a la raíz cuando sus épicas entregan el código. 021 sale de la [revisión de código de montaje](../../production/informes/revisiones/codigo-montaje-2026-12-12.md) (I-1) y va antes de 010a. 022 y 023 salen de D15 y D16 (2026-12-12): conectan el orquestador de ADR-0024 con la raíz.

### Orden y grupos paralelos
1. **Grupo 1 (sin dependencias, en paralelo):** 001, 002, 003 (admin), 005, 006, 009, 016.
2. **Grupo 2:** 004 (admin, tras 003), 007 y 008a (tras 006), 015 (tras 001, 002 y 005; comparte `SaveCoordinator` con 005).
3. **Grupo 3:** 008b (tras 007) y 021 (tras 002).
4. **Grupo 4:** 010a.
5. **Grupo 5:** 014 y 022 (tras 010a y terraformación 001); después 023.
6. **Grupo 6 (tras 023):** 010b (admin); después 013 (tras 010b) y 017; 011b tras 023 y 015. La 012 cuando exista su ADR.
7. **Después, hasta ver un camino construido (fichas repasadas el 2026-12-17):** fuera de `Session/` y en paralelo: 032, 033, terraformación 040 y 041; la 034, después de 032 y 033; caminos 021b cuando convenga y caminos 020 tras la 034. En serie por `Session/`: 020b (tras terraformación 040) y 019a-1 (tras 032), en cualquier orden → 019a-2 → 019b (también tras 033) → 019c-1a (tras caminos 021b) → 019c-1b (tras la 019b y la 035; la 035, de datos, va en cualquier momento antes y en paralelo con todo) → 019c-2 (tras caminos 020). La ruta crítica termina en la 019b; las 019c no hacen falta para ver el camino. Las 019a-2, 019b, 019c-1a, 019c-1b y 019c-2 comparten `SessionRoads.cs` y `SessionPorts.cs` (y la 019a-2 y la 019c-1a, `GameSession.cs`): todas en serie, sin pares en paralelo entre ellas (fichas repasadas el 2026-12-18).

Conflictos de archivos a vigilar: 001 y 015 (códecs y `OrderLog`), 005 y 015 (`SaveCoordinator`), 007 y 008b (descriptor de `needs.shelter`), 003 y 004 (`Program.cs`). La raíz (`src/Simulation/Session/`) solo la tocan 009, 010a, 011, 018, 020a, 020b, 019a-1 a 019c-2, 022 y 023.

## Bloqueos
- **012:** espera el ADR corto del puente necesidades–recursos (ADR-0029 D10, pregunta cerrada 9). Mientras, el neutro de 009.
- **019a-2 y terraformación 023:** esperan a la 020b, que a su vez espera a terraformación 040. La 019a-2 espera además a terraformación 041 (lector de huella y cotas). La 019a-1 no espera a la 020b.
- **Línea base del soak:** 020b, 019a-1, 019a-2, 019c-1a y 019c-1b cambian el hash montado y la renuevan con OK del usuario; 019p, 020a, 019b, 019c-2, 032, 033, 034 y 035 solo comparan (ver cada ficha).
- **010b, 013 (y por ellas 017, el soak):** esperan a 023 (D16). 023 espera a: que estado-de-la-partida 004 admita montar el mundo entre la generación y el asentamiento; estado-de-la-partida 002 (permiso para su carpeta de `data/`); 022, que espera a terraformación 001 (permiso) por el espesor de la capa; y 010a.
- **011b:** espera a 023 y 015.
- **Manifiesto:** la versión 2026-12-12 ya incluye ADR-0029; las historias 001 a 017 citan la anterior y `/dev-story` la actualiza.
- **Sesión admin:** 003, 004 y 010b tocan `tools/SimCli` (solo la principal o una sesión `-Admin`).

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Criterios de validación 1 a 6 de ADR-0029 verificados con test.
- Línea base del soak creada con OK del usuario (017) y /soak-test en PASS.
- Ningún neutro sin anotar en la lista de sistemas ausentes.
