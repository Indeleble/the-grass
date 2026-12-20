---
titulo: Spike S-7b — coste de los canales de cara en el núcleo del agua (marca por trozo, registros empaquetados, gemela y planificador)
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/30-investigacion/spike-esquina-canales.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md]
origen: «Pendiente» 1 y 2 de S-7 (PARCIAL); decisión del usuario (2026-12-03) de estudiar el coste antes de redactar ADR-0020; sesión en paralelo spike-coste-canales, sin usuario delante
resultado: "SUFICIENTE para ADR-0020: marca por trozo + registro empaquetado de 16 B (TF por trozo o PF por índice) cumple ≤ 5 % sin acequias y con 200 (GPU +1,4–3,0 %, gemela −0,8 a +3,8 %), mismo hash que S-7 y balance 0; con 2.000 acequias (estrés) ninguna opción cumple ≤ 10 % (TF +10,7 %, PF +13,4 %, gemela +14 %); planificador SCp = SC* en la carga aislada y = SC con río (−26 a −29 % de subpasos frente a SC*)"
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
| 2026-12-03 | 1fcf4d7 + modos de GPU (955f50b) | `scripts/medir-gpu.ps1 -Only equivb` | `2026-12-03-gpu-equivb.txt` (K6, K7) | RTX 4070 Laptop, driver 581.57; sin procesos ajenos |
| 2026-12-03 | 955f50b | `scripts/medir-gpu.ps1 -Only coste,coste8` | `2026-12-03-gpu-coste.txt`, `2026-12-03-gpu-coste8.txt` (K1, K3–K5) | ídem; CPU 6–27 % (la compilación de la propia tanda), GPU 0 % antes; sin procesos ajenos |
| 2026-12-03 | 1574654 (código), tanda antes del commit | `scripts/medir-cpu.ps1 -Only detcoste` | `2026-12-03-cpu-detcoste.txt` (K8) | i7-13700HX, 16 hilos; sin procesos ajenos |
| 2026-12-03 | 1574654 | `scripts/medir-cpu.ps1 -Only coste,linea` | `2026-12-03-cpu-coste.txt` (K2), `2026-12-03-cpu-linea.txt` (K9) | ídem; CPU 6 % antes |

**Carga de la máquina:** en ninguna tanda había procesos `dotnet`/Godot ajenos (la sesión SP-6 no estaba midiendo); ninguna medida se repitió por carga ni se marca como contaminada. Dos salvedades: (1) en la GPU, el **máximo** de la primera variante de cada grupo (siempre N) recoge la subida del reloj (1,0 ms frente a 0,75 de mediana en la primera pasada); las medianas no se ven afectadas. (2) En la gemela, N varía un 7 % entre grupos (43,0–46,3 ms, mismo código): ruido de unos ±3 puntos en las diferencias de la gemela.

## Resultados
Todo **M** (medido en esta máquina), salvo lo marcado **E** (cuenta).

### K6, K7, K8 — el formato no cambia el resultado
| Caso (geometría cuantizada) | S7 / S7F / P / PF / TF en la GPU: pasada 1 = 2 = repartida en tramos de 7 | Igual a S7 (K7) | Balance GPU | Gemela de coste S7 / S7F / P / PF: 16 hilos = 1 hilo = `CanalWater` (K8) | Balance gemela |
|---|---|---|---|---|---|
| S 45° w = 1 | sí | sí (las 5) | 0 | sí (las 4) | 0 |
| SC* 45° w = 1 | sí | sí | 0 | sí | 0 |
| D 45° w = 1 (107 celdas extendidas) | sí | sí | 0 | — (la gemela de coste es solo ortogonal) | — |
| C3KF (2 celdas extendidas) | sí | sí | 0 | — | — |
| Compuerta (con `ChannelEdits`) | sí | sí | 0 | sí | 0 |

Los cinco formatos dan **el mismo hash** que el núcleo de S-7 sobre la misma geometría; la gemela de coste con la marca y el registro empaquetado da el mismo hash que `CanalWater` con 1 y 16 hilos. El conducto y la diagonal pasan por la extensión al registro de S-7 sin cambiar el resultado. En estos casos pequeños la marca solo deja fuera de 0 a la mitad de los trozos (la compuerta: 13 de 26): la equivalencia del camino rápido se prueba de verdad en la carga de coste (balance 0 en todas las variantes).

### K1, K4, K5 — coste en la GPU a 4 km (`2026-12-03-gpu-coste.txt`)
ms por subpaso (mediana de 3 pasadas) y sobrecoste frente a N medido en el mismo grupo. Los máximos (en el archivo) de las primeras variantes de cada grupo recogen la subida del reloj de la GPU en la primera pasada (hasta +25 %); las pasadas 2 y 3 difieren < 0,5 % y las medianas son estables entre grupos (N: 0,751–0,754 ms).

| Carga | Trozos con marca (K4) | N (ms) | D | S7 | S7F | P | PF | TF |
|---|---|---|---|---|---|---|---|---|
| N = 0 | 0 % | 0,754 | +61,6 % | +8,4 % | **+1,7 %** | +7,1 % | **+1,8 %** | **+1,6 %** |
| N = 200 dispersa | 10,9 % | 0,751 | +62,3 % | +11,7 % | +6,6 % | +8,3 % | **+3,0 %** | **+1,4 %** |
| N = 200 agrupada (1 km²) | 4,3 % | 0,753 | +61,7 % | +11,7 % | +5,9 % | +7,9 % | **+2,6 %** | **+1,6 %** |
| N = 2.000 dispersa | 67,1 % | 0,753 | +61,5 % | +38,6 % | +39,4 % | +16,1 % | +13,4 % | +10,7 % |
| **Criterio K1** | | | ≤ 5 % (N = 0 y 200), ≤ 10 % (N = 2.000) | | | | | |
| Cumple | | | no | no | N = 0 sí; 200 no | no | 0 y 200 sí; 2.000 no | 0 y 200 sí; 2.000 no (por 0,7 puntos) |

Memoria de los canales (K5, cuenta de búferes): D 106,8 MB siempre; S7 15,3 / 20,4 / 65,9 MB (N = 0 / 200 / 2.000); P y PF 15,3 / 15,9 / 21,3 MB (casi todo es el índice por celda); **TF 0,7 / 1,3 / 6,7 MB** (sin índice por celda: 48 B por trozo + 32 B por celda con canal).

- **La marca quita el coste fijo** (S7 +8,4 % → S7F +1,7 %; queda ~1,7 %: leer la marca, el bucle con límite variable y más registros en el núcleo). Pero con 2.000 acequias al azar marca el 67 % de los trozos y no ayuda nada (S7F = S7).
- **El registro empaquetado quita el coste variable** (N = 2.000: S7 +38,6 % → P +16,1 %): lo caro era leer 44 + 12 `float` por celda con canal y por vecina.
- **Las dos juntas** cumplen con N = 0 y N = 200 (dispersa y agrupada). TF es la más rápida y la que menos memoria usa; PF queda a +1,2–2,7 puntos.
- **Con N = 2.000 ninguna cumple ≤ 10 %**, ni el M16 de S-7 (≤ 5 %). Es la carga de estrés: 400 km de acequia, el 5 % de las celdas con canal y dos tercios de los trozos marcados; el coste ya no es del formato sino del trabajo del canal en cada cara.
- El denso cuesta +61 % con o sin canales: descartado.

### K3 — 8 km en la GPU (`2026-12-03-gpu-coste8.txt`)
| Carga | Trozos con marca | N (ms) | S7 | PF | TF | Memoria S7 / PF / TF |
|---|---|---|---|---|---|---|
| N = 0 | 0 % | 3,007 | +9,1 % | +2,0 % | +1,4 % | 61,0 / 61,3 / 2,9 MB |
| N = 800 (densidad de N = 200 a 4 km) | 11,3 % | 3,003 | +12,0 % | +3,0 % | +0,8 % | 81,8 / 63,7 / 5,3 MB |
| N = 8.000 | 68,8 % | 3,006 | +38,0 % | +13,0 % | +11,6 % | 263,7 / 85,1 / 26,7 MB |

Escala como a 4 km (N es 4,0 veces el de 4 km: lineal con las celdas). A 8 km el índice por celda de PF ya son 61 MB; TF se queda en unos pocos MB.

### K2 — coste en la gemela (16 hilos, `2026-12-03-cpu-coste.txt`)
| Carga | N (ms) | D | S7 | S7F | P | PF |
|---|---|---|---|---|---|---|
| N = 0 | 43,0 | +29,0 % | +15,7 % | **+1,7 %** | +15,5 % | **+2,3 %** |
| N = 200 dispersa | 46,3 | +20,0 % | +7,7 % | **+0,6 %** | +8,6 % | **+3,8 %** |
| N = 200 agrupada | 45,1 | +22,4 % | +13,3 % | **+1,0 %** | +10,0 % | **−0,8 %** |
| N = 2.000 | 46,0 | +25,6 % | +15,5 % | +14,2 % | +16,1 % | +14,0 % |

- En la CPU **solo cuenta la marca** (el registro de la gemela se lee en la cara propia; la lámina de la vecina ya está calculada): S7F y PF cumplen con N = 0 y 200 y empatan dentro del ruido (±3 puntos). Con N = 2.000 ninguna cumple ≤ 10 % (+14 %).
- Coste absoluto de la gemela a 4 km: ~45 ms por subpaso con 16 hilos (un núcleo de prueba, no el de `src/`).

### K9 — planificador con la lámina de canal (SCp; `2026-12-03-cpu-linea.txt`)
| Línea, w | Carga | SC | SC* | **SCp** | Subpasos en 2 h SC / SC* / SCp |
|---|---|---|---|---|---|
| 45°, 0,5 | aislada | no (Courant 1,67; 39,8 m³ al campo) | sí | **sí (= SC*)** | 7.434 / 9.489 / **9.489** |
| | con río | sí | sí | **sí (= SC)** | 16.800 / 23.760 / **16.800** |
| 45°, 1 | aislada | no | no (t50 +20 %) | **no (t50 +20 %, = SC*)** | 7.482 / 9.489 / 9.489 |
| | con río | sí | sí | **sí** | 16.800 / 23.760 / **16.800** |
| 1:2, 0,5 | aislada | no | sí | **sí** | 6.793 / 9.015 / 9.015 |
| | con río | sí | sí | **sí** | 16.800 / 22.560 / **16.800** |
| 1:2, 1 | aislada | no | no (t50 +20 %) | **no (t50 +20 %, = SC*)** | 6.830 / 9.015 / 9.015 |
| | con río | sí | sí | **sí** | 16.800 / 22.560 / **16.800** |

- SCp da **exactamente** SC* cuando la acequia es el agua más profunda (el mismo hash del estado en las 8 pasadas: Courant en régimen 0,89, 0 m³ al campo, almacenado −2,3 a +0,5 %) y **exactamente** SC con río (Courant 0,49–0,52, los mismos 16.800 subpasos): ahorra el 26–29 % de subpasos que SC* añadía a todo el mapa.
- Los dos «no» de SCp son la llegada (M2: +2 min sobre 10, +20 %) con w = 1 m en la carga aislada; S-7 ya los tenía con SC* y vienen del arranque en seco con R = 8 (Pendiente 5 de S-7), no del planificador.
- Balance 0 y 0 celdas negativas en todas las pasadas.

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| Con una marca por trozo, los trozos sin canal no pagan nada (S-7, Pendiente 1) | **CONFIRMADA casi** | Sin acequias, +1,6–1,8 % en la GPU y +1,7–2,3 % en la gemela (no 0: la marca y el núcleo más grande cuestan algo) |
| El coste variable del disperso es sobre todo el tamaño del registro (272 B; S-7) | **CONFIRMADA en la GPU, REFUTADA en la gemela** | GPU N = 2.000: S7 +38,6 % → P +16,1 %; gemela: S7 +15,5 % ≈ P +16,1 % |
| Las acequias dispersas al azar marcan una fracción pequeña de los trozos (análisis propio) | **REFUTADA con N = 2.000; CONFIRMADA con N = 200** | 10,9 % (200), 4,3 % (200 agrupadas), 67 % (2.000) |
| El planificador con la lámina máxima de canal hace estable SC en la carga aislada sin el coste de SC* (S-7, recomendación P1) | **CONFIRMADA** | Aislada = SC* (Courant 0,89, 0 m³ al campo); con río = SC (16.800 subpasos frente a 22.560–23.760) |

## Conclusión
**Veredicto: SUFICIENTE** para decidir el formato de los canales de ADR-0020 (TR-agua-015) y el planificador de la cara corta (TR-agua-016): los datos separan las opciones con los criterios fijados antes de medir, y la recomendada cumple en las cargas realistas (N = 0 y 200, dispersas y agrupadas, a 4 y 8 km) en la GPU y en la gemela, con el mismo hash que S-7 y balance 0. **Incumplimiento que queda:** en la carga de estrés (2.000 acequias, 400 km) ninguna opción cumple ≤ 10 % (TF +10,7 %, PF +13,4 %, gemela +14 %). Una sola máquina (portátil x64, RTX 4070 Laptop).

**Revisión de la medición (sin agentes: el encargo pide no lanzarlos).** ¿Es justa? Todas las variantes comparten carga, semilla, Δt y lámina, se miden intercaladas y con N dentro de cada grupo; los formatos se comprueban iguales bit a bit antes de cronometrarlos (K7, K8). La referencia N corre el bucle de 2 enlaces (en S-7, 6 con los 4 vacíos); medida igual (0,754 ms), así que no favorece a nadie. Ninguna variante recibió más optimización que las demás, salvo que TF y PF son las únicas con registro de 16 B (esa es la opción). ¿Se sigue la conclusión? Sí: la marca explica el coste fijo y el registro el variable en la GPU; en la gemela solo la marca. El 10 % de N = 2.000 lo fijó esta ficha (`[PREGUNTA]` aplicada) y no se mueve: TF lo incumple por 0,7 puntos.

### Recomendación (ordenada por los datos; la elección es del usuario)
**Búfer de canales de la GPU (TR-agua-015):**
1. **TF — registro empaquetado por trozo con máscara y marca.** 48 B por trozo + 16 B de registro + 8 B de caudal de canal por celda con canal; sin índice por celda. El más rápido (+1,4–1,6 % con N = 0–200; +10,7 % con 2.000) y el que menos memoria pide (1,3 MB a 4 km con 200 acequias; 27 MB a 8 km con 8.000). Coste: insertar o quitar una celda con canal reordena los registros del trozo (no medido: un `ChannelEdit` reescribe el bloque de su trozo, o se reserva hueco por trozo).
2. **PF — registro empaquetado por índice con marca.** +0,4–1,6 puntos sobre TF (+2,7 con 2.000) y el índice por celda (15 MB a 4 km, 61 MB a 8 km). Más simple de editar: un registro nuevo se añade al final y solo cambia el índice de la celda.
3. **S7F** (el disperso de S-7 con marca): cumple sin acequias, no con 200 (+5,9–6,6 %).
4. Descartadas: S7 sin marca (+8–12 %), P sin marca (+7–8 %), denso (+61 %).
- En las tres primeras: la celda con diagonal, conducto (C3KF) o techo lleva un registro extendido (el de S-7), sin cambiar el resultado (K7).
- **Gemela:** marca por trozo con el registro que se quiera (S7F o PF empatan); el estado canónico sigue siendo el disperso por cara de ADR-0008 D4.

**Planificador (TR-agua-016, opción SC de S-7):** **SCp** — el resumen por trozo lleva la lámina máxima de canal y el planificador toma N = máx(N con `Δx` y la lámina máxima; N con el largo de cara más corto y la lámina de canal). Cuesta lo de SC* solo cuando una acequia es el agua más profunda; con río, nada. Alternativa: SC* (+26–41 % de subpasos en todo el mapa siempre).

### ADR propuesto
- **ADR-0020 — Canales de cara y obras hidráulicas en el solver** (transversal; el mismo de S-7). Esta ficha cierra su parte P6 / TR-agua-015 y la parte del planificador de TR-agua-016.
- **Alternativas que llevar:** búfer TF / PF / S7F / denso; planificador SCp / SC*.
- **Propagaciones si se elige lo recomendado:** agua-nucleo §2 (por cara: «`channelBed` en cm» → en la unidad de ADR-0008 D4, 0,1 mm; memoria de canales 32 MB → ~1–7 MB con TF a 4 km; por trozo: marca «tiene canales» y bloque de registros; resumen: `maxChannelDepth`), §3 (`step_fused`: camino rápido por trozo sin canales), §4 (planificador con la cara corta), §6 (coste del canal: +1,4–3 % con 200 acequias, no «un caudal más por cara»); ADR-0001 D15 (nota: la marca por trozo es una optimización del núcleo que sí gana ≥ 5 %).

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — criterios de K1 con acequias (N = 200 ≤ 5 %, N = 2.000 ≤ 10 %).]
- ¿Hace falta que la carga de estrés (2.000 acequias, 400 km en 4 km²) cumpla ≤ 10 %, o basta con dato? (antes `[PREGUNTA]`) **Decidido por el usuario el 2026-12-03: criterio ≤ 10 %** (ADR-0020, pregunta 1; lo cumplió TFx en S-7d). Fila K2.
- TF o PF (antes `[PREGUNTA]`): **decidido por el usuario el 2026-12-03: TF**, con PF de recambio si editar sale caro (ADR-0020 D3, pregunta 2). Fila K1.
- [PREGUNTA: aplicada la recomendada — el coste de un `ChannelEdit` con TF y el coste con activación dispersa y render (Pendientes 1 y 2) entran como criterio de OH3, sin fila OH propia.] Fila K4.

## Pendiente (fuera de la lista cerrada)
1. Coste de un `ChannelEdit` con TF (reescritura del bloque del trozo o hueco reservado) frente a PF.
2. Coste con activación dispersa de trozos y con el render (S-9); aquí todos los trozos se despachan.
3. El resumen por trozo con `maxChannelDepth` en la GPU (aquí el planificador SCp se mide en la gemela, global; por trozo sería menos conservador).
4. Llegada con w = 1 m en la carga aislada (+20 % con SC* y SCp): arranque en seco con R = 8 (Pendiente 5 de S-7).
5. Bajar el coste con N = 2.000 (TF +10,7 %): menos trabajo por cara con canal (p. ej. leer el registro de la vecina solo si tiene zanja). No medido.
6. Promover a la base de spikes: `sim/Empaquetado.cs` (cuantización y formatos) y los modos 3/4 del núcleo de la GPU (propuesta para la principal).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario al aprobar ADR-0020 (2026-12-03), salvo la carga de estrés, que pasó a criterio ≤ 10 % y la cumplió S-7d. Las filas B van a la épica aplazada `production/epics/obras-hidraulicas.md`.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| K1 | Búfer TF en la GPU (registro empaquetado por trozo con máscara y marca «tiene canales»); PF de recambio si editar sale caro; el trozo sin marca ejecuta el núcleo sin canales; la gemela lleva la misma marca | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D3 (pregunta 2) | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| K2 | Carga de estrés (2.000 acequias) con criterio ≤ 10 % (la recomendada era «dato») | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D3 (pregunta 1) y nota «S-7d» | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| K3 | Planificador SCp global: `maxChannelDepth` en el resumen y N = máx(N₁, N₂) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D4 | obras-hidraulicas | ninguna todavía (OH4) | B (epica aplazada: obras-hidraulicas, fila OH4) |
| K4 | Coste de un `ChannelEdit` con TF y coste con activación dispersa y render (Pendientes 1 y 2) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Compatibilidad con el motor», «Qué probar», y «Riesgos» (criterio 5) | obras-hidraulicas | ninguna todavía; sin fila OH propia `[PREGUNTA: aplicada la recomendada: entra como criterio de OH3]` | B (epica aplazada: obras-hidraulicas, fila OH3) |
| K6 | Arranque en seco con R = 8 y w = 1 m: llegada +20 % en la carga aislada (Pendiente 4); aceptada como dato para el MVP y se revalida en la primera historia de acequias con el núcleo real | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Riesgos» (arranque en seco) | obras-hidraulicas | ninguna todavía (OH12) | B (epica aplazada: obras-hidraulicas, fila OH12) |
| K7 | Pendientes 3 (resumen `maxChannelDepth` por trozo en la GPU), 5 (bajar el coste con N = 2.000) y 6 (promover piezas a la base de spikes) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D4 y nota «S-7d, núcleo TFx» | — | ninguna | D (motivo: la 3 la cierra K3, que adopta el resumen global; la 5 la superó S-7d con TFx, +2,9 % con 2.000; la 6 es una propuesta de herramienta de spikes para la principal, no una decisión del juego) |
| K5 | Opciones S7 sin marca, P sin marca, denso y planificador SC* | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Alternativas consideradas», D3 y D4 | — | ninguna | D (motivo: descartadas por medida: +7 a +61 % o +26–41 % de subpasos) |
