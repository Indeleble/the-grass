---
titulo: Estado del arte — simulación de agua superficial a gran escala en tiempo real
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md]
origen: investigación bibliográfica sin medidas (sesión inv-agua), tras el cuarto spike del agua
---

# Estado del arte: agua superficial a gran escala en tiempo real

## Propósito y alcance
Es una revisión bibliográfica, sin medidas propias. Sirve para elegir el quinto y el sexto spike del agua. **No decide nada:** propone candidatas con hipótesis que se pueden refutar.

Toda cifra de coste de este documento que no venga de los cuatro spikes es una **ESTIMACIÓN** hecha con los rendimientos que ya se han medido. Va marcada como tal.

## Premisas con las que se evalúa cada familia
Son decisiones vigentes del usuario o de especificaciones aprobadas, y no se reabren aquí:
- El agua es 2D en todo el mapa de 4 km, sin zonas declaradas por el jugador ni red de entidades. Celda de 2 m, que es la del terreno (tercer spike).
- Da el mismo resultado a cualquier velocidad (`partida/tiempo`, regla 10). Se busca 10x con la mediana; en los pasos que no caben se pierde tiempo real (S1, S7).
- Es determinista y tiene balance exacto: enteros de 0,1 L o un equivalente con cierre exacto (TR-agua-007).
- Corre en GPU con compute de Godot 4.7 sobre Vulkan (G, en el `RenderingDevice` principal, R = 3), con 4 ms de GPU por fotograma, o en CPU C# (250 ms por segundo real con 16 hilos).
- Fidelidad: IoU ≥ 0,9 y error del pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma. La tormenta se mide frente a la 2D de 2 m (S2).
- **Requisito nuevo:** los edificios son obstáculos que cambian durante la partida. Hidrología, regla 15, ya trata así los muros y las paredes de roca: celdas estancas con la cota de su coronación, que se aplican al empezar el paso siguiente.

## El cuello de botella medido, en una cuenta
Con la forma inercial local explícita, el paso estable es Δt ≤ α·Δx/√(g·h_max), con α ≈ 0,7 ([Bates et al. 2010, resumen en Fathom](https://www.fathom.global/academic-papers/a-simple-inertial-formulation-of-the-shallow-water-equations-for-efficient-two-dimensional-flood-inundation-modelling/); [Wflow.jl, local inertial](https://deltares.github.io/Wflow.jl/dev/model_docs/routing/local-inertial.html)). Con celda de 2 m:

| h_max | √(g·h) | Δt | Subpasos por paso de 60 s |
|---|---|---|---|
| 0,1 m | 0,99 m/s | 1,41 s | 43 |
| 0,3 m | 1,72 | 0,82 | 74 |
| 1,0 m | 3,13 | 0,45 | 134 |
| 1,5 m (pico medido: 166 subpasos) | 3,84 | 0,36 | 166 |
| 4,5 m (tormenta medida: 260–290) | 6,64 | 0,21 | 285 |

El rendimiento medido de G en la tormenta es de unos 1045 M celdas·subpaso en 217 ms, es decir, **~5 G celdas·subpaso/s**. Con eso, la tormenta (4 M celdas casi todas activas) solo cabe así:

| Objetivo | Presupuesto por paso | Celdas·subpaso que caben | Con 4 M celdas activas | Δt necesario a 2 m |
|---|---|---|---|---|
| 10x | 4 ms | ~20 M | ≤ 5 subpasos | **≥ 12 s** |
| 1x | 40 ms | ~200 M | ≤ 50 subpasos | ≥ 1,2 s (h_max ≲ 0,13 m) |

**Conclusión de la cuenta (ESTIMACIÓN):** a 2 m y con un esquema explícito, la tormenta del 100 % de escorrentía no llega a 10x con ninguna mejora del CFL, porque haría falta h_max ≈ 1,5 mm. Solo hay tres palancas, y se pueden combinar:
1. **Menos incógnitas activas:** celda de cálculo más gruesa sin perder el relieve de 2 m (subrejilla).
2. **Sacar del CFL el agua profunda y quieta:** las charcas y los lagos se tratan como embalses de nivel horizontal.
3. **Un paso no limitado por la onda de gravedad:** esquema semiimplícito o implícito, que paga una resolución de un sistema lineal por paso.

En el cauce, G ya da ~10x (3,1–4,1 ms). Ahí el objetivo es ganar margen para la GPU mínima, no cambiar de régimen.

## Familias revisadas

### 1. Forma inercial local explícita (Bates 2010; de Almeida 2012): lo que ya tenemos
- Desprecia la aceleración convectiva y calcula el caudal por cara con la ecuación de momento. El paso escala con Δx (no con Δx², como en los modelos difusivos explícitos), y eso le da entre 1 y 3 órdenes de magnitud sobre los modelos de almacenamiento difusivos ([Fathom](https://www.fathom.global/academic-papers/a-simple-inertial-formulation-of-the-shallow-water-equations-for-efficient-two-dimensional-flood-inundation-modelling/); [EGU2010-5018](https://meetingorganizer.copernicus.org/EGU2010/EGU2010-5018.pdf)).
- Con poca fricción tiene inestabilidades en damero. de Almeida et al. 2012 propone esquemas con difusión numérica controlada para corregirlas ([WRR 2012](https://eprints.soton.ac.uk/356385/2/WRR_2012.pdf); [Bristol, estructura de LISFLOOD-FP](https://bristol.ac.uk/geography/research/hydrology/models/lisflood/structure)).
- Tanaka y Yoshioka (2017) muestran que el límite real del esquema semiimplícito habitual es menos estricto que el CFL estándar y proponen una variante totalmente implícita más estable ([JASSE 2017](https://www.jstage.jst.go.jp/article/jasse/4/2/4_162/_article)).
- LISFLOOD-FP 8.0 añade solucionadores FV1 y DG2 en GPU, entre 2,5 y 4 veces más rápidos que 16 núcleos de CPU en rejillas de más de 1 M celdas. DG2 en rejilla gruesa compite con FV1 y ACC en rejillas 2 a 4 veces más finas. El canal de subrejilla solo se acopla con ACC, la forma inercial ([Shaw et al. 2021, GMD](https://gmd.copernicus.org/articles/14/3577/2021/gmd-14-3577-2021.html)).
- **En nuestro caso:** es G. Ya se exprimió el núcleo fusionado. Lo que falta es atacar h_max y la cuenta de celdas, no el núcleo.

### 2. Semiimplícita e implícita de aguas someras (Casulli; θ-método; ADI)
- **Semiimplícita (Casulli; Casulli y Stelling):** implícita en la cota de la superficie (continuidad y gradiente de presión), explícita en la advección. El paso no lo limita la onda de gravedad ni la fricción, solo la advección, que la forma inercial local desprecia. Cada paso resuelve un sistema de 5 puntos, simétrico y definido positivo, sobre la cota η. Trata el mojado y secado sin umbral de profundidad y sin láminas negativas ([Casulli, UniTN](https://iris.unitn.it/retrieve/e3835199-e6ae-72ef-e053-3705fe0ad821/Casulli_Submitted1.pdf); [preprint de Hamburgo](https://preprint.math.uni-hamburg.de/public/papers/hbam/hbam2016-10.pdf)).
- **Riesgo documentado:** en pendientes suaves, el mojado y secado de Casulli a veces exige pasos muy pequeños. Stelling (2022) lo arregla con un predictor semiimplícito no conservativo y un corrector conservativo sin restricción de paso ([TU Delft, Stelling](https://repository.tudelft.nl/file/File_d9e006d0-cfc8-42a9-b117-329805225fe1)). **Nuestro valle tiene una pendiente de 0,0008:** es justo el caso de riesgo.
- **ADI (Leendertse; Kass y Miller 1990):** parte el paso en direcciones y cada fila o columna es un sistema tridiagonal con solución directa, sin iteraciones ([Kass y Miller, SIGGRAPH '90](https://history.siggraph.org/?p=122046); [PDF](https://ohiostate.pressbooks.pub/app/uploads/sites/45/2017/09/kass-miller.pdf)). Kass y Miller linealizan la ecuación de ondas y no tratan el mojado y secado con conservación: es una técnica de animación. Lo que interesa es la idea del sistema tridiagonal directo, que tiene coste fijo y es determinista.
- **Coste de resolver el sistema en GPU:** en el multimalla geométrico mandan los niveles gruesos, que no llenan la GPU. Arrancar en caliente con un ciclo V suavizado es el punto práctico ([multimalla en CPU–GPU](https://arxiv.org/pdf/1208.4247); [ciclo V con arranque en caliente](https://arxiv.org/pdf/2607.10983)). No se encontró ningún multimalla en compute de Vulkan para juegos.
- **ESTIMACIÓN para 4 M incógnitas en la RTX 4070 Laptop:**
  - Un ciclo V es ~0,75 GB de tráfico, unos 3 ms con 256 GB/s.
  - Con 3 a 5 ciclos por paso (no linealidad de la fricción y del mojado), salen 10–15 ms por resolución.
  - Con Δt = 60 s (una resolución por paso) la tormenta quedaría en **~3x**; con Δt = 12 s, en ~0,5–0,8x.
  - Cada ciclo V son decenas de despachos, y G ya está limitada por los despachos (tercer spike, hallazgo 2).
  - Con subrejilla de 8 m (250 000 incógnitas), la resolución bajaría a menos de 1 ms (ESTIMACIÓN).
- **Determinismo y balance:** se pueden mantener.
  - El solucionador da η en float con un **número fijo de iteraciones** y reducciones en árbol de orden fijo.
  - De η salen los caudales por cara, que **se cuantizan a unidades enteras** y se aplican en forma de flujo conservativo, con el tope de 1/4 del donante, como ahora.
  - El balance queda exacto sea cual sea la precisión del solucionador. La suma en coma fija como garantía de reproducibilidad en GPU tiene precedente ([HTMPC](https://arxiv.org/pdf/2406.15236)).

### 3. Onda difusiva (cero inercia), explícita e implícita
- Explícita: el paso cae con Δx² ([Fathom](https://www.fathom.global/academic-papers/a-simple-inertial-formulation-of-the-shallow-water-equations-for-efficient-two-dimensional-flood-inundation-modelling/)). Implícita: necesita Newton–Krylov con multimalla ([ParFlow, GMD 2020](https://gmd.copernicus.org/articles/13/1373/2020/); [solucionadores implícitos acoplados](https://collaborate.princeton.edu/en/publications/improved-numerical-solvers-for-implicit-coupling-of-subsurface-an/)). ParFlow usa la onda cinemática en la superficie. SERGHEI recuerda que los esquemas explícitos se paralelizan mejor ([SERGHEI-SWE, GMD 2023](https://gmd.copernicus.org/articles/16/977/2023/)).
- El segundo spike ya probó una implícita difusiva básica. Era más cara que la explícita, perdía un 2,5 % de agua y no valía en la tormenta. Un solucionador serio corregiría la conservación con el truco del flujo cuantizado, pero el coste del sistema no lineal no cambia, y pierde la inercia sin ganar nada sobre la semiimplícita inercial de la familia 2.

### 4. Autómatas celulares de agua (CADDIES, WCA2D)
- WCA2D reparte el agua con reglas de transición ponderadas, sin las ecuaciones completas. Es casi difusivo, sin inercia ni conservación del momento, con paso adaptativo dentro de un paso de actualización mayor. Fue hasta 8 veces más rápido que un modelo comercial en un caso real. caflood corre en CPU y en GPU (OpenCL), con licencia MIT ([Guidolin et al. 2016](https://ore.exeter.ac.uk/repository/handle/10871/22670); [CADDIES](https://www.exeter.ac.uk/research/centres/cws/resources/caddies/)).
- **En nuestro caso:** su paso también lo limita el estado local (velocidad y desnivel). No elimina la dependencia de la lámina más profunda: su ganancia es de constante, no de régimen. Su fidelidad sin inercia es peor que la de la 2D inercial, que ya cumple el hidrograma.

### 5. Tuberías virtuales (O'Brien y Hodgins 1995; Mei et al. 2007)
- Cada celda tiene cuatro tuberías hacia sus vecinas. El caudal se acelera con la diferencia de cota y se escala para que una celda no ceda más agua de la que tiene. Es el estándar de la erosión en GPU ([Mei et al. 2007](https://core.ac.uk/download/52631892.pdf); [Štava et al. 2008](https://www.cs.purdue.edu/cgvlab/www/resources/papers/Stava-2008-Interactive_Terrain_Modeling_Using_Hydraulic_Erosion.pdf); [Vanek et al. 2011, teselas adaptativas](https://www.cs.purdue.edu/homes/bbenes/papers/Vanek11CaG.pdf)).
- **En nuestro caso:** es, en la práctica, la forma inercial local sin fricción de Manning, con el mismo límite explícito Δt ~ Δx/√(gh). La «relajación» (el escalado del caudal saliente) garantiza que no haya láminas negativas, no un paso mayor. Con pasos grandes, el agua oscila o se amortigua de forma artificial. **No aporta nada sobre G**, que ya tiene el tope de 1/4 del donante.

### 6. Columnas de altura y Kass–Miller (animación)
- Ecuación de ondas sobre un campo de alturas con ADI implícito: estable con cualquier paso y barata, pero linealizada y no conservativa con mojado y secado ([Kass y Miller](https://history.siggraph.org/?p=122046)).
- Chentanez y Müller (2010) usan aguas someras en GPU con partículas para lo que el campo de alturas no representa. Otros trabajos dicen que sus tuberías virtuales admiten un paso «considerablemente mayor» en escenas pequeñas ([Chentanez y Müller 2010](https://matthias-research.github.io/pages/publications/hfFluid.pdf); [Eurographics](https://diglib.eg.org/items/d0320015-4b07-416b-8f41-047485c9f7f3)).
- **En nuestro caso:** sirve para el render (olas y estelas encima del estado de la simulación), no para el balance exacto ni para la hidrología.

### 7. Embalses de nivel horizontal detectados automáticamente (agregación hidrostática)
- **Idea:** el agua profunda y quieta (charcas, lagos, el vaso de un embalse) fija h_max y el número de subpasos de todo el mapa (cuarto spike, hallazgo 6), pero su superficie es plana y no hace nada. Si un conjunto conexo de celdas con superficie casi horizontal y caudales casi nulos se trata como **un solo nodo** con su curva volumen–cota (de las cotas de 2 m ordenadas), ese nodo:
  - sale del CFL;
  - intercambia caudal con sus vecinas por las caras de su borde;
  - reparte su volumen entero entre las celdas por cota (como el refinado de M, con el resto a las celdas más bajas).
- **Precedentes:**
  - El tránsito de embalse de nivel («level pool») de la hidrología clásica.
  - CaMa-Flood trata cada unidad como un almacenamiento con un perfil de subrejilla que da la profundidad y la extensión a partir del volumen; el flujo entre unidades lo mueve la diferencia de cota. Tiene versión en GPU ([CaMa-Flood-GPU, GMD 2026](https://gmd.copernicus.org/articles/19/5623/2026/)).
  - La jerarquía de depresiones de Fill–Spill–Merge llena, desborda y fusiona depresiones. Procesó un conjunto de unas 4 M celdas en 8,7 s, frente a 33 h de FlowFill ([Barnes et al. 2021](https://esurf.copernicus.org/articles/9/105/2021/)). Da la estructura de datos para encontrar los vasos y su curva, y además sirve para el asentamiento (tercer spike, §5).
- **En nuestro caso:**
  - Es automática (por estado, no por declaración del jugador), así que respeta «sin zonas declaradas».
  - Los edificios y la terraformación invalidan solo los nodos que tocan.
  - **ESTIMACIÓN de ganancia:** si en pico la h_max de 1,5 m está en depresiones quietas y el cauce que corre tiene ~1 m, los subpasos bajan de 166 a ~134 (×1,24). Si la tormenta (260–290 subpasos por charcas de ~4,5 m) queda limitada por vaguadas de ~0,3 m, bajan a ~74 (×3,8), y además las celdas de las charcas salen del trabajo. Ninguna de las dos cifras está medida: hay que saber **dónde** está la h_max que fija el CFL.
  - No basta sola para 10x en la tormenta (ver la cuenta), pero sí podría acercar 1x.
- **Riesgos:**
  - Las transiciones (un nodo que se rompe cuando entra una avenida) necesitan histéresis.
  - Se pierde el oleaje interno del lago, que es invisible para el juego.
  - Hay que asegurar que el mismo estado dé los mismos nodos: identificador por la celda de menor índice y detección en un orden fijo.

### 8. Almacenamiento de microdepresiones por celda (subrejilla) y la tormenta a celda gruesa
- **Subrejilla de Casulli, Volp y Stelling (3Di):**
  - Dos rejillas: la cota y el caudal se calculan en una rejilla gruesa, y el volumen y la conductividad salen de tablas precalculadas sobre el modelo de elevación fino.
  - La relación cota–volumen deja de ser lineal al mojarse y secarse ([3Di, método de subrejilla](https://docs.3di.lizard.net/h_subgrid.html)).
  - Volp et al. lo llevan a volúmenes finitos con correcciones de advección y fricción ([tesis de Volp](https://www.vliz.be/imisdocs/publications/ocrd/300563.pdf); [EGU2011](https://meetingorganizer.copernicus.org/EGU2011/EGU2011-6027.pdf)).
  - Se informa de una precisión parecida a la de las aguas someras estándar por ~5 % del coste ([Sehili et al.](https://par.nsf.gov/servlets/purl/10187154)).
  - 3Di lo combina con un árbol cuaternario y con integración semiimplícita ([DSD 2014](https://www.dsd.gov.hk/rdforum/2014/abstract/Paper%20(A5-3).pdf); [Stelling](https://repository.tudelft.nl/record/uuid:f016c872-1e4c-48da-889d-b84991e5d6c3)).
  - Hay extensiones recientes a segundo orden y a mallas no estructuradas ([arXiv 2601.01895](https://arxiv.org/html/2601.01895v1)).
- **Microtopografía (ORNL):** el almacenamiento y el flujo de la onda difusiva se modifican con un parámetro de profundidad de depresión, que mejora los hidrogramas y el agua total a escala gruesa ([Jan et al. 2018, WRR](https://www.osti.gov/biblio/1469269)). El inicio de la escorrentía con las depresiones aún sin llenar funciona mejor que el «primero se llena, luego escurre» ([UCLouvain](https://research.dial.uclouvain.be/handle/2078.5/251545)). Hay una revisión de las alternativas: rejilla fina interna, curvas de almacenamiento y desagüe, y Manning efectivo ([Frontiers in Water 2024](https://www.frontiersin.org/journals/water/articles/10.3389/frwa.2024.1520913/pdf)).
- **Por qué falló la 8 m del tercer spike y por qué esto es distinto:** la 8 m «agregada» usaba la cota media del bloque. Con ella, un cauce de 1,5 celdas de 2 m desaparece en la media (IoU del hidrograma 0,847), y en la tormenta la media crea charcos de 8 m que el relieve no tiene. La subrejilla calcula a 8 m:
  - el **volumen**, con la hipsometría de las 16 celdas de 2 m;
  - la **conductividad** de cada cara, con el perfil de 2 m de la cara;
  - la **extensión mojada**, que se reconstruye a 2 m desde η, plana dentro de la celda.
- **ESTIMACIÓN de coste:**
  - 8 m son 250 000 celdas (16 veces menos) y un Δt cuatro veces mayor con el mismo h, es decir, ~64 veces menos trabajo que a 2 m.
  - G a 8 m midió 1,8 ms en la tormenta (22x); con las búsquedas en tablas, 2–4 ms, que sigue siendo **≥ 10x**.
  - Las tablas: 16 cotas ordenadas por celda y un perfil por cara, unos 30–60 MB a 4 km.
- **Edificios:** un edificio sube o bloquea celdas de 2 m, y solo se recalculan las tablas de las celdas y caras gruesas que toca (decenas de entradas). También se puede usar la porosidad, que trata los obstáculos menores que la celda como una fracción de área y de cara libre ([Ferrari et al. 2019](https://research.unipd.it/bitstream/11577/3288480/1/Ferrari_etal_2019_AWR_AcceptedManuscript_Flood%20inundation%20modelling%20in%20urbanized%20areas.pdf); [porosidad anisótropa, Özgen et al.](https://www.osti.gov/pages/servlets/purl/1482512)). Un modelo poroso fue 143 veces más rápido que otro que resolvía los edificios ([Frontiers 2021](https://www.frontiersin.org/articles/10.3389/feart.2021.687311/pdf)).
- **Riesgo principal:** un cauce estrecho que cruza las celdas gruesas en diagonal (meandros) puede perder la conexión entre caras. Es el punto débil conocido de las subrejillas; 3Di lo trata con elementos 1D o con obstáculos de cara.
- **Choque con las premisas:** la premisa dice «agua 2D a 2 m». Aquí el relieve y la extensión son de 2 m y el estado (η y caudal) es de 8 m. → Decisión del usuario.

### 9. Rejillas adaptativas y por bloques en GPU
- Hay AMR por bloques en GPU con el esquema de Kurganov–Petrova ([SINTEF](https://www.sintef.no/en/publications/publication/1144575)), árbol de refinamiento para tsunamis en GPU ([TRITON-G, NHESS 2018](https://nhess.copernicus.org/articles/18/2561/2018/)) y adaptación por ondículas, entre 1,3 y 30 veces más rápida que la uniforme en GPU ([Chowdhury et al.](https://eprints.whiterose.ac.uk/205706/1/jh0251210.pdf)). TRITON (inundación, multi-GPU) es explícito y uniforme ([OSTI](https://www.osti.gov/pages/biblio/1783054-triton-multi-gpu-open-source-hydrodynamic-flood-model)).
- **En nuestro caso:** M (8/2 m, CPU) ya lo midió. Conserva y es fiel, pero el agua del pico está en láminas, finas por definición, y el paso sigue siendo global. La AMR por sí sola no ataca ni el CFL ni la tormenta (la estimación de GM daba ~0,5x). La subrejilla (familia 8) consigue lo que buscaba M, pero con todas las celdas gruesas y sin perder el relieve.

### 10. Lo que usan los juegos y los motores
| Juego o motor | Qué se sabe | Fuente | Lección para nosotros |
|---|---|---|---|
| Timberborn | Lámina sobre el terreno por casilla; pasó de un sistema «2,5D» a agua 3D en la actualización 6 (octubre de 2024). La simulación corre a 0,5x; los jugadores ven oleadas en las fuentes. El algoritmo no se ha publicado | [Mechanistry](https://mechanistry.com/press/wonders-of-water-timberborn-update-6-adds-3d-water-physics-new-skyward-engineering-and-official-mod-support); [wiki](https://timberborn.wiki.gg/wiki/Water/Flowing); [Steam](https://steamcommunity.com/app/1062090/discussions/0/4146194159905031302) | Mapas mucho menores y casillas grandes: no es comparable en escala |
| From Dust (2011) | Simulación de roca, arena, agua y lava a 30 fps en consolas; el mundo evoluciona aunque no se mire. Charla en la GDC Europe de 2010 (detalles tras inicio de sesión) | [GDC Vault](https://gdcvault.com/play/1013667/Creating-a-High-Performance-Simulation); [SIGGRAPH 2011](https://history.siggraph.org/learning/developing-the-interactive-dynamic-natural-world-of-from-dust-by-bel-and-vimont/); [Engadget](https://www.engadget.com/2010-08-17-how-project-dusts-world-building-world-was-built.html) | Sin detalles públicos encontrados |
| Cities: Skylines (1 y 2) | Agua dinámica sobre un campo de alturas; según los jugadores, olas exageradas y agua que «no baja». No hay documentación técnica | [Paradox AMA](https://forum.paradoxplaza.com/forum/threads/co-developer-ama.841960/post-19004905); [tesis sobre campos de alturas](https://core.ac.uk/download/250167159.pdf); [Steam](https://steamcommunity.com/app/949230/discussions/0/3877095833474898855) | Sin datos útiles |
| Tropico, Banished | No se encontraron fuentes sobre una simulación de agua dinámica | — | — |
| Unreal (Niagara Fluids) | Simulador de aguas someras en campo de alturas para charcas y estelas; FLIP para líquidos | [Epic](https://dev.epicgames.com/documentation/en-us/unreal-engine/fluid-simulation-in-unreal-engine---overview) | Escala local, no de mapa |
| Fluid Flux (UE) | Aguas someras 2D en campo de alturas con lectura asíncrona desde Niagara | [80.lv](https://80.lv/articles/fluid-flux-a-cool-water-simulation-system-for-unreal-engine/) | La misma pauta de lectura asíncrona que G con R = 3 |
| Still Wakes the Deep (UE5) | Aguas someras 2D en Niagara; lee de vuelta la dirección, la fuerza y la cota en puntos concretos | [Unreal Engine](https://www.unrealengine.com/en-US/spotlights/making-waves-developing-realistic-water-mechanics-for-still-wakes-the-deep-in-ue5) | Ídem |
| Houdini | Shallow Water Solver sobre campos de alturas, por subpasos; picos y celdas que desaparecen con agua rápida | [SideFX](https://www.sidefx.com/docs/houdini/heightfields/shallowintro.html); [problemas](https://www.sidefx.com/docs/houdini/heightfields/shallowtrouble.html) | Uso fuera de línea; mismo límite explícito |

**Lectura:** no se encontró ningún juego documentado con agua 2D sobre 16 M m² a 2 m, con balance exacto y 10x. Lo que se sabe de los juegos es local (Unreal) o de mapas mucho menores (Timberborn). La bibliografía útil es la de hidrología computacional (familias 2, 7 y 8).

### 11. Determinismo y enteros (transversal)
- El determinismo en coma flotante entre máquinas es frágil ([Gaffer On Games](https://gafferongames.com/post/floating_point_determinism)). La suma en coma fija da reproducibilidad exacta en GPU si la arquitectura no cambia ([HTMPC](https://arxiv.org/pdf/2406.15236)). Las comprobaciones con hash en puntos fijos son la práctica habitual ([Box3D](https://raw.githubusercontent.com/Suvitruf/box3d-unity/dev/Documentation~/determinism-testing.md)).
- **Pauta común a todas las candidatas:** el cálculo interno puede ser float (η, solucionador, tablas). Lo que se **aplica** al estado es un flujo entero por cara, con tope por donante y en orden fijo. Así el balance es exacto con cualquier esquema, y el hash depende solo de que el float interno sea reproducible en la misma máquina (ya comprobado con G, salvo la diferencia de `pow` entre GPU y CPU).

## Tabla comparativa
Coste en nuestro caso: 4 km, 2 m de relieve, RTX 4070 Laptop. «Medido» viene de los spikes; lo demás es ESTIMACIÓN.

| Familia | Qué limita el paso | Coste esperado (cauce / tormenta) | Determinismo y enteros | Fidelidad en cauce / tormenta | Complejidad | Riesgo |
|---|---|---|---|---|---|---|
| 1. Inercial local explícita (G) | CFL con h_max global | Medido: ~10x / 0,22–0,9x | Medido: exacto, hash estable | Cumple / cumple frente a 2 m | Hecha | Pico en el límite; GPU mínima por debajo de 10x |
| 2a. Semiimplícita (Casulli, η implícito), 2 m | Advección o precisión; mojado y secado en pendiente suave | Est.: 10–15 ms por resolución; tormenta ~3x con Δt = 60 s, ~0,5–0,8x con 12 s | Sí con iteraciones fijas y flujo cuantizado | Cauce: frente amortiguado con Δt grande. Tormenta: no medido | Alta (solucionador, multimalla en compute, despachos) | Alto: coste de los despachos, Stelling 2022 en pendiente suave |
| 2b. ADI tridiagonal (Leendertse, Kass–Miller) | Precisión (efecto ADI con Courant alto) | Est.: 2 barridos tridiagonales por paso, coste fijo | Sí (solución directa) | Riesgo con geometría escalonada | Media | Medio-alto |
| 3. Onda difusiva implícita | Newton, no linealidad | Medido (solver básico): peor que la explícita | Posible con flujo cuantizado | Medido: −10 % en meseta; pierde inercia | Alta | Alto; ya refutada en S2 |
| 4. Autómata celular (WCA2D) | Paso adaptativo local | ~ como la explícita, con otra constante | Fácil | Peor que la inercial (sin momento) | Baja | No ataca el CFL |
| 5. Tuberías virtuales | CFL explícito | ~ G | Fácil | ~ G sin Manning | Baja | Sin ganancia |
| 6. Kass–Miller (animación) | Ninguno (lineal) | Muy bajo | — | No conserva con mojado y secado | Baja | Solo sirve para el render |
| 7. Agregación hidrostática (lagos automáticos) + G | CFL sin el agua quieta | Est.: cauce ×1,0–1,3; tormenta ×2–4 en subpasos, ~1x | Sí (nodos con orden fijo, volumen entero) | Igual que G si la detección es buena | Media (detección, transiciones) | Medio: histéresis, invalidación con edificios |
| 8. Subrejilla a 8 m sobre relieve de 2 m (Casulli, Volp, 3Di) en G | CFL a 8 m | Est.: cauce y tormenta 2–4 ms, ≥ 10x | Sí (volumen entero por celda gruesa) | Por medir; resuelve el defecto del 8 m agregado | Media (tablas, reconstrucción a 2 m) | Medio: cauces diagonales; choca con la premisa de 2 m |
| 8 + 2a. Subrejilla semiimplícita (3Di) | Precisión | Est.: < 1 ms por resolución a 250 000 incógnitas | Sí | Ídem | Alta | Medio-alto |
| 9. AMR por bloques en GPU (GM) | CFL global | Est.: ~0,5x en la tormenta (tercer spike) | Sí | Medido en CPU: cumple | Alta | No ataca el CFL |
| 10. Microdepresiones (parámetro de almacenamiento) | — (es un término, no un método) | Despreciable | Sí | Mejora el volumen retenido a celda gruesa | Baja | Calibración |

## Candidatas para el quinto y el sexto spike (propuesta)

### Antes de construir nada: una medida barata con lo que ya hay
**P0. ¿Dónde está la h_max que fija el CFL?** Con el código y los estados del cuarto spike (pico, primavera, tormenta del 100 %), se registra en cada paso:
- la celda que fija h_max y si su caudal es casi nulo (agua quieta);
- el h_max que resulta si se excluyen las celdas quietas (|q| < ε y |∇η| < ε);
- el histograma de profundidades de las celdas activas.

Coste: horas. Decide si la candidata B tiene recorrido. **Hipótesis:** excluir el agua quieta multiplica Δt por ≥ 2 en la tormenta y por ≥ 1,2 en el pico. Si no pasa, se descarta B.

### Candidata A: subrejilla a 8 m sobre el relieve de 2 m, explícita, en G (la más prometedora)
- **Qué es:** el núcleo de G a 8 m con, por celda gruesa, la tabla cota→volumen de sus 16 celdas de 2 m y, por cara, la tabla cota→área mojada y conductividad. Volumen entero de 0,1 L por celda gruesa. Extensión, lámina y cota publicadas a 2 m por reconstrucción (η plana en la celda, celda de 2 m mojada si z < η). Edificios y terraformación: recalcular las tablas de las celdas gruesas tocadas al empezar el paso.
- **Hipótesis que se pueden refutar:**
  1. La tormenta del 100 % cabe a **≥ 10x con la mediana** con el render (G a 8 m medía 1,8 ms; con las tablas ≤ 4 ms).
  2. El hidrograma frente a la 0,5 m cumple **IoU ≥ 0,9 y pico ≤ 5 %** (la 8 m agregada daba 0,847).
  3. La tormenta frente a la 2D de 2 m cumple IoU ≥ 0,9 y pico ≤ 5 % (S2).
  4. Recalcular las tablas por un edificio (o por 100 en un paso) cuesta < 1 ms.
- **Qué medir:**
  - Coste por paso en estiaje, primavera, pico y tormenta (100, 25 y 5 %, y lluvia repartida en horas, S9) con el render.
  - Fidelidad con el cauce sinuoso y con un meandro en diagonal (caso de riesgo); memoria de las tablas.
  - Balance exacto; hash entre ejecuciones; coste de editar.
  - Una variante a 4 m para ver cómo cambia la fidelidad con el coste.
- **Si falla la 2:** variante con conductividad de cara por el camino de 2 m de menor cota (conexión en diagonal) antes de descartarla.

### Candidata B: agregación hidrostática automática sobre G (2 m, o sobre A)
- **Qué es:**
  - Al empezar cada paso (o cada ventana de activación) se detectan los componentes conexos de celdas con |∇η| < ε, |q| < ε y profundidad > d_min, en orden fijo de celdas.
  - Cada componente pasa a ser un nodo con su curva volumen–cota (cotas ordenadas; también vale la jerarquía de depresiones de Fill–Spill–Merge).
  - El núcleo trata sus caras de borde como caras hacia una celda de cota η_nodo; el nodo sale del CFL y de los despachos.
  - Un nodo se rompe cuando entra o sale un caudal por encima de un umbral, con histéresis de pasos.
- **Hipótesis:**
  1. Subpasos del pico ≤ 140 y de la tormenta ≤ 120 (P0 lo acota).
  2. Fidelidad sin cambios frente a G: IoU ≥ 0,99 y pico ≤ 1 %.
  3. Balance exacto y hash estable con nodos que se forman y se rompen.
  4. Un edificio o un relleno dentro de un nodo solo invalida ese nodo.
- **Qué medir:** subpasos, coste, número de transiciones por paso (oscilación), fidelidad frente a G, coste de detectar en GPU y de invalidar al editar.
- **Riesgo para el diseño:** ver Decisiones pendientes (regla 6, «el agua no es una entidad»).

### Candidata C: semiimplícita inercial (η implícito) con flujo cuantizado, primero en CPU
- **Qué es:** paso θ de Casulli sobre la forma inercial local, con un sistema de 5 puntos en η resuelto por gradiente conjugado con un ciclo V de multimalla geométrica como precondicionador. **Número de iteraciones fijo** (dato). Caudales por cara cuantizados y aplicados con tope por donante. Variante ADI tridiagonal (solución directa) como segunda opción.
- **Hipótesis:**
  1. Con Δt = 10–20 s, la tormenta mantiene IoU ≥ 0,9 y pico ≤ 5 % frente a la explícita de 2 m.
  2. El hidrograma mantiene IoU ≥ 0,9 frente a 0,5 m.
  3. El mojado y secado con pendiente 0,0008 no fuerza a reducir Δt (riesgo de Stelling 2022).
  4. El coste en CPU por paso permite extrapolar ≤ 40 ms en GPU (tormenta ≥ 1x).
- **Qué medir:** Δt máximo con fidelidad, iteraciones necesarias, coste por resolución a 2 m y a 8 m (combinada con A), balance y hash.
- **Por qué es la tercera:** la cuenta dice que a 2 m ni con Δt = 60 s llega a 10x en la tormenta (~3x, ESTIMACIÓN). Su sitio natural es **combinada con A** (3Di), si A choca con el CFL de lagos profundos a 8 m, o si se quiere un Δt mayor para la GPU mínima.

**Orden propuesto:** P0, luego A, luego B (si P0 lo justifica, o sobre A si los lagos limitan a 8 m), y C solo si A no llega.

## Lo que no merece la pena, y por qué
- **Autómatas celulares (WCA2D/CADDIES) y tuberías virtuales:** son la misma clase explícita que G, con el mismo límite Δt ~ Δx/√(gh), y menos fidelidad (sin momento, o sin Manning). Lo que ganan es de constante, y G ya tiene el núcleo fusionado.
- **Onda difusiva implícita:** pierde la inercia, el sistema no lineal (Newton) es caro y ya falló en el segundo spike. Si se quiere un paso implícito, la candidata C es mejor (sistema lineal y simétrico).
- **Kass–Miller y las ondas de animación como método de simulación:** no conservan con mojado y secado. Valen para el render encima del estado.
- **AMR genérica o multirresolución por bloques en GPU (GM):** medida en CPU (M) y estimada en GPU (~0,5x en la tormenta). No ataca el paso global; la subrejilla (A) consigue lo mismo con menos riesgo.
- **Paso local por trozos de 16×16 (L):** ya medido: ×2,4 en la tormenta, y cuesta un 10–12 % más en el cauce. Una granularidad más fina tropieza con el coste de los despachos de G.
- **Godunov completo (FV1, DG2) como sustituto:** más caro por celda y con el mismo CFL. La ventaja de DG2 (rejilla 2–4 veces más gruesa con la misma precisión) es interesante, pero la subrejilla da esa ventaja con un núcleo más simple.
- **FLIP, SPH o 3D:** órdenes de magnitud fuera de presupuesto a esta escala.
- **Red 1D + 2D local:** la excluyó el usuario (sin zonas declaradas ni red de entidades).

## Edificios como obstáculos que cambian en la partida (requisito nuevo)
Valen dos representaciones con cualquier candidata, y las dos se aplican al empezar el paso siguiente, en orden canónico, como la regla 15:
1. **Celdas estancas** (como los muros): la cota de la celda sube a la coronación y se marcan las caras bloqueadas. En G es una máscara por cara o una cota; en A se recalculan las tablas de las celdas gruesas tocadas; en B se invalida el nodo; en C cambian los coeficientes de esas caras (sin matriz explícita, sin coste extra).
2. **Porosidad** (fracción de área y de cara libres): solo hace falta si los edificios son menores que la celda de cálculo (8 m en A) ([Ferrari et al. 2019](https://research.unipd.it/bitstream/11577/3288480/1/Ferrari_etal_2019_AWR_AcceptedManuscript_Flood%20inundation%20modelling%20in%20urbanized%20areas.pdf); [Özgen et al.](https://www.osti.gov/pages/servlets/purl/1482512)). Con la subrejilla, la porosidad sale de las tablas sin un modelo aparte.

**Qué medir en cualquier spike:** el coste de N ediciones por paso y que el hash sea el mismo con las ediciones a cualquier velocidad.

## Decisiones pendientes para el usuario
1. **[PREGUNTA] ¿Se acepta una celda de cálculo de 8 m (o 4 m) con el relieve, la extensión y la lámina publicados a 2 m (subrejilla)?** La premisa actual dice «agua 2D a 2 m». Condiciona la candidata A.
2. **[PREGUNTA] ¿Es compatible la agregación interna de charcas y lagos en nodos de nivel horizontal con la regla 6 («el agua no es una entidad»)?** El nodo sería interno: el estado publicado seguiría siendo por celda, sin identidad, nombre ni avisos. Condiciona la candidata B.
3. **[PREGUNTA] ¿Qué candidatas se llevan al quinto y al sexto spike, y en qué orden?** La propuesta es P0, luego A, luego B, y C solo si A no llega.
4. **[PREGUNTA] Fidelidad de la subrejilla:** ¿se mide con los mismos criterios (hidrograma frente a 0,5 m, tormenta frente a 2 m), y se exige el caso de meandro en diagonal?
5. **[PREGUNTA] Edificios:** ¿celdas estancas como los muros (regla 15) o porosidad? Es un dato para la especificación de edificios y para `/propagate-design-change`, no para esta investigación.

## Preguntas abiertas
Las cinco de la sección anterior.

## Fuentes no verificadas a fondo
La mayor parte de las fuentes se han leído a través de resúmenes y abstracts de los buscadores, no en el texto completo. Antes de construir conviene confirmar en el original:
- las constantes de Bates 2010 (α, la fórmula exacta del paso);
- el criterio de estabilidad de Tanaka y Yoshioka 2017;
- la cifra de ~5 % del coste de la subrejilla;
- el tratamiento de los cauces en diagonal en 3Di.

Los detalles de From Dust (charla con inicio de sesión), Cities: Skylines y Timberborn no están publicados.

## Correcciones posteriores (2026-11-27)
Las cinco correcciones salen de la verificación en los textos originales de `docs/30-investigacion/agua-realismo-y-renuncias.md` (§3). El texto de arriba no se ha cambiado: donde choque con esta sección, manda esta.
1. **α entre 0,2 y 0,7** (Bates, Horritt y Fewtrell 2010, ec. 14; [DOI 10.1016/j.jhydrol.2010.03.027](https://doi.org/10.1016/j.jhydrol.2010.03.027)), no «α ≈ 0,7»: 0,7 es el extremo menos conservador. Las cifras de subpasos calculadas con 0,7 son una cota inferior; con α = 0,35 los subpasos se duplican.
2. **Tanaka y Yoshioka (2017): el límite real del esquema semiimplícito es más estricto que el CFL**, no menos. El original dice que «the CFL condition is an optimistic stability condition». La variante con la fricción totalmente implícita es más estable y cuesta lo mismo, pero solo cambia la fricción: no escapa del CFL de las ondas de gravedad (ganancia esperable entre ×1 y ×4, sin medir a 2 m ni en 2D).
3. **La cifra de «~5 % del coste» de la subrejilla es de Sehili et al. (2014), citado por Kennedy et al. (2019)**; el enlace par.nsf.gov es de Kennedy (Sehili no se ha leído). Se añaden las cifras de Volp, van Prooijen y Stelling (2013) leídas en el original: 0,01–0,02 % del modelo fino en el canal compuesto y «unos pocos por ciento» en la curva en U, con el paso limitado por el CFL de la velocidad si la advección es explícita. Son relaciones fino/grueso de 25 a 3800 y esquemas semiimplícitos de paso largo: no se trasladan a G.
4. **El riesgo de la subrejilla es más amplio que el meandro en diagonal:** según la documentación de 3Di, cualquier elemento más estrecho que la celda que no caiga en una cara (muros, escalones de terraza, edificios dentro de una celda gruesa) deja pasar el agua (*channel leaking*). Se arregla con refinado cuaternario o con obstáculos lineales con cota de coronación.
5. **Enlace de 3Di:** la antigua docs.3di.lizard.net redirige a [docs.ranawaterintelligence.com](https://docs.ranawaterintelligence.com/h_subgrid.html).

**Resultado del quinto spike (P0) sobre la candidata B:** queda **descartada** con este valle (`docs/30-investigacion/spike-agua-optimizacion-tormenta.md`, P0). Excluir el agua quieta del cálculo del paso da ×1,00 en el pico y en la tormenta, porque la lámina máxima que fija el CFL está en agua que corre (0,5–1,5 m/s), no en agua quieta. Pocas celdas fijan el CFL (excluir las 15 más profundas daría ×1,2 en la tormenta): es una pista para un paso local por celda o por zona pequeña, no para B.
