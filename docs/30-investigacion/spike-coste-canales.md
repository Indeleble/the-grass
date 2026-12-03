---
titulo: Spike S-7b — coste de los canales de cara en el núcleo del agua (marca por trozo, registros empaquetados, gemela y planificador)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/30-investigacion/spike-esquina-canales.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: «Pendiente» 1 y 2 de S-7 (PARCIAL); decisión del usuario (2026-12-03) de estudiar el coste antes de redactar ADR-0020; sesión en paralelo spike-coste-canales, sin usuario delante
resultado: "(en curso)"
---

# Spike S-7b: ¿pueden los canales de cara (ADR-0001 D7, ADR-0008 D4) costar ≤ 5 % del paso del agua a 4 km sin acequias, y lo que fije esta ficha con ellas, en la GPU y en la gemela, con balance 0 y el mismo hash?

## Pregunta
S-7 midió el canal en el núcleo fusionado de la GPU con un índice disperso por celda y registros de 272 B: +8,4 % sin ninguna acequia, +10,8 % con 200 y +38 % con 2.000; denso, +61 %. No cumplió su M16 (≤ 5 %). Dejó sin medir las optimizaciones. Cuatro partes (orden del encargo; primero lo que puede descartar):
1. **Marca «tiene canales» por trozo:** los trozos sin canal en su alcance siguen el camino rápido (el núcleo sin canales) sin leer el índice. ¿Baja el coste fijo a ~0?
2. **Registros empaquetados** (búfer compacto por índice, o por trozo con máscara de ocupación) frente al disperso de S-7 y al denso.
3. **Coste a 4 km (y 8 km)** con 0, 200 y 2.000 acequias, en la GPU y en la gemela de CPU, respecto a sin canales.
4. **Planificador con la lámina máxima de canal en el resumen** (cara corta de SC): ¿cumple SC la carga aislada sin el SC* global?

Y que lo recomendado mantenga el balance 0 y el hash de S-7.

## Requisitos que lo motivan
| TR | Requisito | Estado en el registro |
|---|---|---|
| TR-agua-015 | Almacenamiento de los canales de cara en la GPU (denso o disperso); caber en memoria y mantener el hash | parcial (ADR-0020) |
| TR-agua-016 | Canal en diagonal: largo corregido (SC); su CFL (la cara corta) | [PREGUNTA] (S-7 recomienda SC) |
| TR-agua-019 | Conducto bajo muro (C3KF: enlace E2/S2) — aquí solo para que el formato empaquetado lo admita | [PREGUNTA] |
| TR-agua-020 | Contrato de extracciones — no se mide aquí (S-7 P4) | [PREGUNTA] |

## Decisiones que alimenta
ADR-0020 «Canales de cara y obras hidráulicas en el solver»: forma del búfer de canales de la GPU (TR-agua-015) y planificador con la cara corta (TR-agua-016).

## Restricciones
- **Premisas de `CLAUDE.md`:** código desechable fuera de `src/`; sin `DateTime` ni `Random` globales (RNG con semilla); parámetros en `sim/canales.params.json`.
- **ADR aprobados:** ADR-0001 (núcleo fusionado, D4 enteros y balance 0, D11 hash en la misma máquina y con el mismo solver, D14 10 ms por fotograma, D15 umbral de 5 % de «ganancia significativa»); ADR-0008 D4 (canal canónico disperso en la CPU, `channelWidth` en cm y `channelBed` en 0,1 mm bajo la cota de la cara; el búfer de la GPU es del solver) y D5 (trozos de 16 × 16).
- **Determinismo:** misma máquina, mismo hash. El formato del búfer no debe cambiar el resultado: con la misma geometría, el mismo hash que el núcleo de S-7.
- **Máquina (una sola, compartida):** portátil x64 i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300; .NET 8 `Release`; Godot 4.7.2 mono (dispositivo local, sin render). Otra sesión (spike de rutas SP-6) puede medir a la vez: cada tanda guarda el estado de la máquina antes y después (`scripts/estado-maquina.ps1`: procesos `dotnet`/Godot ajenos, carga de CPU, uso y reloj de la GPU).
- **Arranque:** encargo de la sesión principal (2026-12-03), sin usuario delante: los criterios que no vienen de un documento aprobado se aplican con la opción recomendada y se marcan `[PREGUNTA: aplicada la recomendada …]`.
- **Base:** no se usa `nuevo-spike.ps1`: se copia entero el prototipo de S-7 (`prototypes/spike-esquina-canales/`, que a su vez parte de la base v1.1); el original no se toca.

## Opciones
Formato del canal en el búfer de la GPU (y su equivalente en la gemela):
- **N — sin canales** (núcleo de S-7 modo 0): referencia de coste.
- **D — denso** (S-7): tres palabras por celda (cara E, cara S, zanja) y el caudal del canal por celda, en todo el mapa.
- **S7 — disperso de S-7:** índice `int32` por celda (−1 sin canal) a una tabla de 44 `float` por celda con canal (zanja, 6 enlaces) más 12 de estado dinámico (×2).
- **S7F — S7 + marca por trozo** (parte 1): un `uint` por trozo, puesto si alguna celda a ≤ 2 celdas del trozo tiene registro (alcance de los enlaces E2/S2 del conducto). Un trozo sin marca ejecuta el camino del núcleo sin canales (rama uniforme por grupo de 16 × 16) y no lee el índice.
- **P — empaquetado por índice** (parte 2, sin marca): el mismo índice por celda a un registro de **16 B** (`uvec4`): zanja (ancho en cm | fondo bajo la cota de la celda en 0,1 mm), cara E y cara S (ancho en cm | solera bajo la cota de la cara en 0,1 mm, ADR-0008 D4), y una palabra con los tres largos (cm, 9 bits cada uno: `L_E`, `L_S`, largo de zanja) y las marcas (toma, sumidero, extendido). Estado dinámico: el caudal del canal de E y S (`vec2`, 8 B ×2). Las celdas con enlaces diagonales o de conducto, o con techo (C3KF, D), llevan la marca «extendido» y un índice al registro completo de S-7 (caso raro; no aparece en la carga de coste).
- **PF — P + marca por trozo** (partes 1 y 2).
- **TF — por trozo con máscara + marca**: sin índice por celda; por trozo, 48 B: base de sus registros (−1 sin canal), máscara de 256 bits, recuentos previos por palabra y la marca. El registro de la celda es base + popcount. Registros iguales a P.
- La opción más simple que podría bastar: **S7F** (solo añade la marca).

Para que los formatos sean comparables bit a bit, la geometría de las pruebas de equivalencia se **cuantiza** a las unidades del registro empaquetado (ancho en cm, solera y fondo en 0,1 mm, largos en cm) antes de pasarla a todos los núcleos y a la gemela; las operaciones de decodificación van marcadas `precise` (sin FMA).

**Planificador (parte 4):**
- **SC** (S-7): Δt con `Δx` y la lámina máxima del mapa.
- **SC*** (S-7): Δt con el largo de cara más corto del mapa para todo el mapa.
- **SCp — planificador con canal (propuesta de S-7):** el resumen lleva además la lámina máxima de canal (celdas con zanja); N = máx(N(`Δx`, lámina máxima), N(`L_min` de canal, lámina máxima de canal)), con el mismo retardo R. En el juego sería por trozo; aquí, global (más conservador).

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| K1 | Coste por subpaso en la GPU frente a N | % (ms: mediana y máx. de 3 pasadas) | `scripts/medir-gpu.ps1 -Only coste` (`bench=canales mode=coste`) | 4 km (2000²), lámina de 5 cm en todo el mapa, todos los trozos, Δt 0,4 s; acequias de 100 celdas como S-7 (misma semilla). Dispersa: N = 0, 200, 2.000. Agrupada: N = 200 en un cuadrado de 1 km (500 × 500 celdas) | **N = 0: ≤ 5 %. N = 200 (dispersa y agrupada): ≤ 5 %. N = 2.000: ≤ 10 %.** Se informa también el M16 de S-7 (≤ 5 % con N = 2.000) | N = 0: umbral de D15 y criterio de S-7. N = 200 y 2.000: [PREGUNTA: aplicada la recomendada — 200 acequias son 40 km en 4 km², más que una colonia del MVP: el canal debe ser invisible (≤ 5 %); 2.000 (400 km, 5 % de las celdas con canal) es carga de estrés: el doble del umbral] |
| K2 | Coste por subpaso en la gemela (16 hilos) frente a N | % (ms: mediana y máx. de 3 pasadas) | `scripts/medir-cpu.ps1 -Only coste` (`canales coste`) | Las mismas cargas de K1 a 4 km; variantes N, D, S7, S7F, P, PF | los de K1 | ídem |
| K3 | Coste a 8 km en la GPU | % | `mode=coste8` | 4000², N = 0, 800 y 8.000 (misma densidad) dispersa; variantes N, S7, PF, TF (la memoria no da para todas a la vez) | dato (ADR-0001 D9: 8 km se admite perdiendo tiempo real) | aclaración de medida |
| K4 | Trozos con marca | % de trozos | cuenta en cada carga | K1 y K3 | dato | aclaración de medida |
| K5 | Memoria de los canales en la GPU | MB | cuenta de búferes | 4 y 8 km, cada carga | dato; se compara con los 32 MB de agua-nucleo §2 | aclaración de medida |
| K6 | GPU: hash entre pasadas | hash | `mode=equiv`: dos pasadas y una repartida en tramos de 7 subpasos | casos de S-7 (S, SC*, D a 45° con 1 m; C3KF; compuerta) con la geometría cuantizada; variantes S7, S7F, PF, TF | idéntico; balance 0 | ADR-0001 D6 y D11 |
| K7 | GPU: el formato no cambia el resultado | hash | ídem: hash de cada variante frente a S7 con la misma geometría cuantizada | ídem | idéntico bit a bit | aclaración de medida (TR-agua-015: «mantener el hash») |
| K8 | Gemela con el formato elegido | hash; balance | `canales detcoste`: núcleo de coste de la gemela (PF y S7) con 1 y 16 hilos frente a la gemela de S-7 (`CanalWater`) en la misma geometría cuantizada | S, SC* (45°, 1 m) y compuerta | idéntico con 1 y 16 hilos e igual a `CanalWater`; balance 0 | ADR-0001 pautas; S-7 M18 |
| K9 | Planificador SCp en la línea de P1 | los M1–M8 de S-7 y subpasos en 2 h | `canales linea --opts SC,SC*,SCp` (con la referencia alineada de S-7) | 45° y 1:2; w = 0,5 y 1 m; aislada y con río | los de S-7 (M1 ≤ 5 %, M2 ≤ 10 %, M3 ≤ 10 %, M4 ≤ ref + 0,1 %, M6 ≤ 1 en régimen, 0 negativas, balance 0); subpasos: dato frente a SC y SC* | S-7 (M1–M8) |

**Reglas de medida.** `Release`. GPU: 30 subpasos de calentamiento y 3 pasadas de 200 subpasos, **intercaladas** entre variantes de la misma carga, con N dentro de cada grupo (la referencia se mide junto a las variantes que se comparan con ella); mediana y máximo de las medianas. Gemela: 3 subpasos de calentamiento y 3 pasadas de 10 subpasos, intercaladas, 16 hilos. Antes y después de cada tanda, `estado-maquina.ps1`; una tanda con otro proceso pesado (`dotnet`/Godot ajeno con carga, CPU > 20 % antes de empezar o GPU > 10 %) se repite una vez y, si sigue, se marca **posiblemente contaminada**. Lista cerrada: K1–K9, como mucho 3 pasadas cada una; lo que salga fuera va a «Pendiente».

## Plan
1. Copiar el prototipo de S-7 (hecho). Añadir al núcleo de la GPU los modos S7F, P, PF y TF (marca por grupo; registro empaquetado con extensión al registro de S-7) y la cuantización de la geometría.
2. Gemela: núcleo de coste por trozos (`sim/CosteCpu.cs`) con N, D, S7, S7F, P y PF, con la misma aritmética que `CanalWater` (para K8).
3. Planificador SCp en `CanalWater` y en la línea de P1.
4. Medir: primero K6–K8 (si un formato cambia el resultado, se descarta), luego K1–K5 y K9. Un script por banco (`scripts/medir-gpu.ps1`, `scripts/medir-cpu.ps1`) que escribe en `resultados/`.
- **Se corta:** activación dispersa de trozos (todos los trozos despachados: peor caso, como S-7), render (S-9), otras máquinas, conducto y diagonal en la carga de coste (van por la extensión; casos raros), el resumen por trozo en la GPU (el planificador SCp se mide en la gemela).
- **Tiempo máximo:** el de esta sesión. Si se agota, se cierra con lo medido.
- Código: `prototypes/spike-coste-canales/` · Salidas: `prototypes/spike-coste-canales/resultados/`.

## Piezas copiadas y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Prototipo completo de S-7 (`godot/`, `sim/`, `scripts/`) | `prototypes/spike-esquina-canales/` (commit bb0cb37) | Núcleos, escenarios, bancos | Gemela ≠ GPU bit a bit (`pow` frente a `Cbrt`, D11); «sin canales» sin activación ni render: vale el coste relativo, no el absoluto |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) | Máquina |
|---|---|---|---|---|

## Resultados
(pendiente)

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| Con una marca por trozo, los trozos sin canal no pagan nada (S-7, Pendiente 1) | | |
| El coste variable del disperso es sobre todo el tamaño del registro (272 B; S-7) | | |
| Las acequias dispersas al azar marcan una fracción pequeña de los trozos (análisis propio) | | |
| El planificador con la lámina máxima de canal hace estable SC en la carga aislada sin el coste de SC* (S-7, recomendación P1) | | |

## Conclusión
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios de K1 con acequias (N = 200 ≤ 5 %, N = 2.000 ≤ 10 %).]

## Pendiente (fuera de la lista cerrada)
