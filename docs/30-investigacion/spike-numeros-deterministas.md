---
titulo: Spike — números deterministas (SP-4, mini)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: SP-4 de vision-general.md (fase 2 de /create-architecture), alcance reducido tras la revisión del technical-director (2026-11-30)
resultado: concluyente
---

# Spike: números deterministas (SP-4, mini)

Sesión en paralelo `spike-numeros`, sin usuario delante: las decisiones de alcance y los criterios son los recomendados, aplicados y marcados `[PREGUNTA: aplicada la recomendada …]`.

## Pregunta
¿Qué representación de los números reales (`double` con `System.Math`, `double` con funciones propias, tablas o coma fija de 64 bits) da **el mismo resultado bit a bit en la misma máquina** con 1 y con N hilos, con la resolución que piden atributos (≤ 1e-7 cerca de 100) y clima (± 1e-6), y a qué coste por llamada? Y, para las cantidades: ¿enteros de 64 bits en unidad mínima con un acumulador racional para k = 1461/240 reparten sin deriva y con margen de desbordamiento?

**De paso** (alcance de `vision-general.md`): si el resultado cambia entre una CPU con FMA y otra sin ella. Solo hay una máquina (x64); la CPU sin FMA se **simula** desactivando FMA/AVX en el JIT (`DOTNET_EnableFMA=0`, `DOTNET_EnableAVX2=0`, `DOTNET_EnableAVX=0`) y la ruta FMA3 de la biblioteca matemática del sistema (`_set_FMA3_enable(0)` de `ucrtbase.dll`). No es otra CPU: es la aproximación más cercana disponible.

**Fuera de alcance** (lo dejó fuera la revisión del technical-director): igualdad entre equipos distintos (solo la exige la generación, C6 y TR-mapa-009, que no usa trascendentes en las comparaciones), ARM, la función H del azar (ADR-0005; aquí se usa un hash de prueba) y el coste dentro del bucle real (SP-2).

## Requisitos que lo motivan
- TR-determinismo-003: reales deterministas, resolución ≤ 1e-7 a ~100, `double` en clima (± 1e-6), exp, log, raíz, trigonometría, normal y Weibull reproducibles o tabuladas.
- TR-determinismo-004 (y los que reúne: TR-terra-003, TR-alm-002, TR-nec-002, TR-obras-001, TR-edif-001, TR-trab-002, TR-suelo-005; TR-recur-002): cantidades exactas en unidad mínima, racionales donde haga falta.
- TR-tiempo-002: tiempo con aritmética exacta; el ADR fija el desbordamiento de 64 bits. TR-ciclo-002: edad exacta durante siglos.
- TR-tiempo-009 y TR-proc-003: acumulador racional de k que reparte 6 o 7 unidades por acto sin deriva. TR-clima-002: suma exacta de tormentas.
- TR-atrib-001 (F2, F7), TR-ocio-006 (F3: seno, coseno, raíz y sumas de pesos), TR-cam-010 (`exp` de Tobler), TR-determinismo-005 (1 y N hilos).

## Decisiones que alimenta
ADR-0004 «Cantidades exactas y números deterministas» (`vision-general.md`, bloque 3; decisión pendiente 7). No lo escribe este spike.

## Restricciones
- `Simulation` en C# puro: el prototipo es una consola .NET 8 sin Godot. Sin `Random` ni `DateTime` en lo medido; azar por clave con un hash de prueba (SplitMix64), no el de ADR-0005.
- ADR-0001 (aprobado): el agua ya va en enteros de 0,1 L; no se toca.
- Determinismo exigido: misma semilla → mismo hash en la misma máquina (R-04 D2). Entre equipos solo se informa.
- Máquina de medición: Intel Core i7-13700HX (24 hilos lógicos), 32 GB, Windows 11 Home 10.0.26300, .NET SDK 8.0.428, x64. Es la única disponible.
- Base de spikes **v1.1**, parte `banco` (Args, Registro, Medida, Hash). La carga del valle no se usa: la pregunta es numérica.

## Opciones

### Reales
- **A. `double` con `System.Math`** (la más simple que podría bastar). En Windows x64, `Math.Exp/Log/Sin/Cos` llaman a la biblioteca C del sistema (UCRT), que elige en tiempo de ejecución una ruta con FMA3 si la CPU la tiene; `Math.Sqrt` es IEEE 754 (correctamente redondeada) y sale igual en todas partes. Ganaría si es estable en la misma máquina (lo único exigido) y no cambia con FMA. Se descartaría si la ruta FMA cambia los bits (un mismo guardado daría otro hash en otro equipo) — solo informativo. Origen: análisis propio de `determinismo.md` §5.
- **B. `double` con funciones propias en C#.** Exp, log, seno y coseno con reducción de rango y polinomios usando solo + − × ÷ (correctamente redondeadas en IEEE 754; RyuJIT no contrae a FMA por su cuenta) y `Math.Sqrt`. Ganaría si es tan exacta como A, igual con y sin FMA, y cuesta poco más. Origen: `determinismo.md` §5 (a).
- **C. Tablas con interpolación lineal en `double`.** Exp en un dominio acotado, log por mantisa y seno/coseno en una vuelta, con 65 536 intervalos, construidas con las funciones de B (si se construyen con `Math`, heredan su riesgo). Ganaría por coste o por ser «datos». Se descartaría por error de interpolación o por dominio. Origen: `determinismo.md` §5 (b), TR-cam-010.
- **D. Coma fija Q32.32 en `long`.** Resolución 2,3e-10, rango ± 2,1e9; producto con `Math.BigMul`; exp, log, seno, coseno y raíz en enteros. Ganaría por ser exacta por construcción en cualquier CPU. Se descartaría por coste o por resolución en las sumas de siglos. Origen: `determinismo.md` §5 (c).
- **Control: `float` de 32 bits** en la suma de atributos, para confirmar el descarte de `determinismo.md` §5.

### Cantidades
- **Q1. `long` en unidad mínima + acumulador racional** (numerador entero sobre 240) que reparte ⌊n·1461/240⌋ unidades en n actos (6 o 7 cada vez). Recomendada en `vision-general.md`, decisión 7.
- **Q2 (control). Acumulador en `double`** (k = 6,0875 sumado acto a acto, redondeando lo entregado), para medir la deriva que evita Q1.

Sin dependencias de terceros.

## Métricas y criterios (fijados el 2026-11-30, antes de medir)
`[PREGUNTA: aplicada la recomendada]` en toda la tabla: sin usuario delante, los criterios son los de `determinismo.md` y los TR; los que no tienen fuente quedan como dato.

| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Fuente |
|---|---|---|---|---|---|---|
| M1 | Hash de las cargas W1–W5 por opción | hex | `Banco det` en 2 procesos, 1 y 24 hilos | W1–W5 | Idéntico en las 4 ejecuciones normales (2 procesos × 1/24 hilos) | TR-determinismo-003, 005 |
| M2 | Hash con FMA simulado desactivado | hex | `Banco det --crt-fma 0` con `DOTNET_EnableFMA=0`, `DOTNET_EnableAVX2=0`, `DOTNET_EnableAVX=0` | W1–W5 | **Informativo** para A; para B, C y D se espera igual (si no, se anota como hallazgo) | `vision-general.md` («de paso») |
| M3 | Error de la suma de atributos tras 200 años | abs | W1 frente a referencia en `decimal` (28 dígitos), 8 colonos × 2 atributos | W1 | ≤ 1e-7 `[PREGUNTA: aplicada la recomendada: 200 años como «siglos»]` | TR-atrib-001 |
| M4 | Error máximo de las funciones | abs y rel | Frente a `System.Math` (≤ 1 ulp) en 1e6 puntos por función | W2–W5 | Normal y Weibull ≤ 1e-6 abs (clima); F7 ≤ 1e-7 abs en escala 0–100; Tobler ≤ 1e-7 rel `[PREGUNTA: aplicada la recomendada]` | TR-determinismo-003, TR-atrib-001, TR-cam-010 |
| M5 | Celdas de paseo distintas de la referencia (F3) | fracción | W3, 1e6 candidatos | W3 | Dato: la distribución es la de F3 si la fracción es del orden del error (CA-20 de ocio) | TR-ocio-006 |
| M6 | Coste por llamada y por actualización de atributo | ns | `Banco coste`, Release, 1 calentamiento + 3 repeticiones, mediana y máximo | 1e7 llamadas | Dato, sin umbral (el presupuesto del paso es de SP-2/ADR-0002) `[PREGUNTA]`; se compara con A | — |
| M7 | Reparto del acumulador de k | unidades | `Banco cant`: 1e9 actos; entregado frente a ⌊n·1461/240⌋ | Q1, Q2 | Q1: diferencia 0 y solo 6 o 7 por acto | TR-tiempo-009, TR-proc-003 |
| M8 | Margen de desbordamiento de 64 bits | años de juego | Cálculo con las unidades candidatas | — | ≥ 10 000 años de partida `[PREGUNTA: aplicada la recomendada: ningún límite práctico]` | TR-tiempo-002 |
| M9 | Reducción con N hilos | hex | Suma de 1e6 pesos en 64 particiones fijas sumadas en orden, con 1 y 24 hilos; control con acumuladores por hilo | — | Particiones fijas: idéntico; control: se informa | TR-determinismo-005, TR-ocio-006 |

**Cargas** (todas con semilla 12345 y azar por clave SplitMix64; los valores de diseño son las propuestas de las especificaciones y viven en `prototypes/spike-numeros-deterministas/sim/params.json`):
- **W1 atributos (F2):** 512 colonos × 2 atributos × 365 días × 200 años, Δ diario de F2 con días de práctica y edad por clave. Opciones A/B/C/D y control `float` (F2 no usa trascendentes: mide la resolución del tipo).
- **W2 clima:** 1e6 normales (Box-Muller: log, raíz, coseno) y 1e6 Weibull (λ·(−ln u)^(1/k) = exp(ln(−ln u)/k)).
- **W3 ocio (F3):** 1e6 candidatos: θ = 2πu, r = √(r_min² + u(r_max² − r_min²)), celda ⌊(r cos θ)/32⌋, ⌊(r sin θ)/32⌋.
- **W4 atributos (F7):** 1e6 valores 100·(1 − exp(−k·I)).
- **W5 Tobler (caminos):** 1e6 valores exp(−3,5·|s + 0,05|), s en [−1, 1].

**Pasadas máximas:** 3 por medida (lista cerrada). Lo que no está aquí no se mide.

## Plan
1. Funciones de B, C y D y sus pruebas de error (M4) — puede descartar C o D antes de lo demás.
2. Cargas W1–W5 con hash (M1, M3, M5) y reducción (M9).
3. Acumulador racional y cálculo de desbordamiento (M7, M8).
4. Coste (M6).
5. Un único script `scripts/medir-numeros.ps1` que compila en Release y lanza toda la tanda (incluida la ejecución con FMA desactivado), escribiendo en `resultados/`.
Se corta: integración con un ECS, H del azar real, ARM, otras CPU. Tiempo máximo propuesto: una sesión (`[PREGUNTA: aplicada la recomendada]`).

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|
| 2026-11-30 | d5b26e1 | `scripts/medir-numeros.ps1` (build Release + `det --threads 24` ×2, `det --threads 1`, `det` sin FMA, `coste`, `cant --acts-millions 1000`) | i7-13700HX, 24 hilos, Win 11, .NET 8.0.34 | Tanda completa en una pasada; salidas en `prototypes/spike-numeros-deterministas/resultados/2026-11-30-*.txt` |

Base de spikes copiada: **v1.1**, parte `banco` (`BASE-VERSION.txt`). No se modificó la base.

## Resultados

### M1 y M2 — reproducibilidad (hash de W1–W5 y M9)
| Carga | Opción | 2 procesos, 24 hilos | 1 hilo frente a 24 | FMA simulado desactivado (M2) |
|---|---|---|---|---|
| W1 atributos | `double` / `float` / Q32.32 | idéntico | idéntico | idéntico (las tres) |
| W2 normal y Weibull | A `System.Math` | idéntico | idéntico | **distinto** |
| W2 normal y Weibull | B propias / C tablas / D coma fija | idéntico | idéntico | idéntico |
| W3 puntos (x, y) | A | idéntico | idéntico | **distinto** |
| W3 puntos (x, y) | B / C / D | idéntico | idéntico | idéntico |
| W3 celdas de paseo | A / B / C / D | idéntico | idéntico | idéntico (y las cuatro dan las mismas celdas) |
| W4 F7 | A | idéntico | idéntico | **distinto** |
| W4 F7 | B / C / D | idéntico | idéntico | idéntico |
| W5 Tobler | A | idéntico | idéntico | **distinto** |
| W5 Tobler | B / C / D | idéntico | idéntico | idéntico |
| M9 suma con 64 particiones fijas en orden | — | idéntico | idéntico | idéntico |
| M9 control: acumuladores por hilo | — | **distinto** (`…a58d`, `…a592`) | **distinto** (`…a5da`) | distinto (`…a591`) |

La ejecución sin FMA confirma en su cabecera `crt_fma3_enable=0 jit_fma=False jit_avx2=False jit_avx=False`. No se separó cuál de los dos interruptores (biblioteca C o JIT) cambia A: fuera de la lista cerrada (→ Pendiente).

### M3 — resolución de la suma de atributos (W1, 200 años, frente a `decimal`)
| Tipo | Error máximo | Criterio ≤ 1e-7 |
|---|---|---|
| `double` | 1,9e-12 | cumple |
| `float` (control) | 1,5e-3 | no cumple (descarte confirmado) |
| Q32.32 (D) | 1,8e-6 | **no cumple** |

### M4 y M5 — error de las funciones frente a `System.Math` (1e6 puntos)
| Opción | Normal (abs) | Weibull (abs / rel) | F7 (abs, 0–100) | Tobler (rel) | Celdas F3 distintas | Criterios |
|---|---|---|---|---|---|---|
| B propias | 8,9e-16 | 8,9e-16 / 1,1e-15 | 1,4e-14 | 2,2e-16 | 0 | cumple |
| C tablas (65 536 intervalos) | 5,3e-9 | 2,0e-9 / 1,8e-6 (cola, valores ~1e-5) | 1,4e-9 | 1,4e-11 | 0 | cumple |
| D Q32.32 | 1,8e-8 | 1,4e-8 / 3,6e-6 (cola) | 1,2e-8 | 4,8e-9 | 0 | cumple |

B coincide bit a bit con A en el 83 % de los valores; el resto difiere en el último bit. C y D, prácticamente nunca bit a bit (no se les pide).

### M6 — coste (ns por llamada, mediana de 3; el máximo difiere < 5 %)
| Función | A `System.Math` | B propias | C tablas | D Q32.32 |
|---|---|---|---|---|
| exp | 3,15 | 8,00 (2,5x) | 3,72 | 44,4 (14x) |
| log | 2,80 | 4,96 (1,8x) | 1,79 | 47,9 (17x) |
| sin | 3,83 | 6,61 (1,7x) | 6,46 | 32,8 (8,6x) |
| cos | 3,70 | 6,63 (1,8x) | 6,58 | 32,9 (8,9x) |
| raíz | 3,69 | 3,68 | 3,70 | 3,35 |
| Actualización F2 (W1, con la tirada por clave incluida) | `double` 2,42 | — | — | 6,36 (2,6x) |

`float` en F2: 2,32. Memoria de C: 4 tablas × 65 537 × 8 B ≈ 2 MB. Sin umbral: el presupuesto es de SP-2/ADR-0002 `[PREGUNTA]`. Como orden de magnitud: F2 no usa trascendentes (500 colonos × 10 atributos × 2 entradas ≈ 24 µs por día de juego en `double`); una decisión de ocio (6 candidatos con raíz, seno y coseno) cuesta ~0,1 µs con B frente a ~0,07 µs con A.

### M7 — acumulador de k = 1461/240 (1e9 actos)
| Acumulador | Diferencia con ⌊n·1461/240⌋ en 1e6 / 1e7 / 1e8 / 1e9 actos | Entregas fuera de {6, 7} |
|---|---|---|
| Q1 racional (`long`, numerador sobre 240) | 0 / 0 / 0 / 0 | 0 (912 500 000 de 6 y 87 500 000 de 7) |
| Q2 `double` (control) | 0 / 0 / 0 / 0 | 0 |

### M8 — margen de 64 bits (cálculo, no medida)
| Magnitud y unidad | Máximo de `long` | Comentario |
|---|---|---|
| Tiempo en ms | 2,9e8 años | Cumple ≥ 10 000 años |
| Tiempo en µs | 2,9e5 años | Cumple |
| Volumen en mm³ | 9,2e9 m³ | **No basta para sumas de mapa**: un mapa de 8 km × 200 m de relieve son 1,28e10 m³ (12 km: 2,9e10) |
| Volumen en cm³ | 9,2e12 m³ | Cumple con margen ×300 a 12 km |
| Agua en 0,1 L (ADR-0001) | 9,2e14 m³ | Cumple |
| Masa en g | 9,2e12 t | Cumple |

## Hipótesis del análisis propio
- **H1** «`Math.Exp` del sistema puede cambiar con FMA» (`determinismo.md` §5): **CONFIRMADA** en la CPU sin FMA simulada: A cambia de hash en W2, W3 (puntos), W4 y W5. En la misma máquina y configuración, A es estable.
- **H2** «`float` de 32 bits no basta para atributos»: **CONFIRMADA** (error 1,5e-3 frente a 1e-7).
- **H3** «`double` con funciones propias es reproducible»: **CONFIRMADA** en la misma máquina, con 1 y 24 hilos y con FMA/AVX activado y desactivado (hash idéntico). Entre CPU distintas o en ARM: **NO PROBADA**. La igualdad con y sin FMA es además la prueba medida de que RyuJIT no contrae a FMA este código. Solo en el dominio de W2–W5: fuera de él (ángulos grandes, exp extremos) la reducción de rango no está probada.
- **H4** «coma fija de 64 bits da la resolución de atributos»: **REFUTADA** para Q32.32 con F2 escrita de forma directa (1,8e-6). La causa probable es la resolución absoluta con constantes pequeñas: `tasa/365,25` ≈ 0,0066 queda con error relativo ~3,5e-8, que multiplica ~30 puntos de ganancia. Otra escala (Q16.48) o reordenar las fórmulas podría cumplir: **NO PROBADO** (fuera de la lista).
- **H5** «el acumulador racional reparte sin deriva»: **CONFIRMADA** (0 en 1e9 actos, solo 6 o 7). La hipótesis implícita de que `double` derivaría: **REFUTADA a esta escala** (también 0), porque restar la parte entera mantiene el acumulador pequeño; aun así, `double` no garantiza el resultado exacto ni que una entrega no salte de 6 a 7 en una frontera. Q2 no es un argumento medido contra `double`: la razón para preferir Q1 es la garantía exacta por construcción, no una deriva observada.
- **H6** «particiones fijas y reducción en orden fijo dan el mismo hash con 1 y N hilos» (TR-determinismo-005): **CONFIRMADA**; los acumuladores por hilo cambian el resultado entre ejecuciones (control).
- **H7** «mm³ o cm³» (`vision-general.md`, decisión 7): mm³ **no sirve** para sumas de volumen de todo el mapa a 8 km o más (cálculo); cm³ sí.

## Conclusión
**Resultado: CONCLUYENTE** para la pregunta acotada (misma máquina, resolución, coste), con lo de «entre CPU» solo aproximado por la simulación sin FMA.

- **Misma máquina:** las cuatro opciones son deterministas con 1 y con 24 hilos si el paralelismo usa particiones fijas y reducción en orden. Lo exigido por el proyecto lo cumple incluso A.
- **Resolución:** separa D (Q32.32 no cumple F2) y `float`. A, B y C cumplen.
- **FMA (de paso):** separa A de B, C y D. Con A, un mismo guardado o semilla da otro hash en un equipo cuya CPU o biblioteca matemática elige otra ruta; con B, C y D no cambia (en lo que se puede simular aquí).
- **Coste:** B cuesta 1,7–2,5x A por llamada (3–5 ns más); C es como A salvo seno y coseno (1,7x) y gasta 2 MB; D cuesta 9–17x.

**Orden según los datos** (la elección es del usuario). Con los criterios fijados antes de medir (solo misma máquina; M2 informativo), **A y B empatan en lo exigido y A gana en coste y sencillez**. El orden depende de una decisión que es del ADR, no del spike: si ADR-0004 exige el mismo hash entre equipos (ocio F3 «exacto en todas las máquinas», TR-ocio-006; comparar hashes de partidas, informes de bugs con semilla o `/soak-test` en otra máquina).
- **Si solo se exige la misma máquina:** A, B, C (D descartada).
- **Si se exige el mismo hash entre equipos:** B, C, A (D descartada); A queda fuera por M2.

Las opciones:
- **A. `double` con `System.Math`** — la más barata y simple; cumple «misma máquina». Riesgo medido: el hash cambia con la ruta FMA simulada. También podría cambiar con una actualización de la biblioteca C de Windows (no medido).
- **B. `double` con funciones propias en C#** — cumple todo lo medido, no cambia con FMA, error ~1e-15 y coste ~2x A (unos ns). Riesgos: mantener la biblioteca (5 funciones + normal y Weibull) con vectores dorados en los tests; ARM y otras CPU sin probar; la reducción de rango de un solo paso (`Math.Round(x·2/π)` con π/2 en tres partes) solo está probada en el dominio de W2–W5 (ángulos de 0 a 2π, exp de −20 a 2).
- **C. Tablas** — barata y estable, pero aproxima (1e-9) y gasta memoria; no aporta frente a B salvo si se quiere que una curva sea dato de `data/` (p. ej. Tobler, TR-cam-010). Como complemento, no como tipo base.
- **D. Coma fija Q32.32** — descartada por los datos para atributos (resolución) y por coste; otra escala queda sin probar.

**Cantidades:** Q1 (`long` en unidad mínima + acumulador racional de k) cumple sin riesgos; unidades con margen: **cm³** (no mm³), g, 0,1 L para el agua y ms para tiempo y trabajo.

## ADR propuesto
**ADR-0004 «Cantidades exactas y números deterministas»** (transversal, `docs/40-decisiones/`), lo redacta `/architecture-decision` con Fable (memoria: ADR de mucho alcance).
- **TR que cubre:** TR-tiempo-002, 009; TR-determinismo-003, 004; TR-terra-003; TR-alm-002; TR-nec-002; TR-obras-001; TR-edif-001; TR-trab-002; TR-suelo-005; TR-proc-003, 004; TR-recur-002; TR-atrib-001; TR-clima-002; TR-ocio-006; TR-cult-004; TR-cam-010; TR-ciclo-002; TR-mapa-009 (lista de `vision-general.md`).
- **Alternativas para lo real:** A (si basta la misma máquina), B (si se exige el mismo hash entre equipos), A con B solo en ocio F3, C como complemento para curvas de datos. D, descartada por los datos (citar M3 y M6). La pregunta previa que ordena A y B es si se exige el mismo hash entre equipos.
- **Alternativas para cantidades:** `long` en unidad mínima con cm³, g, 0,1 L y ms + acumulador racional `(numerador, denominador)` compartido por tiempo, procesos y recursos (recomendada); `double` acumulado (descartable: sin garantía exacta, aunque no derive a 1e9).
- **Lo que debería fijar el ADR:** que `Simulation` no llama a `Math.Exp/Log/Sin/Cos/Pow` (regla de analizador o test de arquitectura) si se elige B; vectores dorados de cada función en los tests, que acoten también el dominio admitido de cada argumento (la reducción de rango de B solo está probada en el de W2–W5); paralelismo con particiones fijas y reducción en orden (TR-determinismo-005); si ocio F3 mantiene «exacto en todas las máquinas» (la `[PREGUNTA]` de `vision-general.md`).

## Preguntas nuevas
- ¿Cuál de los dos interruptores cambia A, la ruta FMA3 de la biblioteca C o el JIT? (Pendiente; solo importa si se elige A.)
- ¿B da los mismos bits en otra CPU x64 (AMD, sin AVX-512) y en ARM64? Se puede comprobar barato con los vectores dorados del ADR en cuanto haya otro equipo.
- ¿Una escala Q16.48 o fórmulas reordenadas salvan la coma fija para atributos? Solo si el usuario la quiere como alternativa viva.
- El coste de B dentro del paso real lo mide SP-2.

## Pendiente
- Separar biblioteca C y JIT en el cambio de A (una ejecución más con cada interruptor por separado).
- Pieza para el catálogo: `OwnMath` (exp, log, seno, coseno en `double` sin FMA, error ~1e-15) y el acumulador racional, propuestas a la principal; no se tocan `catalogo.md` ni la base.

## Revisión
**technical-director (2026-11-30, sin escribir archivos): CONCERNS.**
- Medición justa: mismas cargas, semilla, referencia y forma de medir coste; B solo usa operaciones exactas (`Math.Round`, `Math.ScaleB`, `Math.Sqrt`), por eso su M2 vale; D corrige su raíz con enteros. D podría salir peor de lo que es por F2 escrita de forma directa (H4), pero seguiría última aunque costara la mitad.
- La conclusión sobre M3, M7, M8, M9 y el descarte de D y `float` se sigue de los datos. **B delante de A no se seguía** de los criterios fijados (M2 era informativo): corregido, el orden queda condicionado a si ADR-0004 exige el mismo hash entre equipos.
- Las tres correcciones propuestas (orden condicionado, dominio de la reducción de rango de B en H3 y en el ADR, H5 sin usar Q2 contra `double`) están **aplicadas**.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] Criterios de M3, M4, M8 y tiempo máximo (ver tabla de métricas).
- [PREGUNTA] Presupuesto de coste por llamada (M6): lo fija ADR-0002 con SP-2.
- [PREGUNTA] Si ocio F3 mantiene «exacto en todas las máquinas» (decide ADR-0004; condiciona A frente a B).
