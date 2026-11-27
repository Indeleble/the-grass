---
titulo: Realismo del agua — fenómenos, ejes de ajuste, renuncias y paquetes posibles
sistema: transversal
estado: borrador
fecha: 2026-11-27
relacionados: [docs/30-investigacion/estado-del-arte-agua.md, docs/30-investigacion/spike-terreno-agua-caminos.md, docs/30-investigacion/spike-agua-metodo-unico.md, docs/30-investigacion/spike-agua-gpu-multirresolucion.md, docs/30-investigacion/spike-agua-render-paso-local.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md]
origen: investigación técnica sin medidas propias (sesión inv-agua-2), a petición del usuario (2026-11-27)
---

# Realismo del agua: fenómenos, ejes de ajuste, renuncias y paquetes posibles

## Propósito y alcance
El usuario quiere estudiar todas las posibilidades antes de decidir la simulación del agua: lo más realista posible, sabiendo a qué se renuncia. Este documento **no decide nada**. Reúne:
1. un catálogo de los fenómenos reales del agua que importan al juego, con su escala, el método que los captura, su coste y lo que vería el jugador si se renuncia a ellos;
2. los ejes de ajuste (resolución, paso, tamaño del mapa, números, CPU o GPU, fidelidad, determinismo), con cifras;
3. la verificación, en los textos originales, de lo que el estado del arte dejó pendiente, con las correcciones;
4. un mapa de «paquetes» coherentes, del más realista al más barato, para elegir cuando llegue el momento.

**Cómo leer las cifras.** Cada cifra lleva una de estas marcas:
- **MEDIDO**: sale de uno de los cuatro spikes del agua (máquina de referencia: RTX 4070 Laptop, i7-13700HX con 16 hilos; valle sintético de 4 km; celda de 2 m salvo indicación).
- **ESTIMACIÓN**: cuenta propia a partir de lo medido. No es una medida.
- **FUENTE**: lo dice un texto publicado, enlazado. En la sección 3 se distingue lo leído en el original de lo leído en resúmenes.

Presupuestos de referencia (decisiones del usuario, no se reabren aquí): GPU 4 ms por fotograma a 60 fps (= 10x con un paso de 60 s por fotograma); CPU 250 ms de agua por segundo real con 16 hilos; 10x se mide con la mediana y en los pasos que no caben se pierde tiempo real (S1, S7); fidelidad IoU ≥ 0,9 y error del pico ≤ 5 % frente a la 2D de 0,5 m en el hidrograma, y frente a la 2D de 2 m en la tormenta (S2).

## Tensión de partida que conviene tener presente
- El encargo pide «lo más realista posible». Los anti-pilares dicen «sin física de fluidos real: un modelo simplificado y creíble» (`docs/00-vision/pilares.md`, anti-pilares; descripción §4 «Terreno y agua»), e hidrología deja fuera del MVP la erosión, el sedimento y la congelación (regla 18).
- No es una contradicción necesaria: «realista» puede querer decir **realismo percibido** (lo que el jugador ve se comporta como el agua real) o **realismo físico** (las ecuaciones completas). La sección 0 muestra que, con la compresión de tiempo del juego, buena parte de la física rápida del agua no se ve, y que lo que se ve es el balance de masa y las dinámicas lentas. **[PREGUNTA] ¿«Lo más realista posible» se mide por lo que ve el jugador o por las ecuaciones?** Cambia el orden de los paquetes de la sección 4.
- El pilar 1 pone como ejemplo de «cumple» que talar la ladera «aumenta la erosión justo debajo», pero hidrología deja la erosión fuera del MVP. **[PREGUNTA] ¿La erosión entra en el alcance del agua (aunque sea después del MVP), o el ejemplo del pilar 1 se cumple por otra vía (suelo)?**

## 0. La lente de las escalas: qué ve el jugador del agua real
Con `partida/tiempo` (día de juego = 240 s reales a 1x; 86 400 s de mundo por día), **1 s real son 6 min de mundo a 1x y 1 h de mundo a 10x**. Comparado con los tiempos propios del agua (ESTIMACIÓN, cuenta propia salvo donde se indica):

| Proceso | Tiempo de mundo | A 1x (s reales) | A 10x (s reales) | ¿Se ve? |
|---|---|---|---|---|
| Onda de gravedad que cruza una charca de 50 m y 1 m de fondo (√(gh) ≈ 3,1 m/s) | ~16 s | 0,04 | 0,004 | No |
| Relajación de la inercia por fricción, T = h^4/3 / (g n² \|u\|), con n = 0,03: lámina de tormenta (5 cm, 0,1 m/s) / cauce (0,5 m, 0,5 m/s) / crecida profunda (2 m, 1 m/s) | 21 s / 90 s / 285 s | 0,06 / 0,25 / 0,8 | < 0,1 | No |
| Subpaso numérico de G en pico (166 por paso de 60 s; MEDIDO) | 0,36 s | 0,001 | 0,0001 | — |
| Frente de crecida que avanza 250 m por el valle (MEDIDO en el hidrograma de S2: ~20 min por 250 m, ~0,2 m/s) | ~20 min | ~3,5 | ~0,35 | Sí, a 1x; apenas a 10x |
| Crecida que recorre 4 km de valle | ~5–6 h | ~55 | ~5,5 | Sí |
| Escorrentía de una tormenta que baja a las ramblas | 1–3 h | 10–30 | 1–3 | Sí |
| Pico de crecida (`dias_pico_crecida` = 3) | 3 días | 720 | 72 | Sí |
| Llenado de un embalse tras un dique | horas a días | minutos | decenas de s | Sí |
| Descarga del acuífero (`k_descarga_dia` = 0,01) | meses | horas | decenas de min | Sí, como tendencia |
| Migración de un meandro, relleno de un embalse por sedimento | años | horas de juego | — | Sí, como cambio del paisaje |

**Lectura.** La inercia y las ondas de gravedad viven en segundos o minutos de mundo, es decir, en menos de un segundo real a 1x: el jugador no las ve. Lo que ve es: dónde hay agua (extensión), cuánta (balance), por dónde va y hacia dónde (dirección del flujo), cuándo llega (horas) y cómo cambia el paisaje (meses y años). Consecuencia técnica que se repite en todo el documento: **el coste de la 2D explícita lo marca el CFL de las ondas de gravedad (sección 2.2), que es justo la física que no se ve**. Las palancas que la quitan del coste (subrejilla, nodos de nivel, esquemas semiimplícitos) renuncian a algo que, a esta escala de tiempo, casi no se percibe. Es una estimación: no se ha medido con jugadores.

## 1. Catálogo de fenómenos
Para cada fenómeno: qué piden la descripción y las especificaciones; la escala espacial y temporal; el método que lo captura; el coste; y qué vería el jugador si se renuncia o se aproxima. Los métodos se nombran como en el estado del arte: **G** (2D inercial local explícita en GPU, enteros de 0,1 L), **M** (multirresolución 8/2 m en CPU), **L** (paso local en el tiempo), **subrejilla** (Casulli, Volp, 3Di), **1D** (red compuesta de S2), **no explícito** (priority-flood con llenado y desborde).

### 1.1 Flujo por gravedad, cauce y caudal
- **Pide:** hidrología, reglas 1, 2 y 5; descripción §4 («el agua sigue la gravedad»); el molino lee el caudal (regla 12).
- **Escala:** el cauce mide 3 m de ancho y 0,5 m de fondo, con pendiente de 0,0008; caudales de 0,18 a 3 m³/s; minutos a horas.
- **Método:** cualquier 2D. G lo cumple con la fidelidad pedida: pico ≤ 0,2 % e IoU 0,928–0,929 frente a 0,5 m (MEDIDO).
- **Coste (MEDIDO):** G con el render, mediana de 0,96 ms en estiaje (41,6x), 2,8–3,9 ms en primavera (10–14x) y 3,1–4,1 ms en pico (9,8–12,8x). CPU con 2D de 2 m: 0,23x en pico.
- **Si se aproxima:** con la 8 m agregada, el cauce de 1,5 celdas de 2 m desaparece en la media (IoU 0,847, MEDIDO): el arroyo se ve más ancho y somero de lo que es, y se corta antes. La 1D da el caudal casi exacto (≤ 0,6 %), pero la extensión baja a IoU 0,86 y el frente llega un 10–17 % tarde (MEDIDO).

### 1.2 Inercia y ondas de crecida
- **Pide:** hidrología habla de crecidas que «crecen y se extienden» (Fantasía) y de un pico de primavera; no pide inercia como tal.
- **Escala:** la propagación de la crecida (horas) se ve. La inercia local (segundos o minutos) no se ve (sección 0).
- **Método:** la forma inercial local (G) conserva la inercia sin advección. La onda difusiva (sin inercia) da la misma propagación lenta si el flujo es lento y rozado. La 1D cinemática no propaga hacia aguas arriba.
- **Coste:** la inercia explícita obliga a Δt ≤ α·Δx/√(g·h) (sección 3.1): 166 subpasos en pico y 260–290 en la tormenta (MEDIDO).
- **Si se renuncia (ESTIMACIÓN):** a 1x el jugador no distingue la inercia de su ausencia en el valle. Se notaría en el agua rápida y profunda (rotura de un dique, salto de una presa): el frente avanzaría como una difusión, sin «golpe». Los límites físicos de la forma inercial local están en la sección 1.14.

### 1.3 Remansos (backwater)
- **Pide:** hidrología, casos límite («si un dique corta el cauce entero, el agua sube aguas arriba hasta desbordar»); obras: presas, diques, compuertas.
- **Escala:** cientos de metros aguas arriba de la obra; horas a días.
- **Método:** cualquier 2D, la subrejilla y los nodos de nivel. **La 1D cinemática de S2 no lo modela** (el embalse solo funcionó con su zona 2D declarada, MEDIDO). En el embalse tras terraplén la 2D de 2 m quedó a ≤ 0,13 m de la referencia, del orden de la oscilación del nivel (MEDIDO).
- **Si se renuncia:** un dique no hace subir el río aguas arriba; el agua «se para» contra el dique sin llenar el valle. Choca con el pilar 3 («un dique que retiene agua arriba y deja seco el campo de abajo»).

### 1.4 Desbordamiento y llanura de inundación
- **Pide:** D12, hidrología regla 14 (Inundado), edificios F7 (Anegado), caminos (Cortado).
- **Escala:** decenas a cientos de metros; horas a días; lámina de centímetros a 1–2 m.
- **Método:** cualquier 2D. G cumple IoU 0,928 frente a 0,5 m (MEDIDO). El mapa de cota de la 1D da IoU 0,86 (MEDIDO).
- **Coste:** es el caso de pico de 1.1. La lámina del pico es fina por definición, así que M solo ahorra ×1,5 en pico (MEDIDO).
- **Si se aproxima:** con IoU 0,86 (1D) un 14 % de las celdas inundadas cambian de estado; el error se concentra en el borde, que es lo que leen Inundado, Anegado y Cortado.

### 1.5 Charcas y lagos: depresiones que se llenan y desbordan
- **Pide:** hidrología regla 6 (acumulación emergente, desborde por el punto más bajo del borde); el agua no es una entidad.
- **Escala:** charcas de metros a lagos de cientos de metros; se llenan en horas y se secan en semanas.
- **Método:** cualquier 2D. Para el asentamiento, el no explícito: 0,13 s en 1 km, pero un 12–19 % por debajo del explícito en volumen y falla en las charcas pequeñas (MEDIDO). Los nodos de nivel horizontal (candidata B del estado del arte) sacan el agua quieta del CFL.
- **Coste:** el agua profunda y quieta fija h_max y, con ello, el número de subpasos de todo el mapa: las charcas de ~4,5 m llevaron la tormenta a 260–290 subpasos (MEDIDO, tercer spike, hallazgo 4).
- **Si se aproxima:** el oleaje interno de un lago es invisible (sección 0); tratar el lago como un nivel horizontal no cambia lo que se ve. El riesgo está en la transición: un nodo que se rompe y se rehace puede hacer «saltar» el nivel si no hay histéresis.

### 1.6 Escorrentía en ladera y microtopografía
- **Pide:** hidrología, reglas 4 y 5 (la tormenta llena las ramblas); clima («las tormentas de otoño llenan las ramblas»); caminos (barro con el exceso del día).
- **Escala:** láminas de milímetros a centímetros sobre toda la ladera; regueros de decímetros; 1–3 h de mundo.
- **Mecanismos reales:** escorrentía por exceso de infiltración (hortoniana) y por saturación; en una cuenca suelen darse los dos ([Tarboton, *Rainfall-Runoff Processes*, USU](https://hydrology.usu.edu/RRP/pdfs/RainfallRunoffProcesses.pdf)).
- **Método y coste (MEDIDO):** es el caso que domina el presupuesto. G a 2 m: 0,22x / 0,34x / 0,90x con el 100 / 25 / 5 % de escorrentía; con L, ~0,5 / 0,8 / 1,5x (ESTIMACIÓN del cuarto spike); G a 8 m agregada: 22x.
- **Fidelidad (MEDIDO):** frente a la 0,5 m, ni la 2 m, ni M, ni la 8 m cumplen el pico (+16 a +26 %). La 0,5 m retiene 5168 m³ en el relieve fino y la 2 m, 2246 m³ (el 43 %). El usuario decidió medir la tormenta frente a la 2 m (S2).
- **Si se aproxima:**
  - Sin la microtopografía de menos de 2 m, el valle escurre más rápido y retiene menos agua en charquitos de lo que haría el real. El jugador vería ramblas un poco más llenas y una ladera que se seca antes.
  - Un parámetro de almacenamiento en microdepresiones por celda corrige el volumen retenido a coste casi nulo ([Jan et al. 2018](https://www.osti.gov/biblio/1469269), citado en el estado del arte).
  - Con una fracción de escorrentía fija (como en los spikes), la tormenta no responde a la vegetación en el momento: rompe el bucle del pilar 1 si se lleva al juego.

### 1.7 Infiltración y humedad del suelo
- **Pide:** hidrología F2 y F3 (cubo FAO-56 diario), regla 7 (capa activa por estratos); la leen suelo, vegetación y cultivos.
- **Escala:** por celda; la infiltración de una tormenta dura minutos a horas; la humedad cambia en días.
- **Método actual:** infiltración diaria F2 = min(lámina, capacidad, hueco). Es un balance, no la dinámica dentro de la tormenta.
- **Alternativas más realistas (FUENTE):** Green–Ampt (frente húmedo; versión simplificada de la ecuación de Richards, que maneja la humedad previa) u Horton (capacidad que decae con el tiempo). Las dos se calculan por celda en modelos distribuidos ([EPA, modelos de infiltración](https://www.epa.gov/water-research/infiltration-models); [Tarboton, cap. 5](https://hydrology.usu.edu/rrp/pdfs/ch5.pdf)). Richards completa (perfil vertical del suelo) es de otro orden de coste ([ParFlow, GMD 2020](https://gmd.copernicus.org/articles/13/1373/2020/)).
- **Coste (ESTIMACIÓN):** Green–Ampt dentro del paso hidrológico es una cuenta por celda mojada y por paso (no por subpaso): menos del 1 % de los 166 subpasos del pico. Richards con varias capas por celda multiplica la memoria y no cabe en todo el mapa.
- **Si se mantiene el cubo diario:** la tormenta deja toda su lámina en superficie hasta que cierra el día; el jugador ve más escorrentía dentro del día que con una infiltración simultánea. La pregunta abierta 6 de hidrología (clase de la lámina permanente) es la misma cuestión.

### 1.8 Humedad lateral y capilaridad
- **Pide:** hidrología regla 9 y F7 (el suelo se humedece hasta `alcance_humedad_lateral_m` junto al agua; B: water H-13). Es la acequia que «hace verde el borde del campo» del pilar 1.
- **Escala:** 1–10 m; días.
- **Método:** difusión por parejas de celdas en el paso diario (F7). La física real (flujo no saturado lateral, ascenso capilar) es Richards en 2D o 3D: no cabe.
- **Coste:** despreciable con F7 (paso diario).
- **Si se aproxima:** con celda de 2 m y alcance de 2 m, el borde verde es de 1–2 celdas: la resolución de la celda limita lo que se ve, no el método.

### 1.9 Freático, acuífero, manantiales y caudal base
- **Pide:** hidrología regla 10 (acuífero por tramos que descarga en el cauce); D37 (no hay manantial; el río trae un caudal mínimo); pozos aplazados a `agua/obras-hidraulicas`, que expondrán el nivel freático.
- **Física real (FUENTE):** casi todas las aguas superficiales intercambian agua con el subsuelo, y un río puede ganar agua del acuífero en un tramo y perderla en otro ([USGS, Circular 1139](https://www.usgs.gov/publications/ground-water-and-surface-water-a-single-resource)). Los manantiales aparecen donde el freático corta la superficie.
- **Escala:** cientos de metros a kilómetros; meses a años.
- **Métodos:**
  - Actual: depósito lineal por tramo de 500 m. Coste despreciable.
  - Más realista: freático 2D (Dupuit, una incógnita por celda gruesa de 32–64 m) resuelto en el paso diario. Con 32 m son ~15 600 celdas en 4 km: una resolución implícita diaria cuesta menos de 1 ms en CPU (ESTIMACIÓN).
- **Si se mantiene el depósito por tramos:** no hay freático con forma (no sube junto al río ni baja bajo un campo regado); no pueden aparecer manantiales ni zonas encharcadas por el freático; los pozos no verán un nivel local. **[PREGUNTA] ¿Se quiere que el freático pueda aflorar (manantiales o humedales que aparecen al recuperar el valle), o D37 («no hay manantial») lo excluye también como fenómeno emergente?**

### 1.10 Evaporación y transpiración
- **Pide:** hidrología F3 y F4 (FAO-56, sombra de la vegetación); clima (ET0 por estación); vegetación (T_plantas).
- **Escala:** por celda; diaria. Una charca de verano pierde 5,6 mm por día natural, 34 mm por día de juego con 15 días por estación (ejemplo de F4).
- **Método:** el cubo de [FAO-56](https://www.fao.org/4/x0490e/x0490e00.htm) es el estándar de la agronomía para el balance diario. Una evaporación horaria con su ciclo diario (radiación) es posible y barata.
- **Coste:** despreciable en el paso diario o en el paso hidrológico (ESTIMACIÓN).
- **Si se mantiene como golpe diario:** el «golpe» de 42,6 mm de un día de verano puede secar de una vez la lámina visible de un arroyo (pregunta abierta 6 de hidrología). Como flujo en el reloj hidrológico el arroyo menguaría poco a poco y el tramo cortado no dependería de `dias_por_estacion`.

### 1.11 Erosión y sedimento
- **Pide:** hidrología regla 18 la deja fuera del MVP; el pilar 1 la usa como ejemplo; la descripción habla de «extensiones erosionadas» del colapso y de un valle con «sedimentos» y meandros abandonados (D37).
- **Escala:** regueros y cárcavas en una tormenta (horas); migración de meandros, relleno de embalses y terrazas en años.
- **Métodos:**
  - Erosión hidráulica en GPU sobre tuberías virtuales: capacidad de transporte, erosión, depósito y advección del sedimento, en tiempo interactivo ([Mei et al. 2007](https://core.ac.uk/download/52631892.pdf); [Štava et al. 2008](https://www.cs.purdue.edu/cgvlab/www/resources/papers/Stava-2008-Interactive_Terrain_Modeling_Using_Hydraulic_Erosion.pdf)).
  - Morfodinámica con la ecuación de Exner (balance de masa del sedimento del lecho), también con subrejilla ([tesis de Volp, 2017](https://www.vliz.be/imisdocs/publications/ocrd/300563.pdf), leída en el original).
  - Aceleración morfológica (MORFAC): multiplicar el flujo de sedimento de Exner por un factor > 1 para simular décadas, válido mientras la hidráulica sea mucho más rápida que el cambio del lecho ([Roelvink 2006, *Coastal Engineering* 53:277–287](https://open-science.unesco.org/records/xz83w-ds418); leído solo en resúmenes). Encaja con nuestra escala de tiempo: la hidráulica cambia en horas y el paisaje en años.
- **Coste (ESTIMACIÓN):**
  - Un escalar más advectado por subpaso (sedimento) y la actualización del lecho: +30–60 % sobre el núcleo de G.
  - Con MORFAC, el lecho se puede actualizar en el paso diario con el flujo acumulado del día, sin coste por subpaso.
  - El terreno que cambia hay que mandarlo al render (Terrain3D: 64 ediciones de 12 m en 6,4 ms, MEDIDO) y a la colisión (22 ms por reconstrucción, MEDIDO), y obliga a invalidar rutas, plantas y, con subrejilla, tablas.
- **Si se renuncia:** el paisaje solo cambia por la mano del jugador. No hay cárcavas bajo una ladera talada, ni un embalse que se colmata, ni cauces que se mueven. El valle tiene «sedimentos» y meandros abandonados como herencia de la generación, pero ningún proceso los crea durante la partida.

### 1.12 Hielo y nieve
- **Pide:** nada. Anti-pilar («sin congelación del agua»); clima regla 2 (lluvia siempre líquida, aunque baje de 0 °C); hidrología regla 18.
- **Escala:** invierno (estación); deshielo en días o semanas.
- **Método si algún día entrara:** grado-día (la temperatura media diaria como índice del deshielo), una cuenta por celda y día ([USDA NRCS, NEH 630, cap. 11](https://damtoolbox.org/wiki/National_Engineering_Handbook:_Chapter_11_-_Snowmelt); [USGS 1973](https://pubs.usgs.gov/wri/1973/0014/report.pdf)). Coste despreciable.
- **Qué se pierde:** la nieve guardada en invierno que sale en primavera. En este juego el pico de primavera (regla 3) ya hace ese papel como parámetro, así que el jugador no echa de menos el mecanismo, salvo que quiera que reforestar umbrías retrase el deshielo.

### 1.13 Mareas
No aplican: el valle es interior y el río sale libremente por el borde (regla 13). Coste 0. No hay nada que renunciar.

### 1.14 Flujo rápido: saltos, cascadas, rotura de un dique
- **Pide:** hidrología regla 15 (escalón vertical: «el agua cae por él sin límite de pendiente»; «el agua que cae por un escalón se ve caer»); terraformación crea terrazas, muros y escalones; un dique puede romperse si se desmantela.
- **Límites de la forma inercial local (FUENTE, leído en los originales):**
  - Se recomienda para flujo subcrítico y gradualmente variado; de Almeida y Bates (2013) la dan por suficiente con Froude < 0,5, y entre 0,5 y 1 con gradientes de calado suaves. Subestima la velocidad del frente. Cea y Bladé (2015) observan que con Froude > 0,8 subestima la extensión inundada (resumido en [Cozzolino et al. 2019](https://arxiv.org/pdf/1904.12564)).
  - Cozzolino et al. demuestran que en la forma inercial local el frente húmedo forma un choque, que el secado está «prohibido» en el modelo matemático y que la propagación sobre un lecho con escalones del orden del frente no tiene solución; sus límites de aplicabilidad son «desalentadoramente severos» ([Cozzolino et al. 2019](https://arxiv.org/pdf/1904.12564), leído en el original).
  - LISFLOOD-FP 8.0 recomienda su solucionador inercial (ACC) para flujo subcrítico gradualmente variado con Manning ≥ 0,03, y uno de aguas someras completas para roturas de presa y avenidas en cuencas de mucha pendiente ([Shaw et al. 2021](https://gmd.copernicus.org/articles/14/3577/2021/gmd-14-3577-2021.html), leído en resumen).
- **En nuestro caso (ESTIMACIÓN):** G conserva la masa en un escalón (el caudal por cara usa el calado de flujo de la cara alta y el tope de 1/4 del donante), pero la velocidad que calcula en el salto no es física. El balance no se resiente; lo que se resiente es la velocidad (el flow map del render) y el momento en que el agua llega abajo. A escala de juego, la diferencia en el tiempo de llegada es de segundos de mundo: invisible.
- **Si se quisiera la física completa:** aguas someras completas (Godunov, FV1/DG2), más caras por celda y con el mismo CFL (estado del arte, familia 1).

### 1.15 Obras hidráulicas
`agua/obras-hidraulicas` no tiene especificación. Su README lista canales, acequias, compuertas, diques, embalses, cisternas, pozos, norias y shadufs, tuberías y su mantenimiento; la descripción, molinos y riego.

| Obra | Física real | Escala | Cómo la captura una rejilla de 2 m | Coste | Si se aproxima o se renuncia |
|---|---|---|---|---|---|
| Dique, presa, terraplén | Muro estanco; vertido por coronación (ecuación de vertedero) | m a decenas de m; horas | Celdas estancas con la cota de coronación (regla 15); el vertido sale del propio flujo sobre la coronación | 0 extra | Sin ecuación de vertedero calibrada, el caudal que rebosa es el del flujo de 2 m sobre la coronación: plausible, no exacto |
| Aliviadero, vertedero | Q = C·L·H^3/2 | m | Ídem; o una cara con ley de vertedero ([HEC-RAS, referencia hidráulica](https://uon.sdsu.edu/HEC-RAS_5.0_Reference_Manual.pdf); coeficientes: [Kleinschmidt](https://therassolution.kleinschmidtgroup.com/ras-post/weir-equations-in-hec-ras/)) | Una cara especial: despreciable | — |
| Canal ≥ 2 m | Cauce trapecial | 2–4 m | Tallado en la rejilla: sin pérdidas (MEDIDO, B4) | 0 extra | — |
| Acequia de 0,5–1 m | Canal estrecho | 0,5–1 m de ancho; km de longitud | **No cabe en la celda.** Con celda de 1,5 m, el 70 % (0,5 m) y el 20 % (1 m) de las secciones quedan sin canal: «cadena de hoyos» (MEDIDO, B4) | Opciones: celda de 0,5 m (×64 la 2 m); canal como conductancia de cara (subrejilla de cara); red 1D de obras (excluida por la premisa «sin red de entidades», salvo que el usuario la admita para obras) | La acequia no lleva agua o la lleva a saltos; el riego del pilar 1 («una acequia hace verde el borde del campo») no funciona |
| Compuerta | Orificio: Q = Cd·A·√(2gΔh); abierta o cerrada | 1 cara | Cara con apertura variable (máscara o cota de cara) | 0 extra | — |
| Alcantarilla, sifón, tubería | Conducto cerrado bajo un camino o un muro | m; conecta celdas no vecinas | Enlace entre dos celdas no vecinas con ley de orificio | Pequeño | Sin conductos, cada camino en terraplén es una presa (edificios, caso 8b, ya lo admite para filas de edificios) |
| Noria, shaduf, bomba | Elevan agua con energía: P = ρ·g·Q·H / η | Puntual | Extracción en una celda y aporte en otra (regla 12) | 0 extra | — |
| Pozo | Extrae del freático | Puntual; el cono de descenso, decenas de m | Con el acuífero por tramos: extracción del depósito; con freático 2D (1.9): descenso local | Ver 1.9 | Sin freático con forma, un pozo no seca a su vecino |
| Cisterna, aljibe | Depósito cerrado | Puntual | Almacén fuera de la rejilla (como el saldo por sistema de la regla 12) | 0 | — |
| Molino de agua | Lee caudal y salto | Puntual | Lee el caudal por cara (regla 12) | 0 | Con la velocidad no física en saltos (1.14), un molino en un salto ve un caudal correcto y una velocidad dudosa: que lea caudal × salto, no velocidad |
| Terraza, muro | Escalones verticales | 2 m (celda) | Celdas con su cota y caras estancas | 0 extra | Ver 1.14 y el riesgo de la subrejilla (2.1) |
| Edificio | Obstáculo que cambia en la partida | Huella de varias celdas | Celdas estancas (regla 15) o porosidad (estado del arte, «Edificios») | 0 a pequeño | — |

**Lectura.** Casi todas las obras son caras especiales de la rejilla y salen casi gratis con cualquier método 2D. La excepción es la **acequia más estrecha que la celda**, que es la obra más característica del riego. Es la que más empuja hacia celdas pequeñas o hacia representar el canal en la cara (subrejilla de cara). **[PREGUNTA] ¿Qué ancho mínimo de acequia o canal tiene que llevar agua en el juego (0,5 m, 1 m, 2 m)?** Decide si basta la rejilla de 2 m o hace falta un canal subcelda.

### 1.16 Lo que no se simula (por decisión)
Contaminación y calidad del agua (D12, D13); física de fluidos 3D (anti-pilar); viento sobre el agua y oleaje (solo render: Kass–Miller o tuberías virtuales encima del estado; estado del arte, familia 6). Coste 0.

### Resumen del catálogo
| Fenómeno | ¿Se ve a 1x? | Coste de capturarlo bien | Estado en la especificación aprobada |
|---|---|---|---|
| Gravedad y cauce | Sí | Medio (G) | Sí |
| Inercia local, ondas de gravedad | No | **Alto: fija el CFL** | Implícito en el método (G) |
| Propagación de la crecida | Sí | Medio | Sí |
| Remanso | Sí | Medio (cualquier 2D) | Sí |
| Llanura inundada | Sí | Medio | Sí |
| Charcas y lagos | Sí | Alto si son profundos (h_max) | Sí |
| Escorrentía de ladera (tormenta) | Sí | **Muy alto** | Sí, con tiempo real perdido |
| Microtopografía < 2 m | Poco | Inasumible a 0,5 m; parámetro barato | No |
| Infiltración durante la tormenta | Sí | Bajo | No (cubo diario) |
| Humedad lateral | Sí | Bajo | Sí (diaria) |
| Freático con forma, manantiales | Sí, a largo plazo | Bajo | No (depósito por tramos) |
| Evaporación continua | Sí | Bajo | No (golpe diario) |
| Erosión y sedimento | Sí, a largo plazo | Medio y con efectos en otros sistemas | Fuera del MVP |
| Hielo y nieve | — | Bajo | Excluido (anti-pilar) |
| Flujo rápido, saltos | Poco | Alto (SWE completas) | Aproximado |
| Acequias < celda | Sí | Alto (celda) o medio (cara) | Sin especificar |

## 2. Ejes de ajuste y sus balances

### 2.1 Resolución de la celda (0,5 / 2 / 4 / 8 m y subrejilla)
**Ley de coste de la 2D explícita (ESTIMACIÓN, con comprobación):** el trabajo crece con el número de celdas (∝ 1/Δx²) por el número de subpasos (∝ 1/Δx, CFL), es decir, **∝ Δx⁻³**: la mitad de celda cuesta unas 8 veces más. Comprobación con lo medido en la tormenta del 100 %: CPU de 2 a 4 m, ×7,1; de 4 a 8 m, ×6,3; GPU de 2 a 8 m, ×100 (se esperaba ×64; a 8 m pesan los despachos).

| Celda | Celdas a 4 km | Memoria de agua (16 B por celda) | Pico (G, ms) | Tormenta 100 % (G, ms) | Fidelidad | Qué se gana | A qué se renuncia |
|---|---|---|---|---|---|---|---|
| 0,5 m | 64 M | 977 MB (MEDIDO) | ~200–260 (ESTIMACIÓN, ×64): **~0,15x** | ~11 s (ESTIMACIÓN): ~0,003x | Es la referencia | Acequias de 0,5 m continuas (B4); microtopografía | Todo el presupuesto; 8 km son 3,9 GB |
| 1 m | 16 M | 244 MB | ~25–33 (ESTIMACIÓN, ×8): ~1,2–1,6x | ~1,4 s: ~0,03x | — | Acequias de 1 m continuas (B4) | 10x en crecida |
| **2 m** (actual) | 4 M | 61 MB | **3,1–4,1** (MEDIDO): 9,8–12,8x | **179,5** (MEDIDO): 0,22x | Cumple el hidrograma (IoU 0,928) | Cauce de 1,5 celdas fiel | Acequias < 2 m; tormenta lenta |
| 4 m | 1 M | 15 MB | ~0,4–0,5 (ESTIMACIÓN, ÷8) | ~22 (ESTIMACIÓN; CPU MEDIDO 376 ms) | **No medida**; el cauce de 3 m cabe en < 1 celda | Tormenta ~1,8x (ESTIMACIÓN) | El cauce se agrega |
| 8 m agregada | 250 000 | 4 MB | — | **1,79** (MEDIDO): 22x | IoU 0,847 (no cumple) | Tormenta a 22x | El cauce desaparece en la media; charcos artificiales de 8 m |
| 8 m con subrejilla de 2 m | 250 000 + tablas | 30–60 MB de tablas (ESTIMACIÓN, estado del arte) | < 1 (ESTIMACIÓN) | 2–4 (ESTIMACIÓN): ≥ 10x | **No medida** | Tormenta y cauce a ≥ 10x; relieve de 2 m en volumen y caras | Nivel único por celda de 8 m (abajo) |

**Lo que hay que saber de la subrejilla antes de elegirla (FUENTE, sección 3.3):**
- 3Di supone **una sola cota del agua por celda**. Un elemento más estrecho que la celda que no cae en una cara de la celda «no afecta al flujo»: el agua pasa «a través» del obstáculo (lo llaman *channel leaking*). Lo resuelven con refinado en árbol cuaternario o con obstáculos lineales con cota de coronación sobre las caras ([3Di/Rana, flujo superficial](https://docs.ranawaterintelligence.com/h_surfaceflow.html)).
- **Consecuencia para nosotros (ESTIMACIÓN):** los muros, las terrazas y los edificios son de 2 m. Con celda de 8 m, un muro o un escalón de terraza que cae dentro de una celda gruesa (no en su borde) no separa nada: el agua de arriba y la de abajo tienen la misma cota. Hace falta, al menos, una de estas tres cosas:
  1. llevar cada muro o escalón a la cara gruesa más cercana como obstáculo;
  2. refinar a 2 m de forma automática las celdas con obra;
  3. que la terraformación respete la rejilla de 8 m.
  En un juego con terraformación fina este es el riesgo principal de la subrejilla, más que los meandros en diagonal.
- Kennedy et al. (2019) lo ilustran con un dique entre dos láminas a distinta cota: una sola variable de nivel por celda no basta para representarlo ([Kennedy et al. 2019, *Ocean Modelling* 144:101491](https://par.nsf.gov/servlets/purl/10187154), fig. 1, leído en el original).

### 2.2 Paso de tiempo y velocidad del juego
- **El `paso_mundo_s` no cambia el coste de la 2D** (MEDIDO, S2): con 30, 60, 120 y 180 s, los ms por segundo de mundo son 2,65 / 2,67 / 2,89 / 3,04. Lo que manda es el CFL.
- **Pasos por segundo real** con paso de 60 s: 6 a 1x, 60 a 10x, 300 a 50x. El presupuesto GPU por paso a 10x es de 4 ms.
- **Lo que se gana con un paso no limitado por las ondas de gravedad** (semiimplícito en la cota, nodos de nivel, subrejilla): el paso pasa de 0,2–0,4 s a decenas de segundos. Se renuncia a la física que la sección 0 muestra invisible a 1x. El riesgo está en el mojado y secado en pendiente suave (Stelling 2022, estado del arte) y en los casos de agua rápida (1.14).
- **Si se conserva la advección de forma explícita** (como Volp 2013), el paso queda limitado por la velocidad: Δt ≤ Δx/|u| ([Volp et al. 2013](https://www.vliz.be/imisdocs/publications/ocrd/300563.pdf), §2.2.3, leído en el original). Con 2 m y 1 m/s son 2 s, solo ~3 veces más que el CFL de gravedad con 1 m de fondo (ESTIMACIÓN). La forma inercial local no tiene advección, así que no paga ese límite.
- **Tratamiento de la fricción (FUENTE, sección 3.2):** cambiar el tratamiento de la fricción de G a la forma «totalmente implícita» de Tanaka y Yoshioka cuesta lo mismo por celda y amplía el paso estable en sus pruebas. Es una ganancia de constante, no de régimen; la cifra en nuestro caso no se conoce (ESTIMACIÓN: entre ×1 y ×4).
- **Velocidades que caben (MEDIDO, mediana):** cauce con G a 2 m, ~10x en pico y 41x en estiaje; tormenta a 2 m, 0,22–0,90x. **Velocidad máxima posible por paquete:** sección 4.

### 2.3 Tamaño del mapa (4 y 8 km)
- Un mapa de 8 km tiene 4 veces las celdas: 16 M a 2 m, 244 MB de agua (MEDIDO, A1).
- **Coste:** la GPU densa midió 12,9 ms por subpaso a 8 km frente a 3,09 a 4 km (×4,2, MEDIDO). Con G dispersa, el cauce escala con el cauce mojado (el río a 8 km es el doble de largo: ~×2) y la tormenta con el área (×4).
- **ESTIMACIÓN a 8 km con G a 2 m:** pico ~6–8 ms (~5–6x); tormenta del 100 % ~720 ms (~0,06x). Con subrejilla de 8 m: tormenta ~8–16 ms (~2,5–5x).
- **Asentamiento:** el no explícito es lineal en celdas (0,6 s a 4 km, MEDIDO) → ~2,4 s a 8 km (ESTIMACIÓN), dentro de los 60 s.
- **Lo que se gana:** un valle más largo, con más tramos de acuífero y más diversidad. **Se renuncia a:** velocidad en crecida y tormenta (la mitad o menos que a 4 km), y la GPU mínima no llega a 10x en el cauce.

### 2.4 Enteros frente a coma flotante
| | Entero de 0,1 L (actual) | Entero de 1 L | float32 con balance en double |
|---|---|---|---|
| Balance | **0 exacto** (MEDIDO) | 0 exacto, pero retiene +6,5 % de agua en láminas finas (MEDIDO) | Cierre de 6e-10 a 1e-8; con infiltración acumulada en float, hasta 5e-4 (MEDIDO) |
| Fidelidad frente a float | IoU 1,000, diferencia máxima 9,3 mm (MEDIDO) | IoU 0,943 | — |
| Coste | CPU ×1,4 frente a float (S2); en GPU con trozos de 16 no se notó (MEDIDO) | ídem | Referencia |
| Rango | int32 basta: 4,5 m de lámina en 2 m² son 180 000 unidades (MEDIDO) | — | — |
| Determinismo | Hash idéntico entre ejecuciones e hilos (MEDIDO) | ídem | ídem en la misma máquina |

- **Lo que se gana con enteros:** el pilar 3 («nada desaparece») es literal; el agua total de la partida se puede comprobar al litro.
- **A qué se renuncia:** un ×1,4 en CPU, y la unidad mínima (0,1 L = 0,025 mm de lámina en 4 m²). Con subrejilla, la unidad por celda gruesa de 64 m² es 0,0016 mm (ESTIMACIÓN): sobra.

### 2.5 CPU frente a GPU
| | CPU (16 hilos) | GPU (G, RenderingDevice principal) |
|---|---|---|
| Cauce en pico, 2 m | 2D 181,9 ms (0,23x); M 123,8 ms (0,34x) (MEDIDO) | 3,1–4,1 ms (9,8–12,8x) (MEDIDO) |
| Estiaje | 2D 41 ms (1,0x); M 14,6 ms (2,9x) | 0,96 ms (41x) |
| Tormenta del 100 %, 2 m | 4405 ms (0,01x) | 179,5 ms (0,22x) |
| Convivencia | Compite con la IA de colonos y los demás sistemas por los 16 hilos | Comparte con el render: GPU total en pico 4,7–6,1 ms (escena ligera) y 8,5 ms (pesada) de 16,7 ms (MEDIDO) |
| GPU mínima | — | RTX 3060 ~8–12x y RX 6600 ~5,5–8x en pico (ESTIMACIÓN del cuarto spike) |
| Lectura para otros sistemas | Directa | Resumen por trozo asíncrono (R = 3, 0 esperas); lámina completa en 1 fotograma (MEDIDO) |
| Determinismo | Bit a bit entre hilos y entre máquinas x86 si no hay float dependiente del compilador (no medido entre máquinas) | Por máquina; distinto de la gemela de CPU en 24 117 de 250 000 celdas (`pow` frente a `Cbrt`, MEDIDO); entre fabricantes, NO MEDIDO |
| Tests y /soak-test | Naturales | Necesitan la gemela de CPU |

**Balance:** la GPU da ×45–55 en el cauce (MEDIDO); a cambio, el agua depende de Vulkan y del compute de Godot 4.7.2 (con el despacho indirecto inutilizable tal como se probó), comparte la GPU con el render y su resultado depende de la tarjeta.

### 2.6 Fidelidad en el cauce frente a fidelidad en la tormenta
- **Cauce** (hidrograma frente a 0,5 m): G, M y la gemela cumplen IoU ≥ 0,9 y pico ≤ 5 % (MEDIDO). Ahí la fidelidad es barata.
- **Tormenta:** frente a 0,5 m no cumple ningún método (+16 a +26 % en el pico, MEDIDO), porque la tormenta depende de la microtopografía. El usuario decidió medirla frente a la 2D de 2 m (S2). Frente a la 2 m cumplen G con retardo R = 3 (+4,9 %, en el límite) y L (≤ 2,5 %) (MEDIDO).
- **Lo que se renuncia en la tormenta**, con cualquier método por encima de 0,5 m: el volumen retenido en microdepresiones (la 2 m retiene el 43 % de la 0,5 m). Se corrige en volumen con un parámetro de almacenamiento por celda (1.6), no en forma.
- **El criterio decide el paquete:** si la tormenta solo tiene que parecerse a la 2 m, la subrejilla de 8 m se mide contra la 2 m; si se pide más, no hay método barato.

### 2.7 Determinismo entre máquinas
- **Hoy** (MEDIDO): el hash es idéntico entre ejecuciones y entre hilos en la misma máquina, en CPU y en GPU; hidrología regla 17 admite «una pequeña tolerancia» entre equipos.
- **Si se quiere el mismo resultado entre máquinas** (guardados compartidos, repeticiones, multijugador futuro), hay tres caminos (ESTIMACIÓN):
  1. **Núcleo en aritmética entera o de coma fija** también en el cálculo del caudal: potencias (h^2/3, h^7/3) por tablas o por raíz entera, sin `pow` de la GPU. Igual bit a bit en CPU y GPU y entre fabricantes, si el lenguaje de sombreado garantiza la aritmética entera (la garantiza). Coste: +20–50 % sobre G y más código.
  2. **CPU como autoridad y GPU solo para el dibujo:** M da 2,9x en estiaje y 0,34x en pico (MEDIDO).
  3. **Tolerancia** (lo actual): el resultado diverge poco a poco entre máquinas; un guardado carga igual en cualquiera porque guarda el estado, no la historia.
- **[PREGUNTA] ¿Hace falta el mismo resultado entre máquinas distintas?** Solo el camino 1 lo da sin renunciar a la GPU.

## 3. Verificación en los textos originales
Lo que el estado del arte dejó pendiente (su sección «Fuentes no verificadas a fondo»). Se indica si se leyó el original o solo un resumen.

### 3.1 Bates, Horritt y Fewtrell (2010): constantes y límite de paso — **original leído**
Fuente: [Bates et al. 2010, *J. Hydrology* 387:33–45](http://catalytics.asia/wp-content/themes/catalytics/flood/Bates%20et%20al%202010%20new%20lisflood.pdf) (copia del artículo publicado; DOI [10.1016/j.jhydrol.2010.03.027](https://doi.org/10.1016/j.jhydrol.2010.03.027)).
- **Paso estable, ec. 14:** Δt_max = α·Δx/√(g·h_t), «where α is a coefficient **in the range 0.2–0.7** used to produce a stable simulation for most floodplain flow situations». Se introduce porque el CFL (ec. 12) «is not sufficient to ensure model stability», por la hipótesis de onda pequeña y por la fricción. El artículo escribe h_t (calado en el instante t); que se tome el máximo del dominio es la práctica de la implementación con paso global, no una frase del artículo.
- **Caudal con fricción semiimplícita, ec. 11:** q_{t+Δt} = (q_t − g·h_t·Δt·∂(h+z)/∂x) / (1 + g·h_t·Δt·n²·q_t / h_t^10/3), equivalente a 1 + g·Δt·n²·|q|/h^7/3.
- **Calado de flujo** entre dos celdas: «the difference between the highest water free surface in the two cells and the highest bed elevation» (ec. 2, que la ec. 11 hereda).
- **Ganancia frente al modelo difusivo:** de 1 a 3 órdenes de magnitud en el paso; en las cuatro pruebas, 17x, 61x, 60x y 105x en tiempo de cálculo, y 1120x como máximo (resumen). Pequeñas inestabilidades con n = 0,01.
- **Corrección:** el estado del arte dice «α ≈ 0,7». El original da **un intervalo de 0,2 a 0,7**: 0,7 es el extremo menos conservador. Las tablas de subpasos del estado del arte, calculadas con 0,7, son una cota inferior; con α = 0,35 los subpasos se duplican.
- **No verificado:** el θ de de Almeida et al. (2012) contra el damero con poca fricción. La página de la Universidad de Southampton devolvió 403. Una fuente secundaria atribuye θ = 0,7 y α = 0,7 a de Almeida y Bates (2013) ([FloodCast, arXiv 2403.12226](https://arxiv.org/pdf/2403.12226)). LISFLOOD-FP 8.0 usa por defecto un número de Courant de 0,7 en ACC ([Shaw et al. 2021](https://gmd.copernicus.org/articles/14/3577/2021/gmd-14-3577-2021.html), leído en resumen).

### 3.2 Tanaka y Yoshioka (2017): el criterio de estabilidad — **original leído; CORRECCIÓN**
Fuente: [Tanaka y Yoshioka 2017, *JASSE* 4(2):162–175](https://www.jstage.jst.go.jp/article/jasse/4/2/4_162/_article) (PDF de J-STAGE).
- **Lo que dice el estado del arte:** «el límite real del esquema semiimplícito habitual es **menos estricto** que el CFL estándar».
- **Lo que dice el original es lo contrario.** Con la no linealidad del calado en el análisis de von Neumann, el paso máximo admisible (MATS) del esquema semiimplícito de la fricción (el de Bates, ec. 11) es **menor** que el del CFL en los tres casos probados: «the theoretical and simulated MATS are smaller than the CFL condition, which agrees qualitatively with the empirical fact that **the CFL condition is an optimistic stability condition** in practice». La variante con la fricción **totalmente implícita** es más estable: «far closer to the CFL condition than that of the semi-implicit one».
- **Alcance de la prueba:** flujo uniforme 1D en pendiente con n = 0,03; calados de 0,1, 1 y 2 m; pendientes de 0,001 a 0,01; Δx de 100 a 10 000 m. **No se probó a 2 m ni en 2D.**
- **«Implícito» se refiere solo a la fricción.** La continuidad sigue siendo explícita, así que ninguna de las dos variantes escapa del CFL de las ondas de gravedad. No es una palanca de régimen.
- **La variante totalmente implícita cuesta lo mismo:** tiene una fórmula explícita cerrada (ecs. 12–14), sin iteraciones.
- **Trabajo de seguimiento:** [Tanaka et al. 2019, *HRL* 13(2):28–33](https://www.jstage.jst.go.jp/article/hrl/13/2/13_28/_article/-char/en) (leído en el original) añade dos cosas:
  - el semiimplícito «may lead to incorrect numerical solutions if the temporal resolution is not high»: con Δt grande, su caudal depende de la resolución (ec. 16 de 2017);
  - en su prueba (h = 0,1 m, Δx ≥ 100 m) la variante totalmente implícita y su esquema nuevo (+15 % de tiempo) tienen un paso admisible mayor que el CFL, hasta ~4 veces según su figura 1. Atribuyen esa holgura a que la ecuación de momento no es totalmente explícita y no la analizan.
- **Consecuencia para nosotros (ESTIMACIÓN):** cambiar la fricción de G a la forma totalmente implícita es barato (mismo coste por celda, horas de trabajo) y podría permitir un α mayor. La ganancia esperable está entre ×1 y ×4, sin medir a 2 m. Es una ganancia de constante, como dice el estado del arte, pero con el signo corregido: **hoy el semiimplícito está por debajo del CFL**, no por encima.

### 3.3 Coste de la subrejilla (Casulli 2009, Volp 2013, 3Di) — **parcialmente leído; CORRECCIÓN de la cita**
- **La cifra de «~5 % del coste».** Viene de Sehili et al. (2014), pero el estado del arte la cita con un enlace que **no es de Sehili**: [par.nsf.gov/servlets/purl/10187154](https://par.nsf.gov/servlets/purl/10187154) es **Kennedy et al. 2019, «Subgrid theory for storm surge modeling», *Ocean Modelling* 144:101491**. Kennedy escribe: «Sehili et al. (2014) implemented results from Casulli (2009) and Casulli and Stelling (2011) to examine storm surge flooding around Hamburg and found that the subgrid system delivered similar accuracy to the standard shallow water equations, but with around 5% of the cost» (leído en el original de Kennedy; **Sehili no se ha leído**). Kennedy añade que Sehili calculaba la fricción con el calado y la velocidad medios, sin la integral sobre el relieve fino.
- **Volp, van Prooijen y Stelling (2013), en el original** (capítulo 2 de la [tesis de Volp, 2017](https://www.vliz.be/imisdocs/publications/ocrd/300563.pdf)):
  - **Qué calcula sobre la subrejilla:** volumen de la celda (ec. 2.8), área mojada de cada cara (ec. 2.10) y fricción con una «profundidad de fricción» que supone pendiente de fricción uniforme y dirección de flujo uniforme en cada cuarto de celda (ecs. 2.17–2.20); advección conservativa del momento.
  - **Integración en el tiempo:** «semi-implicit for the friction term and fully explicit for the advection. The time step is therefore limited by the CFL condition based on velocity». El método θ para la advección y la gravedad; el sistema no lineal se resuelve con la iteración de Newton de Casulli, «with a rigorous proof of the convergence». En los ejemplos θ = 1 (estacionario).
  - **Canal compuesto:** píxel de 1 × 1 m frente a celda de 60 × 63 m. Coste **0,01–0,02 %** del modelo fino, con desviación del caudal < 1 %; el modelo grueso sin subrejilla en la fricción se desvía hasta un −30 %.
  - **Curva en U:** píxel de 1 m, celdas de 5, 10, 30 y 50 m. Coste «only few percent» del fino. Sin subrejilla, la sobreelevación se equivoca más de un 40 % (10 m) y hasta un 65 % (30 m).
  - **Límite declarado:** el tamaño de la celda gruesa lo limita la escala de la dirección del flujo («if small scale flow directions have to be resolved, a small coarse grid is required»).
  - **Resumen del EGU 2011** ([EGU2011-6027](https://meetingorganizer.copernicus.org/EGU2011/EGU2011-6027.pdf), leído): en el Escalda Occidental, «accelerated by more than a factor ten, with less than 1% deviation».
- **Casulli (2009): original no leído** (el repositorio de la Universidad de Trento devolvió 403). Lo que se sabe viene de Volp (tablas de volumen y Newton anidado) y de resúmenes (tablas de búsqueda para la fracción mojada en función de la cota).
- **3Di, documentación** (la antigua docs.3di.lizard.net redirige ahora a [docs.ranawaterintelligence.com](https://docs.ranawaterintelligence.com/h_subgrid.html), leída):
  - cota del agua uniforme en cada celda;
  - volúmenes en tablas con interpolación lineal;
  - en las caras, «for each pixel pair, the maximum value is used» para el nivel de intercambio;
  - los elementos estrechos que no caen en el borde de la celda no se detectan (*channel leaking*); se arregla con refinado cuaternario (una cara no puede medir menos de la mitad de su vecina) o con obstáculos lineales con cota de coronación;
  - en terreno con pendiente, el área mojada se sobrestima y la fricción se subestima con el ajuste por defecto ([flujo superficial](https://docs.ranawaterintelligence.com/h_surfaceflow.html); [rejilla](https://docs.ranawaterintelligence.com/h_computational_grid.html)).
  - **Los cauces en diagonal no se tratan en las páginas leídas.** El esquema temporal no se describe en ellas; las referencias son Casulli (2009), Casulli y Stelling (2011), Stelling (2015) y Volp et al. (2013).
- **Consecuencia para nosotros:** las cifras publicadas (5 %, 0,01–0,02 %, «unos pocos por ciento», ×10) son de relaciones fino/grueso de 25 a 3800 y de esquemas semiimplícitos con pasos largos. **No se trasladan a G.** Para una subrejilla de 8 m sobre 2 m (relación 16, explícita) vale la cuenta propia del estado del arte (~64 veces menos trabajo, ESTIMACIÓN), que es coherente con lo medido para la 8 m agregada en GPU (×100).

### 3.4 Otras comprobaciones hechas de paso
- **[Bates 2010](http://catalytics.asia/wp-content/themes/catalytics/flood/Bates%20et%20al%202010%20new%20lisflood.pdf):** las «inestabilidades en damero» se describen allí para los modelos de almacenamiento difusivos con paso grande, no para la forma inercial. La inestabilidad con poca fricción de la forma inercial es la de n = 0,01 del resumen.
- **[Cozzolino et al. 2019](https://arxiv.org/pdf/1904.12564)** (original leído): sección 1.14.

### Correcciones para `estado-del-arte-agua.md` (para la sesión principal; este documento no lo edita)
1. §«El cuello de botella»: «α ≈ 0,7» → «α entre 0,2 y 0,7 (Bates 2010, ec. 14); con 0,7 las cifras de subpasos son una cota inferior». Añadir el enlace al artículo (DOI) además del resumen de Fathom.
2. Familia 1, punto de Tanaka y Yoshioka: invertir el sentido. El límite real del semiimplícito es **más estricto** que el CFL («the CFL condition is an optimistic stability condition»); la variante totalmente implícita de la fricción es más estable, con el mismo coste. Solo cambia la fricción: no escapa del CFL de gravedad.
3. Familia 8: la cifra «~5 % del coste» es de Sehili et al. (2014) **citado por Kennedy et al. (2019)**; el enlace par.nsf.gov es de Kennedy. Añadir las cifras de Volp leídas en el original (0,01–0,02 % y «unos pocos por ciento») y su límite (Δt por el CFL de la velocidad si la advección es explícita).
4. Familia 8, «Riesgo principal»: según la documentación de 3Di, el riesgo es más amplio que el meandro en diagonal: cualquier elemento más estrecho que la celda que no caiga en una cara (muro, escalón de terraza, edificio) deja pasar el agua. Añadirlo, con el enlace nuevo (docs.ranawaterintelligence.com).
5. Enlace de 3Di: docs.3di.lizard.net redirige a docs.ranawaterintelligence.com.

## 4. Mapa de paquetes coherentes
Cada paquete combina método, resolución y fenómenos. Están ordenados **del más realista al más barato**. No se recomienda ninguno. Coste a 4 km en la máquina de referencia; «velocidad» con la mediana y el presupuesto GPU de 4 ms (o CPU de 250 ms/s).

### Paquete 0. Referencia de laboratorio (no jugable)
- **Qué es:** aguas someras completas (con advección, Godunov) a 0,5 m; infiltración de Richards; freático 3D; sedimento con Exner.
- **Coste (ESTIMACIÓN):** la 0,5 m explícita sola ya es ×64 sobre G: ~0,15x en pico y ~0,003x en la tormenta, sin contar la advección ni el suelo; 977 MB solo de agua.
- **Sirve para:** ser la vara de medir de los demás paquetes (ya lo es la 0,5 m de los spikes).
- **Renuncia:** a jugar.

### Paquete 1. Máximo realismo jugable: G a 2 m con todos los fenómenos lentos
- **Método:** G a 2 m en todo el mapa (como ahora) más:
  - infiltración Green–Ampt dentro del paso hidrológico (1.7);
  - evaporación como flujo (1.10);
  - freático 2D en celda de 32 m con afloramientos (1.9);
  - acequias como canales de cara (subrejilla solo en las caras con obra, 1.15);
  - erosión y sedimento con aceleración morfológica en el paso diario (1.11);
  - almacenamiento de microdepresiones (1.6);
  - fricción totalmente implícita (3.2).
- **Coste (ESTIMACIÓN):** cauce 3,1–4,1 ms (MEDIDO) +15–40 % por los añadidos → **~7–10x en pico**, ~30x en estiaje; tormenta 0,2–0,9x (MEDIDO, G sola) o ~0,5–1,5x con L; a 8 km, ~2–5x en pico y ~0,05x en la tormenta; GPU mínima ~5–8x en pico.
- **Renuncia:** velocidad en crecida y, sobre todo, en tormenta (se pierde tiempo real durante horas de mundo); física del agua rápida (1.14); microtopografía de menos de 2 m (solo en volumen); el mismo resultado entre máquinas (2.7).
- **Choca con:** hidrología regla 18 (la erosión, fuera del MVP); D37 si los afloramientos se consideran manantiales; el anti-pilar si se lee como «física de fluidos real». Pide especificar `agua/obras-hidraulicas` y `agua/riego`.

### Paquete 2. La especificación aprobada tal como está
- **Método:** G a 2 m, cubo diario de FAO-56, acuífero por tramos de 500 m, sin erosión.
- **Coste (MEDIDO):** 0,96 / 2,8–3,9 / 3,1–4,1 ms → 41x / 10–14x / 9,8–12,8x; tormenta 0,22–0,90x; asentamiento no explícito, 0,6 s.
- **Renuncia:**
  - acequias de menos de 2 m: o geometría aparte (B4) o no llevan agua;
  - freático con forma, pozos con nivel local y manantiales;
  - infiltración durante la tormenta y evaporación continua (preguntas abiertas 4 y 6 de hidrología);
  - erosión;
  - velocidad en la tormenta.
- **Choca con:** nada aprobado. Es la base de la que salen los demás.

### Paquete 3. Subrejilla de 8 m explícita sobre relieve de 2 m (candidata A del estado del arte)
- **Método:** G a 8 m con tablas cota→volumen (16 cotas de 2 m por celda) y perfiles de cara a 2 m; lámina, extensión y cota publicadas a 2 m (η plana en la celda). Los fenómenos lentos, como en el paquete 2 o el 1.
- **Coste (ESTIMACIÓN):** tormenta 2–4 ms → **≥ 10x**; cauce < 1 ms → > 40x; 8 km, tormenta ~8–16 ms (~2,5–5x) y cauce ≥ 10x; tablas de 30–60 MB a 4 km.
- **Fidelidad:** **no medida**. El 8 m sin subrejilla daba IoU 0,847; Volp, con relaciones fino/grueso mayores, cumple con < 1 % en caudal (FUENTE).
- **Renuncia:**
  - una sola cota del agua por celda de 8 m: dentro de 8 × 8 m no hay gradiente (rápidos y saltos dentro de la celda);
  - muros, escalones y edificios dentro de una celda gruesa dejan pasar el agua salvo que se lleven a las caras o se refine (2.1);
  - el riesgo del meandro en diagonal;
  - la velocidad del flujo a 2 m (el flow map sale de la cara de 8 m).
- **Choca con:** la premisa «agua 2D a 2 m» (pregunta 1 del estado del arte), y con la terraformación libre a 2 m si no se resuelve lo de los muros.

### Paquete 4. Subrejilla de 8 m semiimplícita en la cota (tipo 3Di; candidatas A + C del estado del arte)
- **Método:** el paquete 3 con paso semiimplícito en η (sistema de 5 puntos, iteraciones fijas, flujo cuantizado) y Δt de 10 a 60 s.
- **Coste (ESTIMACIÓN):** < 1 ms por resolución con 250 000 incógnitas (estado del arte); con Newton y 3–5 ciclos por paso, ~1–3 ms → **~13–40x incluso en la tormenta**; a 50x (300 pasos/s) cabría con Δt de 60 s si la resolución baja de ~0,8 ms (no comprobado).
- **Renuncia:**
  - las ondas rápidas, que se amortiguan (invisibles, sección 0);
  - el frente de crecida se suaviza con Δt grande;
  - riesgo de mojado y secado en la pendiente de 0,0008 (Stelling 2022);
  - todo lo del paquete 3.
- **Coste de desarrollo:** el más alto (solucionador multimalla en compute, Newton anidado de Casulli, despachos).
- **Choca con:** lo mismo que el paquete 3. Es el único paquete con agua 2D en todo el mapa que podría acercarse a 50x.

### Paquete 5. G a 2 m con lagos de nivel horizontal automáticos (candidata B)
- **Método:** G a 2 m; las celdas de agua quieta y profunda forman nodos con su curva volumen–cota, fuera del CFL.
- **Coste (ESTIMACIÓN del estado del arte):** pico ×1,0–1,3 (sin cambio de régimen); tormenta ×2–4 en subpasos → ~0,5–1x. Depende de dónde esté la h_max (medida P0, horas).
- **Renuncia:** el oleaje interno de los lagos (invisible); riesgo de saltos de nivel en las transiciones (hace falta histéresis).
- **Choca con:** posiblemente con la regla 6 («el agua no es una entidad») si el nodo se interpreta como un objeto (pregunta 2 del estado del arte). Es interno y no se publica.

### Paquete 6. 8 m agregada en GPU (la opción más simple)
- **Método:** G a 8 m con la cota media del bloque.
- **Coste (MEDIDO):** tormenta 1,05–1,79 ms (22–38x); cauce por debajo de 1 ms.
- **Renuncia (MEDIDO):** el cauce de 3 m desaparece en la media (IoU 0,847 en el hidrograma); charcos artificiales de 8 m; acequias, terrazas y muros de 2 m no existen para el agua; el pico de la tormenta, +22,6 % frente a 0,5 m.
- **Choca con:** la fidelidad fijada por el usuario y la terraformación a 2 m.

### Paquete 7. Equilibrio por cuencas, sin dinámica
- **Método:** cada día (o tras cada edición) se recalcula el estado de equilibrio: priority-flood con llenado y desborde de depresiones (Fill–Spill–Merge), enrutado del caudal por la pendiente y mapa de inundación por cota. El agua salta de un equilibrio a otro, con o sin interpolación visual.
- **Coste:** 0,13 s por km² en un hilo (MEDIDO, depresiones a 1 km) → ~2 s a 4 km por recálculo completo (ESTIMACIÓN; incremental, menos); cualquier velocidad.
- **Renuncia:**
  - la crecida como onda (llega de golpe al día siguiente);
  - la inundación transitoria de la tormenta (o se ve el estado final o nada);
  - el orden de llenado de las charcas;
  - un volumen un 12–19 % por debajo del explícito y las charcas pequeñas mal (MEDIDO).
  El pilar 3 se puede conservar con un balance por cuenca.
- **Choca con:** lo que el usuario rechazó como poco realista; sin zonas declaradas sí cumple. Es lo que suelen hacer los city builders sin agua dinámica (estado del arte, §10: sin fuentes detalladas).

### Paquete 8. 1D compuesta con mapa de cota (S2) — excluido por el usuario
- **Coste (MEDIDO):** 318–373x en crecida.
- **Renuncia:** escorrentía de ladera, remanso sin zona 2D, cauces nuevos abiertos por el jugador; IoU 0,86 y retraso del 10–17 %.
- **Choca con:** la premisa «sin red de entidades ni zonas declaradas» (decisión del usuario, 2026-11-27). Se lista solo como referencia de coste.

### Tabla resumen
| Paquete | Pico | Tormenta 100 % | 8 km (pico / tormenta) | Fidelidad | Principales renuncias | Medido o estimado |
|---|---|---|---|---|---|---|
| 0. Laboratorio | ~0,15x | ~0,003x | — | Referencia | Jugar | Estimado |
| 1. G + todos los fenómenos lentos | ~7–10x | 0,2–0,9x (L: ~0,5–1,5x) | ~2–5x / ~0,05x | Hidrograma cumple | Velocidad en tormenta y crecida; agua rápida | Base medida, añadidos estimados |
| 2. Especificación aprobada | 9,8–12,8x | 0,22–0,90x | ~5–6x / ~0,06x | Hidrograma cumple | Acequias < 2 m, freático, erosión, tormenta lenta | Medido (8 km estimado) |
| 3. Subrejilla 8/2 m explícita | > 40x | ≥ 10x | ≥ 10x / ~2,5–5x | No medida | Cota única por 8 m; muros y escalones internos; diagonales | Estimado |
| 4. Subrejilla 8/2 m semiimplícita | ~13–40x+ | ~13–40x | — | No medida | Ídem + frentes suavizados; mojado y secado en pendiente suave; desarrollo alto | Estimado |
| 5. G + lagos de nivel | ~10–13x | ~0,5–1x | — | ≈ G | Transiciones; encaje con la regla 6 | Estimado |
| 6. 8 m agregada | > 40x | 22–38x | — | No cumple (0,847) | Cauce, acequias, terrazas, muros | Medido |
| 7. Equilibrio por cuencas | Cualquiera | Cualquiera | Cualquiera | −12–19 % en volumen | Toda la dinámica | Medido en parte |
| 8. 1D + mapa de cota | 318–373x | No aplica | — | IoU 0,86 | Excluido por premisa | Medido |

### Módulos de fenómenos que se pueden añadir a casi cualquier paquete (ESTIMACIÓN)
| Módulo | Coste añadido | Qué gana el jugador | Compatible con |
|---|---|---|---|
| Fricción totalmente implícita (Tanaka y Yoshioka) | 0 por celda; ×1–×4 en el paso (sin medir) | Velocidad | 1, 2, 3, 5 |
| Infiltración Green–Ampt dentro del paso hidrológico | < 1 % | Escorrentía que responde a la vegetación y al suelo dentro de la tormenta | Todos menos 7 y 8 |
| Evaporación como flujo | < 1 % | Arroyo que mengua poco a poco | Todos |
| Almacenamiento de microdepresiones por celda | < 1 % | Volumen retenido de la tormenta realista | Todos |
| Freático 2D de 32 m con afloramientos | < 1 ms diario en CPU | Manantiales y humedales que aparecen con la recuperación; pozos con nivel local | Todos |
| Acequias como canal de cara | Pequeño (caras especiales) | Riego con acequias de 0,5–1 m | 1, 2, 5 (en 3 y 4 salen de las tablas de cara) |
| Erosión con MORFAC en el paso diario | +30–60 % si va por subpaso; poco si va al paso diario, más las ediciones de terreno | Cárcavas, colmatación, cauces que se mueven | 1, 2, 3, 5 |
| Paso local en el tiempo (L) | +10–12 % en el cauce (MEDIDO); ×2,4 en la tormenta | Tormenta menos lenta | 1, 2, 5 |
| Núcleo de coma fija (mismo resultado entre máquinas) | +20–50 % | Guardados y repeticiones idénticos en cualquier equipo | Todos |

## Medidas baratas que separarían paquetes (propuesta, sin decidir)
- **P0 del estado del arte** (horas): dónde está la h_max que fija el CFL. Separa el paquete 5 de los demás.
- **Fricción totalmente implícita en la gemela de CPU** (horas): ¿cuánto sube α a 2 m sin perder fidelidad? Afecta a los paquetes 1, 2 y 5.
- **Subrejilla de 8 m en la gemela de CPU** con el hidrograma, la tormenta y un caso con un muro y una terraza dentro de una celda gruesa (días): separa el paquete 3 del 2 y mide el riesgo de 2.1.
- **Acequia de 0,5 y 1 m como canal de cara** a 2 m (horas a un día): decide si el paquete 2 puede llevar riego fino sin bajar la celda.

## Preguntas abiertas
1. **[PREGUNTA] ¿«Lo más realista posible» se mide por lo que ve el jugador o por las ecuaciones?** Cambia el orden de los paquetes de la sección 4 (Tensión de partida; sección 0).
2. **[PREGUNTA] ¿La erosión entra en el alcance del agua (aunque sea después del MVP), o el ejemplo del pilar 1 («talar la ladera aumenta la erosión justo debajo») se cumple por otra vía?** Hidrología, regla 18 (Tensión de partida; 1.11).
3. **[PREGUNTA] ¿Se quiere que el freático pueda aflorar (manantiales o humedales emergentes), o D37 («no hay manantial») lo excluye también como fenómeno emergente?** (1.9).
4. **[PREGUNTA] ¿Qué ancho mínimo de acequia o canal tiene que llevar agua (0,5 m, 1 m, 2 m)?** Decide si basta la celda de 2 m o hace falta un canal subcelda; es una pregunta para la futura especificación de `agua/obras-hidraulicas` (1.15).
5. **[PREGUNTA] ¿Hace falta el mismo resultado entre máquinas distintas?** Hidrología, regla 17, hoy admite tolerancia (2.7).

Preguntas del estado del arte que este documento informa sin cerrarlas: la 1 (celda de 8 m con relieve de 2 m: ver 2.1 y el riesgo de muros y terrazas) y la 2 (nodos de nivel horizontal y la regla 6: paquete 5).

## Fuentes
Leídas en el original:
- Bates, Horritt y Fewtrell 2010, *J. Hydrology* 387:33–45: [copia del artículo](http://catalytics.asia/wp-content/themes/catalytics/flood/Bates%20et%20al%202010%20new%20lisflood.pdf); [DOI](https://doi.org/10.1016/j.jhydrol.2010.03.027).
- Tanaka y Yoshioka 2017, *JASSE* 4(2):162–175: [J-STAGE](https://www.jstage.jst.go.jp/article/jasse/4/2/4_162/_article).
- Tanaka et al. 2019, *Hydrological Research Letters* 13(2):28–33: [J-STAGE](https://www.jstage.jst.go.jp/article/hrl/13/2/13_28/_article/-char/en).
- Volp 2017, tesis (capítulo 2 = Volp, van Prooijen y Stelling 2013, *WRR* 49:4126–4135): [VLIZ](https://www.vliz.be/imisdocs/publications/ocrd/300563.pdf); resumen del [EGU 2011](https://meetingorganizer.copernicus.org/EGU2011/EGU2011-6027.pdf).
- Kennedy et al. 2019, *Ocean Modelling* 144:101491: [NSF PAR](https://par.nsf.gov/servlets/purl/10187154).
- Cozzolino et al. 2019, *Adv. Water Resources*: [arXiv 1904.12564](https://arxiv.org/pdf/1904.12564).
- 3Di/Rana: [subrejilla](https://docs.ranawaterintelligence.com/h_subgrid.html), [flujo superficial](https://docs.ranawaterintelligence.com/h_surfaceflow.html), [rejilla](https://docs.ranawaterintelligence.com/h_computational_grid.html).

Leídas en resumen o de forma secundaria:
- Shaw et al. 2021, LISFLOOD-FP 8.0: [GMD](https://gmd.copernicus.org/articles/14/3577/2021/gmd-14-3577-2021.html).
- de Almeida et al. 2012 y de Almeida y Bates 2013 (vía [FloodCast, arXiv 2403.12226](https://arxiv.org/pdf/2403.12226) y Cozzolino 2019).
- Sehili et al. 2014 (vía Kennedy 2019).
- Casulli 2009, *IJNMF* 60:391–408 (vía Volp y resúmenes; el original devolvió 403).
- Roelvink 2006, MORFAC: [UNESCO Open Science](https://open-science.unesco.org/records/xz83w-ds418).
- Fenómenos: [USGS, Circular 1139](https://www.usgs.gov/publications/ground-water-and-surface-water-a-single-resource); [Tarboton, *Rainfall-Runoff Processes*](https://hydrology.usu.edu/RRP/pdfs/RainfallRunoffProcesses.pdf); [EPA, modelos de infiltración](https://www.epa.gov/water-research/infiltration-models); [FAO-56](https://www.fao.org/4/x0490e/x0490e00.htm); [NRCS NEH 630, cap. 11](https://damtoolbox.org/wiki/National_Engineering_Handbook:_Chapter_11_-_Snowmelt); [HEC-RAS 5.0, manual de referencia](https://uon.sdsu.edu/HEC-RAS_5.0_Reference_Manual.pdf); [Kleinschmidt, vertederos en HEC-RAS](https://therassolution.kleinschmidtgroup.com/ras-post/weir-equations-in-hec-ras/).
- Las demás (Mei 2007, Štava 2008, Jan 2018, ParFlow, Fill–Spill–Merge, etc.) son las del estado del arte, con sus enlaces.

Datos propios: los cuatro spikes del agua (`relacionados`).
