---
titulo: ADR-0013 — Humedad del suelo y acuífero
sistema: transversal
estado: borrador
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/agua-nucleo.md, docs/30-investigacion/spike-humedad-acuifero.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/agua/hidrologia/pruebas.md, docs/10-sistemas/agua/riego/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md]
sustituye: nada
origen: sesión en paralelo adr-humedad (sin usuario delante); fuente principal, el spike SP-7 (PARCIAL)
---

# ADR-0013 — Humedad del suelo y acuífero

## Resumen
El agua del suelo (F2, F3, F4 y F7 de hidrología) se calcula con un núcleo entero en la GPU junto al agua superficial, idéntico bit a bit a su gemela en C#, y el acuífero (F5), por tramo en la CPU con solución exacta. Este ADR propone además **cuándo** corre ese núcleo (repartido en el día o en un bloque diario), la unidad del agua del suelo, el método de integración que cierra P8 de ADR-0002 y las propagaciones a hidrología que hacen falta. **Nada está decidido:** las recomendadas van aplicadas y marcadas; el usuario decide.

## Fecha de la decisión
Pendiente (borrador del 2026-12-01).

## Última verificación
2026-12-01, frente al prototipo de SP-7 en Godot 4.7.2 mono y a las especificaciones aprobadas de hidrología, suelo, vegetación, riego y tiempo (por secciones).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-agua-017 | Humedad y acuífero: la opción más optimizada, previsiblemente en la GPU junto al agua, con gemela en CPU y lectura de suelo y vegetación en la fase 3 | D1 (GPU junto al agua, gemela entera idéntica), D2 (cuándo corre), D8 (lectura de H para la fase 3 del cierre) |
| TR-agua-009 (resto) | Presupuesto de coste de la humedad y el acuífero | D2 y «Rendimiento»: 2,06 ms de GPU por subpaso a 4 km (**M**), N = ⌈4k⌉ subpasos por día de juego; presupuesto propuesto en datos |
| TR-suelo-007 | Coste de la actualización diaria de todo el mapa; activación dispersa coherente con hidrología | **Parcial.** D1: hidrología es densa (SP-7 M7: 100 % de trozos activos), así que suelo no puede apoyarse en una lista de trozos activos del agua; lee la foto de H por referencia. El coste del paso diario propio de suelo no se midió (pendiente) |
| TR-tiempo-005 | Tasas de varios días naturales en un paso diario (P8 de ADR-0002) | D5: cubo exponencial por subpaso + F7 explícita, n = 4 por día natural; D6: F5 exacta. Solo la parte de hidrología; las tasas propias de suelo (TR-suelo-002) no se midieron |
| TR-agua-018 | Extracción de los pozos al acuífero: reloj y orden dentro del paso diario | Parcial. D6: el acuífero se resuelve en la CPU en el cierre del día, tramo a tramo y pozos en orden de identificador; el comando es de ADR-0003 y de obras hidráulicas |
| TR-determinismo-004 | Cantidades exactas en unidad mínima | D3: agua del suelo en 0,1 L más un resto de denominador 65 536; balance exactamente 0 |
| Premisa `CLAUDE.md`, Arquitectura | `src/Simulation` sin Godot; balance en `data/` | D1: el contrato y la gemela en `Simulation`; el núcleo de GPU en `src/WaterGpu` (ADR-0001 D13) |

No cubre: TR-suelo-002 (integración de F3 y F5 de suelo), TR-agua-021 (ya resuelto por C3 en ADR-0002), el formato del guardado (ADR-0012) ni el render de la humedad (ADR-0017).

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono |
| Ensamblado | Simulation (contrato, planificación, acuífero y gemela) y `TheGrass.WaterGpu` (núcleo de GPU) |
| Capa | Núcleo |
| APIs de Godot usadas | Solo en el adaptador, las de ADR-0001 (dispositivo principal, cómputo en GLSL con despacho directo, `BufferGetDataAsync`, buffers de almacenamiento), más aritmética entera de 32 bits con `umulExtended` en GLSL |
| Verificación | Sin verificar con Context7. Medido en SP-7 con Godot 4.7.2 en un `RenderingDevice` **local** y sin render; en el dispositivo principal, sin medir |
| Qué probar antes de dar por buena la decisión | Los seis puntos de «Criterios de validación», sección «Antes de aprobar» |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (aprobado: solver, cola, R, `src/WaterGpu`), ADR-0002 (aprobado: fases, subfases 2a–2c, cierre del día, C3), ADR-0004 (aprobado: unidades, `DetMath`), ADR-0008 (aprobado: rejilla, trozos, sitio reservado a las capas de humedad), ADR-0010 (aprobado: foto diaria de la capa Humedad, forma B). Lee de ADR-0006 (aprobado) la cobertura y el consumo de las plantas. Ninguno DESCONOCIDO |
| Permite | ADR-0012 (guardado: qué estado del suelo y del acuífero se guarda), ADR-0017 (render: tinte de humedad del terreno) |
| Bloquea | Las épicas de humedad y acuífero de hidrología y las de suelo, vegetación, cultivos, riego y pozos, que leen H o el acuífero |
| Nota de orden | No sustituye ningún ADR (ver «Encaje con los ADR aprobados»). Necesita propagaciones a hidrología (aprobada) antes de implementarse; se listan en «Propagaciones necesarias» |

## Contexto
### Problema
Hidrología (regla 17, F0) calcula la humedad del suelo, la humedad lateral y el acuífero «con paso diario» sobre 4·10⁶ celdas (4 km a 2 m). Ese paso lee y escribe la lámina, que vive en la GPU (ADR-0001) y solo llega a la CPU R pasos después. Hay que decidir dónde corre, cuándo, con qué aritmética, cómo llega H a suelo, vegetación, cultivos y riego, y cómo se integran las tasas de varios días naturales (P8) sin que el balance dependa de `dias_por_estacion` (regla 4 de tiempo, CA-28).

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0001:** lámina en enteros de 0,1 L en la GPU; los demás ven el agua con R = 3 pasos de retardo; gemela obligatoria; solo despacho directo; el adaptador no contiene reglas ni valores; presupuesto de agua de 4 ms por fotograma, 10 ms al repartir una tormenta (D14).
- **ADR-0002:** paso de 60 s (1.440 por día); la simulación puede ir hasta R pasos por delante del agua; el paso k necesita el resumen de k − R y, si no ha llegado, espera; cola del agua en orden de paso; el cierre del día no se trocea y cabe en 50 ms con 10⁵ plantas; orden del cierre hidrología → suelo → vegetación → cultivos; paso diario diferido (C3) solo para los estados de hidrología; a 50x, 2 pasos por fotograma y un día cada 12 s reales.
- **ADR-0004:** lo que se conserva es entero en unidad mínima (agua: 0,1 L); `float` prohibido en `Simulation`; reales en `double` con `DetMath`; toda división deja su resto en un acumulador.
- **ADR-0008:** trozos de 16×16; rejilla densa en la CPU ≤ 128 MB a 4 km; una capa densa nueva actualiza su tabla.
- **ADR-0010:** la capa Humedad es de cadencia diaria, foto inmutable (forma B) con su paso de origen.
- **Hidrología (aprobada):** F2 es un evento (no lleva `factor_calendario`); E, T, P, lateral y descarga son tasas lentas (× k); nada crea ni destruye agua; garantía del pilar 1 (CA-10c).
- **Riego (aprobada):** regar a mano es un aporte al suelo durante el día y elige celdas por su H (regla 4).
- **Criterio del usuario (memoria del proyecto):** el agua, lo más realista posible, y no decidir hasta tener todas las técnicas y sus renuncias.

### Spike
`docs/30-investigacion/spike-humedad-acuifero.md` (SP-7), resultado **PARCIAL**. Una sola máquina (i7-13700HX, RTX 4070 Laptop). **M** = medido, **E** = estimado.

| Dato | Valor |
|---|---|
| Núcleo en GPU, 4 km | 2,06 ms por subpaso (**M**, dispositivo local, sin render, cota superior): 16,4 / 51,6 / 61,8 ms por día con N = 7 / 25 / 37 |
| Núcleo en CPU denso | 18,0 ms por subpaso con 8–16 hilos (**M**): 451 ms por día con N = 25; con 1 hilo, 86–99 ms por subpaso |
| CPU dispersa | Mediana de trozos activos 100 % (**M**): no ahorra |
| Equivalencia GPU–gemela | Hash idéntico a 4 km con N = 7, 25 y 37 (**M**) |
| P8, subpasos explícitos | Error 0,20 / 0,11 / 0,062 / 0,029 con n = 1 / 2 / 4 / 8: no cumple 0,02 (**M**) |
| P8, cubo exponencial (`double`) | 0,050 / 0,027 / 0,014 con n = 1 / 2 / 4: cumple con n = 4 con 10, 15 y 90 días (**M**); en entero, sin medir |
| F5 | Exacta: error < 1e-6 (**M**) |
| Lectura | H `uint16` (8 MB) 3,4 ms y sumas por trozo (61 KB) 0,07 ms, bloqueantes (**M**); asíncrona en el dispositivo principal, sin medir |
| Balance | 0 exacto en todas las ejecuciones (**M**) |

Hallazgos que este ADR tiene que resolver: (2) con W en 0,1 L los flujos pequeños se truncan a 0; (4) bajo una lámina permanente la recarga depende de `dias_por_estacion`; (6) el día de humedad (52 ms) no cabe en R = 3 a 50x; (8) F7 en paralelo cambia «pareja a pareja».

### Análisis propio de este ADR (sin medir; se valida antes de aprobar)
Tres cosas que el spike no vio y que cambian las opciones:

1. **Un retardo propio R_h no evita perder tiempo real a 50x.** El núcleo diario tiene que correr en la cola del agua entre el paso p (último del día) y el p + 1, porque lee y escribe la lámina exacta de p. Mientras corre (52 ms de GPU ≈ 6 fotogramas a 10 ms, 13 a 4 ms), el agua del paso p + 1 no empieza; la simulación solo puede ir R pasos por delante y el paso p + R + 1 necesita el resumen de p + 1. A 50x la simulación se detiene ahí, lea quien lea H y cuando la lea. Pérdida: ~0,1–0,2 s por día de juego (cada 12 s reales), un 1–2 % (**E**, cuenta propia). Las opciones A (R_h ≈ 20) y A′ (R_h = R) del spike son, en la práctica, la misma: ambas pierden ese tiempo.
2. **El golpe diario no es solo coste.** Con un bloque diario, todo lo que el núcleo intercambia con la lámina entra o sale de una vez a medianoche: la evaporación libre (42,6 mm con 15 días por estación, casi la lámina visible de un arroyo: pregunta abierta 6 de hidrología), la pérdida del cauce por su lecho (hasta 120 mm en grava) y la descarga del acuífero (con el ejemplo de F5, 6.000 m³ de golpe en las celdas del cauce de un tramo: una ola diaria en vez de un caudal base). Con N subpasos repartidos en el día, cada golpe es N veces menor.
3. **La tormenta y la infiltración no coinciden en el tiempo.** Desde el 2026-11-29 la lluvia entra repartida en 1–3 h, pero F2 infiltra una vez al día «la lámina al empezar el paso 2, incluida la lluvia del día». Si la infiltración llega horas después de la lluvia, en una ladera el agua ya ha corrido y no se infiltra casi nada: se pierde el ejemplo de F2 (62,5 de 70 mm) y el efecto de la vegetación en las tormentas (pilar 1). Hace falta decir cómo ve F2 la lluvia de la tormenta.

## Decisión
**[PREGUNTA: aplicada la recomendada en D1–D12; el usuario no ha elegido.]** Las alternativas de cada punto están en «Alternativas consideradas».

### D1. Dónde: núcleo entero en la GPU junto al agua, denso, con gemela idéntica
- F2, F3, F4 y F7 corren en sombreadores de cómputo del mismo dispositivo y la misma cola que el agua, sobre la lámina del solver. Aritmética **solo entera** (32 bits, fracciones Q16, productos con `umulExtended`).
- La gemela es la misma aritmética en C#, en `src/Simulation`, rama a rama. Dado el mismo estado de entrada, **GPU y gemela dan el mismo hash** (no hace falta tolerancia). Como la lámina que reciben viene del agua superficial, que entre GPU y gemela solo coincide con tolerancia (ADR-0001 D11), el hash de la partida sigue valiendo para «misma máquina y mismo solver».
- Sin activación dispersa: todo el mapa en cada subpaso.
- El acuífero (pocos tramos) vive en la CPU (D6).

### D2. Cuándo: subpasos repartidos en el día (recomendada, A1)
- La humedad deja de ser un bloque a medianoche. Sus N subpasos por día de juego se reparten de forma uniforme entre los 1.440 pasos del día: como mucho un subpaso de humedad por paso de mundo, **dentro de la petición del agua de ese paso** (subfase 2b de ADR-0002), justo después de sus subpasos de agua. No es una cadencia nueva del bucle.
- El calendario de subpasos es función solo del número de paso, de N y de R_h: no depende del reloj, de la velocidad ni de los fotogramas. Cada subpaso integra el tiempo transcurrido desde el anterior (Δt = pasos transcurridos × k / 1.440 días naturales), así que el primer día parcial sale exacto sin regla especial. Usa la fecha del inicio de su paso (ET0, estación).
- **Día de humedad adelantado R_h pasos:** el último subpaso del día d corre con el paso p − R_h (p = último paso del día) y en ese paso se pide la foto de H y las sumas de percolación. El cierre del día (fase 3 de p) las usa; si no han llegado, espera (como `WaitSummary`). `R_h` va en `data/` **[PREGUNTA: aplicada la recomendada, 20 pasos]**: son 10 fotogramas a 50x para una lectura asíncrona de 8 MB, y solo desplaza 20 minutos de mundo la frontera del día de humedad.
- Consecuencia: **suelo, vegetación y cultivos no se difieren.** Leen en el cierre del día d la H de ese mismo día, como dicen sus especificaciones (suelo S5; vegetación, regla 24). ADR-0002 D5 no cambia.
- Coste por fotograma: 2,06 ms de GPU en uno de cada ~58 pasos (uno de cada 29 fotogramas a 50x). Cuenta dentro del presupuesto de agua del fotograma; si no cabe, se reparte como la tormenta (ADR-0001 D6) **[PREGUNTA: aplicada la recomendada]**.

### D3. Unidad del agua del suelo: 0,1 L más un resto de denominador 65 536
- El agua del suelo de una celda es `W_f` = W en unidades f = 0,1 L / 65 536, en `uint32` (900 mm caben: 2,36·10⁹ < 2³²). Equivale a un entero de 0,1 L más un resto de acumulador racional de denominador 65 536 (ADR-0004 D3).
- **Todo lo que cruza entre almacenes (lámina ↔ suelo ↔ acuífero ↔ aportes) va en 0,1 L enteros** o en múltiplos fijos de f que suman 0,1 L enteros; lo que no llega a 0,1 L se queda en un **resto por celda** (`uint16`, < 65 536 f), que es estado, entra en el hash y en el guardado.
- Invariante de balance, exacto: Σ celdas (lámina × 65 536 + W_f + resto_f) + Σ tramos V_f + pendientes = constante ± entradas y salidas del mapa.
- La percolación se mueve en múltiplos de 4.096 f (1/16 de 0,1 L) para que la suma por trozo quepa en 32 bits (SP-7).
- No sustituye ADR-0004: ver «Encaje con los ADR aprobados».

### D4. F2: dos clases de infiltración
- **Infiltración de la tormenta (evento, sin k).** En el primer paso de una tormenta, una pasada del núcleo calcula por celda `I = min(lluvia de la tormenta, capacidad, hueco)` con el hueco de ese momento, la suma a W y deja el exceso como **lluvia pendiente** de la celda; los pasos de agua de la tormenta vierten ese exceso en la lámina según el hietograma, con reparto entero de suma exacta. Es la F2 aprobada aplicada a la lluvia, que es de lo que habla su ejemplo.
- **Infiltración de la lámina que ya hay (tasa lenta, × k).** En cada subpaso, una celda con lámina infiltra `min(lámina, capacidad × Δt, hueco)`. Cubre charcas, cauce, acequias (riego por gravedad) y el agua que escurre sobre suelo permeable. Resuelve el hallazgo 4: recarga y percolación van con el mismo reloj.
- Las dos son un cambio de hidrología (regla 17 y F2): ver «Propagaciones necesarias», P-1 y P-2.

### D5. Integración del cubo (cierra P8): exponencial por subpaso, n = 4 por día natural
- `subpasos_por_dia_natural` = **4**, en `data/` (técnico, validado; se guarda con la partida). N = ⌈4 × `factor_calendario`⌉ por día de juego: 5 con 90 días por estación, 25 con 15, 37 con 10.
- Dentro de un subpaso, con los coeficientes fijados al inicio, las pérdidas del cubo (E, T, P) son lineales en W: W decae de forma exponencial hacia su tope (capacidad de campo para P) y lo perdido se reparte entre E, T y P en proporción a sus coeficientes. F7 va explícita, después.
- En la GPU, e^−x sale de una **tabla entera** con interpolación lineal. La tabla se genera al arrancar en `Simulation` con `DetMath.Exp` (igual bit a bit en todos los equipos) y se sube al solver; es un valor técnico interno, con vector dorado. Su tamaño y su precisión (Q16 o más) se fijan al validar (criterio 1).
- Salida si la tabla entera no cumple: subpasos explícitos con n ≈ 16 (unas 4 veces el coste). Con D2 sigue cabiendo: un subpaso cada ~14 pasos.

### D6. Acuífero en la CPU, exacto, y descarga como caudal
- V por tramo en `long`, en unidades f. En el cierre del día: `V ← V·e^(−k·t) + ΣP/k·(1 − e^(−k·t))` con t = días naturales del día de juego. Los dos factores se calculan una vez por día con `DetMath.Exp` y se aplican en enteros; D = V + ΣP − V_nuevo, entero: balance exacto. Después, los pozos del tramo en orden de identificador (obras hidráulicas, F3).
- ΣP llega con la foto del día: sumas por trozo acumuladas en la GPU (61 KB).
- **La descarga D del día no entra de golpe:** se vierte en las celdas de cauce del tramo como un aporte igual en cada paso del día siguiente (0,1 L enteros, resto por tramo), igual que el caudal de entrada del río.
- **Tope del hueco del acuífero sobre P** (F3, sin medir): un factor por tramo (Q16), fijado en el cierre con el hueco de ese momento, escala la percolación del día siguiente; si aun así ΣP supera el hueco, el exceso sale ese mismo día como descarga. V nunca pasa de V_max y no se pierde agua **[PREGUNTA: aplicada la recomendada; cambia el matiz de F3, ver P-6]**.

### D7. F7 por recolección
Cada cara calcula q con el estado del inicio del subpaso y lo limita a **un cuarto** del agua cedible de quien da y a un cuarto del hueco de quien recibe (cuatro vecinos: la suma nunca pasa de lo que hay ni de lo que cabe). Las dos celdas de la cara calculan el mismo entero: balance 0 y resultado independiente del orden, de los hilos y del solver. Quien da desde la lámina da 0,1 L enteros. Las caras cerradas (muro, pared de roca, escalón vertical; regla 15) llegan como máscara por celda derivada en la CPU (sin medir).

### D8. Lectura de H y contrato con quien la lee
- Una vez al día (D2) vuelve la **foto de H**: `uint16` por celda (8 MB a 4 km), con su paso de origen. Es la que leen suelo, vegetación y cultivos en el cierre, por referencia, y es el mismo objeto que se publica a la vista como foto diaria de la capa Humedad (ADR-0010 D5, forma B): no se construye dos veces.
- **Vista de humedad para quien actúa durante el día (riego):** foto de H más una capa dispersa en la CPU con los aportes al suelo hechos desde el paso de la foto. Riego decide con esa vista; así no riega dos veces la misma celda. La capa dispersa es estado de hidrología (hash y guardado) y se vacía al llegar la foto siguiente.
- Ningún sistema lee W del solver. El tinte de humedad del terreno puede leer la textura de W directamente (forma D), si ADR-0017 lo quiere.

### D9. Entradas del núcleo
Todo le llega por la interfaz, en orden estable y en enteros; el adaptador no lee `data/` ni decide nada (ADR-0001).
- **Capas derivadas por celda** (W_max, W_campo, umbral de seco, capacidades de infiltración, percolación y lateral, tramo, máscara de caras): las calcula hidrología en `Simulation` desde la rejilla (ADR-0008) y los datos del sustrato y de caminos, y sube solo los **trozos sucios** tras una edición.
- **De vegetación:** cobertura y coeficiente de consumo por celda (T_plantas sin ET0), por trozos sucios tras su cierre del día.
- **Del clima:** ET0 de la fecha del paso y la tormenta (total y hietograma).
- **Aportes al suelo** (riego): se aplican en la GPU en el paso siguiente: llenan el hueco y el exceso pasa a la lámina en 0,1 L enteros.
- **Edición de la columna** (terraformación, regla 15): al cambiar W_max, W se recorta al nuevo tope y el exceso pasa a la lámina; lo hace el propio núcleo al recibir el trozo.
- **Agua visible** (cobertura 0 en F2–F4): el núcleo aplica el umbral `profundidad_visible_min_m` sobre la lámina del subpaso **[PREGUNTA: aplicada la recomendada; si los estados Con agua e Inundado llevan histéresis, habría que subir el estado del día anterior]**.

### D10. Estado, hash y guardado
Estado: `W_f` y resto por celda, lluvia pendiente (solo durante una tormenta), descarga pendiente y resto por tramo, V por tramo, sumas de percolación en curso, la capa dispersa de aportes de D8 y la última foto de H con su paso. Todo entra en el hash (ADR-0002 D11) con la exportación del solver en una frontera de paso. El formato es de ADR-0012.

### D11. Descartadas
CPU densa (B), CPU dispersa (C) y la mixta (D): ver alternativas.

### D12. Evaporación libre
E_libre se aplica en cada subpaso (tasa lenta, × Δt) con un resto por celda; un sitio evapora como suelo o como agua libre según tenga lámina **en ese subpaso** (hoy la regla dice «el mismo día»: P-4).

### Diagrama
```
fase 2 del paso k
  2a agua.entradas ── CellDeltas + aportes al suelo + trozos sucios (capas derivadas, cobertura)
  2b agua.paso ────── petición k: subpasos de agua [+ pasada de tormenta] [+ 1 subpaso de humedad si toca]
        │  cola del agua (hilo principal, ADR-0002 D7)
        ▼
   GpuWaterSolver / CpuWaterSolver: lámina ⇄ W_f, resto, lluvia pendiente, ΣP por trozo
        │  en el paso p − R_h: foto de H (uint16) + ΣP por trozo, asíncronas
        ▼
fase 3 del paso p (cierre del día)
  hidrología: acuífero F5 exacto + pozos → descarga del día siguiente, factor por tramo
  → suelo → vegetación → cultivos (leen la foto de H del día)      fase 3 de p + R: estados (C3, sin cambios)
```

### Interfaces
Internas de `src/Simulation` (no son ModApi). Nombres propuestos; amplían el contrato de ADR-0001, cuyos nombres eran también propuesta (`agua-nucleo.md`).

```csharp
namespace TheGrass.Simulation.Water;

// Soil work of one world step, fixed by the simulation; travels inside WaterStepInput.
public sealed class SoilStepInput
{
    public SoilSubstep? Substep;            // null on steps without a soil substep; carries dt (Q16 natural days) and ET0
    public StormInfiltration? Storm;        // set on the first step of a storm: total rain and hyetograph shares
    public SoilChunkUpdates DirtyChunks;    // derived layers, cover and plant demand, by dirty chunk
    public SoilWaterAdditions Additions;    // irrigation to soil, summed per cell in stable order
    public ReachInputs Reaches;             // per-reach percolation factor and per-step discharge
    public bool RequestMoisturePhoto;       // true on step p - R_h
}

// New members of IWaterSolver (same object, same queue, same device).
public interface IWaterSolver : IDisposable
{
    // ... members of ADR-0001 ...
    bool TryTakeMoisture(long step, out SoilMoisturePhoto photo);
    SoilMoisturePhoto WaitMoisture(long step);   // blocking fallback, keeps determinism
}

public sealed class SoilMoisturePhoto      // immutable; also the published daily layer (ADR-0010, form B)
{
    public long Step { get; }
    public ReadOnlyMemory<ushort> MoistureQ16 { get; }       // H per cell
    public ReadOnlyMemory<uint> PercolationByChunk { get; }  // in units of 4096 f
}

public static class SoilSubstepPlanner
{
    // Pure function of the step counter and parameters.
    public static SoilSubstep? Plan(long step, SoilParameters parameters);
}
```

Los mods no ven nada de esto: actúan con comandos y leen H por la publicación.

### Pautas de implementación
- El núcleo de humedad **debe** usar solo aritmética entera, la misma rama a rama en GLSL y en C#. **No debe nunca** usar `float` ni funciones de coma flotante, tampoco en la GPU.
- GPU y gemela **deben** dar el mismo hash con la misma entrada; todo cambio del núcleo se hace en los dos a la vez y pasa esa prueba.
- El agua del suelo **debe** guardarse en unidades f (0,1 L / 65 536). Todo traspaso entre lámina, suelo, acuífero y aportes **debe** ser de 0,1 L enteros (o múltiplos fijos de f que sumen 0,1 L enteros), con el resto en el resto de la celda o del tramo. **No debe nunca** descartarse un resto.
- El calendario de subpasos de humedad **debe** salir solo del número de paso y de los parámetros. **No debe nunca** depender del reloj, de la velocidad ni de cuándo llegó una lectura.
- Un paso de mundo **no debe** llevar más de un subpaso de humedad.
- El cierre del día **debe** usar la foto de H pedida en p − R_h; si no ha llegado, **espera**. **No se usa nunca** otra foto.
- Ningún sistema **debe** leer W del solver: solo la foto de H y la vista de humedad de hidrología, con su paso.
- El adaptador de GPU **no debe nunca** leer `data/`, calcular capas derivadas ni decidir subpasos.
- La tabla de e^−x **debe** generarse con `DetMath.Exp` en `Simulation` y tener vector dorado; cambiarla es cambiar el resultado (sube la versión, ADR-0004 D11).
- F5 **debe** calcular sus factores con `DetMath` y aplicarlos en enteros; el estado del acuífero **no debe nunca** ser `double`.
- `subpasos_por_dia_natural`, `R_h` y el presupuesto por fotograma **deben** estar en `data/`.

## Encaje con los ADR aprobados
- **ADR-0004 — no hay que sustituirlo.** D1 fija «Agua: 0,1 L» y añade que «una magnitud nueva declara su unidad mínima con el mismo criterio; no se añaden unidades por ADR». Lectura propuesta: el agua del suelo sigue siendo agua en 0,1 L, y lo que este ADR añade es un **resto de acumulador de denominador 65 536 por celda** (ADR-0004 D3), almacenado junto al entero en un `uint32`. La conversión es exacta (factor entero 65 536, como el 100 entre agua y cm³) y ningún traspaso se hace por debajo de 0,1 L. El almacenamiento en 32 bits es el de una rejilla, como la lámina de ADR-0001 y la altura de ADR-0008; las sumas se hacen en `long` con `checked`. La frase literal de sus pautas («cm³, g, 0,1 L (agua), ms») y la de ADR-0001 («toda cantidad de agua debe ser un entero de 0,1 L») quedan matizadas: si el usuario lo quiere por escrito, basta una **nota posterior** en admin en ADR-0004 (como la del conflicto C1 en ADR-0001), sin tocar ninguna decisión.
- **ADR-0001 — ampliación, no cambio.** Su pregunta 9 deja la humedad a este ADR. Se amplía `IWaterSolver` y `WaterStepInput` (nombres que ya eran propuesta), sube la memoria de GPU y el adaptador sigue sin reglas ni datos. La excepción a S1 (repartir en fotogramas) se usa igual.
- **ADR-0002 — sin cambios con D2.** El subpaso de humedad va dentro de la petición del agua (D3 de ADR-0002); el cierre y C3 quedan como están; P8 se cierra con el número que ADR-0002 dejó a SP-7. Con la alternativa A2 habría que añadir suelo, vegetación y cultivos a la cadencia `diferido` (D5 de ADR-0002 dice «hoy solo hidrología»: cabe sin sustituirlo, pero cambia tres especificaciones).
- **ADR-0008 — actualizar su tabla** (nota en admin): la fila «Humedad del suelo y acuífero» pasa a «W y resto en el solver (GPU o gemela); en la CPU, foto de H `uint16`: 8 MB a 4 km, 32 MB a 8 km». El total denso queda en ~104 / ~416 MB, dentro de 128 / 512.
- **ADR-0010 — sin cambios.** La foto de H ya es la foto diaria de la capa Humedad.

## Alternativas consideradas
### Del lugar y el momento
#### A1 (recomendada): GPU, subpasos repartidos en el día
- Descripción: D1 y D2.
- Pros: nunca espera a ninguna velocidad; 2 ms en un fotograma de cada 29 a 50x; suelo, vegetación y cultivos leen la H de su día sin diferirse (ADR-0002 intacto); los intercambios con la lámina se reparten en N veces (sin ola diaria del acuífero ni golpe de evaporación: responde a la pregunta 6 de hidrología); la lluvia puede caer a su hora; la salida de n ≈ 16 sigue cabiendo; es lo más cercano a un proceso continuo.
- Contras: **el calendario repartido no se midió** (el núcleo por subpaso sí: es el mismo); cambia «con paso diario» de la regla 17 y F0 de hidrología (aprobada); el día de humedad va desplazado R_h pasos respecto al calendario; M1 se midió con la lámina fija durante el día.

#### A2: GPU, bloque diario tras el último paso del día (A y A′ del spike)
- Descripción: los N subpasos seguidos en la cola, entre el paso p y el p + 1. H llega en p + R_h; suelo, vegetación y cultivos pasan a diferidos (o leen la H del día anterior).
- Pros: es exactamente lo medido en SP-7; respeta la letra de «paso diario».
- Contras: a 50x pierde ~0,1–0,2 s por día con cualquier R_h (análisis 1; **E**); mantiene los golpes de medianoche sobre la lámina (análisis 2) y deja abierta la pregunta 6 de hidrología; obliga a diferir tres sistemas (cambia sus especificaciones y amplía C3) o a darles una H un día de juego atrasada (seis días naturales con 15 días por estación); la descarga del acuífero necesita igualmente repartirse en el día siguiente.
- Por qué no se recomienda: cuesta lo mismo en total y más en el peor fotograma, y toca más documentos aprobados que A1. Es la **salida** si A1 falla al medirla.

#### B: CPU densa en el hilo de simulación
- 451 ms por día con 16 hilos (**M**), nueve veces el cierre entero (50 ms). Además lee la lámina completa cada día, sube 32 MB de cambios y tiene que devolver por celda lo que el solver recorte (sin construir). Repartida en el día necesitaría la lámina en cada subpaso. Descartada por coste.

#### C: CPU dispersa
- 100 % de trozos activos tras las tormentas (**M**): no ahorra nada. Descartada con datos.

#### D: mixta (lo que toca la lámina en GPU, el cubo en CPU)
- F2 necesita el hueco del cubo y el cubo la infiltración: dos viajes por subpaso y la suma de los costes. Descartada por análisis, sin medir.

### De la unidad del agua del suelo
- **U1 (recomendada): 0,1 L más resto /65 536 en `uint32`.** D3. Converge (SP-7), cabe en 32 bits, no sustituye ADR-0004.
- **U2: mantener 0,1 L.** Medido: el error crece con los subpasos (0,25 → 1,0) porque la transpiración de invierno y otros flujos se truncan a 0. No cumple.
- **U3: 0,1 L con un resto por proceso y celda.** Equivale a U1 con más capas (E, T, P, lateral) y más memoria. Sin ventaja.
- **U4: sustituir ADR-0004 y afinar la unidad de toda el agua.** La lámina dejaría de caber en 32 bits en la GPU y habría que rehacer el núcleo medido de ADR-0001. Desproporcionado.

### De la integración (P8)
- **Cubo exponencial + F7 explícita, n = 4 (recomendada).** Cumple en `double`; falta en entero.
- **Subpasos explícitos, n ≈ 16.** Cumple por extrapolación (≈ 0,23/n, **E**); cuatro veces el coste. Salida.
- **Un paso explícito por día de juego.** Error 1,0 (la grava pierde toda la percolación). No cumple.
- **F5 por subpasos.** Cumple (≤ 0,0006), pero la exacta no cuesta nada y no depende de N.

### De la infiltración bajo una lámina (hallazgo 4)
- **(a) (recomendada) Infiltración de la lámina como tasa lenta; evento solo para la lluvia de la tormenta.** D4. Es la propuesta del world-builder en la pregunta 6 de hidrología; restablece el invariante y hace que el riego por gravedad no dependa de `dias_por_estacion`.
- **(b) Percolación limitada a lo infiltrado ese día.** Mantiene F2 como está, pero ata una tasa a un evento: bajo un cauce la recarga seguiría siendo «una capacidad por día de juego» y cambiaría con `dias_por_estacion` (menos que hoy, no cero).
- **(c) Dejarlo.** La recarga bajo cauces y charcas pasa de 690 a 1.646 mm por estación entre 10 y 90 días (**M**): rompe CA-28.

### De la lluvia de la tormenta y F2 (análisis 3)
- **(a) (recomendada) Infiltrar sobre la lluvia al empezar la tormenta y verter solo el exceso con el hietograma.** D4. Conserva el ejemplo de F2 y la escorrentía como «lo que el suelo no admite». Añade una lectura por celda en los pasos de tormenta, los más caros: **sin medir**.
- **(b) Cupo de infiltración por celda que la lluvia de cada paso va gastando.** Mismo resultado y mismo coste; más estado.
- **(c) F2 una vez al día sobre la lámina que quede.** Lo que hizo el prototipo. En ladera, la lluvia ya ha corrido cuando llega la infiltración.

### De F7
- **Recolección con límites de un cuarto (recomendada).** D7. Medida: balance 0, mismo resultado con 1–16 hilos y en GPU, converge a la referencia.
- **Pareja a pareja en el orden fijo de celdas** (texto actual). Secuencial: imposible en la GPU y sin particiones en la CPU.
- **Cuatro pasadas por dirección de cara**, cada una paralela y descontando lo ya movido. Conserva mejor la letra, cuesta cuatro pasadas laterales y el resultado depende del orden de las direcciones. Sin medir.

### De la lectura de H (solo con A2)
- Cadena diferida a p + R_h, o H del día anterior. Con A1 no hace falta ninguna.

## Consecuencias
### Positivas
- La opción más barata medida (8,7 veces menos que la CPU) y exacta frente a su gemela: la humedad no añade tolerancia a las pruebas.
- Ningún tirón ni espera por la humedad a ninguna velocidad (con A1); el cierre del día casi no gasta en hidrología (acuífero y entradas).
- P8 queda con número y método; F5, exacta.
- El invariante de `dias_por_estacion` se cumple también bajo cauces, charcas y acequias.
- Riego ve su propio riego durante el día.

### Negativas (costes aceptados)
- Más memoria de GPU: el prototipo usa 20 capas de 16 MB (320 MB a 4 km); empaquetadas, ~100–130 MB (**E**) sobre los ~144 MB del agua; a 8 km, cuatro veces más.
- La gemela cuesta 18 ms por subpaso con 8 hilos o más (450 ms por día de juego; 2,3 s con un hilo): SimCli y /soak-test se alargan.
- Cuatro propagaciones a hidrología aprobada (regla 17/F0, F2, F4, F7) y aclaraciones en riego, suelo y vegetación.
- El día de humedad no coincide con el día del calendario: va R_h pasos por delante.
- Los intercambios con la lámina siguen siendo pulsos, N veces menores que con el bloque diario (en un cauce de grava, del orden de centímetros cada ~58 pasos; **E**).
- Con otro solver u otra máquina, la humedad hereda la diferencia de la lámina (ADR-0001 D11).

## Riesgos
- **El cubo exponencial entero no cumple CA-28** → criterio 1 antes de aprobar; salida: n ≈ 16 explícito, que con A1 cabe.
- **El calendario repartido rinde peor de lo calculado en el dispositivo principal con render** (solo se midió el local aislado) → criterio 2; salida: A2.
- **La lectura asíncrona de 8 MB tarda más de R_h pasos a 50x** → R_h en datos; el cierre espera (pierde tiempo real, no determinismo).
- **La pasada de tormenta encarece los pasos de tormenta**, que ya no caben (ADR-0001) → criterio 3; salida: opción (c), con la renuncia dicha.
- **Los pulsos de intercambio se ven en acequias o cauces someros** → subir `subpasos_por_dia_natural` (dato); con A1 hay margen hasta ~16.
- **Tope del hueco del acuífero, máscara de caras de F7, tramos reales y edición de la columna: sin medir** → criterios 5 y 6, en la primera historia.
- **Suma de percolación por trozo cuando un trozo pisa dos tramos** → [PREGUNTA] técnica: dos sumas por trozo de frontera o reducción por tramo en la GPU; se decide al implementar.
- **Memoria de GPU a 8 km** (~0,5 GB más, **E**) → empaquetar las capas derivadas; medirlo con ADR-0001 D15 (`pack`).
- **P11 sigue abierta y no es de este núcleo:** la gemela del agua superficial prototipada usa `float` y `MathF.Cbrt`, que ADR-0004 prohíbe en `Simulation`. Hay que reescribirla con `double` y `DetMath` y medirla en otro equipo (primera historia del agua). El núcleo de humedad, entero, no tiene ese riesgo.
- **Una sola máquina y un solo fabricante de GPU** → la aritmética entera de 32 bits es la parte más portable del agua, pero no está medido.
- **/soak-test más lento** → se suma a la pregunta 4 de ADR-0001 (soak con la gemela).

## Rendimiento
- **GPU (4 km, máquina de referencia):** 2,06 ms por subpaso (**M**, cota superior). Por día de juego: 10 / 52 / 76 ms con 90 / 15 / 10 días por estación (N = 5 / 25 / 37; **E** a partir del coste por subpaso; con el núcleo explícito se midieron 51,6 y 61,8 ms para N = 25 y 37). El cubo exponencial entero, parecido (**E**: una consulta de tabla y una división más por celda).
- **Por fotograma (A1):** ≤ 2,06 ms en uno de cada ~58 pasos; pasada de tormenta, una por tormenta, del orden de un subpaso (**E**).
- **Presupuesto propuesto (TR-agua-009, resto), en `data/`:** ≤ 2,5 ms de GPU por subpaso de humedad a 4 km en la máquina de referencia, con el render; como mucho un subpaso por paso de mundo **[PREGUNTA: aplicada la recomendada]**.
- **CPU del juego:** acuífero (decenas de tramos, microsegundos), capas derivadas y cobertura solo de trozos sucios, vista de humedad dispersa. En el cierre del día, < 1 ms (**E**).
- **Lectura:** H 8 MB una vez al día (3,4 ms bloqueante **M**; asíncrona sin medir) y 61 KB de sumas.
- **Gemela:** 18,0 ms por subpaso con 8–16 hilos, 86–99 ms con uno (**M**).
- **Memoria:** GPU +100–130 MB empaquetado (**E**), 320 MB sin empaquetar (**M**, prototipo); CPU +8 MB (foto de H).
- **Guardado:** W (16 MB) + resto (8 MB) + tramos, sin comprimir a 4 km (**E**). Formato: ADR-0012.

## Determinismo y mods
- Misma semilla, mismos comandos, misma máquina y mismo solver → mismo hash, a cualquier velocidad y con cualquier reparto en fotogramas. El núcleo de humedad es además igual bit a bit entre GPU y gemela con la misma entrada, y con 1–16 hilos y con AVX-512, AVX2 o AVX desactivados (**M**).
- No usa números aleatorios.
- Mods: no ven el solver. Un mod de datos cambia parámetros del sustrato o `subpasos_por_dia_natural` solo si la partida es nueva (se guarda con la partida, como `paso_mundo_s`) **[PREGUNTA: aplicada la recomendada]**.

## Migración
No hay código en `src/`. El prototipo de SP-7 es desechable: núcleo y gemela se reescriben con TDD, con sus resultados como referencia.

## Criterios de validación
**Antes de aprobar (una tanda corta, «SP-7b», sobre el prototipo existente):**
1. **Cubo exponencial entero.** Con la tabla de e^−x: M1 repetida en la aritmética de la GPU con n = 4 y `dias_por_estacion` 10, 15 y 90: error de cada proceso ≤ 0,02 × máx(|referencia|, 5 mm); CA-10c se cumple en todos los casos; hash GPU = gemela; balance 0. Error de la tabla frente a `DetMath.Exp` ≤ 2⁻¹⁵ en todo su dominio (propuesto; se ajusta con el resultado de M1).
2. **Calendario repartido (A1).** A 50x, con la cola real, el dispositivo principal y el render: ninguna espera atribuible a la humedad en un año de juego; la foto de H llega antes del cierre con R_h = 20; mismo hash que la gemela con el mismo calendario.
3. **Tormenta.** Con la pasada de tormenta y la lluvia pendiente: el ejemplo de F2 (62,5 de 70 mm) sale exacto; coste añadido por paso de tormenta ≤ 5 % (propuesto).
4. **Invariante bajo lámina permanente.** Con la infiltración de la lámina como tasa: lo que cede una fuente permanente no cambia más de 0,02 entre 10, 15 y 90 días por estación (hoy: 690 frente a 1.646 mm).

**En la primera historia:**
5. Balance exactamente 0 con riego, edición de columna, tormenta, descarga y pozos; mismo hash antes y después de guardar y cargar.
6. Tope del hueco del acuífero, caras cerradas de F7 y trozos entre dos tramos: tests propios; CA-11 (alcance de la humedad lateral) con la forma por recolección.
7. Gemela: mismo hash con 1–16 hilos; /soak-test con semilla fija sin regresiones.
8. GPU: ≤ 2,5 ms por subpaso a 4 km con el render.

## Propagaciones necesarias
Todas son a documentos aprobados: se proponen con `/propagate-design-change` y se aplican en admin.

| # | Documento | Cambio propuesto |
|---|---|---|
| P-1 | hidrología, regla 17 y F0 | La humedad del suelo y la lateral pasan de «paso diario» a **subpasos fijos repartidos en el día** (`subpasos_por_dia_natural`); F0 conserva el orden 2–5 dentro de cada subpaso; el paso 6 (acuífero) y el 7 siguen diarios. La descarga del acuífero entra como caudal durante el día siguiente |
| P-2 | hidrología, F2, regla 17 y pregunta abierta 6 | Dos clases: infiltración de la tormenta (evento, sobre la lluvia, al empezar la tormenta; a la lámina solo va el exceso) e infiltración de la lámina existente (tasa lenta, × k). Cierra la primera mitad de la pregunta 6 |
| P-3 | hidrología, nota C3 de F0 | Quitar «los pasos 1 a 6 no se difieren» y decir: los pasos 2 a 5 corren en el solver junto al agua; el cierre lee la H pedida R_h pasos antes; solo el paso 7 es diferido. (Con A2: suelo, vegetación y cultivos pasan a diferidos; tocaría también suelo S5, vegetación regla 24, cultivos, tiempo regla 12 y ADR-0002 D5) |
| P-4 | hidrología, F4 y regla 11 | «Nunca las dos cosas el mismo día» → «en el mismo subpaso». La evaporación libre deja de ser un golpe diario: cierra la segunda mitad de la pregunta 6 |
| P-5 | hidrología, F7 | «Pareja a pareja en el orden fijo de celdas» → cada cara con el estado del inicio del subpaso, limitada a un cuarto del agua cedible y a un cuarto del hueco |
| P-6 | hidrología, F3 y F5 | Tope del hueco del acuífero: factor por tramo del inicio del día y exceso como descarga (si se acepta D6) |
| P-7 | hidrología, pregunta abierta 4, y `pruebas.md` | Piso del invariante: 5 mm por celda y estación (el usado en SP-7); CA-28 con n = 4 |
| P-8 | riego, reglas 4 y 6 | Aclaración: riego decide con la vista de humedad (foto + aportes desde la foto); el aporte se aplica en el paso siguiente |
| P-9 | `partida/tiempo`, Parámetros | `subpasos_por_dia_natural` y `R_h` como parámetros técnicos guardados con la partida |
| P-10 | ADR-0008, tabla de capas | Nota posterior con la fila de humedad (ver «Encaje») |
| P-11 | ADR-0004 (opcional) | Nota posterior: el agua del suelo lleva un resto de denominador 65 536 por celda |
| P-12 | `agua-nucleo.md`, `rendimiento.md`, `determinismo.md`, `rejilla-del-terreno.md`, registro TR | Borradores de arquitectura: ampliar el contrato del solver, el presupuesto, cerrar P8 y pasar TR-agua-017 y TR-tiempo-005 a activo |

## Revisión previa a la escritura
Sin subagentes (regla de ahorro de la sesión); `AskUserQuestion` no se usó (sesión sin ventana). Revisión propia:
- **Godot y C#:** las interfaces no exponen tipos de Godot; el núcleo de GPU usa las mismas API que el prototipo medido. La ampliación de `IWaterSolver` mantiene un solo objeto, una cola y un dispositivo. Sin verificar con Context7.
- **Arquitectura:** `Simulation` sin Godot; valores en `data/`; no pide carpetas ni ensamblados nuevos. No contradice ningún ADR aprobado si se acepta la lectura de ADR-0004 de «Encaje».
- **Lo más débil del borrador:** A1, la lluvia pendiente y la infiltración como tasa son análisis de esta sesión, no medidas. Por eso la recomendación pide medir antes de aprobar.
- **Sincronía con las especificaciones:** los nombres W, H, W_max, W_campo, P, D, V y `k_*` son los de hidrología. Nombres nuevos sin equivalente: `subpasos_por_dia_natural`, `R_h`, «lluvia pendiente», «vista de humedad». Los cambios de fondo van como propagaciones P-1 a P-9. Cultivos y obras hidráulicas no se leyeron: NOT ASSESSED para ellas.
- Conviene pasar el borrador por `technical-director` y `world-builder`, y `/architecture-review` en otra sesión.

## Preguntas abiertas
1. **[PREGUNTA: aplicada la recomendada]** Momento del núcleo: A1 (repartido en el día) o A2 (bloque diario). Recomendada: A1, tras el criterio 2.
2. **[PREGUNTA: aplicada la recomendada]** Unidad del agua del suelo: U1 (0,1 L + resto /65 536), sin sustituir ADR-0004; ¿se quiere la nota posterior en ADR-0004 (P-11)?
3. **[PREGUNTA: aplicada la recomendada]** Infiltración bajo lámina: (a) tasa lenta para la lámina y evento para la tormenta.
4. **[PREGUNTA: aplicada la recomendada]** Lluvia de la tormenta y F2: (a) infiltrar sobre la lluvia al empezar y verter el exceso.
5. **[PREGUNTA: aplicada la recomendada]** F7 por recolección con límites de un cuarto.
6. **[PREGUNTA: aplicada la recomendada]** P8: cubo exponencial con tabla entera, n = 4; criterio de la tabla (criterio 1); salida n ≈ 16.
7. **[PREGUNTA: aplicada la recomendada]** `R_h` = 20 pasos.
8. **[PREGUNTA: aplicada la recomendada]** Descarga del acuífero como caudal del día siguiente y tope del hueco por factor de tramo con exceso a descarga.
9. **[PREGUNTA: aplicada la recomendada]** Agua visible en el núcleo por umbral sobre la lámina del subpaso (D9).
10. **[PREGUNTA: aplicada la recomendada]** Presupuesto: ≤ 2,5 ms por subpaso; el subpaso cuenta en el presupuesto de agua del fotograma.
11. **[PREGUNTA: aplicada la recomendada]** `subpasos_por_dia_natural` se guarda con la partida y los mods no lo cambian en una partida empezada.
12. **[PREGUNTA]** Suma de percolación en trozos que pisan dos tramos (técnica; al implementar).
13. **[PREGUNTA]** Reparto de los 50 ms del cierre entre sistemas y coste del paso diario de suelo (TR-suelo-007, resto): sin medir.
14. **[PREGUNTA]** P11 de ADR-0002: gemela del agua superficial con `double` y `DetMath`, medida en otro equipo.
15. **[PREGUNTA]** Hardware objetivo (R-04) y memoria de GPU a 8 km.

## Recomendación
**No aprobar todavía.** Primero la tanda corta SP-7b (criterios 1 a 4), que mide lo que este borrador solo razona. Si pasa: **A1** — núcleo entero en la GPU junto al agua, con subpasos repartidos en el día, agua del suelo en 0,1 L más resto /65 536, cubo exponencial con n = 4, F5 exacta con descarga como caudal, F7 por recolección e infiltración en dos clases. Si el calendario repartido falla al medirlo: **A2** (bloque diario), aceptando ~1–2 % de tiempo real perdido a 50x y los golpes de medianoche. B y C, descartadas con datos. No exige sustituir ningún ADR aprobado.

## Decisión del usuario
Pendiente.
