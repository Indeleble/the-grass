---
titulo: ADR-0005 — Azar determinista por clave
sistema: transversal
estado: aprobado
fecha: 2026-11-30
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/determinismo.md, docs/20-arquitectura/mods.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md, docs/10-sistemas/colonos/ocio/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/partida/inicio-y-fin/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
sustituye: nada
origen: sesión en paralelo adr-azar (sin usuario delante); la decisión queda pendiente del usuario
---

# ADR-0005 — Azar determinista por clave

## Resumen
Toda tirada de la simulación (atributos, ciclo de vida, ocio, fundadores, vegetación, clima y mods) debe salir de la semilla de la partida de forma reproducible, sin depender del orden en que se piden las tiradas ni de qué mods hay cargados. Este ADR compara un generador con estado por sistema con tres formas de azar por clave sin estado y recomienda una. **Decisión del usuario (2026-11-30): A-3.**

## Fecha de la decisión
2026-11-30 (decisión del usuario: A-3).

## Última verificación
2026-11-30, frente a las especificaciones aprobadas citadas y a `determinismo.md` §4. No toca APIs de Godot.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-determinismo-001 | Mundo determinista por semilla; RNG con semilla inyectada, sin `DateTime` ni `Random` globales | Una única fuente de azar, inmutable, construida con la semilla e inyectada a cada sistema. Ningún estático, ningún reloj. Un test de arquitectura prohíbe `System.Random`, `DateTime.Now`, `Guid.NewGuid` y `string.GetHashCode` en `Simulation` y `ModApi` |
| TR-determinismo-002 | Azar por clave sin estado: H(semilla, entidad, día, propósito, índice), estable entre plataformas y versiones; un mod no desplaza las tiradas | La función H, la forma canónica de la clave, la codificación de propósitos e IDs por hash estable de su texto y los vectores dorados que la congelan |
| TR-atrib-002 | Tiradas por clave para las normales de F3, F8 y el caso 19; sorteo de oficios previos sobre las categorías en orden fijo de ID | Clave (colono, ID de atributo o categoría); muestra sin repetición definida sobre la lista ordenada por ID de texto; la normal, con las funciones de ADR-0004 |
| TR-ciclo-001 | Tiradas por clave (semilla, colono, día, propósito) para muerte, pareja, concepción, nombre y especie; exactas al comparar con 1/365,25 y con tablas | Comparación de probabilidad en enteros (`Chance(numerador, denominador)`), sin pasar por reales; elección ponderada con acumulados en orden fijo |
| TR-veg-004 | Flujos de vegetación y su derivación (por año y especie), separados de los de clima | Cada «flujo» pasa a ser un propósito con nombre propio; la separación la da la clave. La clave lleva el ID de texto de la especie y el identificador de la planta |
| TR-clima-001 | El tipo del año n depende solo de la semilla y de n; las tormentas, de la semilla, el año y la estación | Claves (año) y (año, estación, índice): se cumple por construcción, sin reiniciar ni avanzar ningún generador |
| TR-partida-003 | Clave de azar de los fundadores estable entre versiones | Propósito `partida.fundador` congelado, vectores dorados y regla de versión de propósitos |
| TR-mods-006 (parte de azar) | ModApi da a los mods un azar derivado de la semilla, nunca el reloj ni un azar global | La misma H con el ID del mod metido a la fuerza en el propósito. La superficie de la API y el gancho de guardado son de ADR-0021 |
| Premisa: `src/Simulation` en C# puro | Sin Godot ni dependencias que la aten | Implementación propia, solo aritmética de `ulong`; sin paquetes nuevos |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo Simulation y ModApi) |
| Ensamblado | Simulation (núcleo); ModApi (fachada para mods, ADR-0021) |
| Capa | Base |
| APIs de Godot usadas | Ninguna |
| Verificación | No aplica. Los generadores de Godot (`RandomNumberGenerator`, `GD.Randf`) quedan fuera de la simulación |
| Qué probar antes de dar por buena la decisión | Vectores oficiales de la función elegida; mismo resultado en Debug y Release y en x64 y ARM64; coste por tirada (ver Rendimiento) |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | **ADR-0004** (aún no existe) solo para la parte real: tipo de `u ∈ [0, 1)`, logaritmo, raíz, seno y coseno de las distribuciones, y cómo se representa una probabilidad. El núcleo entero (H, claves, `Below`, `Chance`) no depende de ningún ADR |
| Permite | ADR-0009 (generación: puede usar H por celda), ADR-0012 (guardado sin estado de azar), ADR-0021 (azar de mods) |
| Bloquea | Las historias de atributos, ciclo de vida, ocio, vegetación (dispersión y edad máxima), clima e inicio y fin (fundadores) |
| Nota de orden | Puede aprobarse antes que ADR-0004: las distribuciones reales quedan bloqueadas hasta que ADR-0004 exista, pero las tiradas enteras no. ADR-0001 (aprobado) no usa azar: no hay conflicto |

## Contexto
### Problema
Seis especificaciones aprobadas piden tiradas reproducibles con la semilla, y casi todas piden además algo que un generador secuencial no da:
- **Independencia del orden.** El tipo del año n depende solo de la semilla y de n (clima, regla 3); las preferencias de un colono no cambian si nace otro antes (ocio, regla 17); un propágulo no desplaza a los siguientes (vegetación, F12).
- **Independencia de los mods.** Un mod que añade un atributo, un rasgo o una especie no cambia las tiradas de lo que ya existía (atributos, caso 19; ocio, caso 20).
- **Misma partida a cualquier velocidad y tras guardar y cargar** (tiempo, regla 10), en cualquier equipo.
- **Estabilidad entre versiones** para los fundadores (inicio y fin).

`determinismo.md` §4 ya orienta hacia H(semilla, entidad, día, propósito, índice) y deja abierta la función H. Este ADR compara esa orientación con la alternativa clásica y fija los detalles que faltan.

### Restricciones (técnicas, de rendimiento, de las premisas)
- C# puro, sin `Random`, `DateTime` ni `string.GetHashCode` (`CLAUDE.md`, `.claude/rules/simulation.md`).
- Una dependencia nueva exige preguntar al usuario: las alternativas se valoran con implementación propia.
- Los IDs de texto de `data/` se convierten a enteros al cargar. Ese entero depende de qué mods hay y en qué orden se cargan, así que **no puede entrar en la clave**.
- La semilla es un texto (inicio y fin, regla 1).
- Resultado idéntico con 1 y con N hilos (TR-determinismo-005).
- El volumen mayor es la dispersión de vegetación: del orden de 10⁷ tiradas en un solo paso diario en un valle restaurado (estimación: cientos de miles de adultas × `propagulos_por_anio` × 3 sorteos; sin medir).

### Spike
Sin spike: `vision-general.md` no prevé ninguno para este ADR. Las funciones candidatas tienen especificación pública y su coste es de nanosegundos por tirada. La medida que falta (coste real en la dispersión) es un criterio de validación de la primera historia, no una condición para decidir.

## Decisión
**Decisión del usuario (2026-11-30): A-3**, hash por clave con xxHash64 sobre una clave de forma fija e índice derivado con SplitMix64. Lo que sigue describe esa alternativa.

### Diagrama
```
texto de la semilla ──hash estable──► semilla (64 bits) ─┐
                                                         ▼
propósito «sistema.nombre» ──hash estable──► p ─► H(semilla; p, a, b, c) ─► base (64 bits)
sujeto: a, b, c (entidad, tiempo, ID de contenido por hash de su texto)      │
                                                                             ▼
índice j ─────────────────────────────────────────────► mezcla(base, j) ─► 64 bits
                                                                             │
                              enteros exactos: Below(n), Chance(num, den) ◄──┤
                              reales y distribuciones (ADR-0004) ◄───────────┘
```

### Interfaces
Borrador; los nombres definitivos se fijan en la historia. Todo es interno de `Simulation` salvo la fachada de mods.

```csharp
namespace TheGrass.Simulation.Randomness;

// 64-bit seed derived once from the seed text with the stable text hash.
public readonly record struct WorldSeed(ulong Value);

// Stable identity of a kind of roll. Built at load time from a text id ("lifecycle.death").
public readonly record struct RollPurpose(ulong Hash);

// Canonical key: always purpose + three subject words; unused words are 0.
public readonly record struct RollKey(RollPurpose Purpose, ulong A = 0, ulong B = 0, ulong C = 0);

// Immutable and thread-safe. Injected into every system; never static.
public sealed class KeyedRandom
{
    public KeyedRandom(WorldSeed seed);
    public ulong Bits(in RollKey key, uint index = 0);
    // Integer in [0, bound). Multiply-high reduction, no rejection.
    public ulong Below(in RollKey key, ulong bound, uint index = 0);
    // True with probability numerator/denominator, compared in 128-bit integers.
    public bool Chance(in RollKey key, ulong numerator, ulong denominator, uint index = 0);
}

// Stable hash of content ids and purposes (UTF-8 bytes). Never string.GetHashCode.
public static class StableHash { public static ulong OfText(ReadOnlySpan<char> text); }
```

Lo real (`Unit(key, index)` en [0, 1), normal, Weibull, punto en un anillo) se define sobre el tipo y las funciones de **ADR-0004** y no se fija aquí. Si ADR-0004 elige `double`, `Unit` son los 53 bits altos por 2⁻⁵³, que es exacto en IEEE 754; si elige coma fija, los bits altos que quepan.

**ModApi** (pública, con versión; la superficie exacta es de ADR-0021): el mod recibe un servicio equivalente a `KeyedRandom` cuyos propósitos se construyen siempre como `mod:<id_del_mod>/<nombre>`. El mod no elige ese prefijo ni recibe la semilla en bruto.

### Pautas de implementación
Válidas con cualquiera de las alternativas por clave (A-2, A-3, A-4).

**Función y clave**
- H debe ser una función pública con especificación y vectores de prueba, implementada en `Simulation` solo con aritmética de `ulong`. No debe depender del orden de bytes de la máquina ni de intrínsecos.
- La clave debe tener siempre la misma forma: propósito y tres palabras de sujeto de 64 bits. Lo que no se usa vale 0. El significado de cada palabra lo fija el propósito y se documenta junto a su constante.
- El índice j debe derivarse de la base con una mezcla de 64 bits (la salida de SplitMix64 sobre `base + (j + 1) × γ`), para que muchas tiradas de un mismo sujeto cuesten una sola H.
- La semilla de 64 bits debe salir del texto de la semilla con el hash estable, sobre sus bytes UTF-8 tal como los deja la regla de inicio y fin. Sin normalización Unicode, porque `string.Normalize` depende de la plataforma (decisión del usuario, 2026-11-30).

**Qué entra en la clave**
- Un ID de contenido (atributo, categoría, rasgo, especie, propósito) debe entrar como hash estable de su **texto**. No debe entrar nunca su índice entero de carga.
- Una entidad (colono, planta) debe entrar por su identificador numérico, que no se reutiliza nunca. No debe entrar su posición en una lista ni en el almacenamiento.
- El tiempo debe entrar como número entero de día, de paso o de año, el que diga la especificación. No debe entrar nunca tiempo real.
- Dos hashes de texto iguales dentro del mismo dominio deben hacer fallar la validación de arranque, con los dos IDs en el mensaje.

**Propósitos**
- Cada propósito debe ser una constante con nombre `<sistema>.<propósito>`, declarada una sola vez en su sistema. Los nombres son los de las especificaciones (`concepcion`, `gestante`, `nombre`, `especie_funeraria`, `candidato`, `sorteo`, `preferencia_paseo`, `fundador`…).
- Un propósito publicado no debe cambiar de nombre ni de significado. Si cambia el algoritmo de una tirada, se crea un propósito nuevo (`<nombre>@2`) y el antiguo se conserva mientras haya guardados que lo usen.
- No debe usarse la misma clave e índice para dos decisiones distintas: darían el mismo valor.

**Uso**
- No debe existir ningún generador con estado en `Simulation` ni en `ModApi`, ni estático ni por sistema. No se guarda ningún estado de azar.
- Las comparaciones con probabilidades exactas (F de muerte, de concepción, `prob_gestante`) deben hacerse con `Chance` en enteros; no se convierte a real para comparar.
- Una elección ponderada debe recorrer los candidatos en orden fijo (ID de texto o identificador) y acumular en ese orden.
- Un muestreo por rechazo debe consumir índices consecutivos de la misma clave, con un máximo de intentos tomado de `data/` y un resultado definido al agotarlo.
- `Game` puede usar su propio azar para lo visual y para proponer una semilla; ese azar no debe llegar nunca a un comando ni a la simulación.

## Alternativas consideradas
### Alternativa 1 (A-1): generador con estado por sistema
- **Descripción.** Cada sistema (o cada «flujo»: clima-año, clima-tormentas, vegetación…) tiene su generador secuencial (PCG64 o xoshiro256\*\*), sembrado con una subsemilla derivada de la semilla y del nombre del flujo con SplitMix64. Las tiradas se consumen en un orden fijo documentado y el estado de cada generador va en el guardado.
- **Pros.** Es el patrón más conocido. Calidad estadística contrastada. La tirada más barata (1-2 ns). Literal con «RNG con semilla inyectada» y con la palabra «flujo» de clima y vegetación.
- **Contras.**
  - **Orden de consumo:** el resultado depende de cuántas tiradas se hicieron antes. Añadir una tirada, una entidad o un atributo de un mod desplaza todas las siguientes del flujo. Para evitarlo hay que abrir un flujo por entidad y por propósito, que es la clave con otro nombre y con estado.
  - **Requisitos:** «el año n depende solo de n» obliga a resembrar por año de todos modos. Contradice la letra de TR-determinismo-002 («sin estado») y la regla 17 de ocio («no hay estado del azar que guardar»).
  - **Guardado:** un estado más por flujo, con su versión. Un flujo olvidado en el guardado rompe el determinismo solo tras cargar, que es el fallo más difícil de encontrar.
  - **Hilos:** un generador compartido impide repartir un proceso entre hilos sin cambiar el resultado.
- **Valoración.** No cumple TR-determinismo-002 sin convertirse en una de las otras.

### Alternativa 2 (A-2): hash por clave con mezclador encadenado (SplitMix64)
- **Descripción.** Sin estado. H absorbe las palabras de la clave una a una: `h = mezcla(h ⊕ palabra + γ)`, con el finalizador de SplitMix64. Unas 15 líneas.
- **Pros.** La más simple y la más barata por clave corta. Solo `ulong`. El finalizador es público y tiene vectores.
- **Contras.** La **construcción encadenada es propia**: no hay especificación externa ni vectores de un tercero para la función completa, solo para su pieza. La calidad con claves muy regulares (colonos 1…N, días 1…M) hay que demostrarla con una batería propia. «Estable entre versiones» descansa únicamente en nuestros vectores dorados.
- **Valoración.** Válida. Es la segunda opción.

### Alternativa 3 (A-3): hash por clave con xxHash64 e índice por SplitMix64
- **Descripción.** Sin estado. H es **xxHash64** (especificación pública y vectores oficiales) con la semilla de la partida como semilla del hash, sobre la clave canónica de cuatro palabras de 64 bits. El índice se deriva de esa base con la salida de SplitMix64. El mismo xxHash64, con semilla 0, es el hash estable de los textos. Implementación propia (unas 60 líneas); no hace falta el paquete `System.IO.Hashing`.
- **Pros.**
  - La función entera está fijada por una especificación ajena: nadie la «ajusta», y los vectores oficiales detectan cualquier error de implementación.
  - Calidad contrastada por terceros en avalancha y en claves dispersas y secuenciales (SMHasher).
  - Una sola primitiva para tiradas y para IDs de texto.
  - El índice barato resuelve el volumen de la dispersión: una H por planta y año, y una mezcla por sorteo.
- **Contras.** Más código que A-2. Unos 10-20 ns por H (estimación, sin medir). xxHash64 es un hash, no un generador diseñado como tal: sus garantías son de dispersión, no de batería de generadores. Hay dos piezas (hash y mezcla de índice) en vez de una.
- **Valoración.** Recomendada.

### Alternativa 4 (A-4): generador por contador (Philox o Threefry)
- **Descripción.** Sin estado. Familia Random123, diseñada justo para esto: `salida = f(clave, contador)`, con vectores publicados y baterías de generadores superadas (BigCrush). La semilla y el propósito irían en la clave; entidad, tiempo e índice, en el contador.
- **Pros.** La mejor garantía estadística de las cuatro. Pensada para cálculo paralelo.
- **Contras.** La clave de Philox4x32 es de 64 bits y el contador de 128: nuestras claves (semilla, propósito, tres palabras e índice, 384 bits) no caben y habría que comprimirlas antes con un hash, de modo que se acaba teniendo A-3 más Philox. Más código y más rondas por tirada. Su ventaja real (flujos largos e independientes en GPU) no se usa: ADR-0001 no tiene azar en el agua.
- **Valoración.** Sobredimensionada para este uso. Sería la opción si algún día hiciera falta azar dentro de un núcleo de GPU.

### Comparación
| Criterio | A-1 estado por sistema | A-2 SplitMix encadenado | A-3 xxHash64 + índice | A-4 Philox |
|---|---|---|---|---|
| Sin orden de consumo | No | Sí | Sí | Sí |
| Un mod no desplaza tiradas | Solo con un flujo por entidad | Sí | Sí | Sí |
| Estado en el guardado | Uno por flujo | Ninguno | Ninguno | Ninguno |
| Paralelizable sin cambiar el resultado | No | Sí | Sí | Sí |
| Especificación y vectores de terceros | Sí | Solo de la pieza | Sí, de H completa | Sí |
| Código propio | Poco | Mínimo | Medio | El mayor |
| Coste por tirada (estimado) | 1-2 ns | 5-10 ns | 10-20 ns; 2-3 ns por índice | 15-30 ns |
| Cumple TR-determinismo-002 | No | Sí | Sí | Sí |

## Consecuencias
Con cualquiera de las alternativas por clave.

### Positivas
- Guardar y cargar no puede romper el azar: no hay nada que guardar salvo la semilla.
- Una tirada se puede recalcular en un test, en SimCli o en un informe de bug a partir de su clave, sin reproducir la partida hasta ese punto.
- Añadir o quitar un mod, un atributo o una especie no cambia las tiradas de lo demás.
- Los procesos por colono o por trozo se pueden repartir entre hilos.
- Lo derivable no se guarda: preferencias de ocio, nombre o `puede_gestar` pueden recalcularse (cada especificación decide si los guarda).

### Negativas (costes aceptados)
- Cada tirada cuesta más que con un generador secuencial.
- La unicidad de las claves pasa a ser responsabilidad de quien escribe el sistema: reutilizar una clave no falla, da valores iguales.
- H, los propósitos publicados y la codificación de la clave quedan congelados. Cambiarlos cambia todos los mundos y exige un ADR nuevo.
- **Redacción de dos especificaciones aprobadas.** Vegetación (regla 26, tabla de guardado, «Si se guarda y se carga») y clima (regla 18, guardado) hablan de «flujos» con estado que se guarda, y vegetación fija un orden de sorteo. Con azar por clave se cumplen sin estado y el orden deja de importar. No hay contradicción de comportamiento, pero el texto debería ajustarse con `/propagate-design-change` (lo hace la principal). La frase de clima «su sorteo se consume igualmente» se cumple sola: cada año tiene su clave.

## Riesgos
- **Clave repetida** (dos decisiones con la misma clave e índice quedan correlacionadas) → propósitos declarados una sola vez por sistema; test que falla con dos propósitos de igual texto o igual hash; en los tests y en SimCli, un detector opcional que registra las claves de cada paso y falla si se repite una.
- **Colisión de hash de 64 bits entre IDs de texto** (improbable: del orden de 10⁻¹³ con mil IDs) → se comprueba al cargar y falla la validación con un mensaje claro.
- **Identificador de entidad reutilizado** → la clave se repetiría. ADR-0006 debe garantizar identificadores que no se reutilizan; ciclo de vida ya guarda «el siguiente identificador».
- **Azar de `Game` que se cuela en la simulación** (una semilla visual que acaba en un comando) → los comandos no aceptan valores aleatorios de la vista; se revisa en `/revisar-codigo`.
- **Calidad estadística con claves secuenciales** → batería propia en los tests (uniformidad, correlación entre entidades, días e índices consecutivos), sea cual sea la función.
- **Coste en la dispersión de vegetación** → índice barato dentro de una misma base; medir en la primera historia de vegetación y, si no cabe, es asunto del paso diario pesado (ADR-0002), no de H.
- **Reales no reproducibles** (logaritmo, seno) → no se implementa ninguna distribución real hasta ADR-0004; mientras tanto solo se usan `Below` y `Chance`.
- **«Estable entre versiones» entendido de más** → este ADR congela las tiradas, no el valle: el mismo valle exige además la misma generación (ADR-0009) y los mismos datos. El guardado registra la versión del azar para detectarlo.

## Rendimiento
- **CPU:** estimado, sin medir. Clima: decenas de tiradas al día. Colonos: unas pocas por colono y día, más unas 13 por decisión de paseo. Vegetación: el pico, del orden de 10⁷ tiradas en el paso diario de dispersión; con A-3 y el índice barato, unos 30-60 ms en un hilo, y es repartible.
- **Memoria:** ninguna por tirada. Una tabla de propósitos por sistema.
- **Carga:** el hash de los IDs de texto, una vez.
- **Tamaño del guardado:** 0 bytes de estado de azar.

## Determinismo y mods
- Es el ADR del determinismo del azar: con la misma semilla, los mismos datos y los mismos comandos, cada tirada es la misma en cualquier equipo, a cualquier velocidad, con 1 o N hilos y antes o después de cargar.
- **Mods de datos:** un ID nuevo es una clave nueva y no desplaza nada. Quitar un mod deja las demás tiradas igual.
- **Mods de código:** azar solo a través de ModApi, con su ID en el propósito. Un mod no puede pisar los propósitos del juego ni los de otro mod, y no accede al reloj ni a un azar global. Que un ensamblado de mod no llame por su cuenta a `System.Random` no lo puede impedir este ADR: la comprobación al cargar es de ADR-0021.
- **Guardado:** registra la semilla y la versión del azar; el estado propio de un mod va por el gancho de ADR-0021.

## Migración
No hay código que migrar: `src/Simulation` no tiene todavía ningún azar.

## Criterios de validación
Cómo se prueba (tests en `tests/Simulation.Tests`, deterministas):
1. **Vectores oficiales** de la función elegida y de SplitMix64, bit a bit.
2. **Vectores dorados propios:** una tabla fija de (semilla, propósito, sujeto, índice) → valor, con los propósitos publicados (primero `partida.fundador`). Si cambian, el test falla; cambiarlos exige un ADR.
3. **Independencia del orden:** las mismas claves pedidas en orden inverso y desde varios hilos dan los mismos valores.
4. **Independencia de los mods:** con un atributo y una especie añadidos por un mod de prueba, las tiradas de lo existente no cambian (atributos caso 19, ocio caso 20).
5. **Clima:** el tipo del año n coincide calculado solo o tras calcular los años 1 a n − 1.
6. **Exactitud:** `Chance` en los bordes (0, 1, 1/365,25 como 4/1461) y `Below` en límites; la elección ponderada reproduce el ejemplo de ocio F3 y el de ciclo de vida F7.
7. **Estadística:** uniformidad y correlación con claves secuenciales, con tolerancias en el propio test (valor técnico interno, no de balance).
8. **Arquitectura:** el test que prohíbe `System.Random`, `Random.Shared`, `DateTime`, `Guid.NewGuid`, `Environment.TickCount` y `string.GetHashCode` en `Simulation` y `ModApi`.
9. **Hash del estado** (ADR-0002): dos ejecuciones de SimCli con la misma semilla dan el mismo hash a mitad y al final de cada día; guardar y cargar a mitad no lo cambia; semillas distintas dan hashes distintos. Entra en `/soak-test`.
10. **Coste:** medida de H y del índice en la primera historia; la dispersión de vegetación, en la suya.

## Qué queda para otros ADR
- **ADR-0002 (bucle y hash):** qué número de paso y de día entra en la clave, el hash del estado y el orden de los procesos. Con azar por clave ese orden deja de afectar a las tiradas.
- **ADR-0004 (números):** el tipo real, `u ∈ [0, 1)`, logaritmo, raíz, seno y coseno, y con ellos el algoritmo de la normal (propuesta para ese ADR: inversa de la distribución, una sola tirada por valor y monótona), Weibull y el punto en el anillo de ocio F3. También cómo se expresa una probabilidad de `data/` como fracción para `Chance`.
- **ADR-0006 (entidades):** identificadores estables que no se reutilizan.
- **ADR-0007 (datos):** IDs de texto estables, su validación y el aviso de colisión de hash.
- **ADR-0009 (generación):** si el ruido y la colocación usan esta misma H por celda.
- **ADR-0012 (guardado):** registrar la semilla, la versión del azar y los propósitos con versión; no hay estado de azar.
- **ADR-0021 (ModApi):** la superficie pública del azar de mods, su versión, el gancho de guardado (la otra mitad de TR-mods-006) y la comprobación de que un mod no usa azar ni reloj propios.

## Revisión previa a la escritura
Sin agentes (sesión sin subagentes por ahorro de tokens); las dos revisiones las hace esta sesión.
- **C# y separación Simulation/Game:** solo `ulong`, `UInt128` o `Math.BigMul` para `Chance` y `Below`, y estructuras de solo lectura; nada de Godot. Riesgo anotado: los reales, que son de ADR-0004. Sin bloqueos.
- **Coherencia con la arquitectura:** cubre los ocho TR de la fila 4 de `vision-general.md` (TR-mods-006 solo en su parte de azar) y coincide con `determinismo.md` §4, con dos precisiones: el índice se deriva aparte de H, y la clave tiene forma fija. No contradice ADR-0001. Resultado propio: CONCERNS menores (la redacción de «flujos» en vegetación y clima). Una revisión independiente queda para `/architecture-review` en otra sesión.
- **Sincronía con las especificaciones:** los propósitos conservan los nombres de las especificaciones. Diferencias: «flujo aleatorio» y «estado del flujo» (vegetación, clima) pasan a «propósito» sin estado; ocio usa `paso` donde otras usan `día`, y la clave admite ambos.

## Preguntas abiertas
1. Cerrada (2026-11-30): A-3.
2. Cerrada (decisión del usuario, 2026-11-30): el texto de la semilla se convierte a 64 bits sin normalización Unicode, sobre los bytes UTF-8 que deja la regla de inicio y fin.
3. Cerrada (decisión del usuario, 2026-11-30): los nombres de propósito son los de las especificaciones, en español y con prefijo de sistema (`<sistema>.<propósito>`); son IDs estables de contenido, no identificadores de código.
4. Cerrada (decisión del usuario, 2026-11-30): un cambio de algoritmo de una tirada crea un propósito con versión (`@2`) en vez de cambiar el existente.
5. Cerrada (decisión del usuario, 2026-11-30): sí, la redacción de «flujos» y de su guardado en vegetación y clima se ajusta en la próxima pasada admin. Solo cambia el texto, no el comportamiento.
6. Cerrada (2026-11-30): las distribuciones reales las define ADR-0004 (D8), con B decidida por el usuario.

## Recomendación
**A-3: azar por clave sin estado con xxHash64 sobre una clave de forma fija, e índice derivado con SplitMix64**, con las pautas de implementación de este documento.

- Es la única familia que cumple TR-determinismo-002 tal como está escrito; A-1 lo incumple o acaba imitándola con estado añadido.
- Frente a A-2, la función completa queda fijada por una especificación y unos vectores ajenos, que es lo que mejor sostiene «estable entre plataformas y versiones». Cuesta unas decenas de líneas más.
- Frente a A-4, da lo mismo que necesita el juego con menos código, y A-4 necesitaría igualmente un hash previo para nuestras claves.
- Si el usuario prefiere el mínimo código, A-2 es aceptable con las mismas pautas y la batería estadística como condición.

## Decisión del usuario: A-3 (2026-11-30)
Elegida A-3 y confirmadas las preguntas 2 a 4. Aprobado el 2026-11-30, tras ADR-0004. El núcleo entero puede implementarse sin esperar a ADR-0004; las distribuciones reales, no.

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Donde «Depende de» dice «ADR-0004 (aún no existe)»: ADR-0004 existe y está aprobado desde el 2026-11-30 (opción B, `DetMath` en `double` sin FMA). La dependencia sigue siendo solo la de las distribuciones reales.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** La semilla escrita como texto la **normaliza a NFC la capa de entrada** (ADR-0009 D7); **`Simulation` no normaliza**. La conversión a 64 bits se hace sobre los bytes UTF-8 que le llegan (pregunta 2 de este ADR, que se refiere a lo que hace `Simulation`).
- **2026-12-06 (admin, decisión del usuario: «Quinta» y «Sexta ronda», aplicada en la séptima; sin tocar el texto anterior).** Sexo y orientación de los colonos (`colonos/ciclo-de-vida`, reglas 12 y 12b). El propósito `gestante` desaparece. Entran los propósitos `sexo` y `orientacion` (en inglés `lifecycle.sex` y `lifecycle.orientation`, ADR-0026). En la pauta de `Chance`, `prob_gestante` pasa a `prob_mujer`. La orientación usa la elección ponderada exacta (como la especie funeraria). Sexo, orientación y nombre se guardan en la ficha (decisión del usuario, 2026-12-06, S4): donde este ADR dice que «el nombre o `puede_gestar`» pueden recalcularse, ya no vale para esos tres campos. El orden de sorteo al crear la ficha es sexo, orientación y nombre.
- **2026-12-06 (admin, decisión del usuario: ADR-0026 aprobado; sin tocar lo anterior).** Propósitos en inglés (ADR-0026 R5 y su tabla): la pregunta 3 (nombres de las especificaciones, en español) y la pauta de nombres quedan **sin efecto**; `partida.fundador` → `game.founder` (la clase `PartidaRollPurposes` → `GameRollPurposes`); `concepcion`, `gestante`, `nombre`, `especie_funeraria`, `candidato`, `sorteo`, `preferencia_paseo` → `conception`, `pregnancy`, `name`, `funeral_species`, `candidate`, `draw`, `walk_preference` (con la nota anterior, `lifecycle.sex`, `lifecycle.orientation` y `lifecycle.name`). «Un propósito publicado no debe cambiar de nombre» rige **desde** esta migración. Los vectores dorados (criterio 2) se regeneran en M-5 y M-6. Hasta que se cierren las historias M-1 a M-6 (`registro-de-contenido` 032 a 037, en curso), el código sigue con los nombres antiguos.
