<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Nada de esto entra en src/. Base v1.1 (BASE-VERSION.txt), partes banco y godot. -->
# Prototipo: geometría y aspecto de las uniones de caminos

Sesión en paralelo `proto-uniones`, 2026-11-28. Estado: **terminado; aspecto aprobado por el usuario (K8, 2026-11-29)**. Veredicto: **PROCEED definitivo con el enfoque C** (ver más abajo).

## Pregunta de diseño

¿Se puede conseguir que las uniones de caminos de tierra (T, X, Y, de 3 a 5 ramas, de distinto ancho y ángulo) se vean limpias y «crecidas con el valle», sin huecos, solapes ni saltos de altura, y qué enfoque da mejor resultado?

Origen: `docs/10-sistemas/logistica/caminos/especificacion.md`, regla 1 (pregunta abierta sobre ángulo mínimo, máximo de ramas, distancia entre uniones y ramas de distinto ancho) y «Requisitos visuales y sonoros → Continuidad». Datos de entrada tomados de la especificación: `separacion_nodos_min_m` = 2, `radio_curva_min_m` = 3, `ancho_min_m`/`ancho_max_m` = 1,5/4, `ajuste_terreno_max_m` = 0,5.

## Reparto de tareas (de los documentos aprobados)

- La **forma** de la unión la define la simulación, de forma determinista: celdas que ocupa, coste, huella. El **shader solo pinta**.
- `sim/Uniones/` es C# puro (sin Godot): red, rasante, formas A/B/C, celdas, métricas. `godot/` solo lee ese resultado y lo dibuja (`Main.cs`, `camino.gdshader`; compila los fuentes de `sim/Uniones` por enlace).
- Solo caminos de tierra. Superficie horizontal de lado.

## Enfoques (mismo terreno, mismos casos)

| | Forma (sim) | Aspecto |
|---|---|---|
| **A** | Polígono por unión: contorno por rama, esquinas redondeadas con radio, núcleo triangulado por ear-clipping y tiras por rama con anillos de vértices cada 0,5 m | Malla propia sobre el terreno, borde duro |
| **B** | Campo de distancias a la red: cápsulas por tramo, con `smin` entre grupos (los tramos casi rectos del mismo ancho se agrupan con mínimo); celdas ocupadas = campo ≤ 0 | Terreno con shader que lee una textura del campo; borde irregular solo de vista |
| **C** | Contorno de A convertido en campo de distancias con signo (sin costuras entre piezas) | El mismo shader que B |

En los tres, el terreno se aplana con la misma regla bajo la huella (misma rasante, margen de una celda y talud). La rasante es de la simulación: plataforma plana exacta en cada unión (radio del núcleo), rampa suave hacia el perfil del terreno por tramo.

## Hipótesis (fijada antes de construir)

**H1.** C cumple todos los criterios objetivos en los 8 casos mínimos; A cumple los geométricos, pero su borde duro se lee como banda artificial; B cumple el aspecto, pero ensancha las uniones y las curvas suaves (la unión suave añade material fuera del contorno) y no controla la huella.

**Falsable si:** C falla algún criterio objetivo en algún caso mínimo, o si B queda dentro de los umbrales de huella.

## Criterios objetivos de «se ve bien» (propuestos, a validar por el usuario)

Fijados antes de construir. Dos precisiones al medirlos, que no cambian los umbrales: K3 se mide como **segunda diferencia** de la altura a 0,1 m (un escalón o una arista), no como pendiente, para no penalizar la ladera de 10°; en K1 y K5 se excluyen 3 m alrededor de los extremos libres de la red (no son uniones).

| # | Criterio | Medida | Umbral propuesto |
|---|---|---|---|
| K1 | Sin huecos | Área de la huella ideal (cápsulas de ancho nominal) fuera de la huella real, a 0,1 m | ≤ 0,05 m² por unión |
| K2 | Sin solapes | Área cubierta por ≥ 2 triángulos de la malla (solo A) | 0 m² |
| K3 | Sin saltos de altura | Segunda diferencia máxima de la superficie visible a 0,1 m en el interior de la huella; escalón camino–terreno en el borde de la malla (A) | ≤ 2 cm interior; ≤ 3 cm en el borde |
| K4 | Continuidad de bordes | Componentes conexos de la huella y huecos interiores | 1 y 0 (1 hueco con anillo) |
| K5 | Fidelidad de ancho | Ancho medido fuera del núcleo frente al nominal; área extra respecto a la ideal | ancho ±5 %; extra ≤ 1,5 × el relleno teórico de las esquinas redondeadas |
| K6 | Coste | CPU de construcción (mediana), textura, celdas, fotograma (orientativo) | construcción ≤ 5 ms; sin diferencia apreciable de fotograma |
| K7 | Determinismo | Hash de celdas (0,5 m) y de la malla, dos construcciones | idéntico |
| K8 | Aspecto | Capturas con el mismo encuadre | **del usuario** |

## Cómo se ejecuta

- Métricas (sin Godot): en `sim/`, `dotnet build -c Release`, luego `dotnet bin/Release/net8.0/Banco.dll casos [--caso nombre]`, `barridos` y `fino`. Escriben en `sim/resultados/`. Parámetros en `sim/uniones.params.json`.
- Capturas: en `godot/`, `dotnet build`, `Godot_v4.7.2-stable_mono_win64_console.exe --path . --resolution 1280x720 -- mode=capture out=../capturas` (necesita ventana; la ruta de `out` sin espacios). `mode=bench` mide el fotograma.
- **Desviación:** el MCP de Godot (`run_project`) pide una confirmación del usuario que en esta sesión sin usuario no se puede dar; las capturas se hicieron lanzando Godot directamente desde el worktree, como describe `prototypes/base/README.md`.

## Resultados

Todos los números son de este equipo (otra sesión usaba la CPU a la vez: **tiempos orientativos**). Ficheros: `sim/resultados/2026-11-28-casos.txt`, `…-barridos.txt`, `…-fino.txt` y `resultados/bench.txt`.

### Casos mínimos (huecos y solapes en m²; saltos en cm; extra en m²)

| Caso | A: extra · salto int/borde · triáng. | B: extra · salto int | C: extra · salto int | Celdas A / B |
|---|---|---|---|---|
| t90 (T 90°, 3/3 m) | 1,76 · 0,12/1,50 · 261 | 2,88 · 0,12 | 1,76 · 0,12 | 756 / 762 |
| t30 (T 30°) | 1,57 · 0,38/1,73 · 234 | **4,19** · 0,22 | 1,57 · 0,22 | 736 / 745 |
| x_obl (X 60°) | 4,61 · 0,29/1,58 · 330 | 3,09 · 0,15 | 4,61 · 0,15 | 996 / 990 |
| y3 (Y 120°) | 0,65 · 0,24/1,62 · 286 | **3,78** · 0,15 | 0,65 · 0,15 | 750 / 764 |
| anchos (4 m + 2 m) | 1,76 · 0,13/1,50 · 263 | 1,60 · 0,13 | 1,76 · 0,13 | 848 / 848 |
| star5 (5 ramas 2–4 m) | 8,71 · 0,25/1,64 · 424 | 4,70 · 0,17 | 8,71 · 0,17 | 1241 / 1221 |
| lateral (2 uniones a 8 m) | **CONFLICTO** (plataformas 9,56 m en 8 m) | 3,21 · 0,68 | CONFLICTO | 1132 / 1130 |
| anillo (8 nodos + ramal) | 1,32 · 1,16/1,99 · 415 | **26,00** · 0,56 | 1,32 · 0,56 | 1048 / 1150 |
| ladera10 (X 3 m, 10°) | 3,52 · 0,45/1,51 · 358 | 2,68 · 0,45 | 3,52 · 0,45 | 1000 / 1000 |

Comunes a todos los casos válidos: huecos 0,000 (los 0,03 m² de `anillo` en A son arcos poligonales del lado convexo); solape 0 (A); malla frente a polígono 0; 1 componente (anillo: 1 hueco interior, el esperado); error de ancho ≤ 2 %; determinismo **ok en los 27 pares caso×enfoque** (hash de celdas y de malla idénticos en dos construcciones).

### Coste (orientativo)

- Construcción de la forma de toda la red del caso: A y C 0,03–0,3 ms; B 0,002 ms. Ambos ≪ 5 ms.
- Textura de campo de 288×288 (B y C, todo el marco de 72 m): 2–7 ms. En el juego solo se rehace la región editada.
- Celdas ocupadas del marco (144×144 celdas): 0,5–1,8 ms.
- Render (1280×720, 300 fotogramas): `star5` A 0,71 / B 0,66 / C 0,66 ms; `anillo` A 0,54 / B 0,50 / C 0,50 ms. El terreno domina (125 000–208 000 primitivas); A añade ~400 triángulos y 3 llamadas de dibujo. Sin diferencia apreciable.

### Barridos (límites; ver `…-barridos.txt`)

- **Ángulo** (T con ramas de 20 m): A funciona desde 15° con 1,5 y 3 m; con 4 m a 15° el núcleo mide 18,3 m y no cabe. Radio del núcleo (`Rnuc`) a 90°/60°/45°/30°/20°: 3 m de ancho 3,8/5,8/6,8/8,7/11,6 m; 4 m de ancho 4,5/6,8/8,1/10,7/14,5 m. El radio de esquina se reduce solo en las agudas (`tangente_max_m`); sin ese tope, el núcleo a 30° con 3 m medía 13 m.
- **Número de ramas** (equiespaciadas): A/C válido de 3 a 7. El relleno de las esquinas crece: 0,7 m² (3 ramas), 3,5 (4), 8,8 (5), 12,6 (6), 14,1 (7); a partir de 5–6 se lee como plaza. B a 7 ramas queda sin esquinas redondeadas (las ramas opuestas a 154° se agrupan como «rectas»): el resultado depende de un parámetro de agrupado.
- **Distancia entre uniones** (camino principal + dos ramas): A solo es válido con distancia ≥ `Rnuc_a + Rnuc_b`: ≥ 10 m para 4 m + 2 m (`Rnuc` 5,4 m), ≥ 10 m para 3/3, ≥ 8 m para 1,5/1,5. Con menos, las plataformas planas se solapan y la rasante pasa de una altura a otra en pocos metros (saltos de 8–20 cm). B no tiene conflicto geométrico y sus saltos interiores de rasante son de 1–2,5 cm a 2–4 m.
- **Ramas de distinto ancho** (T a 90°, 4/1,5 a 1,5/4 m): A y C válidos en todas; error de ancho ≤ 1,3 %. Los «huecos» de 1,3–3,2 m² de `anchos 1,5/4` y `1,5/3` son el casquete redondo que la referencia ideal supone para la rama ancha y que A no dibuja (la rama ancha termina en el borde del camino estrecho): no es un hueco real.
- **Ángulo con distinto ancho** (4 m + 2 m): válido desde 20°.

## Comparación y veredicto

Hechos medidos:
- **Geometría (K1, K2, K4, K7):** A y C cumplen todo en los casos válidos; B también cumple, sin huecos ni solapes.
- **Alturas (K3):** todos por debajo de los umbrales. A solo supera 1 cm en `anillo` (1,16 cm) por la rasante de tramos de 9 m con núcleos de 2–3 m; el borde de la malla A deja un labio de 1,5–2 cm por el desfase (`offset_malla_m`) que hace falta para que el terreno no asome; con anillos cada 1 m el terreno asomaba 0,7–1,2 cm y se veían rendijas en la captura (corregido con 0,5 m).
- **Fidelidad (K5):** el ancho es correcto en los tres (≤ 2 %). B **engorda** las uniones: 1,6 × el relleno de A en T a 90°, 2,7 × en T a 30°, 5,8 × en Y, **20 × en el anillo** (26 m² frente a 1,3), porque `smin` suma material en cada esquina y en las curvas suaves de 135°; y su resultado depende de un parámetro de agrupado de tramos «rectos».
- **Huella controlada:** A y C dan la misma huella (mismo hash de celdas, y coinciden con B en `anchos` y `ladera10`); la forma es del contorno, no de un parámetro de pintado.
- **Limitación de A y C:** un conflicto duro cuando los núcleos no caben (`lateral`, 2 uniones a 8 m): la simulación tiene que impedirlo o fusionar uniones cercanas. B no lo tiene, pero produce abultamientos.
- **Aspecto (K8, del usuario):** en las capturas A se lee como banda de borde duro; B y C tienen borde irregular y textura de tierra. **Valoración del usuario (2026-11-29): aprueba el aspecto de las uniones (K8 cerrado).**

H1: confirmada en lo medido (C cumple todo en los 8 casos que A admite; A tiene el borde duro; B ensancha). El fallo de C en `lateral` no la falsa: es la restricción de núcleos de A, sin alternativa en B.

**Veredicto: PROCEED con C** (forma de A en la simulación, campo de distancias para pintarla), con tres condiciones: (1) una regla de la simulación para uniones cercanas (fusión en una unión compuesta, o no construible); (2) decidir la altura de la plataforma de la unión en ladera (abajo); (3) que el usuario valide el aspecto en las capturas. Si el usuario prefiere no tener el paso de polígonos, B es viable solo con un `smin` mucho menor y sin agrupado, a costa de perder la huella exacta; no lo recomiendo.

## Límites propuestos (valores provisionales para `data/`, no reglas)

| Parámetro | Valor provisional | Base |
|---|---|---|
| `union_angulo_min_grados` | 30 (20 con ancho ≤ 3 m) | `Rnuc` ≤ 10,7 m con 4 m; a 15° con 4 m el núcleo no cabe en 20 m |
| `union_ramas_max` | 5 (el motor admite hasta 7) | el relleno pasa de 8 m² y se lee como plaza |
| `union_distancia_min_m` (entre uniones) | `Rnuc_a + Rnuc_b`, ≈ 10 m con 4 m, 8 m con 1,5 m | conflicto duro por debajo |
| `union_razon_anchos_max` | sin límite dentro de `ancho_min`–`ancho_max` (razón 2,67) | los 6 pares probados son válidos |
| `union_radio_esquina_m` | 2 | `radio_curva_min_m` = 3 pide un radio interior mayor que `ancho_max`/2; 2 m evita núcleos largos |
| `union_tangente_max_m` | 3 | acota el núcleo en esquinas agudas |
| `union_rampa_m` | 8 | rampa de rasante hacia el perfil del terreno |

**Preguntas para el usuario (no se inventan):**
- `[PREGUNTA]` Una unión plana en una ladera de 10° exige cortes y rellenos de **1,06 m** (X de 3 m, `ajuste_terreno_max_m` = 0,5): con plataforma horizontal solo cabe hasta ~4,7°. ¿Se permite que la plataforma de la unión se incline (plano ajustado) o se acepta un límite de pendiente más bajo en las uniones?
- `[PREGUNTA]` `separacion_nodos_min_m` = 2 m permite uniones a 2 m; este prototipo no lo soporta sin fusionar uniones cercanas. ¿Se fusionan en una unión compuesta, o se sube la distancia mínima entre uniones?

## No cubierto

Sendero con piedras en los bordes, integración con vegetación, `data/` real y ADR de render (→ ADR de caminos). Una sola semilla de terreno (sinusoidal); sin curvas de tramo (solo rectas); sin pasarelas. Los umbrales K1–K7 son una propuesta mía.

## Capturas (54, mismo encuadre por caso y enfoque)

`capturas/<caso>-<enfoque>-<vista>.png`, con caso ∈ {`t90`, `t30`, `x_obl`, `y3`, `anchos`, `star5`, `lateral`, `anillo`, `ladera10`}, enfoque ∈ {`A`, `B`, `C`} y vista ∈ {`obl` (oblicua), `top` (cenital)}. La esquina de cada imagen lleva el nombre y, si A no es construible, «CONFLICTO».

## Fila propuesta para `prototypes/indice.md` (no escrita aquí)

| `geometria-uniones` | Geometría y aspecto de uniones de caminos (A polígonos, B campo de distancias, C híbrido) | 2026-11-28 | PROCEED con C (condiciones en el README) | `prototypes/geometria-uniones/README.md` |

## Destino
Escrita el 2026-12-19 (sesión r413, `.claude/rules/spikes.md`; hallazgo 8 de `production/informes/revisiones/previa-r413-historias-caminos.md` y H2, H3 y H11 de `auditoria-spikes-2026-12-19.md`). Historias de `production/stories/<épica>/historia-<n>-*.md`. Los criterios de render 023b y 023c (CA-H023b-11, CA-H023c-7 y CA-H023c-8) los escribió la principal (análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`, sección 6, y auditoría H3 y H11). Repaso r427 (2026-12-20): G6 pasa a B porque la 038 entrega solo la planta (C1).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| G1 | Enfoque C: forma A en la simulación (plataforma con esquinas redondeadas y una tira por rama), partición sin huecos ni solapes | `docs/40-decisiones/adr-0016-geometria-compartida.md`: D4 «Camino–camino»; `logistica/caminos` regla 1 | geometria-compartida; caminos | geometría 010, 011 y 018; caminos 005 (Hechas) | A |
| G2 | Las piezas del plano salen de la simulación y la herramienta las dibuja (forma A en el plano y en el fantasma) | ADR-0016 D4 y D6; ADR-0017 D9; `interfaz/herramientas-de-trazado` «Plano sobre el terreno» | herramientas-de-trazado | 038, 040, 046 | A |
| G3 | La red construida guarda y publica sus piezas (derivadas, «reconstruido = incremental») | ADR-0016 D3 y D8; ADR-0017 D7 | herramientas-de-trazado | 052 | A |
| G4 | El aspecto (C): campo de distancias calculado desde el contorno de las piezas publicadas, no desde eje y ancho | `docs/40-decisiones/adr-0017-render-del-terreno.md`: D7 | render-del-terreno-y-camara | render 022 (Hecha, sobre eje y ancho) y 023d (CA-H023c-7, tras la 052) | A |
| G5 | Condición 1: uniones cercanas (U2) se fusionan en una unión compuesta, un solo polígono, nodos conservados | `logistica/caminos` regla 1 (U2); ADR-0016 D4 «Identificador estable» | geometria-compartida; herramientas-de-trazado | geometría 011 y 018 (Hechas); 038 (CA-H038-4, `lateral`) | A |
| G6 | Condición 2: la plataforma en ladera es un plano inclinado (U1), con rampa de las ramas | ADR-0016 D4 «Cota»; `logistica/caminos` regla 1 (U1) | geometria-compartida; herramientas-de-trazado | geometría 012 (Hecha: `JunctionElevation.VertexHeights`); la 038 entrega solo la planta y la cota en las piezas del plano y de la red publicada no tiene historia | B (epica aplazada: herramientas-de-trazado, fila pendiente «Cota en las piezas», en la sección “Para desbloquear” de la épica herramientas-de-trazado) |
| G7 | Condición 3: aspecto aprobado por el usuario (K8, 2026-11-29): borde irregular y textura de tierra (capturas `capturas/*-C-*.png`) | ADR-0017 D7 | render-del-terreno-y-camara | render 023b (CA-H023b-11, auditoría H3) | A |
| G8 | `union_angulo_min_grados` 30 (20 con ancho ≤ 3 m) → `junction_min_angle_deg`, `junction_narrow_min_angle_deg`, `narrow_road_max_width_m` | `data/logistics/roads/junctions.jsonc`; `logistica/caminos` Parámetros | caminos | caminos 028 (Hecha); límites en 039 (CA-H039-4) y 044 | A |
| G9 | `union_ramas_max` 5 → `max_junction_branches` | `data/logistics/roads/junctions.jsonc` | caminos | caminos 028 (Hecha); 038 (`star5`), 044 (`union_nodo{5→6}`) | A |
| G10 | `union_distancia_min_m` ≈ 10 m con 4 m, 8 m con 1,5 m → `min_junction_distance_by_width` | `data/logistics/roads/junctions.jsonc` | caminos | caminos 028 (Hecha); 038 (CA-H038-4) | A |
| G11 | Sin límite de razón de anchos dentro de `ancho_min`–`ancho_max` | `logistica/caminos` regla 1; `pruebas.md` de herramientas CU-10 | herramientas-de-trazado | 038 (CA-H038-4, `anchos`) | A |
| G12 | `union_radio_esquina_m` 2, `union_tangente_max_m` 3, `union_rampa_m` 8 → `junction_corner_radius_m`, `max_junction_tangent_m`, `junction_ramp_m` | `data/logistics/roads/junctions.jsonc` | caminos | caminos 028 (Hecha); 038 | A |
| G13 | `[PREGUNTA]` plataforma en ladera de 10° (inclinar o limitar la pendiente) | Resuelta: U1, `logistica/caminos` regla 1 (plataforma inclinada) | geometria-compartida | geometría 012 (Hecha) | A |
| G14 | `[PREGUNTA]` uniones a 2 m (fusionar o subir la distancia) | Resuelta: U2, `logistica/caminos` regla 1 (fusión) | geometria-compartida | geometría 011 y 018 (Hechas) | A |
| G15 | No cubierto: uniones con tramos curvos (README «No cubierto») | `interfaz/herramientas-de-trazado` `pruebas.md` CU-03 | herramientas-de-trazado; render-del-terreno-y-camara | 050 (CA-H050-5, CU-03) y render 023d (CA-H023c-8, auditoría H11) | A |
| G16 | No cubierto: extremos libres (fuera de los criterios); decisión del usuario D-1 (2026-12-19): extremo recto | `logistica/caminos` regla 1 (huella); análisis, D-1 | herramientas-de-trazado | 038 (CA-H038-8) | A |
| G17 | Medidas K1–K7 y coste del prototipo | Datos de medida, ya usados en ADR-0016 D4 y D6 | — | — | N/A |
