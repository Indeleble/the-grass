---
titulo: Spike S-7d — optimizar el núcleo TF de canales para la carga de estrés (2.000 acequias a 4 km) sin cambiar el resultado
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-coste-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: decisión del usuario (2026-12-03, ADR-0020 pregunta 1) de exigir ≤ 10 % con 2.000 acequias; la historia de acequias queda bloqueada hasta que se cumpla; sesión en paralelo spike-nucleo-canales, sin usuario delante
resultado: "(pendiente)"
---

# Spike S-7d: ¿puede el núcleo TF de ADR-0020 D3 costar ≤ 10 % más que el núcleo sin canales con 2.000 acequias (400 km) a 4 km en la GPU, sin empeorar los casos de 0 y 200 acequias y con el mismo resultado bit a bit?

## Pregunta
S-7b midió TF (registro de 16 B por trozo con máscara y marca) a +10,7 % con 2.000 acequias (67 % de los trozos marcados); el usuario exige ≤ 10 % (ADR-0020 D3). Se optimiza el núcleo TF **sin cambiar el resultado**: mismo hash que TF de S-7b/S-7c en sus casos, balance 0, gemela igual con 1 y 16 hilos, GPU igual entre pasadas y con el paso repartido.

## Requisitos que lo motivan
| TR | Requisito | Estado en el registro |
|---|---|---|
| TR-agua-015 | Almacenamiento de los canales en la GPU; caber y mantener el hash | resuelto por ADR-0020 D3, con el criterio de estrés pendiente de este spike |

## Decisiones que alimenta
ADR-0020 D3 (presupuesto de 2.000 acequias): si cumple, la forma del núcleo TF que lo consigue (nota posterior a ADR-0020 y a `agua-nucleo.md` §3); desbloquea la historia de acequias.

## Restricciones
- **ADR aprobados:** ADR-0001 (núcleo fusionado, D4 enteros y balance 0, D11 hash en la misma máquina), ADR-0020 D3 (TF, registro de 16 B, marca por trozo, «un trozo sin marca ejecuta el núcleo sin canales») y D9.
- **Qué cuenta como «sin cambiar el resultado»:** cada variante da el mismo hash de `V` que TF (S-7b, modo 4) sobre la misma geometría y los mismos subpasos.
- **Referencia justa:** una optimización que también sirva al núcleo sin canales (p. ej. guardar la lámina de las vecinas en memoria compartida) se aplicaría también a N; aquí solo se miden optimizaciones del trabajo propio de los canales. Si alguna resultara genérica, se anota y se mide también en N.
- **Máquina (una sola, compartida):** portátil x64 i7-13700HX (16 núcleos, 24 hilos), 31,7 GB, RTX 4070 Laptop (Vulkan), Windows 11 10.0.26300; .NET 8 `Release`; Godot 4.7.2 mono (dispositivo local, sin render). Otra sesión (S-7e, compuerta) puede medir a la vez: cada tanda guarda el estado antes y después (`scripts/estado-maquina.ps1`).
- **Arranque:** encargo de la sesión principal (2026-12-03), sin usuario delante: lo no decidido se aplica con la recomendada y se marca `[PREGUNTA: aplicada la recomendada …]`.
- **Base:** se copia el prototipo de S-7c (`prototypes/spike-acequias-libres/`, commit 865c515; parte de S-7b, S-7 y la base v1.1); el original no se toca.

## Opciones
Análisis previo del núcleo TF de S-7b (`godot/GpuCanal.cs`, modo 4) en un trozo marcado: (a) recorre los 6 enlaces (E, S, SE, SO, E2, S2) aunque el trozo no tenga ninguna celda extendida; tras la barrera, los hilos del borde recalculan los enlaces entrantes de fuera del trozo también para las direcciones 2–5, y cada uno decodifica la celda vecina (`recOf`: 3 lecturas de la cabecera + popcount) para descubrir que no hay enlace; (b) cada hilo decodifica 3 veces o más el registro (su celda, E, S, y en el borde las de fuera); (c) los trozos sin marca corren el mismo núcleo, con la rama uniforme pero con los registros (y la ocupación) del núcleo grande.

Variantes (todas sobre TF; la lista es cerrada):
- **N** — sin canales (S-7b modo 0). Referencia del coste.
- **TF** — S-7b modo 4. Referencia del hash y del coste de partida.
- **TFx — enlaces 2–5 solo donde hacen falta** («lo que el perfil señala», análisis propio (a)): la marca del trozo gana un bit «hay celda extendida a ≤ 2 celdas»; sin él, el trozo marcado recorre solo E y S.
- **TFs — lectura agrupada en memoria compartida** (b): TFx + el índice de registro de las 18 × 18 celdas del trozo y su borde de 1 celda, calculado una vez por grupo; las vecinas lo leen de la memoria compartida.
- **TFd — despacho propio para los canales (activación dispersa por trozos)** (c): dos despachos por subpaso sobre listas de trozos: los trozos sin marca con el núcleo N (compilado sin canales) y solo los marcados con el núcleo de canales (la mejor de TFx/TFs). Misma escritura, trozos disjuntos.
- **Empaquetado más estrecho:** se evalúa por cuenta antes de construir: el registro de D3 lleva 3 anchos (16 bits), 3 fondos (16 bits), 3 largos (9 bits) y 3 marcas = 102 bits; no cabe en 12 B (96) ni en 8 B sin reducir rangos aprobados. Solo se construiría si TFs mostrara que la lectura del registro pesa (si TFs no gana frente a TFx, leer menos bytes tampoco).
- **Gemela:** **PFc** — PF de S-7b + activación por celda: en un trozo marcado, la cara solo pasa por el camino del canal si su celda tiene registro (análogo de TFx/TFs en la CPU).

## Métricas y criterios (fijados el 2026-12-03, antes de medir)
| # | Métrica | Unidad | Cómo se mide | Carga | Criterio | Origen del criterio |
|---|---|---|---|---|---|---|
| G1 | Coste por subpaso en la GPU frente a N | % (ms: mediana y máx. de 3 pasadas) | `scripts/medir-gpu.ps1 -Only coste` (`mode=costed`) | la de S-7b a 4 km: lámina de 5 cm, Δt 0,4 s, acequias de 100 celdas, semillas de S-7; N = 0, 200 dispersa, 200 agrupada, 2.000 | **N = 2.000: ≤ 10 %.** N = 0 y 200: ≤ 5 % **y** no peor que TF en más de 0,5 puntos | ADR-0020 D3 (≤ 10 % y ≤ 5 %); «no empeorar»: [PREGUNTA: aplicada la recomendada — 0,5 puntos es el ruido entre pasadas de S-7b] |
| G2 | GPU: mismo resultado | hash de `V`; balance | `mode=equivd`: los casos de S-7b (S, SC*, D 45°, C3KF, compuerta, geometría cuantizada) y los tres de S-7c, pasada 1 = 2 = repartida en tramos de 7; y en G1, el hash de `V` de cada variante tras las pasadas cronometradas | ídem | igual a TF bit a bit; determinista; balance 0 | ADR-0001 D6 y D11; encargo |
| G3 | Gemela: mismo resultado | hash; balance | `canales detcoste` (PFc añadida) | S, SC*, compuerta | 1 hilo = 16 hilos = `CanalWater`; balance 0 | S-7b K8 |
| G4 | Coste de la gemela (16 hilos) | % | `canales coste` | las de G1 | **dato**, se compara con ≤ 10 % | [PREGUNTA: aplicada la recomendada — D3 encabeza el presupuesto con «en la GPU y en la gemela», pero su criterio de validación 1 deja el de 2.000 «anotado» y el encargo exige la GPU; se anota si cumple] |
| G5 | Memoria de los canales en la GPU | MB | cuenta de búferes | G1 | dato (frente a 6,7 MB de TF con 2.000) | aclaración de medida |

**Reglas de medida.** `Release`. GPU: 30 subpasos de calentamiento y 3 pasadas de 200 subpasos, intercaladas entre variantes de la misma carga, N dentro de cada grupo; mediana y máximo de las medianas. Gemela: 3 de calentamiento y 3 × 10 subpasos, 16 hilos. Antes y después de cada tanda, `estado-maquina.ps1`; si antes hay otro proceso `dotnet`/Godot ajeno con carga, CPU > 20 % o GPU > 10 %, la tanda se repite una vez y, si sigue, se marca **posiblemente contaminada**. Lista cerrada: G1–G5, como mucho 3 pasadas cada una (y una repetición por carga); lo que salga fuera va a «Pendiente».

## Plan
1. Copiar el prototipo de S-7c (hecho). Añadir al núcleo de la GPU las variantes TFx, TFs y TFd (bit «extendida» en la marca, memoria compartida, listas de trozos y dos despachos) y el hash de `V` en el banco de coste. Gemela: PFc.
2. Medir primero G2 y G3 (una variante que cambie el resultado se descarta), después G1, G4 y G5. Un script por banco (`scripts/medir-gpu.ps1`, `scripts/medir-cpu.ps1`).
- **Se corta:** render, otras máquinas, 8 km, edición (`ChannelEdit`) con las variantes nuevas, el empaquetado más estrecho (salvo lo dicho en Opciones).
- **Tiempo máximo:** el de esta sesión.
- Código: `prototypes/spike-nucleo-canales/` · Salidas: `prototypes/spike-nucleo-canales/resultados/`.

## Piezas copiadas y sus defectos conocidos
| Pieza | Origen | Uso aquí | Defectos que se heredan |
|---|---|---|---|
| Prototipo completo de S-7c (`godot/`, `sim/`, `scripts/`) | `prototypes/spike-acequias-libres/` (commit 865c515) | Núcleo TF, bancos, gemela de coste | Gemela ≠ GPU bit a bit (`pow` frente a `Cbrt`, D11); todos los trozos tienen agua (sin activación por lámina): vale el coste relativo; el máximo de la primera variante de cada grupo recoge la subida del reloj de la GPU |

## Registro de ejecución
| Fecha | Commit | Comando | Resultado (`resultados/`) | Máquina |
|---|---|---|---|---|

## Resultados
(pendiente)

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| Los enlaces 2–5 recorridos en trozos sin celdas extendidas son una parte apreciable del sobrecoste (análisis propio (a)) | NO PROBADA | |
| Decodificar el registro una vez por grupo (memoria compartida) baja el coste (encargo; análisis propio (b)) | NO PROBADA | |
| Un despacho propio para los trozos marcados quita lo que el núcleo grande cuesta a los no marcados (encargo; análisis propio (c)) | NO PROBADA | |

## Conclusión
(pendiente)

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — «no empeorar» los casos de 0 y 200: ≤ TF + 0,5 puntos.]
- [PREGUNTA: aplicada la recomendada — la gemela con 2.000 acequias se mide y se anota; el criterio exigido es el de la GPU.]

## Pendiente (fuera de la lista cerrada)
