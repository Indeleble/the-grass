---
titulo: Arquitectura — escalas y presupuestos de rendimiento
sistema: arquitectura
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/30-investigacion/spike-terreno-agua-caminos.md
  - docs/30-investigacion/spike-bucle-entidades.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
  - docs/30-investigacion/spike-generacion-b.md
  - docs/30-investigacion/spike-humedad-acuifero-b.md
  - docs/30-investigacion/spike-guardado.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
---

# Escalas y presupuestos de rendimiento

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** cifras de SP-2 y SP-3 (`spike-bucle-entidades.md`) y presupuestos P9 de ADR-0002 (en borrador, confirmados por el usuario el 2026-12-01). SP-2/SP-3 se midieron en una sola máquina de gama alta (24 hilos) y con carga sintética: hay que repetirlos en el equipo de referencia y con rutas y asignación reales (SP-6).

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** cifras de humedad, generación y guardado; R = 8; presupuestos de ADR-0009, 0012 y 0013. ADR-0002 está aprobado. Todo sale de una sola máquina (i7-13700HX, RTX 4070 Laptop).

Reúne lo medido y lo que falta medir. Ninguna cifra objetivo es vinculante hasta su ADR; la GPU mínima y el reparto del fotograma siguen abiertos (decisión 12 de `vision-general.md`, TR-render-003).

## Escalas de diseño
| Magnitud | Valor | Origen |
|---|---|---|
| Lado del mapa | 4 km (MVP); 4–8 km (versión completa) | Descripción §5 (D1); mapa de sistemas |
| Celdas | 4 M a 4 km; 16 M a 8 km (2 m) | ADR-0001 D1 |
| Colonos vivos | «Unos cientos» (D2); colonos/transporte habla de miles (conflicto C4) | Descripción §6; colonos/transporte |
| Fallecidos | Miles tras siglos | Ciclo de vida, Pendiente 3 |
| Plantas | Cientos de miles en un valle restaurado | Vegetación, Pendiente |
| Edificios | Cientos | Edificios, Pendiente |
| Puestos | Miles (obras publican por tramo) | Trabajo, Pendiente |

## Pasos por segundo real
Un día de juego = 86.400 s de mundo. Con un día de 600 s reales a 1x (sin franjas, uniforme):

| `paso_mundo_s` | Pasos por día | 1x | 5x | 50x |
|---|---|---|---|---|
| 60 s | 1.440 | 2,4/s | 12/s | 120/s |
| 30 s | 2.880 | 4,8/s | 24/s | 240/s |
| 12 s | 7.200 | 12/s | 60/s | 600/s |

A 50x el cierre del día llega cada 12 s reales. El coste por paso de los procesos de colonos es O(colonos) (necesidades, TR-nec-001) más rutas y asignación (TR-ctrans-003, TR-trab-001). El criterio real es el coste por segundo de mundo (tiempo, regla 11): **SP-2** lo midió con colonias sintéticas y cada `paso_mundo_s` candidato, y ADR-0002 D1 fijó **60 s** (1.440 pasos por día) con `pasos_por_s_max` = 2.400 (P6). Con el paso de 60 s a 50x son 120 pasos por segundo real (8,3 ms por paso, 2 por fotograma).

## Presupuestos medidos
| Qué | Cifra | Fuente |
|---|---|---|
| Agua, GPU por fotograma a 60 fps | 4 ms (10 ms repartiendo una tormenta) | ADR-0001 D6, D14 |
| Agua, pico de primavera (α = 0,85) | 3,69 ms por paso ≈ 10,8x con un paso de 60 s por fotograma | S-7 |
| Agua, estiaje | 0,96 ms ≈ 41x | S-4 |
| Tormenta (100/25/5 % de escorrentía) | 126/79/32,5 ms → ~0,3/0,5/1,2x | S-7 |
| Gemela del agua, 16 hilos | 1,0x / 0,27x / 0,23x; tormenta 0,01–0,05x | S-4 |
| Lectura del resumen (R = 3, sin render en el principal) | 0 esperas | S-4 |
| Pérdida de tiempo real a 50x con render en el principal | R = 3: 25 % (agua sola); R = 8: 0,07 % | SP-7b |
| Humedad, un subpaso a 4 km (dispositivo principal con render) | 0,9–1,5 ms (máx. 1,71) | SP-7b |
| Agua + humedad por fotograma a 50x, estiaje | ≤ 5,6 ms (p99 ≤ 5,2) | SP-7b |
| Foto de H (8 MB) asíncrona; aviso en el cierre | Llega en 1 fotograma; 0,9–3,2 ms de CPU | SP-7b |
| Gemela de la humedad, un subpaso | 18 ms con 8–16 hilos; 86–99 ms con uno | SP-7b |
| Generación de 4 km (CPU, sin asentamiento) | 1,21–1,25 s de mediana, 2,2–2,3 s la primera vez; pico 378–404 MB. 8 km: 4,9–5,4 s, 1,25–1,37 GB | SP-1, SP-1b |
| Trozo suelto regenerado | 0,33 ms de mediana (3,3 máx.) | SP-1 |
| Guardado a 4 km (10⁶ plantas, 5 % editado) | 38,6 MB; 0,40 s; parada G-2 de 22 ms; carga 1,26 s; pico 2,2 GB | SP-9 (estado sintético) |
| Guardado a 8 km (10⁷ plantas, 25 % editado) | 225,9 MB; 1,80 s (3,5 s en segundo plano); parada 122 ms; carga 5,46 s; pico 10,3 GB | SP-9 (estado sintético) |
| Terrain3D, ediciones | 0,13–6,4 ms para 1–64 ediciones (sin colisión); colisión 22 ms por `Collision.Update` | Spike del terreno, B |
| Conectividad de caminos | Rejilla completa 256–920 ms; peor partición ~0,9 s a 8 km | Spike del terreno, C |
| Asentamiento no explícito | 0,61 s | `agua-nucleo` §10 |
| Paso normal de simulación (sin agua) | ≤ 0,4 ms p99 a 50x; suelo de coste del paso 22–38 µs | SP-2 |
| Cierre del día, 10⁵ plantas, 1 hilo | 50–55 ms (54 ms en el banco): no cabe en un fotograma de 16,7 ms | SP-2 |
| Cierre del día con 24 hilos | 22 ms con 10⁶ plantas; 106 ms con 10⁷ | SP-2 |
| Exportar 10⁶ plantas para el hash | 61–63 ms | SP-2 |
| Números deterministas (`DetMath`, opción B) | 5,0–8,0 ns por llamada (1,7–2,5x `System.Math`); error ~1e-15 | SP-4 |
| Carga y validación de datos (JSONC + JSON Schema) | 0,89 ms (9 entradas reales); 72 ms por 1.000 sintéticas | SP-5 |

Observación: el agua en el pico cabe a unas 10x con un paso de 60 s; **a 50x el agua no sigue** y se pierde tiempo real (aceptado en ADR-0001). Con un paso de 12 s, el agua no cambia de coste por segundo de mundo (los subpasos dependen del Δt físico), pero sí el resto de procesos por paso. SP-2 midió el resto por separado: lo que importa del agua es que **la simulación puede ir hasta R pasos por delante** de ella (ADR-0002 D7, P2), de modo que el agua no frena el paso.

## Otros presupuestos fijados por ADR
| Qué | Presupuesto | ADR |
|---|---|---|
| Humedad, GPU por subpaso a 4 km, con render | ≤ 2,5 ms; como mucho un subpaso por paso; cuenta en el presupuesto de agua del fotograma | 0013 |
| Generación de 4 km (60 s) | ≤ 5 s generación y remate, ≤ 5 s vista, el resto asentamiento; pico ≤ 512 MB | 0009 |
| Guardado, 4 km / 8 km (provisionales) | Archivo ≤ 150 / 300 MB; parada ≤ 50 / 250 ms; guardado en segundo plano ≤ 2 / 6 s; carga ≤ 5 / 15 s | 0012 |
| Memoria densa de la rejilla en la CPU | ≤ 128 MB a 4 km, ≤ 512 MB a 8 km (hoy ~104 / ~416) | 0008 |

## Presupuestos del hilo de simulación (ADR-0002, P9; 1.000 colonos en el equipo de referencia)
| Qué | Presupuesto | Notas |
|---|---|---|
| Paso normal, sin contar el agua | p99 ≤ 4 ms | Medido ≤ 0,4 ms con carga sintética; el margen es para rutas, asignación y mods |
| Cierre del día con 10⁵ plantas | ≤ 50 ms | 1 hilo: 50–55 ms; paralelizado con particiones fijas (D6) baja con los hilos |
| Efecto del cierre a 50x | 6 pasos de retraso una vez cada 12 s reales (0,4 % de tiempo real) | Pierde tiempo real, no pasos |
| Coste de la simulación en el hilo principal | ≤ 0,5 ms por fotograma | Planificar, drenar colas, intercambiar publicaciones |
| Hilo principal en tormenta | agua hasta 10 ms (4 ms en régimen normal); resto ≥ 6 ms para render e interfaz | ADR-0001 D14; el render lo mide SP-8 |
| Pasos autorizados pendientes | T = máx(1, ⌈2 × pasos_por_s / 60⌉) (4 a 50x) | ADR-0002 D8 (P5) |

Con 4–8 hilos, el cierre de 10⁶ plantas puede acercarse a 50 ms (riesgo de ADR-0002): se repite en el equipo de referencia.

## Lo que falta medir
| Qué | TR | Spike |
|---|---|---|
| ~~Coste por paso de colonos y cierre del día~~ (medido con carga sintética; repetir con rutas y asignación reales y en el equipo de referencia) | TR-nec-001, TR-veg-003, TR-clima-004, TR-tiempo-004 | SP-2 hecho; SP-6 |
| ~~Almacenamiento de entidades~~ (SP-3 hecho; decisión: tablas propias) | TR-veg-001, TR-atrib-003 | SP-3 hecho |
| Viaje encadenado: pérdida de tiempo en tramos de 10–100 m con logística real (objetivo 0 %) | TR-ltrans-003 | escenario de SimCli (ADR-0002, criterio 11) |
| Rutas con la cola por paso y caché | TR-ctrans-001 a 003, TR-ocio-002 | SP-6 |
| ~~Humedad y acuífero~~ (SP-7 y SP-7b). Faltan: vertido de la lluvia pendiente fundido en la entrada de lluvia (≤ 5 %), tope del hueco, caras cerradas, 8 km y otra GPU | TR-agua-009 | ADR-0013, primera historia |
| Coste del paso diario de suelo y reparto de los 50 ms del cierre | TR-suelo-007 | primera historia |
| Render: terreno a 8 km, vegetación, sombras, presupuesto del fotograma | TR-render-001, 003; TR-veg-007; TR-luz-003 | SP-8 |
| ~~Guardado y carga~~ (SP-9, estado sintético). Faltan: partida real, parada con la lectura de la GPU, hash del pie y memoria | TR-guardado-004 | ADR-0012, criterios 6–8 |
| ~~Generación en CPU~~ (SP-1, SP-1b). Faltan: días de G, importación en Terrain3D y otra máquina | TR-mapa-002 | ADR-0009, SP-8 |

## Reglas de diseño para que quepa (principio 5)
- Lo que no cambia en el paso no se calcula en el paso: índices por evento (huecos, demandas, reservas, plantas elegibles; ADR-0015), valores efectivos al leer (atributos, aforo), contenido de zonas por franja.
- Lo diario va en el paso diario y lo lento por trozos activos (agua y suelo dispersos por zonas activas).
- Las vistas leen publicaciones; no recorren la rejilla entera por fotograma (TR-capas-001, TR-panel-001).
- Si algo no cabe, se baja la resolución o la cadencia, con tolerancia declarada (microclima en rejilla gruesa), nunca el efecto local.

## Preguntas abiertas
1. [PREGUNTA] GPU mínima, reparto del fotograma del render y hardware objetivo (decisión 12, R-04). El portátil de ADR-0001 es la referencia de los presupuestos de ADR-0002, 0009, 0012 y 0013.
2. Cerrada (decisión del usuario, 2026-11-30): 500 colonos vivos con margen ×2 (conflicto C4).
3. [PREGUNTA] Qué velocidad máxima debe sostener la colonia objetivo (tiempo, pregunta 3).
