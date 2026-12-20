---
titulo: Spike S-7d — optimizar el núcleo TF de canales para la carga de estrés (2.000 acequias a 4 km) sin cambiar el resultado
sistema: transversal
estado: borrador
fecha: 2026-12-03
relacionados: [docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/spike-coste-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/20-arquitectura/agua-nucleo.md, docs/40-decisiones/adr-0001-metodo-del-agua.md]
origen: decisión del usuario (2026-12-03, ADR-0020 pregunta 1) de exigir ≤ 10 % con 2.000 acequias; la historia de acequias queda bloqueada hasta que se cumpla; sesión en paralelo spike-nucleo-canales, sin usuario delante
resultado: "SUFICIENTE: TFx (la marca del trozo gana un bit «hay celda extendida a ≤ 2 celdas»; sin él, el trozo marcado solo recorre los enlaces E y S) cuesta +2,9 % con 2.000 acequias (TF +10,8 %), +0,5 % con 200 dispersas, +2,7 % agrupadas y +1,4 % sin acequias, con el mismo hash que S7/TF, determinista y balance 0; memoria compartida y despacho propio empeoran; gemela con activación por celda +1,1 a +6,2 % con 2.000 (ruido ±5 puntos)"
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
| 2026-12-03 | 98879ff (código; tanda antes del commit) | `scripts/medir-gpu.ps1 -Only equivd` | `2026-12-03-gpu-equivd.txt` (G2) | RTX 4070 Laptop, dispositivo local; CPU 22 % antes (la compilación de la tanda), 0 procesos ajenos |
| 2026-12-03 | 98879ff | `scripts/medir-gpu.ps1 -Only costed` | `2026-12-03-gpu-costed.txt` (G1, G2, G5) | ídem; CPU 4 %, GPU 0 % antes; 0 procesos ajenos |
| 2026-12-03 | a0e5144 | `scripts/medir-cpu.ps1` (`detcoste`, `coste`) | `2026-12-03-cpu-detcoste.txt` (G3); `2026-12-03-cpu-coste.txt` (G4, **posiblemente contaminada**: 1 `dotnet` ajeno y CPU 46 % antes) | i7-13700HX, 16 hilos |
| 2026-12-03 | a0e5144 | `scripts/medir-cpu.ps1 -Only coste -Tag -r2` (repetición por carga) | `2026-12-03-cpu-coste-r2.txt` (G4) | ídem; CPU 0 % antes, 0 procesos ajenos |

**Carga de la máquina:** las tandas de la GPU, sin procesos ajenos. La primera de coste de la gemela empezó con un `dotnet` ajeno (probablemente S-7e) y se repitió una vez, limpia. El máximo de la primera variante de cada grupo en la GPU recoge la subida del reloj (como en S-7b); las medianas de N son estables entre grupos (0,753–0,760 ms).

## Resultados
Todo **M** (medido en esta máquina).

### G2, G3 — mismo resultado (`2026-12-03-gpu-equivd.txt`, `2026-12-03-cpu-detcoste.txt`)
| Caso (geometría cuantizada) | S7 = TF = TFx = TFs = TFdx = TFds; cada una pasada 1 = 2 = repartida en tramos de 7 | Celdas extendidas | Balance GPU | Gemela PFc: 1 hilo = 16 hilos = `CanalWater` | Balance gemela |
|---|---|---|---|---|---|
| S 45° w = 1 | sí | 0 | 0 | sí | 0 |
| SC* 45° w = 1 | sí | 0 | 0 | sí | 0 |
| D 45° w = 1 | sí | 107 | 0 | — (gemela de coste solo ortogonal) | — |
| C3KF | sí | 2 | 0 | — | — |
| Compuerta (`ChannelEdits`) | sí | 0 | 0 | sí | 0 |
| S-7c: EM 22,5° w = 1; EMf arco R = 5 w = 1; U 10° w = 0,5 | sí | 0 | 0 | — | — |

Y en la carga de coste (G1), el hash de `V` de las cinco variantes tras los 630 subpasos es igual al de TF en las cuatro cargas, con balance 0. D y C3KF ejercitan el camino de 6 enlaces (bit puesto); los demás, el de 2.

### G1, G5 — coste en la GPU a 4 km (`2026-12-03-gpu-costed.txt`)
ms por subpaso (mediana de 3 pasadas) y sobrecoste frente a N en el mismo grupo.

| Carga | Trozos con marca | N (ms) | TF | **TFx** | TFs | TFdx | TFds |
|---|---|---|---|---|---|---|---|
| N = 0 | 0 % | 0,759 | +0,9 % | **+1,4 %** | +1,8 % | +3,6 % | +4,0 % |
| N = 200 dispersa | 10,9 % | 0,760 | +1,6 % | **+0,5 %** | +0,3 % | +4,7 % | +6,6 % |
| N = 200 agrupada | 4,3 % | 0,753 | +2,7 % | **+2,7 %** | +2,4 % | +5,1 % | +3,6 % |
| N = 2.000 | 67,1 % | 0,755 | +10,8 % | **+2,9 %** | +3,7 % | +21,1 % | +38,7 % |
| Criterio | | | ≤ 10 % (2.000); ≤ 5 % y ≤ TF + 0,5 puntos (0 y 200) | | | | |
| Cumple | | | no (2.000) | **2.000 sí; 200 sí; 0: ≤ 5 % sí, frente a TF +0,6 puntos (0,1 sobre el margen)** | 2.000 sí; 0: +0,9 puntos, no | no | no |

- **TF reproduce S-7b** (+10,8 % frente a +10,7 %).
- **TFx quita casi todo el sobrecoste de la carga de estrés** (−7,9 puntos). Lo caro de TF no era el registro sino recorrer los enlaces 2–5 en los trozos marcados: tras la barrera, los hilos del borde decodificaban la celda de fuera del trozo para cada uno de esos 4 enlaces y descubrir que no existe. Sin celdas extendidas en el alcance, ese trabajo sobra.
- **Con N = 0, TFx ejecuta el mismo camino que TF** (ningún trozo marcado: 2 enlaces en los dos); la diferencia de 0,6 puntos es de compilación o ruido (S-7b midió TF a +1,6 % en esta misma carga). Se anota como incumplimiento estricto del margen propio de 0,5 puntos, no del presupuesto (≤ 5 %).
- **La memoria compartida (TFs) no gana**: la barrera y el relleno del borde cuestan lo que ahorran las lecturas de la cabecera, que ya estaban en caché (+3,7 % frente a +2,9 % con 2.000; empate con 200).
- **El despacho propio por listas de trozos (TFd) empeora en todo** (+21 % y +39 % con 2.000): no medido por qué (hipótesis: los dos despachos se serializan y el orden por lista pierde la localidad). Descartado.
- **Memoria (G5):** TF y TFx 0,72 / 1,32 / 6,68 MB (0 / 200 / 2.000); el bit no ocupa nada (va en la palabra de la marca). TFd, +0,06 MB de listas.
- **Empaquetado más estrecho: NO MEDIDO** — por la regla fijada antes de medir: TFs (leer el registro una vez por grupo) no gana a TFx, así que leer menos bytes tampoco; además, los campos de D3 son 102 bits y no caben en 12 B sin reducir rangos.

### G4 — coste en la gemela (16 hilos; `2026-12-03-cpu-coste-r2.txt`, y la primera tanda, posiblemente contaminada)
| Carga | N (ms) | S7F | PF | PFc |
|---|---|---|---|---|
| N = 0 | 35,7 (37,2) | +4,0 % (+0,4) | +4,6 % (+3,7) | +8,0 % (+0,1) |
| N = 200 dispersa | 38,8 (35,6) | +0,5 % (+4,1) | −1,0 % (+1,3) | +9,9 % (+4,6) |
| N = 200 agrupada | 37,8 (36,6) | +2,4 % (+4,2) | +2,9 % (+2,8) | +2,2 % (+7,4) |
| N = 2.000 | 43,6 (37,6) | +15,1 % (+11,8) | +12,8 % (+7,4) | **+1,1 % (+6,2)** |

- La gemela es ruidosa: las pasadas de una misma variante difieren hasta un 15 % y N cambia un 22 % entre grupos; con N = 0 las cuatro variantes ejecutan el mismo camino y aun así difieren hasta 8 puntos. Las diferencias de menos de ~8 puntos no se pueden atribuir.
- Con N = 2.000, **PFc queda ≤ 10 % en las dos tandas** (+1,1 y +6,2 %); PF, una sí y otra no (+7,4 y +12,8 %); S7F, ninguna. Dato, no criterio (`[PREGUNTA]` de G4).

## Hipótesis
| Hipótesis (origen) | Veredicto | Dato |
|---|---|---|
| Los enlaces 2–5 recorridos en trozos sin celdas extendidas son una parte apreciable del sobrecoste (análisis propio (a)) | **CONFIRMADA** (es casi todo) | 2.000 acequias: TF +10,8 % → TFx +2,9 % |
| Decodificar el registro una vez por grupo (memoria compartida) baja el coste (encargo; análisis propio (b)) | **REFUTADA** | TFs +3,7 % frente a TFx +2,9 % (2.000); empate con 200 |
| Un despacho propio para los trozos marcados quita lo que el núcleo grande cuesta a los no marcados (encargo; análisis propio (c)) | **REFUTADA** | TFdx +21,1 %, TFds +38,7 % (2.000); peor también con 0 y 200 |
| En la gemela, la activación por celda baja el coste de 2.000 (análisis propio) | **NO PROBADA** (indicio a favor) | PFc +1,1 / +6,2 % frente a PF +12,8 / +7,4 %, dentro del ruido de la gemela |

## Conclusión
**Veredicto: SUFICIENTE.** TFx cumple el criterio del usuario con margen: **+2,9 % con 2.000 acequias** (≤ 10 %), +0,5 % y +2,7 % con 200 (dispersas y agrupadas) y +1,4 % sin acequias (≤ 5 %), con **el mismo hash** que S7 y TF en los casos de S-7b y S-7c y en la carga de coste, determinista entre pasadas y con el paso repartido, y con balance 0. La gemela no cambia de resultado: PFc da lo mismo que `CanalWater` con 1 y 16 hilos. **Salvedad:** sin acequias, TFx queda 0,6 puntos sobre TF y el margen propio de «no empeorar» era 0,5. Es el mismo camino de código y está dentro de la diferencia entre S-7b y esta tanda. Una sola máquina (portátil x64, RTX 4070 Laptop).

**Revisión de la medición (sin agentes: el encargo pide no lanzarlos).** ¿Es justa? La carga, la semilla, Δt y las pasadas son las de S-7b. Las variantes se miden intercaladas, con N y TF dentro de cada grupo, y se comprueban iguales bit a bit antes y después de cronometrarlas. La optimización ganadora solo quita trabajo propio de los canales: N no la necesita, porque ya recorre solo 2 enlaces. ¿Se sigue la conclusión? Sí para la GPU: TF reproduce el +10,7 % de S-7b y la única diferencia de TFx es el número de enlaces en los trozos marcados sin celdas extendidas. La gemela no permite conclusiones finas por el ruido, y su criterio no es el exigido.

### Recomendación (ordenada por los datos; la elección es del usuario)
1. **TFx — bit «extendida a ≤ 2 celdas» en la palabra de la marca del trozo.** El trozo marcado sin ese bit recorre solo los enlaces E y S (y sus entrantes); con él, los 6 como hoy. **Coste de implementación: mínimo.** El bit se calcula donde se calcula la marca (la misma dilatación de 2 celdas, en la CPU, al construir el búfer y en cada `ChannelEdit` que cree o quite una celda extendida), y el núcleo lo lee para fijar el número de enlaces (`nl = marca && extendida ? 6 : 2`): unas 10 líneas, sin memoria nueva y sin cambiar el formato de D3. El riesgo es olvidar el bit al editar: una celda extendida sin bit pierde sus enlaces diagonales o de conducto. Lo cubre el criterio 6 de ADR-0020 (GPU = gemela) y un test de la edición.
2. TFs (TFx + memoria compartida): cumple (+3,7 %), pero es más complejo y no gana. No se recomienda.
3. Descartadas: TFd (despacho propio por listas, +21 % a +39 %) y el empaquetado más estrecho (no ayuda, porque leer el registro no es lo caro).
- **Gemela:** PFc (activación por celda: en un trozo marcado, solo la celda con registro pasa por el camino del canal; unas 5 líneas, mismo hash). Recomendada por coherencia, sin poder afirmar que gane.

### ADR propuesto
- No hace falta un ADR nuevo. Basta una **nota posterior a ADR-0020 D3** (la marca por trozo lleva además el bit «extendida»; el trozo marcado sin él ejecuta solo los enlaces ortogonales; la carga de estrés cumple: +2,9 %). Esa nota desbloquea la historia de acequias. Propagación a **`agua-nucleo.md` §3** (`step_fused`: número de enlaces según el bit) y a «Rendimiento» de ADR-0020.

## Preguntas abiertas
- [PREGUNTA: aplicada la recomendada — «no empeorar» los casos de 0 y 200: ≤ TF + 0,5 puntos.]
- [PREGUNTA: aplicada la recomendada — la gemela con 2.000 acequias se mide y se anota; el criterio exigido es el de la GPU.]
- ¿Basta el +0,6 puntos de TFx frente a TF sin acequias, o se repite en la historia? (antes `[PREGUNTA]`) **Decidido por el usuario el 2026-12-03: la medida se repite en la historia** (ADR-0020, nota «S-7d, núcleo TFx»). Fila X3.
- [PREGUNTA: aplicada la recomendada — la gemela usa activación por celda (PFc), como recomienda este spike («Recomendación», línea 140); la nota de ADR-0020 la mide sin adoptarla de forma explícita.] Fila X4.

## Pendiente (fuera de la lista cerrada)
1. Por qué el despacho por listas de trozos (TFd) cuesta tanto (¿serialización de los dos despachos en el grafo de render de Godot, o localidad?). Importa para la activación dispersa real por lámina (`agua-nucleo.md`), que también despachará listas de trozos.
2. TFx a 8 km y con el render (S-9).
3. La gemela con menos ruido (más pasadas, o hilos fijados) para separar PF de PFc.
4. Promover a la base de spikes el modo 4 con el bit «extendida» (propuesta para la principal).

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Adoptado por el usuario el 2026-12-03 (nota «S-7d, núcleo TFx» de ADR-0020). Las filas B van a la épica aplazada `production/epics/obras-hidraulicas.md`.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| X1 | TFx: bit «extendida» en la marca del trozo; sin él, solo los enlaces E y S; se recalcula en cada `ChannelEdit` que crea o quita una celda extendida | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «2026-12-03: S-7d, núcleo TFx» (línea 417) | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| X2 | La historia de acequias deja de estar bloqueada por la carga de estrés | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «S-7d» | geometria-compartida | 014 (Hecha, desbloqueada) | A |
| X3 | Repetir en la historia la medida sin acequias (+0,6 puntos sobre TF, margen 0,5) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «S-7d» | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| X4 | Gemela con activación por celda (PFc) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «S-7d» (medida, «recomendada por coherencia») | obras-hidraulicas | ninguna todavía (OH3, gemela) | B (epica aplazada: obras-hidraulicas, fila OH3) `[PREGUNTA: aplicada la recomendada: PFc, como recomienda este spike (línea 140); la nota de ADR-0020 solo da su medida]` |
| X6 | Coste de TFx con la activación dispersa real (despacho por listas de trozos: por qué TFd costaba tanto) y con el render, a 4 y 8 km (Pendientes 1 y 2) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` «Criterios de validación» 1 | obras-hidraulicas | ninguna todavía (OH3) | B (epica aplazada: obras-hidraulicas, fila OH3) |
| X7 | Pendientes 3 (gemela con menos ruido para separar PF de PFc) y 4 (promover el modo 4 a la base de spikes) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` nota «S-7d, núcleo TFx» | — | ninguna | D (motivo: la 3 no cambia la elección, PFc da el mismo hash y se adopta por coherencia (X4); la 4 es una propuesta de herramienta de spikes para la principal, no una decisión del juego) |
| X5 | TFs (memoria compartida), TFd (despacho por listas) y empaquetado más estrecho | — | — | ninguna | D (motivo: descartadas por medida: TFs no gana, TFd +21–39 %, el empaquetado no ayuda) |
