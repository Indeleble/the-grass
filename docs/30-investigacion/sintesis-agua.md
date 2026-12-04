---
titulo: Síntesis de la investigación del agua — para decidir una sola vez
sistema: transversal
estado: borrador
fecha: 2026-11-29
relacionados: [docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/30-investigacion/spike-agua-optimizacion-tormenta.md, docs/30-investigacion/spike-agua-subrejilla-embalses.md, docs/30-investigacion/spike-agua-cfl-local-acequias.md, docs/30-investigacion/spike-agua-refinado-local.md, docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/agua-realismo-y-renuncias.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: sesión en paralelo sintesis-agua (sin usuario delante), sin medidas ni código nuevos
---

# Síntesis de la investigación del agua

## Decisiones del usuario (2026-11-29)
El usuario eligió **la opción recomendada en las 12 decisiones** de la sección 4:
- **W1** Paquete **P1**: G a 2 m en GPU.
- **W2** Cálculo a 2 m (no a 8 m).
- **W3** Todas las obras finas funcionan en cualquier posición; acequia mínima de 0,5 m como canal de cara.
- **W4** El paso de la tormenta se reparte en varios fotogramas: **excepción a S1 solo para el agua**.
- **W5** Tormenta de diseño repartida en 1–3 h; α = 0,85 en datos.
- **W6** Embalses automáticos descartados (las presas del jugador siguen como obstáculo).
- **W7** Meandro cerrado: renuncia aceptada.
- **W8** GPU con compute obligatoria (la gemela en CPU, solo para pruebas y /soak-test).
- **W9** Tolerancia entre máquinas (regla 17 de hidrología), sin coma fija.
- **W10** Asentamiento no explícito, más unos días de G al generar si caben en los 60 s.
- **W11** 4 km de referencia del presupuesto; 8 km con pérdida de tiempo real.
- **W12** Fenómenos lentos (realismo percibido, erosión, freático): se deciden al propagar a hidrología.

Hidrología **no se cambia** todavía por esto: se hará con los ADR de la sección 6.

**Actualización (2026-12-04, decisión del usuario; notas posteriores de ADR-0001 y ADR-0020).** Los spikes S-7f ([`spike-estabilidad-agua.md`](spike-estabilidad-agua.md)) y S-7g ([`spike-remedio-agua.md`](spike-remedio-agua.md)), posteriores a esta síntesis, hallaron que el núcleo de G oscila en agua quieta y honda. Se adopta `factor_cfl_2d` = 0,8 y la difusión θ = 0,9 de de Almeida, solo en la superficie (en `data/`), con +17 a +28 % por paso donde manda la superficie. Las cifras de abajo son **sin el remedio**. La tormenta de S-4 se valida ahora frente a la 2D de 0,5 m en coma flotante (IoU y volumen; el pico, dato), no frente a la 2D de 2 m con enteros (S2); se acepta la IoU 0,86 en la meseta del hidrograma.

Junta en un solo documento los ocho spikes del agua y los dos estudios. **No hay medidas nuevas.** Cada cifra cita su ficha:

| Clave | Ficha |
|---|---|
| S-1 | `spike-terreno-agua-caminos.md` |
| S-2 | `spike-agua-metodo-unico.md` |
| S-3 | `spike-agua-gpu-multirresolucion.md` |
| S-4 | `spike-agua-render-paso-local.md` |
| S-5 | `spike-agua-optimizacion-tormenta.md` |
| S-6 | `spike-agua-subrejilla-embalses.md` |
| S-7 | `spike-agua-cfl-local-acequias.md` |
| S-8 | `spike-agua-refinado-local.md` |
| S-9 | `spike-agua-fotogramas-optimizacion.md` |
| EA | `estado-del-arte-agua.md` (con sus correcciones del 2026-11-27) |
| RR | `agua-realismo-y-renuncias.md` |

S-9: medido (ver ficha); decisiones en ADR-0001 D14–D16.

Marcas: **M** = medido con reloj; **E** = estimación (trabajo contado o cuenta propia, sin reloj). Máquina de todo lo medido: el portátil (i7-13700HX y RTX 4070 Laptop). Valle sintético de 4 km con celda de 2 m, salvo indicación.

## 1. Lo que ya está decidido y no se reabre
- **Agua 2D en todo el mapa**, sin zonas declaradas por el jugador ni red de entidades. El jugador abre cauces nuevos al terraformar. Cualquier refinado tiene que ser automático (S-3, Restricciones). La 1D compuesta queda excluida.
- **El mismo método a cualquier velocidad** (`partida/tiempo`, regla 10). Cada paso del mundo es atómico.
- **A1–A6 (2026-11-27):**
  - 10x como máximo;
  - fidelidad: IoU ≥ 0,9 y error del pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma;
  - cantidades enteras de 0,1 L con balance exacto;
  - asentamiento no explícito;
  - la 1D, solo como plan B.
- **S1:** 10x se mide con la mediana. En los pasos que no caben se pierde tiempo real; no se reparte un paso entre dos fotogramas.
- **S2:** la tormenta se compara con la 2D de 2 m, no con la de 0,5 m.
- **S7:** se acepta perder tiempo real en las crecidas que no lleguen a 10x.
- **S8:** de momento, la tormenta va con G sola, perdiendo tiempo real. El paso local por trozos (L) no se adopta.
- **S10:** la única máquina de referencia es el portátil. La GPU mínima queda como estimación (S-4 §6).
- **S11:** el retardo de lectura es R = 3 y vive en datos.
- **S3–S5 y S9** ya están cumplidas: los spikes 4 y 5 midieron lo que pedían.
- **S6:** la GPU objetivo mínima es una gama media de unos 4 años (RTX 3060 o RX 6600). Con S10, solo se estima.
- **Presupuestos:**
  - GPU: 4 ms por fotograma a 60 fps, lectura incluida (= 10x con un paso de 60 s por fotograma);
  - CPU: 250 ms de agua por segundo real con 16 hilos (S-3, criterios).
- **Determinismo:** mismo hash en la misma máquina. La igualdad entre PCs no se exige (S-2, Restricciones). Hidrología, regla 17, admite tolerancia.
- **Edificios = obstáculo de cota elevada** (`construccion/edificios`, regla 10):
  - la cota sube con los cimientos y con los muros;
  - el agua rodea el edificio o pasa por encima;
  - sin abertura (Q15);
  - las cotas cambian en la fase 1 del paso, por cientos y sin recalcular el mapa.
- **Ríos y cauces son orografía:** se avisa, pero no se prohíbe construir sobre ellos (edificios, caso 18).

## 2. Lo que se sabe

### 2.1 Velocidad, fidelidad y determinismo por método
Velocidad = la mayor que cabe en el presupuesto, con la mediana. Tormenta = 20 mm en todo el mapa con escorrentía del 100 / 25 / 5 %, en 1 h.

| Método | Estiaje | Primavera | Pico | Tormenta 100 / 25 / 5 % | Fidelidad | Determinismo y balance | Fuente |
|---|---|---|---|---|---|---|---|
| **G**: 2D explícita a 2 m, en GPU (render a la vez, R = 3, α = 0,7) | 0,96 ms · 41x **M** | 2,8–3,9 ms · 10–14x **M** | 3,1–4,1 ms · 9,8–12,8x **M** | 145 / 94 / 39,5 ms · 0,28 / 0,43 / 1,0x **M** | Hidrograma: IoU 0,929, pico ≤ 0,2 %. Tormenta repartida frente a 2 m: ≤ 0,8 % | Mismo hash con y sin render; balance 0. Entre fabricantes: no medido | S-4 §1–2; S-5 P1; S-7 |
| G con α = 0,85 (un dato) | — | — | 3,69 ms (−9 %) **M** | 126 / 79 / 32,5 ms (−13 a −18 %) **M** | Cumple todo salvo la tormenta de golpe en un paso (11,0 %) | Igual que G | S-7 P3 |
| G + D: conmuta al CFL local por caras cuando hay ≥ 200 subpasos | = G | = G | 4,08 ms (= G, mismo hash) **M** | 84 / 58 / 39 ms (−42 / −39 / 0 %) **M** | Sin medir en la gemela. El CFL local deja +51 % de agua en la llanura tras la bajada y falla la tormenta de golpe | Determinista | S-7 P1 |
| 2D a 2 m en CPU (gemela de G) | 1,0x **M** | 0,27x **M** | 0,23x **M** | 0,01 / 0,02 / 0,05x **M** | La de G | Mismo hash con 1–16 hilos | S-3 §1 |
| M: multirresolución automática 8/2 m en CPU | 2,9x **M** | 0,45x **M** | 0,34x **M** | 0,02 / 0,06 / 0,22x **M** | Hidrograma: IoU 0,929 | Mismo hash; balance 0 | S-3 |
| **sg8**: subrejilla de 8 m sobre el relieve de 2 m | 48–72x **E** | 31–47x **E** | 30–44x **E** | 2,5–3,7 / 3,2–4,8 / 4,7–7,0x **E** | Hidrograma: IoU 0,940. Tormenta en 3 h: +3,1 %, IoU 0,960. Tormenta de golpe: **+130 %** | Mismo hash, también con ediciones | S-6 |
| **rl8**: sg8 + refinado automático a 2 m (colonia grande) | — | — | 16–25x **E** | 1,8–2,8x **E** (100 %) | La de sg8 en el cauce. Obras finas: §3 | Mismo hash; ediciones exactas | S-8 §5 |
| 8 m agregada (la cota media del bloque), en GPU | — | — | — | 22 / 23 / 38x **M** | Hidrograma: IoU 0,847, **no cumple** | Balance 0 | S-3 |
| 1D compuesta + mapa de cota | > 1000x **M** | 318x **M** | 373x **M** | no aplica | IoU 0,86; frente 10–17 % tarde | — | S-2 (excluida) |

### 2.2 Otros resultados que sirven a la decisión
- **El coste lo fija el CFL de las ondas de gravedad, no el paso del mundo.** Con 30 a 180 s, el coste por segundo de mundo casi no cambia (S-2). Esa física no se ve: dura menos de un segundo real a 1x (RR §0, **E**).
- **Lo que no funcionó:**
  - lagos de nivel horizontal (B): ×1,00, descartados (S-5 P0; S-6);
  - paso local por trozos (L): ahorra ×2,4 de trabajo en la tormenta, que en GPU daría ~0,5–1,5x **E**, y cuesta +10–12 % en el cauce (S-4);
  - bloqueo temporal: +9–11 % (S-5);
  - trozo de 8×8: no ahorra tiempo (S-7);
  - la implícita mínima de S-2: no conserva el agua.
- **Ninguna palanca exacta baja el pico de G de ~3,7 ms** (S-5 P2; S-7). El reloj de la GPU varía entre 1080 y 2475 MHz según la carga: cualquier cifra en ms depende de la carga a la que se mide (S-5, hallazgo 6).
- **La tormenta no cabe con ningún método a 2 m.**
  - Repartir la lluvia en 1–6 h no la abarata: la primera lluvia activa todo el mapa y unas pocas pozas fijan los subpasos (S-5 P1; S-6).
  - Sí cambia mucho la avenida: los picos son un 13–77 % menores que con todo en un paso (S-5 P1).
- **Con G sola y 1 paso por fotograma, la tormenta del 100 % da fotogramas de 147–170 ms** (S-5 P1). Son ~6–7 fps, con una velocidad conseguida de ~1,1x.
  - Cuenta propia (**E**): 2 h de mundo (1 h de lluvia + 1 h) duran ~18 s reales, frente a ~2 s a 10x.
  - Con la lluvia repartida en 6 h: ~70 s frente a ~7 s.
- **Obstáculos de cota elevada:**
  - en G cuestan ~0 (≤ 0,1 ms con hasta 10 000 celdas) y son exactos y deterministas;
  - lo que cuesta es la física que provocan: una presa que corta el valle sube el pico un 8 % (S-5 P3).
- **Acequia de 0,5–1 m como canal en las caras de la celda de 2 m:**
  - error ≤ 1,3 % y llegada con 0–3 min de retraso (S-7 P4);
  - tallada en la celda, llega un 40–80 % más tarde;
  - sin zanja, no llega.
- **Meandro cerrado** (λ = 400 m, amplitud 200 m): la 2 m se aparta de la 0,5 m (IoU 0,70, pico +36 %).
  - Es convergencia lenta con la resolución: a 1 m, pico +18 % (S-8 §6).
  - Afecta igual a G, a sg8 y a rl8. No hay arreglo barato.
- **Asentamiento no explícito:**
  - 0,61 s a 4 km en el cauce y la llanura (S-2 B);
  - en las depresiones desconectadas retiene un 12–19 % menos que el explícito y llena mal las charcas pequeñas (S-3 §5).
- **Enteros de 0,1 L:** balance 0 exacto; IoU 1,000 frente a float32 (S-2 C).
- **Lectura asíncrona del resumen con R = 3:** 0 esperas. La lámina completa (16 MB) llega en 1 fotograma sin bloquear (S-4).
- **Los tirones de ~450 ms son del sistema, no del juego** (S-7 P6).
- **GPU mínima** (**E**, S-4 §6): en pico, RTX 3060 ~8–12x y RX 6600 ~5,5–8x.
- **Mapa de 8 km** (**E**, RR §2.3): con G, pico ~5–6x y tormenta ~0,06x.

## 3. Paquetes viables, del más realista al más barato
Todos comparten:
- enteros de 0,1 L;
- obstáculos de cota elevada;
- R = 3;
- asentamiento no explícito;
- el mismo resultado a cualquier velocidad.

| | **P1. G a 2 m** (recomendado) | P2. rl8: 8 m con refinado automático a 2 m | P3. sg8s: 8 m, obstáculos llevados a la cara | P4. G a 2 m + D (variante de P1) |
|---|---|---|---|---|
| Método | 2D explícita en GPU, núcleo fusionado, despacho directo; gemela en CPU para las pruebas | Subrejilla de 8 m que refina sola a 2 m las celdas gruesas partidas por una barrera de ≥ 0,10 m; dos niveles de tiempo | Subrejilla de 8 m; cada obstáculo se lleva a la cara gruesa más cercana | P1 + CFL local por caras en los pasos de ≥ 200 subpasos |
| Resolución publicada | 2 m | 2 m (cota única por cada celda gruesa sin refinar) | 2 m (cota única por cada celda de 8 m) | 2 m |
| Obras finas | **Todas exactas a 2 m**: muros en cualquier orientación, bancales con pretil, filas de casas (S-6, columna «2 m») | Cumplen muro recto y diagonal (fuga 0), bancal con pretil (69–70 % frente a 72 %), fila interior (−16 %) y casas. **Fallan los bancales sin pretil** en extensión, no en volumen (S-8 §3) | **Muro diagonal: fuga del 66,6 %; bancal con pretil: IoU 0,22; fila interior: +56 %** (S-8 §3) | Como P1 |
| Acequias de 0,5–1 m | Canal de cara, medido: ≤ 1,3 % (S-7) | Su caballón se refina (38 %); canal de cara sobre la parte refinada sin medir | Sin medir | Como P1 |
| Tormenta del 100 % | 0,28x **M**: ~6–7 fps durante la tormenta, o se pierde tiempo real (§4, decisión 4) | 1,8–2,8x **E** | 2,4–3,7x **E** | 0,47x **M** (84 ms) |
| Pico / estiaje | 9,8–12,8x / 41x **M** (con α = 0,85: 3,69 ms) | 16–25x **E** / — | 28–41x **E** / — | = P1 |
| Edificios | Cota elevada, ~0 de coste **M** | Las casas sueltas no refinan; las filas, poco (S-8 §5) | Bien (S-6) | = P1 |
| Lo que el jugador **no** vería | La tormenta fuerte a velocidad alta. El meandro cerrado como en la realidad (todos los paquetes) | Bancales sin pretil que guardan agua al pie de cada escalón; lámina fina y secado peores (IoU tras la bajada 0,38–0,56, S-6); tormenta de golpe (+130 %) | Muros diagonales y bancales con pretil que no retienen; lo mismo que P2 | Igual que P1, salvo que la tormenta va casi al doble. Mientras D está activo, la llanura retiene más agua tras la bajada |
| Riesgos | Margen nulo en el pico de la 4070; GPU mínima por debajo de 10x **E**; determinismo entre fabricantes sin medir | **Todas sus cifras son estimaciones sin reloj ni GPU**. El coste sube con las hectáreas de bancales (+68 % en el pico con 20 ha). La GPU en dos niveles no está construida | Ver lo que el jugador no vería; todo estimado | Fidelidad de la conmutación sin medir; umbral que depende del mapa |
| Complejidad | **Baja**: el prototipo de GPU ya existe (S-4, S-5) | Media-alta: interfaz, subciclado, listas incrementales, tope o aviso de coste | Media | Alta: tres núcleos más, listas e intercalado |

**Recomendado: P1 (G a 2 m)**, con canal de cara para las acequias y α en datos. Por qué:
- Es el único paquete medido con reloj y con el render a la vez.
- Es el más fiel: cumple el hidrograma y todas las obras finas a 2 m sin trucos.
- Es el más simple de construir.
- Su renuncia es la velocidad durante las tormentas fuertes. Según la sección 0 de RR, en ese momento es lo que menos realismo quita.
- P2 es la alternativa si esa lentitud no se acepta, pero hay que medirla antes (§5).
- P4 es una optimización que se puede añadir más tarde sobre P1 sin cambiar de método.

**Descartados con datos:**
- 8 m agregada: no cumple la fidelidad del hidrograma;
- M: 0,34x en el pico;
- lagos de nivel horizontal (B): ×1,00;
- L: no hace caber la tormenta;
- 1D compuesta: excluida por la premisa;
- equilibrio por cuencas: renuncia a toda la dinámica (RR, paquete 7).

**Sin medir y de desarrollo alto:** la subrejilla semiimplícita tipo 3Di (RR, paquete 4). Es la única vía conocida hacia la tormenta a ≥ 10x (~13–40x **E**).

## 4. Decisiones que tiene que tomar el usuario
1. **Decidida (2026-11-29): P1.** Paquete.
   - Opciones: P1 / P2 / P3 (P4, como mejora posterior de P1).
   - **Recomendado: P1.**
2. **Decidida (2026-11-29): cálculo a 2 m.** ¿Celda de cálculo de 8 m con el relieve de 2 m? (EA, pregunta 1).
   - Se sigue de la decisión 1: sí con P2 y P3, no con P1.
   - **Recomendado: no; cálculo a 2 m.**
3. **Decidida (2026-11-29): todas, acequia mínima de 0,5 m como canal de cara.** Obras más finas que la celda gruesa que tienen que funcionar en cualquier posición** (S-6; RR, pregunta 4).
   - Candidatas: muros en cualquier orientación, bancales con pretil, bancales sin pretil, filas de edificios, acequias (ancho mínimo 0,5 / 1 / 2 m).
   - **Recomendado: todas, con acequia mínima de 0,5 m como canal de cara.** Solo P1 las cumple todas.
4. **Decidida (2026-11-29): (b), excepción a S1 solo para el agua.** La tormenta fuerte en pantalla. Con S1 tal como está, un paso de ~145 ms ocupa un fotograma: ~6–7 fps durante la tormenta (S-5 P1). Opciones:
   - (a) aceptarlo;
   - (b) excepción a S1 solo para el agua: repartir el paso en varios fotogramas, con 60 fps y la tormenta a ~0,25–0,4x;
   - (c) además, P4 para casi doblarla.
   - **Recomendado: (b).** Es una consecuencia de S1 que las fichas no habían hecho explícita.
5. **Decidida (2026-11-29): repartida en 1–3 h, α = 0,85 en datos.** Hietograma de diseño de la tormenta** (forma y duración; es de `clima`; S-5).
   - Opciones: lluvia repartida en 1–3 h / todo en un paso.
   - **Recomendado: repartida**: es más realista y permite α = 0,85 (−9 % en el pico, −13 a −18 % en la tormenta, S-7). Con todo en un paso, α queda en 0,7.
6. **Decidida (2026-11-29): descartados.** Embalses automáticos (B).
   - **Recomendado: confirmar el descarte** (×1,00 en dos spikes).
   - Las presas del jugador ya funcionan en G como obstáculo (S-5 P3).
7. **Decidida (2026-11-29): (a), renuncia aceptada.** Meandro cerrado. Opciones:
   - (a) aceptarlo como renuncia de cualquier paquete;
   - (b) medir la 0,25 m para saber si la 0,5 m es una referencia válida;
   - (c) que la generación del mapa no cree meandros tan cerrados (propuesta de diseño, sin estudiar).
   - **Recomendado: (a).**
8. **Decidida (2026-11-29): sí, obligatoria.** ¿GPU con compute (Vulkan) obligatoria? El agua en CPU no pasa de 0,34x en el pico (S-3).
   - **Recomendado: sí.** La gemela en CPU queda solo para las pruebas y el /soak-test.
9. **Decidida (2026-11-29): tolerancia entre máquinas.** ¿El mismo resultado entre máquinas distintas? (RR §2.7).
   - Opciones: tolerancia, como ahora (regla 17) / núcleo de coma fija (+20–50 % **E**).
   - **Recomendado: tolerancia.**
10. **Decidida (2026-11-29): (b) si cabe en los 60 s de generación.** Asentamiento de las depresiones desconectadas. Opciones:
    - (a) el no explícito tal cual (−12–19 %);
    - (b) el no explícito y después unos días de G al generar.
    - En (b), un día en estiaje son ~1,4 s (1440 pasos × 0,96 ms, cuenta propia **E**), pero las charcas desconectadas solo se llenan si llueve.
    - **Recomendado: (b)**, si cabe en los 60 s de generación.
11. **Decidida (2026-11-29): 4 km de referencia; 8 km con pérdida de tiempo real.** Mapa de 8 km.
    - Opciones: se admite perdiendo velocidad (G: pico ~5–6x **E**) / el agua se dimensiona para 4 km.
    - **Recomendado: 4 km como referencia del presupuesto; 8 km, con pérdida de tiempo real.**
12. **Decidida (2026-11-29): se deciden al propagar a hidrología.** Fenómenos lentos fuera del método (RR, preguntas 1–3): ¿realismo percibido o de ecuaciones?, erosión, afloramientos del freático.
    - No cambian la elección del método.
    - **Recomendado: decidirlos después, al propagar a hidrología.**
    - Nota: la infiltración dentro de la tormenta (Green–Ampt, < 1 % **E**) bajaría la escorrentía real por debajo del 100 % y, con ella, el coste de la tormenta (con el 5 %, G ya va a ~1x).

## 5. Medidas que faltan
- **Para P1: ninguna imprescindible.** Opcionales:
  - repartir el paso de tormenta en varios fotogramas, si se elige 4 (b): horas;
  - relajar el asentamiento con G, si se elige 10 (b): horas;
  - fidelidad de la conmutación D en la gemela, si algún día se añade P4: horas.
- **Para P2 sí hay una imprescindible:** rl8 en GPU, con reloj y con el render. Todas sus cifras son trabajo contado, con una banda de ×1–1,5 sin comprobar (S-8, pregunta abierta). Coste: días, por la complejidad media-alta (dos niveles e interfaz en compute).
- **Para P3:** las mismas que P2, pero sin el refinado.

## 6. ADR que saldrían una vez decidido
Cada ADR tiene que citar sus TR. Faltan dos TR (obstáculos y acequias, S-5 y S-7), y la especificación de obras hidráulicas aún no existe.
1. **Método del agua** (TR-agua-001, 003, 004, 009): el paquete elegido, con GPU en el `RenderingDevice` principal, núcleo fusionado, despacho directo (el indirecto es inutilizable tal como se probó, S-3) y gemela en CPU obligatoria.
2. **Determinismo y unidades** (TR-agua-007, TR-determinismo-001):
   - enteros de 0,1 L;
   - los subpasos del paso k se fijan con el resumen del paso k − R;
   - sin despacho indirecto;
   - tolerancia entre máquinas.
3. **Tiempo y presupuesto** (con `partida/tiempo`): 10x con la mediana; pérdida de tiempo real; qué pasa con la tormenta en pantalla (decisión 4); carga fija a la que se miden los ms de GPU.
4. **Tormenta** (TR-agua-004, 009): hietograma, α en datos y, si llega, P4.
5. **Obstáculos del agua** (TR nuevo): cota elevada por celda, aplicada con un despacho al empezar el paso.
6. **Canales más finos que la celda** (TR nuevo; pide antes la especificación `agua/obras-hidraulicas`): canal de cara con su ancho y cota.
7. **Asentamiento** (TR-agua-010): no explícito, con o sin relajación con G.
8. **Rejilla y resolución del terreno** (TR-mapa-001, TR-terra-005): celda de 2 m; altura en float32 o entero de 32 bits (S-1).
9. **Publicación del agua a los demás sistemas** (TR-agua-005): resumen por trozo en cada paso y lámina completa asíncrona.

## Preguntas abiertas
Ninguna. Las doce de la sección 4 las decidió el usuario el 2026-11-29 (la recomendada en todas); ver «Decisiones del usuario». Hidrología no cambia todavía por el agua: se hará con los ADR.
