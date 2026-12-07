---
titulo: ADR-0004 — Cantidades exactas y números deterministas
sistema: transversal
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/30-investigacion/spike-numeros-deterministas.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0005-azar-determinista.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/produccion/procesos-y-subproductos/especificacion.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md]
sustituye: nada
origen: sesión en paralelo adr-numeros (sin usuario delante); criterio entre equipos decidido por el usuario, B frente a C pendiente de su confirmación
---

# ADR-0004 — Cantidades exactas y números deterministas

## Resumen
La simulación necesita que lo que se conserva (agua, tierra, recursos, trabajo, tiempo) se sume sin error durante siglos y que lo real (atributos, clima, ocio, pendientes) dé los mismos bits en cualquier equipo. Se decide: cantidades en `long` en unidad mínima con un acumulador racional compartido, y reales en `double` con funciones matemáticas propias en C# sin FMA (opción B del spike SP-4, decidida por el usuario el 2026-11-30).

## Fecha de la decisión
2026-11-30 (decisiones del usuario: hash igual en todos los equipos y opción B).

## Última verificación
2026-11-30, frente a SP-4 (`spike-numeros-deterministas.md`, concluyente), `determinismo.md` §5, las filas TR citadas, ADR-0001 (aprobado) y ADR-0005 (borrador, A-3 decidida). No toca APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-determinismo-003 | Reales deterministas: resolución ≤ 1e-7 a ~100, clima ± 1e-6; exp, log, raíz, trigonometría, normal y Weibull reproducibles o tabuladas | `double` + `DetMath` propio (D5–D7) y distribuciones sobre él (D8). SP-4: error ~1e-15, mismo hash con y sin FMA |
| TR-determinismo-004 | Cantidades exactas en unidad mínima, racionales donde haga falta | `long` por magnitud en unidad mínima (D1), `Ratio` y acumulador racional (D3) |
| TR-determinismo-005 (parte numérica) | Mismo resultado con 1 y con N hilos | Regla de reducciones: particiones fijas y suma en orden fijo (D9). SP-4 M9. El resto del TR es de ADR-0002 y ADR-0006 |
| TR-tiempo-002 | Tiempo con aritmética exacta; el ADR fija el desbordamiento de 64 bits | Tiempo en ms en `long`: margen de 2,9e8 años (D1, D2) |
| TR-tiempo-009 | Flujos × k (1461/240) con acumulador racional que reparte 6 o 7 sin deriva | `RationalAccumulator` (D3). SP-4 M7: diferencia 0 en 1e9 actos |
| TR-proc-003 | Acumulador racional por puesto, compartido con recursos y tiempo | El mismo tipo de D3, un estado por puesto o acto |
| TR-proc-004 | `masa_por_unidad_kg` decimal exacto, cantidades racionales y conservación en kg | Masa en g enteros; el decimal de `data/` se convierte sin pasar por `double` (D4); conservación comprobada en enteros |
| TR-terra-003 | Unidades de volumen que hagan exacto el balance de tierra | Volumen en cm³ (no mm³: desborda en sumas de mapa de 8 km) |
| TR-alm-002 | Hueco exacto: apartar y llenar deja 0 | Volúmenes enteros; las divisiones por `v_ap` son división entera con resto explícito (D3) |
| TR-nec-002 | Consumos pequeños (ceniza 0,000336 m³, leña 0,0168 m³) exactos durante siglos | 336 cm³ y 16 800 cm³: enteros en la unidad mínima |
| TR-obras-001 | Trabajo y avance exactos | Trabajo en ms de trabajo en `long` (milésimas de segundo), mismo criterio que el volumen |
| TR-edif-001 | `A`, `P`, volúmenes, cotas y fracciones exactos | Enteros en unidad mínima y `Ratio`; la unidad de longitud y cota y el tamaño de celda son de ADR-0008, con la condición de D1 |
| TR-trab-002 | Horas del día, eficiencia y `⌊n × fraccion⌋` exactos | Tiempo en ms; fracciones como `Ratio`; suelo en enteros de 128 bits intermedios (D3) |
| TR-suelo-005 | Tipo de las cantidades de enmienda y de `mo_pct` | Enmienda en g o cm³ enteros. `mo_pct`: ver D1 (decisión del usuario, 2026-11-30) |
| TR-recur-002 | Σ q y Σ q·a exactos por lote; redondeo del destino y reparto al partir | q en unidad mínima, a en ms, Σ q·a en `Int128`; reparto entero con resto asignado (D3) |
| TR-clima-002 | Suma exacta de las tormentas de una estación | Cantidades discretas y reparto entero cuya suma es el total por construcción (D3) |
| TR-cult-004 | Integración exacta del rastrojo y del reloj del cultivo con Δ variable | Δ en ms enteros y tasas como `Ratio` con acumulador: el resultado no depende de cómo se parte Δ |
| TR-ciclo-002 | Edad exacta durante siglos | Diferencia de contadores en ms; fracciones de día natural como `Ratio` |
| TR-atrib-001 | Resolución ≤ 1e-7 cerca de 100 en sumas diarias de siglos; `exp` de F7 propia o tabulada | `double` (SP-4 M3: 1,9e-12 tras 200 años) y `DetMath.Exp` |
| TR-ocio-006 | Sumas de pesos en orden fijo; seno, coseno y raíz de F3 bit a bit | D9 y `DetMath`; se mantiene «exacto en todas las máquinas» (decisión del usuario) |
| TR-cam-010 | `exp` de Tobler igual en todos los equipos | `DetMath.Exp`; una tabla en `data/` queda como opción de ADR-0014 |
| TR-mapa-009 | Sin trascendentes en las comparaciones de la generación | Regla D10; la generación es de ADR-0009 |
| Premisa: simulación determinista | Misma semilla → mismo resultado | Todo lo anterior; el criterio pasa de «misma máquina» a «todos los equipos» |
| Premisa: `src/Simulation` en C# puro | Sin Godot ni dependencias | Implementación propia, sin paquetes nuevos |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo Simulation y ModApi) |
| Ensamblado | Simulation (tipos y `DetMath`); ModApi (los expone a los mods, ADR-0021) |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica. `Mathf`, `float` y `Vector3` de Godot quedan en `src/Game` |
| Qué probar antes de dar por buena la decisión | Vectores dorados de `DetMath` idénticos bit a bit en otra CPU x64 (AMD) y en ARM64, y en el juego exportado (ver Criterios de validación) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001 (aprobado): el agua va en enteros de 0,1 L y no se toca. Ningún otro |
| Permite | ADR-0005 (parte real: `u`, distribuciones, probabilidad como fracción), ADR-0002 (qué escribe el hash), ADR-0007 (unidades y decimales en `data/`), ADR-0008 (unidades de la rejilla), ADR-0009 (generación), ADR-0012 (guardado de cantidades y acumuladores), ADR-0014 (coste de Tobler), ADR-0021 (tipos numéricos en ModApi) |
| Bloquea | Toda historia de `Simulation` que guarde una cantidad o calcule un real; en particular tiempo, recursos, procesos, obras, atributos, clima y ocio F3 |
| Nota de orden | Bloque fundacional. ADR-0005 espera a este para aprobarse. No espera a ningún spike: SP-2 solo medirá el coste dentro del paso real |

## Contexto
### Problema
Dos necesidades distintas con el mismo fin (que el hash del estado sea reproducible):
1. **Lo que se conserva.** Tierra, recursos, agua, horas de trabajo, avance de obras y tiempo se suman paso a paso durante cientos de años. Con coma flotante, la suma depende del orden y acumula error: apartar un hueco y llenarlo no deja 0, y la tierra movida no cuadra.
2. **Lo real.** Atributos, clima, ocio y pendientes usan exponenciales, logaritmos, senos y raíces. `System.Math` delega en la biblioteca C del sistema, que elige otra ruta de cálculo si la CPU tiene FMA: los bits cambian entre equipos (SP-4, H1 confirmada).

Además, k = `factor_calendario` = 1461/240 no es entero: cada acto debe repartir 6 o 7 unidades sin deriva.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **Decisión del usuario (2026-11-30): el hash de partida debe ser igual en todos los equipos.** Hasta ahora solo se exigía la misma máquina (`determinismo.md` §6); esto descarta `System.Math` para las funciones trascendentes de la simulación.
- C# puro en `Simulation`; una dependencia nueva exige preguntar: todo es implementación propia.
- ADR-0001 (aprobado): agua en enteros de 0,1 L.
- Resolución: ≤ 1e-7 cerca de 100 (atributos), ± 1e-6 (clima), bit a bit en F3 de ocio.
- Mismo resultado con 1 y con N hilos (TR-determinismo-005).
- El presupuesto de coste por paso lo fijan SP-2 y ADR-0002; aquí solo hay coste por llamada.

### Spike
`docs/30-investigacion/spike-numeros-deterministas.md` (SP-4, **concluyente**, revisado por el technical-director). Una máquina (i7-13700HX, .NET 8, x64); la CPU sin FMA se simuló desactivando FMA y AVX en el JIT y la ruta FMA3 de la biblioteca C.

| Opción | Mismo hash, 1 y 24 hilos | Mismo hash sin FMA (simulado) | Resolución (F2, 200 años) | Error de funciones | Coste por llamada |
|---|---|---|---|---|---|
| A `double` + `System.Math` | sí | **no** | 1,9e-12 | referencia | 2,8–3,8 ns |
| B `double` + funciones propias | sí | sí | 1,9e-12 | ~1e-15 | 5,0–8,0 ns (1,7–2,5x) |
| C tablas (65 536 intervalos) | sí | sí | 1,9e-12 | ~1e-9 (cola de Weibull 1,8e-6 rel.) | 1,8–6,6 ns; 2 MB |
| D coma fija Q32.32 | sí | sí | **1,8e-6 (no cumple)** | ~1e-8 | 33–48 ns (9–17x) |
| `float` (control) | sí | sí | **1,5e-3 (no cumple)** | — | — |

Cantidades: acumulador racional con diferencia 0 en 1e9 actos y solo entregas de 6 o 7 (M7); mm³ en `long` no alcanza para sumas de volumen de un mapa de 8 km (9,2e9 m³ frente a 1,28e10 m³), cm³ sí con margen ×300 a 12 km (M8); acumuladores por hilo cambian el hash, particiones fijas sumadas en orden no (M9).

Con el criterio «igual en todos los equipos», el orden del spike es **B, C, A**, con D descartada.

## Decisión
**Cantidades (D1–D4): decididas según la recomendación de `vision-general.md` (decisión 7) y SP-4.** **Reales (D5–D8): B, decisión del usuario (2026-11-30).** **Reglas de uso (D9–D11):** valen con B y con C.

### D1. Cantidades en `long` en unidad mínima
Todo lo que se conserva o se acumula es un entero de 64 bits con signo en la unidad mínima de su magnitud:

| Magnitud | Unidad mínima | Máximo de `long` | Uso |
|---|---|---|---|
| Volumen de sólidos y graneles | cm³ | 9,2e12 m³ | Tierra, huecos de almacén, leña, ceniza, enmiendas en volumen |
| Masa | g | 9,2e12 t | Recursos por masa, `masa_por_unidad_kg`, conservación de procesos |
| Agua | 0,1 L (= 100 cm³) | 9,2e14 m³ | Ya fijada por ADR-0001; conversión exacta a cm³ por el factor entero 100 |
| Tiempo de mundo y trabajo | ms | 2,9e8 años | Contador, edad, horas de trabajo, avance de obras |

- **cm³ y no mm³:** mm³ desborda al sumar el volumen de un mapa de 8 km.
- Longitudes, cotas y tamaño de celda son de ADR-0008, con una condición de este ADR: área de celda × unidad de cota debe dar un número entero de cm³.
- Las magnitudes intensivas o derivadas que no se conservan (un atributo, una temperatura, un porcentaje calculado) son `double`. Decisión del usuario (2026-11-30): `mo_pct` (TR-suelo-005): el estado es la materia orgánica como cantidad entera por celda y `mo_pct` se deriva de ella en `double` al leerlo; si la especificación de suelo lo trata como estado propio, pasa a `double` guardado.
- Una magnitud nueva (de un sistema o de un mod) declara su unidad mínima con el mismo criterio; no se añaden unidades por ADR.

### D2. Desbordamiento
- La aritmética de los tipos de cantidad es `checked`: un desbordamiento es un error que detiene, nunca un valor envuelto.
- Los productos intermedios (cantidad × numerador, Σ q·a) se calculan en 128 bits (`Int128` o `Math.BigMul`) y se comprueba que el resultado cabe antes de volver a `long`. Σ q·a por lote (TR-recur-002) se guarda en `Int128`.

### D3. Racionales y acumulador compartido
- `Ratio`: fracción de dos `long` reducida, con denominador positivo. Se usa para k (1461/240), las fracciones de procesos, la eficiencia y cualquier factor no entero de `data/` que multiplique una cantidad.
- `RationalAccumulator`: un resto entero (0 ≤ resto < denominador) por puesto o acto. En cada acto suma `cantidad × numerador`, entrega el cociente entero y conserva el resto. Tras n actos lo entregado es exactamente ⌊n·1461/240⌋. **Es el mismo tipo para tiempo, procesos y recursos**; su resto forma parte del estado, del hash y del guardado.
- Toda división de cantidades es entera con resto explícito: el resto se queda en un acumulador o va a un destino declarado por la regla de la especificación (TR-recur-002, TR-alm-002). Nunca se pierde ni se redondea en silencio.
- Repartir un total entre partes (tormentas de una estación, partir un lote) usa un reparto entero cuya suma es el total por construcción, con las partes en orden fijo.

### D4. Decimales de `data/`
- Una cantidad escrita en `data/` como decimal (`0.000336` m³, `masa_por_unidad_kg`) se convierte a la unidad mínima **desde su texto**, sin pasar por `double`. Si no es múltiplo de la unidad mínima, la carga falla con archivo y clave.
- Un factor o una probabilidad se convierte desde su texto a `Ratio` exacto (`0.25` → 1/4) o se escribe ya como fracción (`4/1461`). Así `Chance(numerador, denominador)` de ADR-0005 compara en enteros.
- Un parámetro real (un coeficiente de una curva) se lee como `double` con cultura invariante; el análisis de .NET es de redondeo correcto, igual en todas las plataformas.
- El formato, los sufijos de unidad y el esquema son de ADR-0007.

### D5. Tipo real: `double`
Los reales de la simulación son `double` (IEEE 754 binary64). **`float` queda prohibido en `Simulation` y `ModApi`** (SP-4 M3: 1,5e-3 de error en atributos). `decimal` solo en tests, como referencia.

### D6. Funciones matemáticas propias sin FMA (opción B, propuesta)
`DetMath`, en `Simulation`, implementa en C# **exp, log, seno, coseno** (y `Pow(x, y)` como `Exp(y · Log(x))`; las potencias de exponente entero, por productos en orden fijo) con reducción de rango y polinomios que solo usan `+ − × ÷`, más las operaciones exactas de `System.Math` de la lista permitida.

- **Permitido de `System.Math`** (resultado definido por IEEE 754 o entero, igual en toda CPU): `Sqrt`, `Abs`, `Floor`, `Ceiling`, `Round`, `Truncate`, `Min`, `Max`, `Sign`, `ScaleB`, `BigMul`.
- **Prohibido en `Simulation` y `ModApi`:** `Math.Exp`, `Log`, `Log2`, `Log10`, `Pow`, `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Sinh`, `Cosh`, `Tanh`, `Cbrt`, `Math.FusedMultiplyAdd`, todo `MathF`, `System.Runtime.Intrinsics` y `System.Numerics.Vector<T>` (su anchura depende del equipo).
- **Sin FMA:** el código escribe `a * b + c` y confía en que RyuJIT no lo contrae (medido en x64 por SP-4: mismo hash con FMA activado y desactivado). Nadie llama a FMA de forma explícita.
- **Dominio declarado.** Cada función declara el intervalo de argumentos admitido y lo comprueba; fuera de él lanza una excepción en vez de devolver un valor sin garantía. Dominio de partida, el probado por SP-4: ángulos en [0, 2π], exp en [−20, 2] y log en los argumentos positivos de las cargas W2–W5. La primera historia lo amplía a lo que pidan las especificaciones, con vectores dorados nuevos para cada tramo añadido.
- Una función nueva (arcotangente, por ejemplo) se añade igual: implementación propia, dominio y vectores dorados. No hace falta otro ADR.

### D7. Vectores dorados
- Cada función de `DetMath` y cada distribución tiene en los tests una tabla fija de (argumento → resultado), ambos como bits de `double` en hexadecimal: bordes del dominio, puntos de cambio de tramo de la reducción de rango y una muestra por clave.
- El test exige **igualdad bit a bit**. Otro test acota el error frente a una referencia de alta precisión (tolerancia técnica del propio test).
- Los vectores congelan el comportamiento: cambiar un bit de una función cambia las partidas guardadas, así que exige una versión nueva de la biblioteca numérica (D11) y la aprobación del usuario.

### D8. Lo que ADR-0005 encarga a este ADR
- **`u ∈ [0, 1)`:** `Unit = (bits >> 11) × 2⁻⁵³`, exacto en `double`.
- **`u ∈ (0, 1)`** para lo que toma logaritmos: `OpenUnit = (2 × (bits >> 12) + 1) × 2⁻⁵³`, exacto (53 bits), nunca 0 ni 1.
- **Normal:** por inversa de la distribución sobre `OpenUnit`, una tirada por valor y monótona, con una aproximación racional (propuesta: algoritmo AS 241 de Wichura, que solo usa `+ − × ÷`, `Sqrt` y `DetMath.Log`). Decisión del usuario (2026-11-30). SP-4 midió Box-Muller, no la inversa: su error (≤ 1e-6, clima) y sus vectores dorados son criterio de validación de la primera historia.
- **Weibull:** `escala × Exp(Log(−Log(u)) / forma)` con `OpenUnit`.
- **Punto en el anillo (ocio F3):** `θ = 2π·u₁`, `r = Sqrt(r_min² + u₂·(r_max² − r_min²))`, celda por `Floor`; 2π es una constante `double` literal fija.
- **Probabilidad:** las de `data/` son `Ratio` (D4) y se tiran con `Chance` en enteros. Una probabilidad calculada en tiempo de ejecución (depende de un atributo) es un `double` y se compara con `Unit(key) < p`.

### D9. Reducciones y paralelismo
- Una suma o reducción de `double` se hace siempre en un orden fijo que no depende del número de hilos: particiones fijas definidas por los datos (no por el planificador) y combinación de los parciales en orden de partición. Prohibidos los acumuladores por hilo, `Parallel.For` con estado local agregado y `AsParallel().Sum()`.
- Las sumas de enteros son exactas en cualquier orden; aun así recorren colecciones de orden estable (ADR-0006).
- Las sumas de pesos de un sorteo (ocio F1–F5) van en orden fijo de ID.

### D10. Comparaciones y conversiones
- Las decisiones discretas que deben coincidir incluso entre versiones (generación del mapa, TR-mapa-009) no comparan resultados de trascendentes: usan tangentes o cocientes precalculados.
- De `double` a entero solo con una función propia que comprueba el rango antes de convertir: la conversión fuera de rango difiere entre x64 y ARM.
- Ningún `NaN` ni infinito entra en el estado: una operación que pueda producirlos valida su entrada.

### D11. Versión de la biblioteca numérica
`DetMath` y las distribuciones llevan un número de versión entero. Se registra en el guardado (ADR-0012). Un cambio que altere un solo bit de un resultado sube la versión.

### Diagrama
```
data/ (texto) ──D4──► long en unidad mínima ─┐
                 ├──► Ratio (num/den) ───────┼─► aritmética entera checked ─► estado (long)
                 └──► double (parámetros) ─┐ │        ▲
                                           │ └─► RationalAccumulator (resto en el estado)
ADR-0005: bits de H ─► Unit / OpenUnit ────┤
                                           ▼
                     DetMath (exp, log, sin, cos; + − × ÷, Sqrt) ─► double ─► estado (double)
                                           ▲
                          vectores dorados (bit a bit, toda CPU)

estado (long, double como bits) ─► escritor canónico y hash (ADR-0002) ─► guardado (ADR-0012)
```

### Interfaces
Borrador; los nombres definitivos se fijan en la historia. Internos de `Simulation`; cuáles se exponen en `ModApi` (pública, con versión) lo fija ADR-0021.

```csharp
namespace TheGrass.Simulation.Numerics;

// One wrapper per magnitude so units cannot be mixed. Arithmetic is checked.
public readonly record struct Volume(long CubicCentimetres);
public readonly record struct Mass(long Grams);
public readonly record struct WaterVolume(long TenthsOfLitre);   // unit fixed by ADR-0001
public readonly record struct Duration(long Milliseconds);

// Reduced fraction, positive denominator. Built from data text or from two integers.
public readonly record struct Ratio(long Numerator, long Denominator)
{
    public static Ratio ParseDecimal(ReadOnlySpan<char> text);
    public long FloorOf(long amount);                     // 128-bit intermediate
}

// Hands out whole units of amount × factor and keeps the remainder. Part of the state.
public struct RationalAccumulator
{
    public long Remainder { get; }
    public long Take(long amount, Ratio factor);
}

public static class Apportion
{
    // Splits total into parts proportional to weights; the parts always sum to total.
    public static void Split(long total, ReadOnlySpan<long> weights, Span<long> parts);
}

// Own implementations: only + - * /, Math.Sqrt and exact helpers. No FMA.
public static class DetMath
{
    public const int Version = 1;
    public static double Exp(double x);
    public static double Log(double x);
    public static double Sin(double radians);
    public static double Cos(double radians);
    public static double Sqrt(double x);                  // Math.Sqrt, IEEE exact
    public static double Pow(double x, double y);
    public static long ToInt64Checked(double x);
}

// Real-valued draws on top of the 64 bits produced by KeyedRandom (ADR-0005).
public static class Distributions
{
    public static double Unit(ulong bits);                // [0, 1)
    public static double OpenUnit(ulong bits);            // (0, 1)
    public static double StandardNormal(ulong bits);      // inverse CDF, monotonic
    public static double Weibull(ulong bits, double scale, double shape);
}
```

### Pautas de implementación
**Cantidades**
- Toda cantidad que se conserva o se acumula debe ser un `long` en la unidad mínima de su magnitud: cm³, g, 0,1 L (agua), ms.
- No debe usarse nunca `double` ni `float` para guardar o acumular una cantidad que se conserva.
- El volumen de sólidos debe ir en cm³; no debe usarse mm³.
- La aritmética de cantidades debe ser `checked`; los productos intermedios deben calcularse en 128 bits.
- Un factor no entero que multiplica una cantidad debe ser un `Ratio`; el reparto de k (1461/240) debe usar `RationalAccumulator`, el mismo tipo en tiempo, procesos y recursos.
- El resto de un acumulador debe formar parte del estado, del hash y del guardado.
- Una división de cantidades no debe perder nunca su resto: va a un acumulador o a un destino declarado.
- Las cantidades y fracciones de `data/` deben convertirse desde su texto, sin pasar por `double`; un valor que no sea múltiplo de la unidad mínima debe hacer fallar la carga.

**Reales**
- Los reales de `Simulation` y `ModApi` deben ser `double`. No debe aparecer nunca `float` ni `MathF` en esos ensamblados.
- Exp, log, seno, coseno y potencias deben pasar por `DetMath`. No debe llamarse nunca a las funciones prohibidas de `System.Math` (lista de D6).
- No debe usarse nunca `Math.FusedMultiplyAdd`, `System.Runtime.Intrinsics` ni `Vector<T>` en la simulación.
- Cada función de `DetMath` debe declarar y comprobar su dominio, y tener vectores dorados bit a bit.
- Un cambio que altere un bit de un resultado de `DetMath` o de una distribución debe subir `DetMath.Version` y no debe hacerse sin aprobación del usuario.
- Una reducción de `double` debe hacerse en orden fijo con particiones fijas; no deben usarse nunca acumuladores por hilo.
- La conversión de `double` a entero debe pasar por la función comprobada; ningún `NaN` ni infinito debe entrar en el estado.
- Las comparaciones de la generación del mapa no deben depender de trascendentes.

**Test de arquitectura**
- Un test debe recorrer los ensamblados `Simulation` y `ModApi` (metadatos e IL, con `System.Reflection.Metadata`, que ya viene con .NET) y fallar si encuentra: campos, parámetros o variables locales `float`; llamadas a los miembros prohibidos de D6; referencias a `MathF`, `System.Runtime.Intrinsics` o `System.Numerics.Vector`. No hay exenciones: `DetMath` también usa solo la lista permitida de D6.
- Se suma al test que prohíbe Godot y al de ADR-0005 (`Random`, `DateTime`).

## Alternativas consideradas
### Alternativa C: tablas con interpolación lineal en `double` (viva; a confirmar frente a B)
- **Descripción:** exp en un dominio acotado, log por mantisa y seno y coseno en una vuelta, con 65 536 intervalos e interpolación lineal. El resto de este ADR (cantidades, D8–D11, test de arquitectura) no cambia.
- **Pros:** mismo hash con y sin FMA (medido). Coste como `System.Math` en exp y log (3,7 y 1,8 ns frente a 8,0 y 5,0 de B). Una curva tabulada puede ser un dato de `data/` que un mod sustituye (Tobler, TR-cam-010).
- **Contras:** aproxima: error ~1e-9, y 1,8e-6 relativo en la cola de Weibull; cumple los criterios, pero con mucho menos margen que B (~1e-15). 2 MB de tablas. El dominio es rígido: fuera de la tabla no hay valor. Seno y coseno cuestan lo mismo que B. **No elimina B:** las tablas hay que construirlas con funciones deterministas (con `System.Math` heredarían su problema), así que o se mantiene el código de B para generarlas al arrancar, o se distribuyen como un binario congelado de 2 MB que nadie puede regenerar igual.
- **Por qué no es la recomendada:** se mantiene lo mismo que con B (las funciones propias) más las tablas, a cambio de 3–4 ns por llamada en funciones que se llaman poco (una decisión de ocio cuesta ~0,1 µs con B). Sí encaja como **complemento** para una curva que el diseño quiera como dato; eso lo decide el ADR del sistema (ADR-0014 para Tobler) sobre la base de B.

### Alternativa A: `double` con `System.Math` (descartada)
- **Descripción:** llamar a `Math.Exp/Log/Sin/Cos` del sistema.
- **Pros:** la más simple y barata; estable en la misma máquina.
- **Contras:** el hash cambia en W2–W5 con la ruta sin FMA (SP-4 M2); podría cambiar también con una actualización de la biblioteca C de Windows.
- **Por qué no se eligió:** incumple la decisión del usuario de que el hash sea igual en todos los equipos.

### Alternativa D: coma fija Q32.32 en `long` (descartada)
- **Descripción:** todo real como entero con 32 bits de fracción.
- **Pros:** exacta por construcción en cualquier CPU.
- **Contras:** 1,8e-6 de error en atributos tras 200 años (no cumple 1e-7); 9–17x el coste de A. Otra escala (Q16.48) quedó sin probar.
- **Por qué no se eligió:** descartada por los datos (M3 y M6).

### Alternativa: `float` de 32 bits (descartada)
- 1,5e-3 de error en atributos. Solo vale en `src/Game`.

### Alternativa para cantidades: acumular en `double` (descartada)
- **Descripción:** sumar k = 6,0875 acto a acto y redondear lo entregado.
- **Pros:** sin tipos nuevos. En SP-4 tampoco derivó en 1e9 actos.
- **Contras:** no garantiza el resultado exacto ni que una entrega no salte en una frontera; las sumas de volumen dependen del orden.
- **Por qué no se eligió:** la garantía de `long` + racional es por construcción, no por medida, y cuesta lo mismo.

### Alternativa para volumen: mm³ (descartada)
- Desborda `long` al sumar el volumen de un mapa de 8 km (cálculo de SP-4 M8).

## Consecuencias
### Positivas
- Una semilla o un guardado dan el mismo hash en cualquier equipo: los informes de bugs con semilla y `/soak-test` valen en otra máquina.
- Balances de tierra, recursos y trabajo exactos: los tests de conservación comparan con igualdad, sin tolerancias.
- Se cierra la `[PREGUNTA]` de ocio F3 («exacto en todas las máquinas»): se mantiene.
- ADR-0005 queda desbloqueado para aprobarse.
- Sin dependencias nuevas.

### Negativas (costes aceptados)
- Una biblioteca matemática propia que mantener (cuatro funciones, la normal inversa y sus vectores).
- 1,7–2,5x el coste de `System.Math` por llamada trascendente (3–5 ns más).
- Disciplina en todo el código de simulación: tipos de cantidad, restos explícitos, dominio declarado, sin `float`. El test de arquitectura cubre lo comprobable; el resto es de revisión de código.
- Los datos deben escribirse en valores representables en la unidad mínima.
- Cambiar una función numérica rompe la compatibilidad de partidas y exige versión.

## Riesgos
- **La igualdad entre CPU distintas no está medida**, solo simulada desactivando FMA en una máquina → vectores dorados ejecutados en otra CPU x64 y en ARM64 antes de dar por validada la decisión (criterio 2). Si fallaran, se corrige la función afectada o se pasa a C para ella.
- **El JIT contrae a FMA en otra arquitectura o versión de .NET** (en ARM64 no está medido) → los vectores dorados y el hash de SimCli lo detectan; se ejecutan también al subir de versión de .NET o de Godot.
- **El juego exportado usa otro modo de compilación** que el de los tests → los vectores se ejecutan también dentro del juego exportado (criterio 3).
- **Reducción de rango fuera del dominio probado** (ángulos grandes, exp extremos) → dominio declarado y comprobado; ampliarlo exige vectores nuevos.
- **La normal por inversa no se midió en SP-4** → error y vectores como criterio de la primera historia; si no cumpliera, Box-Muller con `DetMath` (medido: 8,9e-16) con dos tiradas por valor, cambio que tocaría a ADR-0005.
- **Un mod de código usa `System.Math` o `float`** → ADR-0021 decide si se inspecciona el ensamblado del mod con el mismo test; mientras tanto, el hash por mod en el guardado delata la diferencia.
- **Código que elude los tipos** (un `long` suelto en otra unidad) → envoltorios por magnitud y revisión de código.
- **`checked` detiene la partida por un desbordamiento** → es preferible a un valor corrupto; los márgenes de D1 lo dejan fuera de cualquier partida real.
- **Divergencia silenciosa entre equipos que nadie compara** → criterio 5: el hash de una partida de referencia se publica con cada versión.

## Rendimiento
- **CPU:** `DetMath` 5,0–8,0 ns por llamada frente a 2,8–3,8 de `System.Math`; raíz igual (3,7 ns). Atributos F2 no usa trascendentes: ~24 µs por día de juego para 500 colonos × 10 atributos. Una decisión de ocio (6 candidatos): ~0,1 µs. Aritmética entera `checked` y acumulador: una división entera por acto. El coste dentro del paso real lo mide SP-2; el presupuesto lo fija ADR-0002.
- **Memoria:** B no añade nada. Un `long` de resto por puesto o acto. (C añadiría ~2 MB.)
- **Carga:** conversión de decimales de `data/` a enteros y fracciones, una vez.
- **Tamaño del guardado:** 8 bytes por cantidad o real; 16 por Σ q·a.

## Determinismo y mods
- Es el ADR que hace posible «misma semilla → mismo hash en todos los equipos» para lo numérico. El alcance de `determinismo.md` §6 («misma máquina») debe actualizarse; el solver de agua mantiene su propio alcance (ADR-0001 D11: gemela en CPU exacta, GPU con tolerancia).
- Mods de datos: sus cantidades pasan por la misma conversión y validación (D4).
- Mods de código: reciben por `ModApi` los tipos de cantidad, `Ratio`, el acumulador, `DetMath` y las distribuciones; las mismas prohibiciones les aplican. La superficie y su comprobación son de ADR-0021.
- El guardado registra `DetMath.Version`.

## Migración
No hay código de simulación todavía. Los prototipos de los spikes no se migran. Las piezas `OwnMath` y el acumulador racional de SP-4 sirven de referencia para la primera historia, que las reescribe con TDD.

## Criterios de validación
1. **Vectores dorados** de exp, log, seno, coseno, normal, Weibull y punto en el anillo: igualdad bit a bit en Debug y Release.
2. **Otra CPU (pendiente):** los mismos vectores y el hash de una partida de SimCli de referencia, idénticos en una CPU x64 de otro fabricante (AMD) y en ARM64. Hasta que pase, la igualdad entre equipos es una propiedad esperada, no comprobada.
3. **Juego exportado (pendiente):** los vectores pasan ejecutados dentro del juego exportado con Godot 4.7.2.
4. **Error:** normal y Weibull ≤ 1e-6 absoluto; F7 ≤ 1e-7 en escala 0–100; Tobler ≤ 1e-7 relativo; atributos ≤ 1e-7 tras 200 años frente a `decimal`.
5. **Hash de referencia:** SimCli con semilla fija da el mismo hash con 1 y con N hilos y en dos procesos; ese hash se anota por versión para compararlo en otros equipos. Entra en `/soak-test`.
6. **Acumulador:** tras n actos entrega ⌊n·1461/240⌋ y solo 6 o 7 por acto (propiedad, hasta 1e9); guardar y cargar a mitad no cambia el reparto.
7. **Conservación:** apartar y llenar un hueco deja exactamente 0; el balance de tierra y el de masa de un proceso cuadran con igualdad.
8. **Datos:** un valor no múltiplo de la unidad mínima falla al cargar con archivo y clave; `0.25` se carga como 1/4.
9. **Test de arquitectura:** falla con un `float`, un `Math.Exp` o un `Math.FusedMultiplyAdd` de prueba en `Simulation`.
10. **Desbordamiento:** sumar el volumen de un mapa de 12 km en cm³ no desborda; un producto que no cabe lanza excepción.

## Qué queda para otros ADR
- **ADR-0002 (bucle y hash):** el escritor canónico (`long` en little-endian, `double` por sus bits, tratamiento de −0), qué estado entra en el hash, el presupuesto de coste por paso y cómo se definen las particiones fijas del paralelismo. Este ADR solo fija que los restos de acumulador y `DetMath.Version` entran.
- **ADR-0005 (azar):** H, claves, `Below` y `Chance`. Este ADR le da `Unit`, `OpenUnit`, las distribuciones y la probabilidad como `Ratio`.
- **ADR-0006 (entidades):** orden estable de iteración.
- **ADR-0007 (datos):** cómo se escribe una cantidad con su unidad en `data/` (sufijos, `_mundo`), el esquema que valida decimales y fracciones, y el mensaje de error. Este ADR fija solo la conversión exacta desde el texto y las unidades mínimas.
- **ADR-0008 (rejilla):** unidad de longitud y cota y tamaño de celda, con la condición de D1.
- **ADR-0009 (generación):** tangentes precalculadas y demás detalle de TR-mapa-009.
- **ADR-0012 (guardado):** serializar `long`, `Int128`, bits de `double` y restos de acumulador; registrar `DetMath.Version` y qué hacer si no coincide.
- **ADR-0014 (rutas):** si Tobler usa `DetMath.Exp` directo o una tabla por pendiente en `data/` (opción C como complemento).
- **ADR-0021 (ModApi):** qué tipos numéricos son API pública y si se inspecciona el IL de los mods.

## Revisión previa a la escritura
Sin agentes (sesión sin subagentes por ahorro de tokens); las dos revisiones las hace esta sesión.
- **C# y separación Simulation/Game:** solo tipos de .NET (`long`, `Int128`, `double`, `System.Reflection.Metadata` en tests); nada de Godot. `float` sigue siendo libre en `src/Game`. Sin bloqueos. Nota: que RyuJIT no contrae a FMA está medido solo en x64.
- **Coherencia con la arquitectura:** cubre los 21 TR de la fila 3 de `vision-general.md` y añade la parte numérica de TR-determinismo-005 (TR-edif-001 y TR-mapa-009 con remisión a ADR-0008 y ADR-0009). Coincide con `determinismo.md` §5 y lo cierra; cambia el alcance de §6. No contradice ADR-0001. Resultado propio: CONCERNS menores (validación entre CPU pendiente; normal inversa sin medir). La revisión independiente es de `/architecture-review` en otra sesión.
- **Sincronía con las especificaciones:** NOT ASSESSED en detalle: por ahorro de tokens no se abrieron las especificaciones, solo las filas TR. Los nombres usados (`factor_calendario`, `masa_por_unidad_kg`, `mo_pct`, `v_ap`, F2, F3, F7) son los de esas filas y del spike.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-11-30): B.
2. Cerrada (decisión del usuario, 2026-11-30). Normal por inversa con AS 241 (lo que propone ADR-0005); sin medir en SP-4.
3. Cerrada (decisión del usuario, 2026-11-30). `mo_pct` derivado en `double` de una cantidad entera de materia orgánica por celda; depende de cómo lo trate la especificación de suelo.
4. Cerrada (decisión del usuario, 2026-11-30). Envoltorios por magnitud (`Volume`, `Mass`…) en vez de `long` desnudo, y aritmética `checked`.
5. Cerrada (decisión del usuario, 2026-11-30). Fuera de dominio, `DetMath` lanza excepción en vez de saturar.
6. Cerrada (decisión del usuario, 2026-11-30). Test de arquitectura con `System.Reflection.Metadata` (sin dependencias). Un analizador de API prohibidas daría el error al compilar, pero es una dependencia nueva: requiere el permiso del usuario.
7. Cerrada (decisión del usuario, 2026-11-30): no bloquea la aprobación. Queda como criterio de validación: con qué equipos se hace la comprobación en otra CPU y en ARM64 (criterio 2) y si bloquea la aprobación o queda como condición posterior. Recomendada: no bloquea; se ejecuta en cuanto exista `DetMath` y haya un segundo equipo.
8. [PREGUNTA] Dominio final de cada función: lo fija la primera historia con las especificaciones delante.

## Recomendación
**B: `double` con funciones matemáticas propias en C# sin FMA**, con `long` en unidad mínima (cm³, g, 0,1 L, ms) y el acumulador racional compartido para las cantidades.

- Es la primera del orden de SP-4 una vez decidido que el hash debe coincidir entre equipos (B, C, A; D descartada).
- Error ~1e-15: seis órdenes de margen sobre el requisito más estricto, frente a ~1e-9 de C.
- Su sobrecoste (3–5 ns por llamada) es irrelevante en funciones que se llaman pocas veces por paso.
- C no ahorra el mantenimiento de B, porque las tablas se construyen con él; queda como complemento para curvas que el diseño quiera en `data/`.

## Decisión del usuario
- **Decidido (2026-11-30):** el hash de partida debe ser igual en todos los equipos. En consecuencia, `System.Math` (A) queda descartado para las funciones trascendentes de la simulación y la coma fija Q32.32 (D), por resolución.
- **Decidido (2026-11-30): B**, funciones propias en `double` sin FMA. Se confirman las cantidades (D1–D4) y las preguntas 2 a 6. La comprobación en otra CPU y en ARM64 no bloquea la aprobación: es criterio de validación de la primera historia de `DetMath`.

## Notas posteriores
- **2026-12-01 (admin, propagación P-11 de ADR-0013; decisión del usuario, 2026-12-01):** la unidad fina del agua del suelo es un **resto de denominador 65 536 por celda**, el acumulador de D3 (`RationalAccumulator`), almacenado junto al entero de 0,1 L en un `uint32` (`W_f` = W en unidades f = 0,1 L / 65 536). No sustituye ni cambia ninguna decisión de este ADR: D1 sigue fijando «Agua: 0,1 L» y todo lo que cruza entre almacenes (lámina, suelo, acuífero, aportes) va en 0,1 L enteros; lo que no llega a 0,1 L se queda en el resto de la celda, que es estado, entra en el hash y en el guardado. Matiza la frase literal de las pautas («cm³, g, 0,1 L (agua), ms»). Ver ADR-0013 D3 y «Encaje con los ADR aprobados».
- **2026-12-02 (revisión de arquitectura, conflicto 1; decisión del usuario, admin; sin cambiar ningún texto anterior).** La prohibición de `float` en `Simulation` y `ModApi` (D5, D6, pautas, criterio 9) tiene desde hoy **una exención, nominal y cerrada**: el **caudal por cara del agua en `float32`, solo como almacén del estado del agua** (los tipos de estado de `TheGrass.Simulation.Water`; ADR-0001 D13 y D16, ADR-0012 D4). El test de arquitectura la admite por una lista de tipos por nombre; ampliar esa lista exige una decisión del usuario. Nada más queda exento: ningún cálculo, parámetro ni local en `float`, ni `MathF`; la gemela calcula en `double` con `DetMath` y redondea al guardar. Donde este ADR dice «no hay exenciones», se lee con esta. `PathVertex` (ADR-0010 D7) no necesita exención: pasa a enteros de milímetro (nota de la misma fecha en ADR-0010).
- **2026-12-02 (revisión de arquitectura, conflicto 2; decisión del usuario, admin).** Redacción única del alcance del hash, que sustituye la lectura de «gemela en CPU exacta, GPU con tolerancia» de «Determinismo y mods»: (1) con `CpuWaterSolver`, el objetivo es el **mismo hash en todos los equipos** para toda la partida, pendiente de medir (P11 de ADR-0002): es un objetivo, no un hecho comprobado; (2) con el solver de GPU, el mismo hash solo **en la misma máquina y con el mismo solver durante toda la partida**; (3) SimCli y los tests usan el solver de CPU.
- **2026-12-02 (revisión de arquitectura, texto residual; admin).** Donde «Última verificación» dice «ADR-0005 (borrador…)»: ADR-0005 está aprobado desde el 2026-11-30.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Dónde viven los tipos (ADR-0021 D1, aprobado el 2026-12-03; precisa «Ensamblado» y el espacio de nombres del esbozo): los tipos numéricos exactos que reciben los mods (envoltorios de cantidad, `Ratio`, `RationalAccumulator`, `DetMath` y `Distributions`) se implementan en `TheGrass.ModApi`, espacio de nombres `TheGrass.ModApi.Numerics`; `Simulation` los usa desde ahí y hay una sola implementación. `Apportion`, `StableHash`, `KeyedRandom`, `WorldSeed` y `RollKey` se quedan en `Simulation`. Las prohibiciones siguen valiendo para los dos ensamblados. Ninguna decisión numérica cambia.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** La exención de `float32` de la nota del 2026-12-02 se **amplía** al **caudal de canal** y al **caudal del enlace de conducto** (ADR-0020 D9, pregunta 5), solo como almacén y **dentro de los tipos ya exentos** (`WaterState`): la lista nominal no gana tipos. La gemela calcula en `double` con `DetMath` y redondea al guardar. Nada más queda exento.
- **2026-12-04 (admin, decisión del usuario; historias numeros-exactos 006, 015 y 016; sin cambiar el texto anterior).** El test de arquitectura prohíbe en `Simulation` y `ModApi` más de lo que nombran D5, D6 y las pautas, porque son otras puertas a lo mismo:
  1. **`float` con otro nombre:** `Vector2`, `Vector3`, `Vector4`, `Quaternion`, `Plane`, `Matrix3x2` y `Matrix4x4` de `System.Numerics`, además de `Vector` y `Vector<T>`.
  2. **Otros tipos numéricos:** `System.Half`, `System.Numerics.Complex`, `NFloat`, y `BigInteger.Log` y `Log10`.
  3. **Otras vías a las funciones trascendentes, la FMA y las estimaciones recíprocas:** los miembros equivalentes de `System.Double` y de las interfaces de matemática genérica (`IExponentialFunctions`, `ILogarithmicFunctions`, `IPowerFunctions`, `ITrigonometricFunctions`, `IHyperbolicFunctions`, `IRootFunctions`, `IFloatingPointIeee754`).
  4. **Azar, relojes y hash por proceso** (amplían ADR-0005): `RandomNumberGenerator`, `DateTimeOffset`, `Stopwatch`, `TimeProvider` y `System.HashCode`, enteros; `Environment.TickCount64`; y `GetHashCode` sobre textos también a través de `StringComparer` o `EqualityComparer<string>`.

  La lista vigente y completa es la de `tests/Simulation.Tests/Arquitectura/ForbiddenApiScanner.cs`. La exención de `float32` no cambia.
- **2026-12-07 (admin, ADR-0014 aprobado; sin cambiar el texto anterior).** La forma del `exp` de Tobler, que este ADR dejó a ADR-0014, es una **tabla derivada en memoria** de 2.001 entradas (pendiente en ‰, de −1000 a 1000) construida al cargar con `DetMath.Exp`, no una curva en `data/` (ADR-0014 D2).
