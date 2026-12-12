---
titulo: Arquitectura — escalas y presupuestos de rendimiento
sistema: arquitectura
estado: borrador
fecha: 2026-12-07
relacionados:
  - docs/30-investigacion/spike-estabilidad-agua.md
  - docs/30-investigacion/spike-remedio-agua.md
  - docs/40-decisiones/adr-0023-microclima.md
  - docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md
  - docs/40-decisiones/adr-0021-modapi-y-mods.md
  - docs/30-investigacion/spike-coste-canales.md
  - docs/30-investigacion/spike-acequias-libres.md
  - docs/10-sistemas/partida/guardado/especificacion.md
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
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
  - docs/30-investigacion/spike-generacion-b.md
  - docs/30-investigacion/spike-humedad-acuifero-b.md
  - docs/30-investigacion/spike-guardado.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/30-investigacion/spike-rutas-b.md
  - docs/30-investigacion/spike-render.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md
  - docs/40-decisiones/adr-0017-render-del-terreno.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
  - docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md
  - docs/40-decisiones/adr-0028-asignacion-con-rutas.md
  - production/informes/decisiones-2026-12-07.md
---

# Escalas y presupuestos de rendimiento

> **Actualizado 2026-12-01 con SP-2..5 y ADR-0002..0007:** cifras de SP-2 y SP-3 (`spike-bucle-entidades.md`) y presupuestos P9 de ADR-0002 (en borrador, confirmados por el usuario el 2026-12-01). SP-2/SP-3 se midieron en una sola máquina de gama alta (24 hilos) y con carga sintética: hay que repetirlos en el equipo de referencia y con rutas y asignación reales (SP-6).

> **Actualizado 2026-12-02 con ADR-0009, 0012, 0013 y SP-1b/7b/9:** cifras de humedad, generación y guardado; R = 8; presupuestos de ADR-0009, 0012 y 0013. ADR-0002 está aprobado. Todo sale de una sola máquina (i7-13700HX, RTX 4070 Laptop).

> **Actualizado 2026-12-02 (2) con la revisión de arquitectura y ADR-0016 (aprobado):** cierre del día en **50 ms de simulación + 10 ms de publicación, separados** (decisión del usuario; notas de ADR-0002 y ADR-0010); presupuestos de la vista previa de ADR-0016 (fantasma ≤ 2 ms, consulta p95 < 100 ms, captura ≤ 0,5 ms; provisionales, sin medir); escala de colonos cerrada en 500 vivos con margen ×2.

> **Actualizado 2026-12-03 con ADR-0023 (aprobado) y `partida/guardado` (aprobada):** la foto del microclima tiene 6 ms dentro de los 50 ms del cierre; sección propia para los presupuestos de guardado de ADR-0012.

> **Actualizado 2026-12-03 (decisiones del usuario):** el tope de 128 MB es solo de la rejilla del terreno; el microclima tiene 40 MB propios (celda de 8 m); en el MVP se acepta la parada del guardado en modo congelado.

> **Actualizado 2026-12-03 con ADR-0020 y ADR-0021 (aprobados):** presupuestos de canales (el de 2.000 acequias, exigido) y de llamadas a mods; formato del guardado del MVP sin compresión.
>
> **Actualizado 2026-12-03 con S-7d y S-7e:** el criterio de 2.000 acequias se cumple con TFx y la compuerta de fondo GR tiene su coste medido (notas posteriores de ADR-0020). S-7f, en curso.
>
> **Actualizado 2026-12-04 con S-7f y S-7g:** coste del remedio de estabilidad del agua, aceptado por el usuario (sección «Estabilidad del núcleo del agua»).
>
> **Actualizado 2026-12-07 con SP-6b, SP-8 y las decisiones R1 a R9:** secciones «Rutas y pasos de frontera» y «Fotograma y GPU mínima». ADR-0014 y 0017 a 0019 siguen en borrador. El portátil es el **equipo de referencia provisional** (R3).
>
> **Actualizado 2026-12-07 (2) con ADR-0014, 0015, 0017, 0018, 0019 y 0028 (aprobados) y las decisiones R10 a R12** (`production/informes/decisiones-2026-12-07.md`): GPU mínima fijada (R10), reparto de los 4 ms fijado como provisional (R11) y mediana del exceso de ruta ≤ 5 % (R12). Sustituye a lo que la nota anterior daba como borrador.
>
> **Actualizado 2026-12-07 (3), revisión de arquitectura y decisiones R16 a R20:** CPU mínima **provisional** de 6 núcleos / 12 hilos de hace unos 4 años (Ryzen 5 3600 / i5-10400), sin medir; el presupuesto del agua escala con el fps objetivo (30 o 60, opción del jugador), y la velocidad del agua por escalón de GPU se define en la primera historia de agua; la memoria de rutas a 8 km (≈ 326–350 MB frente a 256) limita las rutas a 4 km hasta medirla o subir el tope. El detalle, en las notas posteriores de ADR-0002, 0014, 0017 y 0019.

Reúne lo medido y lo que falta medir. Ninguna cifra objetivo es vinculante hasta su ADR. Siguen abiertos el equipo de referencia definitivo, la medida de la GPU mínima y el reparto definitivo de los 4 ms del paso (decisión 12 de `vision-general.md`; TR-render-003, `parcial`).

## Escalas de diseño
| Magnitud | Valor | Origen |
|---|---|---|
| Lado del mapa | 4 km (MVP); 4–8 km (versión completa) | Descripción §5 (D1); mapa de sistemas |
| Celdas | 4 M a 4 km; 16 M a 8 km (2 m) | ADR-0001 D1 |
| Colonos vivos | 500 en el MVP, con margen ×2 (los presupuestos se miden con 1.000). La descripción dice «unos cientos» (D2) | Decisión del usuario, 2026-11-30 (conflicto C4); TR-ctrans-003 y TR-ocio-002 |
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
| Guardado, 4 km / 8 km (provisionales) | Ver «Presupuestos de guardado» | 0012 |
| Foto del microclima, 4 km (dentro de los 50 ms del cierre) | ≤ 6 ms en paralelo y ≤ 15 ms en un hilo (≤ 20 ms a 8 km en paralelo, provisional); publicación ≤ 0,1 ms de los 10 ms | 0023 D5 |
| Memoria densa de la rejilla del terreno en la CPU (el tope es solo de la rejilla) | ≤ 128 MB a 4 km, ≤ 512 MB a 8 km (hoy ~104 / ~416) | 0008 (nota del 2026-12-03) |
| Memoria del microclima, presupuesto propio con celda de 8 m | ≤ 40 MB (4 km); se mide en su primera historia y se revisa si se valora la celda de 4 o 2 m | 0008 (nota del 2026-12-03), 0023 |
| Publicación en el cierre del día (fase 7) | ≤ 10 ms, tope propio y separado de los 50 ms de simulación del cierre | 0010 (nota del 2026-12-02) |

## Presupuestos de canales (ADR-0020 D3)
Sobrecoste del paso del agua frente al núcleo sin canales, a 4 km, en la GPU y en la gemela.

| Caso | Presupuesto | Medido en la GPU (S-7d, formato TFx; entre paréntesis, TF de S-7b) |
|---|---|---|
| Sin acequias | ≤ 5 % | +1,4 % (TF +1,6 %). TFx quedó 0,6 puntos sobre TF en la misma tanda (+0,9 %), probable ruido: **se repite en la historia de acequias**. Gemela TF (S-7b): +1,7 a +2,3 % |
| 200 acequias de 200 m | ≤ 5 % | +0,5 % dispersas y +2,7 % agrupadas (TF +1,4 a +1,6 %) |
| 2.000 acequias (400 km) | **≤ 10 %, exigido** (decisión del usuario) | **+2,9 %: cumple** (TF +10,7 % en S-7b y +10,8 % en S-7d). Gemela con activación por celda: +1,1 y +6,2 % (ruido ±5 puntos) |
| 200 / 2.000 compuertas de fondo GR (una por acequia) | sin presupuesto propio | +0,20 / +0,55 % frente a TF sin compuertas (S-7e) |
| Memoria de GPU de los canales | 0,7 / 1,3 / 6,7 MB (0 / 200 / 2.000); 27 MB a 8 km con 8.000 | S-7b; el bit de TFx no ocupa nada |
| `apply_sources` con 10.000 entradas | ≤ 0,15 ms | 0,12 ms |
| Subpasos por la cara corta (SCp) | hasta +36 a +41 % solo si una acequia es el agua más profunda | S-7b, S-7c |

## Estabilidad del núcleo del agua (nota de ADR-0001 del 2026-12-04)
Remedio `factor_cfl_2d` 0,8 y `theta_difusion` 0,9, solo en la superficie. (El factor es 0,7 desde el 2026-12-12, D12 y nota de ADR-0001: +13 a +15 % de subpasos sobre las cifras de abajo, sin medir en GPU.) Coste **aceptado por el usuario**; medido en una sola máquina (S-7f, S-7g). Las cifras de agua de «Presupuestos medidos» son anteriores al remedio.

| Qué | Coste | Fuente |
|---|---|---|
| Subpasos donde manda el agua de superficie | +13 a +24 % (S-7f, depósitos y tomas); +22 a +29 % en la tormenta y el hidrograma de S-4 | S-7f, S-7g |
| Por subpaso, 4 km | −3,7 a −2,4 % sin acequias y con 200; **+4,4 % con 2.000** | S-7f |
| Por subpaso, 8 km (0 / 200 / 2.000 acequias) | −4,5 / −4,1 / −0,8 % | S-7g |
| **Por paso, 8 km, donde manda la superficie** | **+17 a +28 %** | S-7g |

Con río o acequia mandando el planificador del canal (SCp), el factor de superficie no añade subpasos.

## Llamadas a mods (ADR-0021)
Una llamada vacía cuesta 0,1–0,7 µs (SP-10). El tope por llamada es `presupuesto_operaciones_por_llamada` = 10.000 (≈ 3,5 ms en el peor caso, extrapolado; a calibrar en el vertical slice). El tiempo de reloj es solo diagnóstico.

## Cierre del día: 50 ms + 10 ms (decisión del usuario, 2026-12-02)
Cierra el conflicto 3 de la revisión de arquitectura (el presupuesto del cierre no tenía dueño de la suma). Son dos topes **separados**; cada parte se mide contra el suyo y no se compensan:

| Parte | Fases | Tope | Qué entra |
|---|---|---|---|
| Simulación | 3 y 5 | ≤ 50 ms con 10⁵ plantas (ADR-0002 P9) | Pasos diarios internos (hidrología, suelo, vegetación, cultivos, colonos, acuífero, otros diarios) y el clima del cierre, incluida la foto del microclima; también el aviso de la foto de H (0,9–3,2 ms medidos, SP-7b) |
| Publicación | 7 | ≤ 10 ms (ADR-0010) | Lo que el cierre añade a la publicación del paso |
| Total | | 60 ms | Un cierre de 58 ms cumple solo si cada parte está bajo su tope |

**Reparto de los 50 ms:** la foto del microclima tiene **6 ms** en paralelo (ADR-0023 D5; estimado, sin medir). Si no cabe, primero vegetación y el agua mantienen las sumas por celda de microclima y después se agranda la celda. Sigue abierto el resto del reparto entre sistemas (ADR-0013): el paso diario de suelo no está medido (TR-suelo-007).

## Presupuestos de guardado (ADR-0012, P8; provisionales, en la máquina de medición)
| Qué | 4 km | 8 km | Medido en SP-9 (estado sintético, 4 / 8 km) |
|---|---|---|---|
| Archivo | ≤ 150 MB | ≤ 300 MB | 38,6 / 225,9 MB |
| Parada de la simulación (desde el vertical slice, con G-2) | ≤ 50 ms | ≤ 250 ms | 22 / 122 ms (copia en la frontera, G-2); 0,49 / 2,19 s congelando (G-1) |
| Guardado completo en segundo plano | ≤ 2 s | ≤ 6 s | 0,74 / 3,5 s |
| Carga | ≤ 5 s | ≤ 15 s | 1,26 / 5,46 s |

Faltan por medir una partida real, la lectura de la GPU en la parada, el hash del pie y la memoria (criterios 6 a 8 de ADR-0012). **MVP (decisión del usuario, 2026-12-03; notas de ADR-0012):** el guardado mínimo (`partida/guardado`, P1) es **sin compresión** (archivos 3–3,5 veces mayores, aceptado: unos 135 MB con 10⁶ plantas y 400–460 MB estimados con 10⁷ a 4 km); el presupuesto de archivo (P8) se exige desde el vertical slice. Es en modo congelado y se acepta su parada (~0,5 s a 4 km, medida con compresión; sin comprimir no está medida), con «Guardando…» visible antes de la parada. El presupuesto de parada de 50 ms y la copia en segundo plano (G-2) se exigen desde el vertical slice, y el formato en disco puede cambiar sin compatibilidad hasta entonces (P15). La foto del microclima añade 8,4 MB (4 km) antes de comprimir (ADR-0023 D6), no incluidos en las medidas.

## Presupuestos de la vista previa (ADR-0016; provisionales, sin medir)
Ningún spike los ha medido: el prototipo `geometria-uniones` solo midió la forma de las uniones con tramos rectos. Se miden en la primera historia de la herramienta de caminos (criterios 4 y 5 de ADR-0016); si fallan tras optimizar, se revisa D7 (alternativa 2) antes de construir el resto de herramientas.

| Qué | Presupuesto | Dónde corre | Caso |
|---|---|---|---|
| Geometría del fantasma | ≤ 2 ms de CPU, percentil 95 por fotograma | Hilo principal, dentro de los 16 ms del fotograma | Peor plano de CA-83 (1 km, 40 nodos) |
| Consulta de vista previa (validación, costes, plano de terraformación) | percentil 95 < 100 ms por consulta | Hilo de trabajo de `Presentation`; una en vuelo y una pendiente | Planos de CA-83 y CE-88 |
| Captura de lo publicado (`WorldCapture`) | ≤ 0,5 ms por consulta | Hilo principal | El mismo |
| Memoria de una captura | ~0,4–1,2 MB (100–300 trozos × 4 capas × 1 KB) más la columna completa de esos trozos; sin crecer en 1.000 consultas seguidas | — | Plano de 1 km |
| Hilo de simulación | Sin coste por paso nuevo: publicar la red y las caras solo al editar, y un `CanApply` por comando en la fase 1 | Hilo de simulación | — |

Los 2 ms del fantasma y los 0,5 ms de la captura salen del «resto ≥ 6 ms para render e interfaz» del hilo principal en tormenta (tabla siguiente): compiten con el render (SP-8, sección «Fotograma y GPU mínima»).

## Presupuestos del hilo de simulación (ADR-0002, P9; 1.000 colonos en el equipo de referencia)
| Qué | Presupuesto | Notas |
|---|---|---|
| Paso normal, sin contar el agua | p99 ≤ 4 ms | Medido ≤ 0,4 ms con carga sintética; el margen es para rutas, índices y resto: reparto provisional 3 + 0,5 + 0,5 ms (R11) |
| Cierre del día con 10⁵ plantas | ≤ 50 ms de simulación (fases 3 y 5); la publicación del cierre (fase 7) tiene sus 10 ms aparte | 1 hilo: 50–55 ms; paralelizado con particiones fijas (D6) baja con los hilos |
| Efecto del cierre a 50x | 6 pasos de retraso una vez cada 12 s reales (0,4 % de tiempo real) | Pierde tiempo real, no pasos |
| Coste de la simulación en el hilo principal | ≤ 0,5 ms por fotograma | Planificar, drenar colas, intercambiar publicaciones |
| Hilo principal en tormenta | agua hasta 10 ms (4 ms en régimen normal); resto ≥ 6 ms para render e interfaz | ADR-0001 D14; el render, medido en SP-8 |
| Pasos autorizados pendientes | T = máx(1, ⌈2 × pasos_por_s / 60⌉) (4 a 50x) | ADR-0002 D8 (P5) |

Con 4–8 hilos, el cierre de 10⁶ plantas puede acercarse a 50 ms (riesgo de ADR-0002): se repite en el equipo de referencia.

## Rutas y pasos de frontera (SP-6b; provisionales, en el portátil)
Fuente: [`spike-rutas-b.md`](../30-investigacion/spike-rutas-b.md) (PARCIAL), ADR-0014, 0015 y 0028 (aprobados) y notas de ADR-0002 del 2026-12-07. Criterios de tiempo juzgados con 4 hilos.

**Reparto provisional** del p99 ≤ 4 ms del paso normal (R11): **rutas 3 + índices 0,5 + resto 0,5**. **Sigue reabierto** en su parte de rutas (2026-12-07). SP-6c ([`spike-rutas-c.md`](../30-investigacion/spike-rutas-c.md), negativo) descartó el campo local de la casa; SP-6d ([`spike-rutas-d.md`](../30-investigacion/spike-rutas-d.md), parcial) resuelve el pico del ocio (≤ 7,7 ms, con los 4 puntos más cercanos y sin desfase del ocio) y confirma los índices, pero el p99 de rutas en pasos normales es 37–40 ms. El criterio 4 de ADR-0014 queda en **«tope propio provisional»** (R34), no cumplido en sentido estricto. El desfase de salida es solo el del turno (R33). Reparto definitivo, cuando haya hardware objetivo.

| Qué | Medido en SP-6b (sin R1) |
|---|---|
| Rutas por paso, p99 | 35–55 ms con 4 hilos (154 ms con 1); frente a 3 ms: **no cumple** |
| Determinismo; guardar y cargar | mismo hash con 1–24 hilos; 5 cortes sin diferencias |
| Exceso de ruta (modelo estimado, dilatación 2) | máximo 23,2 %, mediana ≤ 2,9 % (tolerancia: máximo 25 %, R2; mediana ≤ 5 %, R12) |
| Campos con retraso fijo | sin esperas con 180 pasos y 2 hilos de fondo; se fijan **270 pasos** (R8) |
| Memoria de rutas | ≈ 96 MB a 4 km y ≈ 197 MB a 8 km, más 7–13 MB por buscador |
| Índices y asignación, paso normal (ADR-0015 y 0028, frente a 0,5 ms) | 0,22–0,28 ms p99; cobertura del cambio de turno 3,2–4,8 ms; recuento de franja < 0,4 ms |

**Pasos de frontera** (R9, topes provisionales; no cuentan en el p99):

| Clase | Al día | Tope | Medido |
|---|---|---|---|
| Cambio diario | 1 | ≤ 25 ms | 14–20 ms |
| Cambio de turno | 2 | índices ≤ 5 ms + el lote de rutas con su tope | índices 3,2–4,8 ms |
| Frontera de franja | 7 | índices ≤ 5 ms + el lote de rutas con su tope | índices ≤ 4,8 ms |
| Crecida general (≥ 64 sectores) | ≤ 20 en un día de crecida, una por lectura de la lámina | ≤ 200 ms a 4 km | 29–180 ms |

**Topes propios por tipo de búsqueda** (R31 y R34, provisionales; en `data/`, `route_boundary_step_budget_ms`; se comprueban al medir y no cortan búsquedas):

| Tipo de paso | Tope | Medido en SP-6d (4 hilos, portátil) |
|---|---|---|
| Comedor de las 13:00 con crecida | ≤ 200 ms | 139–197 ms (el paso 780, frontera de franja, 220) |
| Tráfico durante la crecida | ≤ 60 ms | 38–48 ms |
| Camino terminado | ≤ 80 ms | 60 ms |
| Porteadores | ≤ 20 ms | 11,4 ms (p99 de un día sin cambios; pasos de hasta 22) |

**Riesgo:** el cierre del día con barro midió hasta 65 ms (14–65 ms de barro más 2–4 ms de aristas), por encima de los 50 ms de simulación; se mide en la historia de `roads.daily`.

## Fotograma y GPU mínima (SP-8; provisionales, en el portátil, greybox)
Fuente: [`spike-render.md`](../30-investigacion/spike-render.md) (PARCIAL), ADR-0017 D11, ADR-0018 y ADR-0019 (aprobados). 1080p, vista media; el agua no se ejecutó en el mismo fotograma: se suman las cifras de SP-7b y ADR-0001.

| Medida | 50x con lluvia | Tormenta |
|---|---|---|
| GPU del render | 1,15 ms | 1,00 ms (0,94 con toda la degradación) |
| GPU con el agua sumada (5,6 / 10 ms) | 6,75 ms | 11,0 ms |
| CPU del fotograma (1,85 medido + 4 de hipótesis) | ≈ 5,9 ms (p99 ≈ 7,1) | — |

**GPU por parte** (ADR-0017 D11; el solver del agua va aparte):

| Parte | 50x con lluvia (ms) | Tormenta, escalón 0 → 9 (ms) |
|---|---|---|
| Superficie del agua | 0,11 | 0,11 |
| Terreno, caminos y acequias | 0,51 | 0,41 → 0,42 |
| Instancias (plantas y colonos; sin edificios ni montones) | 0,06 | 0,06 → 0,01 |
| Sombras | 0,18 | 0 |
| Cielo, niebla y procesado | 0,05 | 0,05 |
| Clima (lluvia) | 0,02 | 0,07 → 0,04 |
| Interfaz, marcas, fantasma y capas | 0,12 | 0,14 → 0,18 |
| Fondo (viewport vacío) | 0,08 | 0,08 |

La CPU del motor de la tabla de D11 se midió con bloques de plantas de 64 m. Con los **128 m** decididos (R4, `instance_block_size_m`), dibujar los lotes cuesta 0,29 ms con 10⁵ plantas y 0,36 ms con 10⁶; los colonos, 0,14 ms (p99 0,24); las instancias tienen 1,5 ms provisionales de CPU del hilo principal (ADR-0018, «Rendimiento»). Sombras: 0,17–0,38 ms de GPU con el sol girando, techo 2,5 ms; cielo, niebla y procesado, techo 1 ms; clima, techo 1 ms (ADR-0019).


- **El agua decide la GPU mínima:** es el 83 % de la GPU con lluvia y el 91 % en tormenta. La escalera de degradación ahorra 0,24 ms de GPU y 0,6 ms de CPU del motor.
- **GPU mínima** (R6 y R10; ADR-0017 D11): **nivel de una GTX 1660** (≈ 0,45 veces la RTX 4070 Laptop) con **≥ 30 fps** en todo; recomendada RTX 3060 / RX 6600; 60 fps en la de referencia. Estimación por proporción publicada, **sin medir**. En la mínima, la tormenta a 50x queda al borde de los 30 fps y el margen solo puede salir del agua o de subir la mínima.
- El escalón de degradación del terreno se conserva (R5).
- Sin medir: el solver en el mismo fotograma, edificios, montones, arte real y `Presentation`.

| Escalón de equipo | GPU (frente a la RTX 4070 Laptop) | 1x sin lluvia | 50x con lluvia | 50x en tormenta | fps objetivo |
|---|---|---|---|---|---|
| Referencia (provisional, R3) | RTX 4070 Laptop (1,0×) | ≈ 8,5 ms | ≈ 10,1 ms | ≈ 14,5 ms | 60 en todo |
| Recomendada | RTX 3060 de escritorio / RX 6600 (≈ 0,75–0,9×) | ≈ 9,4–11,3 ms | ≈ 11,2–13,5 ms | ≈ 16,1–19,3 ms | 60; en tormenta a 50x se admite bajar hasta 30 |
| Mínima | nivel GTX 1660 (≈ 0,45×) | ≈ 18,9 ms | ≈ 22,4 ms | ≈ 32,2 ms | ≥ 30 en todo |

Tiempos estimados con el render con arte real en 4,5 ms en el portátil (ADR-0017 D11).

## Lo que falta medir
| Qué | TR | Spike |
|---|---|---|
| ~~Coste por paso de colonos y cierre del día~~ (medido con carga sintética; repetir con rutas y asignación reales y en el equipo de referencia) | TR-nec-001, TR-veg-003, TR-clima-004, TR-tiempo-004 | SP-2 hecho; SP-6 |
| ~~Almacenamiento de entidades~~ (SP-3 hecho; decisión: tablas propias) | TR-veg-001, TR-atrib-003 | SP-3 hecho |
| Viaje encadenado: pérdida de tiempo en tramos de 10–100 m con logística real (objetivo 0 %) | TR-ltrans-003 | escenario de SimCli (ADR-0002, criterio 11) |
| ~~Rutas con la cola por paso y caché~~ (SP-6, SP-6b). Faltan: p99 con las salidas de R1, una jornada sensible a un cambio de solo coste, el cierre con barro y otro equipo | TR-ctrans-001 a 003, TR-ocio-002 | ADR-0014, criterio 4 |
| ~~Humedad y acuífero~~ (SP-7 y SP-7b). Faltan: vertido de la lluvia pendiente fundido en la entrada de lluvia (≤ 5 %), tope del hueco, caras cerradas, 8 km y otra GPU | TR-agua-009 | ADR-0013, primera historia |
| Coste del paso diario de suelo y reparto de los 50 ms del cierre | TR-suelo-007 | primera historia |
| Foto del microclima: coste con vegetación y agua reales, y con obras en todo el mapa; tolerancia del valle | TR-clima-003 | primera historia del microclima (ADR-0023, criterios 3, 5 y 6) |
| Publicación del cierre contra sus 10 ms | TR-capas-005, TR-panel-001 | primera historia de publicación (ADR-0010) |
| Fantasma (≤ 2 ms p95), consulta de vista previa (p95 < 100 ms) y captura (≤ 0,5 ms) | TR-trazado-001, 010; TR-terra-011 | primera historia de la herramienta de caminos (ADR-0016, criterios 4 y 5) |
| Canales con el núcleo real, activación dispersa y render; repetir sin acequias TFx frente a TF; coste de un `ChannelEdit` con TF | TR-agua-015 | historia de acequias; ADR-0020, criterios 1 y 5 |
| ~~Courant al reabrir una compuerta y oscilación de un depósito profundo~~ (S-7f, S-7g; remedio adoptado). Faltan: tormenta repartida en horas y a 4 km con el remedio en la GPU, y otras máquinas | TR-agua-024 | primera historia del agua |
| Tamaño del búfer de transferencia de la GPU con la lámina de 16 MB y la foto de H de 8 MB | TR-agua-022 | primera historia del agua |
| ~~Render: terreno a 8 km, vegetación, sombras, presupuesto del fotograma~~ (SP-8, greybox). Faltan: revisión de capturas, arte real, edificios y montones, el agua en el mismo fotograma, medir la GPU mínima (R10) y otro equipo | TR-render-001, 003; TR-veg-007; TR-luz-003 | ADR-0017 a 0019 |
| ~~Guardado y carga~~ (SP-9, estado sintético). Faltan: partida real, parada con la lectura de la GPU, hash del pie y memoria | TR-guardado-004 | ADR-0012, criterios 6–8 |
| ~~Generación en CPU~~ (SP-1, SP-1b). Faltan: días de G, importación en Terrain3D y otra máquina | TR-mapa-002 | ADR-0009, SP-8 |

## Reglas de diseño para que quepa (principio 5)
- Lo que no cambia en el paso no se calcula en el paso: índices por evento (huecos, demandas, reservas, plantas elegibles; ADR-0015), valores efectivos al leer (atributos, aforo), contenido de zonas por franja.
- Lo diario va en el paso diario y lo lento por trozos activos (agua y suelo dispersos por zonas activas).
- Las vistas leen publicaciones; no recorren la rejilla entera por fotograma (TR-capas-001, TR-panel-001).
- Si algo no cabe, se baja la resolución o la cadencia, con tolerancia declarada (microclima en rejilla gruesa), nunca el efecto local.

## Preguntas abiertas
1. [PREGUNTA] Equipo de referencia definitivo (decisión 12, R-04; provisional el portátil, R3), medida de la GPU mínima (modelo fijado por R10, estimado) y reparto definitivo de los 4 ms del paso (provisional, R11). El portátil de ADR-0001 es la referencia de los presupuestos de ADR-0002, 0009, 0012 y 0013, y de los provisionales de ADR-0016 (que remite aquí para la máquina de referencia). El reparto del fotograma de ADR-0017 D11 es una medida en greybox, provisional; no hay presupuesto aprobado de memoria total y de GPU (revisión del 2026-12-02).
2. Cerrada (decisión del usuario, 2026-11-30): 500 colonos vivos con margen ×2 (conflicto C4).
3. [PREGUNTA] Qué velocidad máxima debe sostener la colonia objetivo (tiempo, pregunta 3).
