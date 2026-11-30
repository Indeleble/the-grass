---
titulo: Spike — números deterministas (SP-4, mini)
sistema: transversal
estado: borrador
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: SP-4 de vision-general.md (fase 2 de /create-architecture), alcance reducido tras la revisión del technical-director (2026-11-30)
resultado: pendiente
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

## Resultados
Pendiente.

## Hipótesis del análisis propio
Pendiente.

## Conclusión
Pendiente.

## ADR propuesto
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada] Criterios de M3, M4, M8 y tiempo máximo (ver tabla).
- [PREGUNTA] Presupuesto de coste por llamada (M6): lo fija ADR-0002 con SP-2.
