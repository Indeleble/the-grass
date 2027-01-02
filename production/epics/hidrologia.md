# Épica: Hidrología
> **Capa**: Núcleo · **Estado**: Lista · **Historias**: 63 (35 hechas, 22 listas, 1 bloqueada y 5 partidas; contadas en las cabeceras el 2026-12-16, más la 024a añadida y la 028 bloqueada el 2026-12-17)
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema (**en borrador**: los criterios de las historias pueden cambiar con ella) · **Módulo**: Agua (`TheGrass.Simulation.Water`; adaptador `TheGrass.WaterGpu`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-11 sin usuario delante y sin informe de puerta de fase propio. `[PREGUNTA: aplicada la recomendada]` Se crea como las demás épicas de la ronda, a petición de la sesión principal.

## Visión general
Toda el agua del valle: río de entrada y salida, lámina superficial, lluvia, infiltración, humedad del suelo, acuífero, extracciones y aportes, y los estados diarios por celda y por tramo. Primero la **gemela en CPU** dentro de `src/Simulation` (sirve a tests, SimCli y soak, y desbloquea el asentamiento de la generación); el solver de GPU va al final, detrás de `IWaterSolver`.

Fuera de esta épica: canales de cara, conductos y compuertas (ADR-0020, D1–D6; obras hidráulicas), pozos como comando, dibujo del agua, riego y la capa hídrica de la interfaz.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0001 | Rejilla 2D explícita de 2 m, enteros de 0,1 L, gemela CPU, GPU tras `IWaterSolver`, retardo R | aprobado |
| ADR-0013 | Humedad en el solver con subpasos repartidos, cubo exponencial, acuífero en CPU | aprobado |
| ADR-0020 (D7, D8) | Contrato de extracciones BT y reparto a igual fracción | aprobado |
| ADR-0004 | Números exactos; única exención `float32` para el caudal guardado | aprobado |
| ADR-0008, ADR-0002 | Rejilla del terreno; fases del paso, hash e hilos | aprobado |
| ADR-0023 (D7) | Contrato de la lluvia de una tormenta | aprobado |

`docs/20-arquitectura/agua-nucleo.md` (borrador) concreta el ADR-0001 y el ADR-0013; donde difieran, manda el ADR. Lo marcado allí «(a contrastar)» se contrasta con el prototipo `prototypes/spike-agua-fotogramas-optimizacion/sim/` y con `prototypes/spike-remedio-agua/` antes de programarlo.

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-agua-001, 002 | Método y resolución del agua | ✅ ADR-0001 D1 |
| TR-agua-003, 014 | CPU de referencia y GPU fuera de `Simulation` | ✅ ADR-0001 D2, D10, D13 |
| TR-agua-004 | Activación dispersa | ✅ ADR-0001 |
| TR-agua-005, 021 | Publicación y foto del último paso | ✅ ADR-0001 D5, ADR-0002 D5 |
| TR-agua-007 | Determinismo | ✅ ADR-0001 D11, ADR-0004 |
| TR-agua-008 | Guardado del agua | ✅ ADR-0001 D16, ADR-0012 |
| TR-agua-009, 024 | Coste por paso y estabilidad | ✅ ADR-0001 y notas |
| TR-agua-010 | Asentamiento en la generación | ✅ ADR-0001 D12, ADR-0009 D13 |
| TR-agua-011 | Obstáculos de cota elevada | ✅ ADR-0001 D3 |
| TR-agua-013 | Paso repartido en fotogramas | ✅ ADR-0001 D6 |
| TR-agua-017 | Humedad y acuífero | ✅ ADR-0013 |
| TR-agua-020 | Extracción mayor que el agua que hay | ✅ ADR-0020 D7 |
| TR-agua-022 | Ajustes del adaptador de GPU | ✅ (por fijar y comprobar en la 029) |

## Historias
Las rutas van en `production/stories/hidrologia/`. «Permiso» = condición previa de permiso del usuario (P-W: `src/Simulation/Water/` y `tests/Simulation.Tests/Water/`; P-D: `data/water/hydrology/`; P-G: proyecto `src/WaterGpu` con GodotSharp).

| # | Historia | Tipo | Estado | ADR | Permiso |
|---|---|---|---|---|---|
| 001 | Parámetros del solver en datos | Datos | Hecha | 0001 | — |
| 002 | Estado del agua y contratos | Lógica | Hecha | 0001 | P-W |
| 003 | Planificador de subpasos | Lógica | Hecha | 0001 | P-W |
| 004 | Gemela: núcleo de superficie | Lógica | Hecha | 0001 | P-W |
| 005 | Activación, hilos y reparto del paso | Lógica | Hecha | 0001 | P-W |
| 006 | Entradas del paso y extracciones | Lógica | Hecha | 0001, 0020 | P-W |
| 007 | Cotas editadas y obstáculos | Lógica | Hecha | 0001, 0008 | P-W |
| 008 | Retardo de lectura y estado exportable | Integración | Hecha | 0001 | P-W |
| 009 | Asentamiento no explícito | Lógica | Hecha | 0001, 0009 | P-W |
| 010 | Bucle de asentamiento y convergencia | Lógica | Hecha | 0001, 0009 | P-W |
| 011 | Datos de hidrología y validación | Datos | Hecha | 0007 | P-W, P-D |
| 012 | Caudal de entrada y pico | Lógica | Hecha | 0004, 0005 | P-W, P-D |
| 013 | Entrada y salida por los bordes | Lógica | Hecha | 0001 | P-W |
| 014 | Lluvia de la tormenta | Lógica | Hecha | 0023, 0013 | P-W |
| 015 | Procesos del paso y hash del agua | Integración | Hecha | 0001, 0002 | P-W |
| 016 | Guardado del agua | Integración | Hecha | 0012, 0001 | P-W |
| 017 | Capas derivadas del suelo | Lógica | Hecha | 0013 | P-W, P-D |
| 018 | Infiltración en dos clases | Lógica | Hecha | 0013 | P-W |
| 019 | Tablas φ y ψ | Lógica | Hecha | 0013, 0004 | P-W |
| 020 | Cubo del suelo: evaporación y percolación | Lógica | Hecha | 0013 | P-W |
| 021 | Humedad lateral | Lógica | Hecha | 0013 | P-W |
| 022 | Calendario de subpasos de humedad | Lógica | Hecha | 0013 | P-W |
| 023 | Acuífero por tramos y descarga | Lógica | Hecha | 0013 | P-W |
| 024a | Saldo de agua retirada y peticiones en vuelo (antes que la 024) | Lógica | Hecha | 0020, 0012 | P-W |
| 024 | Aportes contra el saldo de agua retirada | Lógica | Hecha | 0020, 0012 | P-W |
| 025 | Estados diarios por celda | Lógica | Hecha | 0001, 0022 | P-W |
| 026 | Inundación junto al cauce | Lógica | Hecha | 0001 | P-W |
| 027 | Tramos del cauce cortados | Lógica | Lista | 0001 | P-W |
| 028 | Nivel de crecida ordinaria | Lógica | Bloqueada (cálculo estacionario por celda, sin historia) | 0001, 0009 | P-W |
| 029 | Solver de GPU: proyecto, búferes, arranque y arnés | Integración | Hecha | 0001, 0029 | P-W, P-G |
| 029d | Solver de GPU: entradas del paso | Integración | Hecha | 0001, 0020 | P-W, P-G |
| 029b | Solver de GPU: núcleo de superficie, activación y salida del río | Integración | Hecha | 0001 | P-W, P-G |
| 029c | Solver de GPU: lecturas asíncronas, resumen, valores inválidos y medida | Integración | Hecha | 0001 | P-W, P-G |
| 029e | Solver de GPU: montaje en `Game` y hilo de render | Integración | Hecha | 0001, 0012 | P-W, P-G |
| 029f | La lámina pedida entra en el hash al publicarse | Lógica | Hecha | 0001, 0002, 0012 | P-W |
| 030 | Correcciones de la gemela y decisiones D8 a D10 | Lógica | Hecha | 0001, 0004 | P-W |
| 031 | Estabilidad de la lámina en llano | Lógica | Hecha | 0001 | P-W y `data/water/core/` |
| 032 | La humedad corre dentro del paso de la gemela (índice) | Integración | Partida | 0013 | P-W |
| 032a | El subpaso normal de humedad en la gemela (CA-43, 45, 15e) | Integración | Hecha | 0013 | P-W |
| 032b | Tormenta, factor y sumas de percolación en la gemela (D19) | Integración | Hecha | 0013 | P-W |
| 033 | Cierre del día de la humedad y el acuífero, hash y guardado (índice) | Integración | Partida | 0013, 0012 | P-W |
| 033a | Cierre del día y montaje del suelo en la partida (CA-44) | Integración | Bloqueada (033c, 033d) | 0013, 0002, 0029 | P-W |
| 033b | Hash y guardado de la humedad y el acuífero (CA-22a, 22d) | Integración | Bloqueada (033a) | 0013, 0012, 0002 | P-W |
| 033c | [Cierre del día del acuífero](../stories/hidrologia/historia-033c-cierre-del-dia-del-acuifero.md) | Lógica | Lista | 0013 | P-W |
| 033d | [El suelo en la entrada de cada paso](../stories/hidrologia/historia-033d-el-suelo-en-la-entrada-del-paso.md) | Integración | Bloqueada (033c) | 0013, 0002 | P-W |
| 033e | [Umbral de escalón vertical](../stories/hidrologia/historia-033e-umbral-de-escalon-vertical.md) | Datos | Lista | 0007 | P-W |
| 034 | Publicación de la foto de H (índice) | Integración | Partida | 0013, 0010 | P-W |
| 034a | Foto de H y su puerto en el solver, con decoradores y stub de GPU | Integración | Lista | 0013 | P-W, P-G |
| 034b | Publicación de la foto, capa dispersa, hash y guardado | Integración | Bloqueada (034c, 033b) | 0013, 0010 | P-W |
| 034c | [La gemela toma la foto de H](../stories/hidrologia/historia-034c-la-gemela-toma-la-foto.md) | Lógica | Bloqueada (034a) | 0013 | P-W |
| 034d | [Capa Humedad publicada y aportes al suelo del día](../stories/hidrologia/historia-034d-capa-humedad-y-aportes-del-dia.md) | Integración | Bloqueada (034b) | 0013, 0010 | P-W |
| 035 | Agua del suelo al cortar o rellenar (CA-19d) | Lógica | Lista | 0013, 0008 | P-W |
| 036 | Saldo de agua del valle (CA-02a, 02b, 06b, 20c) | Integración | Lista | 0001, 0013, 0020 | P-W |
| 037 | Tasas lentas, primer día y fechas (CA-28, 28c, 31, 32) | Integración | Bloqueada (033a) | 0013, 0002 | P-W |
| 038 | Lámina y estados publicados (CA-08e, 18d) | Integración | Lista | 0001, 0002 | P-W |
| 039 | Núcleo de humedad en GPU (índice) | Integración | Partida | 0013 | P-W, P-G |
| 039a | Humedad en GPU: búferes y sombreador del subpaso normal | Integración | Bloqueada (039d) | 0013 | P-G |
| 039b | Humedad en GPU: foto, percolación e hilo de render | Integración | Bloqueada (039a, 034c) | 0013 | P-G |
| 039c | Humedad en GPU: paridad de tormenta, cortes, aportes y películas | Integración | Bloqueada (035, 039b) | 0013 | P-G |
| 039d | [Acceso público al agua del suelo](../stories/hidrologia/historia-039d-acceso-publico-al-agua-del-suelo.md) | Lógica | Lista | 0001, 0013 | P-W |
| 039e | [La partida con GPU tiene humedad](../stories/hidrologia/historia-039e-humedad-en-la-partida-con-gpu.md) | Integración | Bloqueada (033a, 039c) | 0013, 0029 | P-G |
| 040 | Las películas no activan trozos (D19; antes de la 029) | Lógica | Hecha | 0001 | P-W |
| 041 | Un fallo a mitad de paso no deja el solver a medias (H3) | Lógica | Hecha | 0001, 0020 | P-W |
| 042 | Acceso público mínimo al agua para el solver de GPU (D39) | Lógica | Hecha | 0001 | P-W |
| 043 | Acarreo entero del resto por cara (D40) | Lógica | Hecha | 0001, 0004 | P-W |
| 044 | Activar solo el trozo vecino al que el agua puede llegar (D103), gemela y GPU | Lógica | Hecha | 0001 | P-W, P-G |
| 045 | Cierre limpio de Godot con el agua en la GPU (TD-514, TD-515) | Integración | Hecha | 0001 | P-G |
| 046 | Repartir los subpasos del agua entre fotogramas, con presupuesto de GPU (TD-485; índice) | Integración | Partida | 0001, 0002, 0010 | P-G |
| 046a | El presupuesto de GPU del solver por fotograma, en datos | Datos | Hecha | 0001, 0007 | — |
| 046b | Bomba de subpasos entre fotogramas (TD-485; tras render 026) | Integración | Implementada | 0001, 0002, 0010 | P-G |
| 056 | [El subpaso de humedad, repartido entre hilos](../stories/hidrologia/historia-056-subpaso-de-humedad-repartido.md) | Lógica | Hecha | 0013, 0002 | P-W |
| 048 | [Al cargar una partida, el agua ve las obras guardadas (S1 de la revisión r354)](../stories/hidrologia/historia-048-el-agua-ve-las-obras-guardadas.md) | Lógica | Hecha | 0001, 0029 | P-W |
| 049 | [Dos traslados desde la misma celda no tumban el paso (M1 de r354)](../stories/hidrologia/historia-049-traslados-repetidos-no-tumban-el-paso.md) | Lógica | Hecha | 0001 | P-W |
| 050 | [Limpieza de hidrología: guardado corrupto y reservas por paso (m1 y m2 de r354)](../stories/hidrologia/historia-050-limpieza-de-carga-y-coste-por-paso.md) | Lógica | Hecha | 0001, 0029 | P-W |
| 051 | [Régimen del asentamiento sobre la sección compuesta](../stories/hidrologia/historia-051-regimen-sobre-la-seccion-compuesta.md) | Lógica | Lista (caudal de partida fijado el 2026-12-23) | 0001, 0009 | P-W |
| 052 | [La lámina del solver de GPU, a su clase (TD-487)](../stories/hidrologia/historia-052-lamina-del-solver-de-gpu-a-su-clase.md) | Lógica | Hecha | 0001, 0029 | P-G |
| 053 | [Contratos de lámina y carga del solver (TD-426)](../stories/hidrologia/historia-053-contratos-de-lamina-y-carga-del-solver.md) | Lógica | Hecha | 0012 | P-G |
| 047 | [La inundación junto al cauce, montada en la partida](../stories/hidrologia/historia-047-inundacion-montada-en-la-partida.md) | Integración | Bloqueada (por generación 037; contar archivos) | 0001, 0029 | P-W |
| 054 | [El solver de GPU queda inválido si falla al empezar un paso](../stories/hidrologia/historia-054-solver-de-gpu-invalido-tras-fallar-al-empezar.md) | Lógica | Hecha | 0001, 0002 | P-G |
| 055 | [La carga respeta los subpasos de la partida guardada](../stories/hidrologia/historia-055-la-carga-respeta-los-subpasos-guardados.md) | Integración | Bloqueada (por la 033a) | 0029 | P-W |
| 057 | [El test de reservas del reloj no falla con la máquina cargada (TD-520)](../stories/hidrologia/historia-057-el-test-del-reloj-sin-reservas-no-falla-con-carga.md) | Lógica | Hecha | 0001 | P-W |
| 058 | [Las pruebas de «cero reservas» no miden una sola vez](../stories/hidrologia/historia-058-las-medidas-de-reservas-de-una-sola-vez.md) | Lógica | Lista | 0001 | P-W |
| 059 | [El río no sube a sus orillas](../stories/hidrologia/historia-059-el-rio-no-sube-a-sus-orillas.md) | Integración | Implementada | 0001 | P-W |
| 060 | [Medir si los subpasos del agua llegan tarde](../stories/hidrologia/historia-060-los-subpasos-no-llegan-tarde.md) | Lógica | Lista | 0001 | P-W |
| 061 | [La GPU lanza solo los trozos con agua (TD-490; tras la 046b)](../stories/hidrologia/historia-061-calcular-solo-los-trozos-con-agua.md) | Integración | Lista | 0001 | P-G |
| 062 | [Una sola pasada de GPU por subpaso (TD-490)](../stories/hidrologia/historia-062-una-sola-pasada-por-subpaso.md) | Integración | Bloqueada (061 y su medida) | 0001, 0020 | P-G |

**Orden del solver de GPU (D39 a D42):** 040 → 043 → 042 → 029 → 029d → 029b → 029c → 029e (029f, sin orden propio). Las tres primeras van después de la 015 (tocan los mismos archivos de `Simulation`).

«Lista» significa sin bloqueo de decisión; las dependencias de cada historia dicen cuándo se puede empezar.

## Criterios que estaban sin historia (repaso del 2026-12-12)
| Criterio | Destino |
|---|---|
| CA-02a, 06b, 20c | Historia 036 |
| CA-08e, 18d | Historia 038 |
| CA-19d | Historia 035 |
| CA-28, 28c, 31, 32 | Historia 037 |
| CA-19g | [Montaje 019](../stories/montaje/historia-019-caminos-en-la-raiz.md) (CA-MON019-7): solo se puede comprobar con la pasarela montada |
| Publicación de la foto de H | Historias 034a y 034b |
| Núcleo de humedad en GPU | Historias 039a a 039c |
| CA-15g (molino) | Excluido: no hay molino ni lectura de caudal por celda; la define la historia que traiga el molino (TD-434) |
| CA-28b (valle entero) | Excluido: es una medida sin umbral que fija el spike R-04 (TD-435) |
| CA-33, parte de `tormentas_por_estacion` | Excluido hasta que el parámetro exista en `data/` (es de clima; TD-436). `dias_pico_crecida` es de la historia 011 |

## Pendiente
Criterios de validación de ADR que salen de los `## Destino` de los spikes (sesión r439, 2026-12-20) y no tienen historia todavía. `/create-stories` los convierte en criterio de una historia o en historia propia.

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| HP1 | Medir con el remedio (θ 0,9 y `factor_cfl_2d` 0,7) y R = 8 las tormentas repartidas en 1 y 3 h (pico ≤ 5 % frente a la 2D de 2 m, que sigue de referencia) y la tormenta a 4 km en la GPU; con el resultado, el usuario decide si la referencia pasa a la 2D de 0,5 m | `docs/40-decisiones/adr-0001-metodo-del-agua.md` «Criterios de validación» y nota del 2026-12-04 (decisión del usuario) | S-7g `spike-remedio-agua` (M6) | Antes de cerrar la épica (gemela completa) |
| HP2 | Recarga bajo lámina sobre grava con n = 4: un 8–9 % por debajo de la referencia (arena −4 %, limo −1 %); riesgo aceptado, se mide como criterio de validación | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D4 «Riesgo aceptado» | SP-7b `spike-humedad-acuifero-b` (W11) | Antes de cerrar la épica, con 037 |
| HP3 | Error de la evaporación libre con n = 4 y 10 o 15 días por estación (0,032 y 0,026): confirmar la causa (redondeo del lateral y de la percolación en múltiplos de 4.096 f) y medir la evaporación libre integrada dentro del cubo (D12); 037 solo acota el error (CA-28c) | `docs/40-decisiones/adr-0013-humedad-y-acuifero.md` D5 «Pendiente, no bloquea» | SP-7b `spike-humedad-acuifero-b` (W12) | Antes de cerrar la épica, con 037 |

## Dependencias
- Rejilla del terreno (hecha), bucle y hash, azar, números exactos, guardado (Base). Generación 015 (mapa estático del agua) para 009, 023 y 026.
- Desbloquea: generación del mapa 021 (con 009 y 010), recursos 013 y 014, caminos (profundidad por celda), terraformación (bajo agua), suelo y vegetación.

## Para la historia de canales (sin escribir; ADR-0020)
H2 de la [revisión adversaria](../informes/revisiones/codigo-agua-adversaria-2026-12-12.md): el solver exige `periodo de activación ≤ lado del trozo` porque el agua cruza una cara por subpaso. El enlace de conducto salta la celda de muro (2 celdas) y los extendidos son diagonales: con los datos actuales (16 y 8) llega justo, con otros el agua saldría de los trozos activos y **se perdería**. La historia que traiga conductos valida `periodo × salto máximo ≤ lado` y añade la sonda P1 con un conducto en el borde de un trozo.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `pruebas.md` de hidrología verificados (test o captura). Sin historia aquí: CA-22b, 22c y 23 (integración con vegetación y velocidades), CA-25 y 26 (soak y rendimiento) y CA-27 (capturas, épica del dibujo del agua).
- /soak-test sin regresiones (aplazado mientras no haya línea base).
