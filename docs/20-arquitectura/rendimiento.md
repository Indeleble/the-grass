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
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
---

# Escalas y presupuestos de rendimiento

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** cifras de SP-2 y SP-3 (`spike-bucle-entidades.md`) y presupuestos P9 de ADR-0002 (en borrador, confirmados por el usuario el 2026-12-01). SP-2/SP-3 se midieron en una sola máquina de gama alta (24 hilos) y con carga sintética: hay que repetirlos en el equipo de referencia y con rutas y asignación reales (SP-6).

Reúne lo medido y lo que falta medir. Ninguna cifra objetivo es vinculante hasta su ADR; el equipo de referencia y los fps son la decisión 12 de `vision-general.md` (TR-render-003).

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
| Lectura del resumen (R = 3) | 0 esperas | S-4 |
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

## Presupuestos propuestos del hilo de simulación (ADR-0002, P9; 1.000 colonos en el equipo de referencia)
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
| Humedad y acuífero | TR-agua-017 | SP-7 |
| Render: terreno a 8 km, vegetación, sombras, presupuesto del fotograma | TR-render-001, 003; TR-veg-007; TR-luz-003 | SP-8 |
| Guardado y carga | TR-guardado-004 | SP-9 |
| Generación de 4 km en 60 s | TR-mapa-002 | SP-1 |

## Reglas de diseño para que quepa (principio 5)
- Lo que no cambia en el paso no se calcula en el paso: índices por evento (huecos, demandas, reservas, plantas elegibles; ADR-0015), valores efectivos al leer (atributos, aforo), contenido de zonas por franja.
- Lo diario va en el paso diario y lo lento por trozos activos (agua y suelo dispersos por zonas activas).
- Las vistas leen publicaciones; no recorren la rejilla entera por fotograma (TR-capas-001, TR-panel-001).
- Si algo no cabe, se baja la resolución o la cadencia, con tolerancia declarada (microclima en rejilla gruesa), nunca el efecto local.

## Preguntas abiertas
1. [PREGUNTA] Equipo de referencia, GPU mínima y fps (decisión 12).
2. [PREGUNTA] Colonia objetivo (conflicto C4; recomendada 500 vivos con margen ×2).
3. [PREGUNTA] Qué velocidad máxima debe sostener la colonia objetivo (tiempo, pregunta 3).
