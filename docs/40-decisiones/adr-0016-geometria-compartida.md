---
titulo: ADR-0016 — Geometría compartida entre simulación y herramientas
sistema: transversal
estado: aprobado
fecha: 2026-12-02
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/revision-arquitectura-2026-12-02.md, docs/20-arquitectura/determinismo.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, prototypes/geometria-uniones/README.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0003-comandos.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0006-entidades.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0010-publicacion-a-la-vista.md, docs/40-decisiones/adr-0011-presentacion-sin-godot.md]
sustituye:
---

# ADR-0016 — Geometría compartida entre simulación y herramientas

## Resumen
Lo que el jugador traza (caminos, terreno, acequias, zonas, edificios) debe verse antes del clic exactamente como se construirá, y validarse con las mismas reglas que al aplicar el comando. Se propone una biblioteca de geometría del dominio en `Simulation`, en enteros de milímetro y determinista, que usan por igual los manejadores de comandos y la vista previa; el fantasma se calcula en el fotograma, en el hilo principal, y la validación en un hilo de trabajo de `Presentation` sobre una captura inmutable de la publicación, con la misma función de evaluación del dueño y la huella de ADR-0003.

## Fecha de la decisión
Pendiente (borrador del 2026-12-02).

## Última verificación
2026-12-02: contrastado con los ADR 0002, 0003, 0004, 0006, 0008, 0010 y 0011 aprobados y con las decisiones del usuario del 2026-12-02 (`revision-arquitectura-2026-12-02.md`).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-trazado-001 | Geometría del fantasma: servicio síncrono y determinista con el mismo cálculo que la simulación; coste medido en el peor plano | D1 (una sola biblioteca), D6 (fantasma síncrono en el fotograma), Rendimiento y criterio 4 |
| TR-trazado-003 | Uniones robustas: partición sin solape con cota e identificador estable, en doble precisión, con batería de tests propia | D2 (rejilla de milímetro, predicados exactos), D4 (partición topológica, forma canónica, identificadores), criterio 2 |
| TR-trazado-004 | Posiciones de la presentación a la simulación en doble precisión y en una sola dirección | D2: se cuantizan **una vez** a enteros de milímetro al resolver el punto y ya no vuelven. Cambia la letra del TR («doble precisión» → «enteros de milímetro»; ver Propagaciones) por la decisión del usuario del 2026-12-02 |
| TR-trazado-009 | Resolución de puntos a caras (E2) y de celdas de una forma (E1), con el mismo cálculo en la herramienta y en la simulación | D5 |
| TR-trazado-010 | Consulta de la vista previa pura: versión del estado, motivos como código estable con parámetros, una consulta en vuelo con coalescencia, «calculando», hilo y estado de error; también los tres planos de la extensión | D7 y D8 |
| TR-trazado-012 | Ajuste del trazo libre a curvas suaves con el radio mínimo, antes de buscar uniones | D3 |
| TR-cam-008 | Representación de la red (nodos, tramos, curvas y su muestreo), geometría del paso y búsqueda de pilares junto a un camino | D3 (red y muestreo), D4 (uniones), D10 (pilares y primitivas del paso). El **uso** de la geometría del paso en el coste de ruta es de ADR-0014: cobertura parcial |
| TR-terra-011 (resto) | Cálculo incremental del plano fuera del hilo principal | D9. El orden fijo de las celdas ya es de ADR-0008 D1 |
| Premisas | `Simulation` en C# puro y determinista; valores en `data/`; presentación que solo lee y envía comandos | D1, D2, D8, Pautas |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | No aplica (solo `Simulation` y `Presentation`, C# puro) |
| Ensamblado | `Simulation` (biblioteca y evaluadores), `Presentation` (herramienta, imán, consulta) |
| Capa | Núcleo y Presentación |
| APIs de Godot usadas | Ninguna. El dibujo del fantasma, la malla y el campo de distancias del enfoque C son de ADR-0017 (TR-trazado-007) |
| Verificación | No hace falta Context7: no se cita ninguna API del motor |
| Qué probar antes de dar por buena la decisión | Los criterios 1 a 7; en especial el coste de la consulta (4 y 5), que ningún spike ha medido |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0002 (hilos, hash), ADR-0003 (D2, D6, D7, D8, D9), ADR-0004 (D5, D6, D10 y la decisión del 2026-12-02 sobre `float`), ADR-0006 (tablas e identificadores), ADR-0007 (parámetros en `data/`), ADR-0008 (celda, caras, trozos, `ITerrainReader`), ADR-0010 (publicación, interés), ADR-0011 (`Presentation`). Todos aprobados |
| Permite | ADR-0014 (rutas: usa la red y las primitivas del paso), ADR-0017 (dibujo del fantasma, del plano y de los caminos a partir de los polígonos publicados), ADR-0020 (esquina en diagonal de la acequia, S-7) |
| Bloquea | Las historias de las herramientas de trazado (base y extensión), de la red de caminos y de sus uniones, y la vista previa de terraformación |
| Nota de orden | No espera a ningún spike (revisión del 2026-12-02). ADR-0005 no le afecta: la geometría no usa azar (los tests de propiedades inyectan su semilla). Pide notas posteriores en ADR-0010 y ADR-0011 (Propagaciones) |

## Contexto
### Problema
Las herramientas de trazado prometen que «la unión de la vista previa es la misma que se construye» y que la validación no duplica reglas. Hoy no está decidido: qué geometría es de la simulación y cuál solo de la vista; en qué números se calcula; cómo se representan trazos, curvas y uniones; cómo se resuelven a celdas y caras; en qué hilo corre la consulta y contra qué estado; y cómo se garantiza que vista previa y aplicación den lo mismo.

### Restricciones (técnicas, de rendimiento, de las premisas)
- **ADR-0002:** la simulación corre en su hilo; lo que cruza hilos es una lista cerrada (D7). La consulta de vista previa no puede mutar estado ni entrar en el hash (D11).
- **ADR-0003:** la única validación con autoridad es la del dueño al aplicar (D2); la vista previa es una consulta de solo lectura; el comando del jugador lleva la huella de la evaluación y el dueño la recalcula **con la misma función** (D7). Un plano de acequias o de zonas es un comando y uno de edificios son N en lote (D6). Deshacer solo existe en la herramienta (D9).
- **ADR-0004 y decisión del 2026-12-02:** reales en `double` con `DetMath`; `float` prohibido en `Simulation` (salvo el caudal del agua); **geometría pública en enteros de milímetro**; las decisiones discretas no comparan trascendentes (D10); de `double` a entero con función propia.
- **ADR-0008:** celda de 2 m, caras este y sur con índice `2 × i + d`, altura `int32` en 0,1 mm, trozos de 16 × 16, orden canónico por índice, `ITerrainReader`/`ITerrainEditor`; N1 (celda ocupada de una cara con acequia).
- **ADR-0010:** la vista solo lee publicaciones inmutables; `PathVertex` en milímetros enteros; el interés de la vista (D8) es lo único que va de la vista a la publicación.
- **ADR-0011:** estado de la herramienta, historial, imán, vista previa y causas viven en `Presentation`, sin Godot y probados sin motor; `Game` solo dibuja.
- **Especificaciones:** geometría del fantasma en el mismo fotograma (unos 16 ms) y validación asíncrona con percentil 95 < 100 ms para un plano de 1 km (trazado, «Respuesta»; CA-83, CE-88); una consulta en vuelo, coalescencia, «calculando», error (regla 11); la huella solo cuenta motivos estructurales (regla 4); sin drenaje: una acequia no cruza un camino de tierra (`cara_ocupada`), dos acequias comparten celda pero no cara (`cara_con_canal`); límites de las uniones en `data/` (caminos, regla 1), uniones cercanas fusionadas (U2) y plataforma en ladera (U1).

### Spike
Sin spike propio. El prototipo `prototypes/geometria-uniones/` (PROCEED con el enfoque C, aspecto aprobado por el usuario el 2026-11-29) midió la **forma** de las uniones: sin huecos ni solapes, determinista en 27 pares caso × enfoque, construcción de la red de un caso en 0,03–0,3 ms (tiempos orientativos; solo tramos rectos, una semilla de terreno). El coste de la **consulta** de vista previa y el del plano de terraformación no se han medido: son los criterios 4 y 5, que se miden en la primera historia; si fallan, se vuelve a la alternativa 2 de D7 antes de seguir.

## Decisión
`[decisión del usuario, 2026-12-02 en D1–D10; el usuario decide]`. Cada punto dice su recomendada; las alternativas están más abajo.

### D1. Qué geometría es del dominio y cuál de presentación
**Recomendada: una biblioteca pura `TheGrass.Simulation.Geometry` (módulo de `src/Simulation`, sin ensamblado nuevo), que usan los manejadores de comandos y, a través de la referencia `Presentation → Simulation` de ADR-0011, las herramientas.**

| Es del dominio (`Simulation`, entra en la huella o en el estado) | Es de presentación (`Presentation`, nunca en el estado) | Es de `Game` (ADR-0017) |
|---|---|---|
| Forma canónica de un trazo; ajuste del trazo libre; muestreo de curvas; reglas de enganche de caminos (regla 1: unirse a un nodo a menos de `separacion_nodos_min_m`); polígonos de tramos y uniones, su partición, cota e identificadores; huella en celdas y caras; E1 y E2; punto del eje más cercano (pilares); evaluación de un plano (clases, causas, costes) y su huella | Punto bajo el cursor y proyección; guías de alineación; imán (distancias en píxeles y elección del candidato); estado de la herramienta e historial; cola de consultas, «calculando» y error; texto de las causas | Mallas, campo de distancias para el shader (enfoque C), materiales, conversión de milímetros a `float` al dibujar |

La regla que lo separa: **todo lo que decide qué se construye, qué celdas o caras toca o cuánto cuesta es del dominio**; todo lo que ayuda a apuntar es de presentación. El imán y las guías producen un punto (o una referencia a un nodo o tramo); a partir de ahí manda el dominio.

### D2. Números: rejilla de milímetro, predicados exactos, `double` solo en lo derivado
- **Coordenadas públicas:** `Mm2` (x, z en `int32`, milímetros desde la esquina (0, 0) del mapa; 8 km = 8 000 000, cabe). Alturas en la unidad de ADR-0008 D2 (`int32`, 0,1 mm). Todo lo que entra en un comando, en el estado, en la publicación o en la huella está en esos enteros. Ningún `float`; ningún `double` cruza una interfaz pública.
- **Una sola cuantización y en una sola dirección:** `Presentation` redondea el punto resuelto (tras la guía y el imán) a `Mm2` una vez; desde ahí fantasma, validación, comando y aplicación usan ese mismo entero. La simulación nunca devuelve posiciones a la herramienta para que las reenvíe.
- **Decisiones discretas en enteros exactos:** orientación, lado de una recta, punto en polígono, orden angular de las ramas, celda y cara de un punto, comparación con un radio o un ángulo mínimo. Se calculan en `long` (productos de diferencias ≤ 6,4 × 10¹³) o, donde hagan falta tres factores, en `Int128`. Los ángulos de `data/` (`union_angulo_min_grados`) se convierten al cargar en un par entero (coseno y seno escalados) y se comparan por producto escalar y vectorial: ninguna trascendente en una comparación (ADR-0004 D10).
- **Puntos derivados** (intersecciones, desplazamientos del eje, tangencias, muestreo de arcos, rasante): se calculan en `double` solo con `+ − × ÷` y `Sqrt` (lista permitida de ADR-0004 D6) y se **redondean al milímetro con una única función** (`GeoRound`, con comprobación de rango, D10 de ADR-0004). Tras el redondeo, toda decisión posterior parte del entero. Si alguna vez hace falta una trascendente, es de `DetMath` con sus vectores dorados.
- `tolerancia_geometrica_m` (trazado, Parámetros) se convierte a milímetros enteros al cargar y es el único umbral de «mismo punto» o «colineal»; nunca menos de 1 mm.
- **Relación con «doble precisión» (TR-trazado-003 y 004):** el requisito del usuario (2026-11-22) pedía no perder precisión. El milímetro entero con predicados exactos lo cumple con más garantía que el `double` (no hay casi-colineales que cambien de lado entre equipos) y es lo que fijó la decisión del 2026-12-02. La letra de los dos TR se actualiza en el registro (Propagaciones).

### D3. Trazos, curvas y red
- **Forma canónica de un trazo (`Stroke`):** lista ordenada de puntos de control y, entre cada dos, un tramo primitivo. Cada punto es un `Mm2` más, si procede, su **ancla** (identificador de un nodo existente, o de un tramo existente con el punto sobre su eje) y su altura fijada. **Solo hay dos primitivas: recta y arco de circunferencia.** El arco se guarda como (inicio, fin, flecha con signo en milímetros): la flecha es la distancia del punto medio del arco a la cuerda, positiva a la izquierda; recta = flecha 0; |flecha| ≤ media cuerda (un arco de más de 180° se parte en dos). Es compacto, entero y siempre coherente (no hay un centro que pueda no cuadrar con los extremos).
- **Radio mínimo en enteros:** r ≥ r_min ⇔ c²/4 + f² ≥ 2·|f|·r_min (c cuerda, f flecha), exacto en `long`.
- **Modos de caminos (regla 2):** Recto → rectas. Curva tangente → un arco definido por la tangente de salida del tramo anterior y el punto final. Curva de tres puntos → uno o dos arcos tangentes entre sí (biarco) definidos por inicio, punto de control y final. Libre → ajuste (abajo). «La herramienta la abre hasta el radio mínimo» es la misma función: si el arco pedido es más cerrado, se sustituye por el de `radio_curva_min_m` y la parte queda marcada «ajustado».
- **Ajuste del trazo libre (TR-trazado-012):** entrada, las muestras del cursor ya en `Mm2`; (1) simplificación de Douglas-Peucker con tolerancia de `data/` `[decisión del usuario, 2026-12-02, parámetro nuevo tolerancia_trazo_libre_m, provisional 0,5 m, de herramientas de trazado]`; (2) ajuste de biarcos entre los puntos que quedan, con continuidad de tangente; (3) radio mínimo aplicado como arriba; (4) después, y no antes, búsqueda de uniones. Es una función pura de `Simulation.Geometry` que llama la herramienta; **el comando lleva el resultado canónico (rectas y arcos), no las muestras**: la simulación no repite el ajuste, solo valida el radio y lo demás, y una repetición no depende de que el algoritmo de ajuste cambie.
- **Muestreo de arcos:** por **mitades sucesivas** (2ⁿ cuerdas iguales; el punto medio de cada subarco sale de la cuerda y la flecha con `Sqrt`), hasta que la flecha de cada cuerda sea ≤ `tolerancia_muestreo` (valor técnico interno, 10 mm, con comentario; no cambia el juego, solo la suavidad). n se decide en enteros. Los vértices se redondean al milímetro. El perfil longitudinal de caminos (cada `separacion_nodos_min_m` / 4) se toma sobre esa polilínea por longitud acumulada.
- **Red de caminos (TR-cam-008):** tablas de ADR-0006 en orden de identificador: **nodos** (id, `Mm2`, altura) y **tramos** (id, nodo A, nodo B, lista de primitivas, ancho en mm, tipo). Eso, y solo eso, es estado: entra en el hash y en el guardado. La polilínea muestreada, los polígonos, las celdas que ocupa y el índice por trozo son **derivados**: se reconstruyen al cargar y se actualizan por edición (test «reconstruido = incremental», como en ADR-0008 D6).
- **Comandos:** un plano de caminos lleva sus `Stroke` canónicos, ancho, tipo y modos; uno de zonas, celdas por tramos de fila (ADR-0003 D6); uno de acequias, **la lista de caras ya resuelta** en orden de trazo (la simulación valida que es una cadena conexa, no la vuelve a resolver); uno de edificios, celda de anclaje, orientación y tipo.

### D4. Uniones y cruces: forma canónica
- **Camino–camino.** La del prototipo, enfoque C, que caminos (regla 1) ya adopta: por unión, una plataforma (núcleo con esquinas redondeadas de `union_radio_esquina_m`, tope `union_tangente_max_m`) y una tira por rama. **Partición topológica:** todas las piezas de un plano comparten una lista de vértices `Mm2` y se refieren a ellos por índice; dos piezas vecinas comparten los mismos vértices de su borde común, así que no hay huecos ni solapes por construcción y no por coincidencia numérica.
- **Forma canónica:** ramas en orden angular exacto (cuadrante y producto vectorial) empezando por la del tramo de menor identificador; contorno de cada pieza en sentido antihorario empezando por su vértice menor en (z, x); piezas en orden (identificador de nodo o tramo, clase de pieza). La huella y el hash de la malla salen de esa forma.
- **Identificador estable:** la pieza de una unión es (id del nodo); la de un tramo, (id del tramo); en una **unión compuesta** (U2: uniones a menos de `union_distancia_min_m`), el menor id de sus nodos, que se conservan. En un plano sin confirmar los identificadores son provisionales, por posición en el plano; los definitivos los da el dueño al aplicar.
- **Cota:** cada vértice de pieza lleva altura. La plataforma es un plano inclinado, horizontal de lado y en rampa en el sentido de la ladera (U1), definido por tres enteros; la rasante de las ramas llega a él en `union_rampa_m`. Se calcula en `double` y se redondea a la unidad de altura.
- **Límites** (`union_angulo_min_grados`, `union_ramas_max`, razón de anchos): se comprueban en enteros y dan causas estables; el caso T, X, Y, estrella, anillo, lateral y anchos distintos del catálogo de trazado es la batería del criterio 2.
- **Camino–acequia.** No hay forma de unión: sin drenaje, la acequia no cruza un camino de tierra. Se resuelve **en la rejilla**, no con polígonos: una cara es `cara_ocupada` si alguna de sus celdas está en la capa de ocupación con edificio, camino de tierra, pozo o shaduf (extensión, tabla de causas); bajo una pasarela la celda no está ocupada por el camino y la cara es válida. En el otro sentido, un camino cuya huella pisa una celda bloqueada por N1 no es construible con la causa de ocupación del dueño.
- **Acequia–acequia.** La unión es una **celda** con tres o más caras con canal; no se guarda, se deriva de la tabla de caras (ADR-0008 D4). Compartir cara es `cara_con_canal` en la segunda. Su forma visible y su hidráulica son de ADR-0020 y ADR-0017.
- **Huella de un camino en celdas:** `[decisión del usuario, 2026-12-02]` la unión de (a) las celdas cuyo centro cae en algún polígono y (b) las celdas que atraviesa el eje, para que un sendero de 1,5 m sobre celdas de 2 m no quede con huecos. La regla de qué cuenta como «celda del camino» es de `logistica/caminos`; aquí se fija solo que es una función de D5.

### D5. Resolución a celdas y caras
Todo en enteros, con el centro de la celda (x, y) en (2000·x + 1000, 2000·y + 1000) mm.
- **E1, celdas de una forma:** recorrido por filas; una celda entra si su centro está dentro del polígono, con regla de borde **semiabierta** (el centro justo en un borde izquierdo o superior entra; en uno derecho o inferior, no), para que dos formas adyacentes nunca compartan ni dejen celdas. Salida: tramos de fila ordenados (fila, x inicial, x final), que es el formato del comando de zona.
- **Celdas que atraviesa una polilínea:** recorrido entero de rejilla (variante «supercubierta» de Bresenham), en orden de avance.
- **E2, caras de un trazo de acequia:** entre las celdas de dos puntos de control consecutivos, recorrido entero de rejilla que da una **cadena 4-conexa** de celdas (las caras son las que separan cada dos consecutivas); cuando el segmento pasa por una esquina, se entra por la celda cuyo centro queda más cerca del segmento y, en empate, por la de menor índice. El primer punto es el arranque. **Esquina en diagonal:** `[decisión del usuario, 2026-12-02]` la función admite un modo que emite el paso en diagonal en vez de las dos caras; queda apagado hasta que ADR-0020 (prototipo S-7) decida si el solver lo admite.
- Estas funciones son las únicas que convierten formas en celdas o caras; la herramienta y el manejador llaman a la misma.

### D6. Fantasma: síncrono, en el fotograma, incremental
- La **geometría** del fantasma (forma ajustada del tramo desde el último nodo al punto resuelto, sus uniones con lo existente, lo que cambia en el tramo anterior y en el camino tocado, y su partición) la calcula `Presentation` en el hilo principal, en el mismo fotograma, llamando a `Simulation.Geometry` con: el plano en curso, el punto resuelto y la red publicada cerca del cursor.
- **Incremental:** las piezas del plano ya colocado se guardan por versión del plano; por fotograma solo se rehacen el tramo fantasma y las uniones que toca. Si el punto resuelto no cambia, no se recalcula.
- **Presupuesto (provisional, a medir):** ≤ 2 ms de CPU en el percentil 95 por fotograma en el peor plano de CA-83 (1 km, 40 nodos), dentro de los 16 ms. La cota fina (rasante sobre el terreno) y los cortes no son del fantasma síncrono: llegan con la consulta (D7); el fantasma se dibuja sobre el terreno con la cota de la réplica.
- La red que lee es la publicada (D8). El resultado es exactamente el que tendrá el clic porque el clic usa el mismo punto entero y la misma función.

### D7. Consulta de vista previa: hilo de trabajo sobre una captura de la publicación
**Recomendada (alternativa 1).** La validación y los costes se calculan en **un hilo de trabajo de `Presentation`**, contra una **captura inmutable** de lo publicado, ejecutando el **evaluador del dueño**, que es código de `Simulation` (D8). No toca el hilo de simulación ni su estado.
- **Captura (`WorldCapture`):** se toma en el hilo principal al lanzar la consulta. Contiene: copia de los trozos de las capas que el plano toca más un margen (relieve, columna, ocupación, zonas; 1 KB por trozo y capa `int32`), reutilizados de la captura anterior si su versión no cambió; y **referencias** a los objetos inmutables publicados (red de caminos con sus piezas, tabla de caras con canal, huellas de edificios y obras). Lleva el **paso** de la publicación de la que sale.
- **Petición y resultado:** `PreviewRequest` (id de plano, versión del plano, plano canónico, captura) → `PreviewResult` (id y versión del plano, paso del estado, por parte: clase —construible, ajustado, no construible— y motivos como **código estable con parámetros enteros**; costes; notas de hoy; datos propios del plano, como el perfil de solera o las celdas inválidas; huella; estado: correcto o error).
- **Una en vuelo y coalescencia:** hay como mucho una consulta en ejecución y una pendiente; una petición nueva sustituye a la pendiente; al terminar la que corre se lanza la pendiente. El resultado de otro plano o de una versión ya superada del mismo plano se descarta, salvo para mostrar el resumen marcado «calculando». La lógica de «calculando» va por versiones, no por reloj.
- **Entrega:** el hilo de trabajo deja el resultado en una casilla que `Presentation` recoge en `OnFrame`; no hay retrollamadas fuera del hilo principal. **Cancelación** cooperativa entre tramos cuando hay una pendiente.
- **Error:** una excepción del evaluador se captura en el hilo de trabajo y vuelve como estado «error»: la validez queda desconocida y confirmar no envía nada hasta una consulta correcta (regla 11).
- **Ejecutor inyectado:** `IPreviewExecutor`, con una versión en línea (tests y herramientas sin hilos: mismo resultado, sin carreras) y una con hilo dedicado.
- **Confirmar (regla 4):** se lanza una consulta sobre la publicación más reciente; si la clase, los códigos de motivo o el coste necesario difieren de lo que el jugador veía, no se envía y se muestra la diferencia. Si coinciden, el comando sale por el buzón con la huella (ADR-0003 D7). Al aplicar, el dueño evalúa con la misma función sobre el estado real; si la huella no coincide, rechaza entero.
- **Objetivo:** percentil 95 < 100 ms para el plano de CA-83 y el de CE-88 en la máquina de referencia `[decisión del usuario, 2026-12-02: provisionales; la máquina de referencia la fija rendimiento.md; aquí no se inventa]`; captura ≤ 0,5 ms en el hilo principal por consulta (provisional, a medir).

### D8. Validación compartida: un evaluador por dueño, dos lectores
- Cada dueño de un tipo de plano (caminos, terraformación, obras hidráulicas, zonas, edificios) implementa en su módulo de `Simulation` un **evaluador puro**: `Evaluate(plano, lectores) → evaluación`. No tiene estado, no muta nada y solo lee por **interfaces de lectura** (`ITerrainReader` de ADR-0008 y las equivalentes de red, caras, ocupación, zonas y existencias).
- **El manejador del comando llama a ese mismo evaluador** en su `CanApply` con los lectores del estado real; la vista previa lo llama con los lectores de la captura. No existe otra implementación de las reglas: las causas, sus códigos y sus parámetros son los mismos por construcción.
- **Los lectores de la captura viven en `Simulation`** (`TheGrass.Simulation.Preview`), junto a los tipos de publicación en que se apoyan, y se prueban allí contra los del estado (criterio 1).
- **La huella** es el hash de 64 bits (función y escritor de ADR-0002) de la parte **estructural** de la evaluación en forma canónica: clase y código de motivo de cada parte, en orden de parte, y coste necesario. Quedan fuera los números dentro de un motivo y las notas de hoy (agua, existencias, acuífero), como pide la regla 4. El evaluador marca cada dato como estructural o nota; no lo decide la herramienta.
- **Lo que un evaluador lee debe estar publicado.** Lo que hoy no publica nadie y hace falta (red de caminos con piezas, tabla de caras con canal, columna completa de los trozos del plano) se publica así: lo que cambia poco, como objeto inmutable por referencia (forma B de ADR-0010); la columna completa, solo para los trozos de la **región de interés de la herramienta abierta**, declarada con `ViewInterest` (ADR-0010 D8). Un test de arquitectura impide que un evaluador reciba otra cosa que interfaces de lectura.
- **Órdenes en cola en pausa:** el estado publicado no las incluye. `[decisión del usuario, 2026-12-02]` la herramienta pasa al evaluador, como parte de la petición, los planos propios aún no aplicados (en cola o confirmados en este paso), y el evaluador los trata como ya existentes para ocupación y uniones; al aplicar, el orden de ADR-0003 resuelve lo que cambie y la huella lo detecta.

### D9. Plano de terraformación fuera del hilo principal (resto de TR-terra-011)
- El plano de terreno (celdas de cada tramo en orden canónico, altura objetivo F1, volúmenes de corte y relleno, taludes y muros, material por estrato) es la parte cara: se calcula **dentro de la consulta de D7**, en el hilo de trabajo, nunca en el principal.
- **Incremental por tramo:** el resultado se guarda por tramo (`tamano_tramo_m`) con la clave (geometría del tramo, versiones de los trozos que toca). Al mover el cursor solo se recalculan los tramos cuya clave cambia; el resto se reutiliza de la consulta anterior. El resultado incremental es idéntico al completo (criterio 3).
- En el hilo principal solo queda el contorno del plano (D6) y aplicar el resultado inmutable cuando llega. Lo mismo vale para la terraformación que pide un camino de rasante fija.

### D10. Alineación, imán y primitivas de consulta
- **Guías de alineación** (paralela, perpendicular, ángulo, distancia): solo de `Presentation`, con sus parámetros de `data/`. Calculan en `double` y entregan el punto resuelto, que se cuantiza (D2). No son estado ni van en el comando: el comando lleva el punto, no la guía.
- **Imán:** `Presentation` busca candidatos en la red publicada (índice por trozo) con la primitiva compartida `ClosestPointOnAxis`, mide en píxeles con la proyección del fotograma (`distancia_iman_px`, topes en metros, `metros_por_pixel_max_trazado`) y entrega **un ancla** (id de nodo, o id de tramo y punto del eje en `Mm2`). El comando lleva identificadores y milímetros, nunca píxeles.
- **Enganche del dominio:** las reglas de caminos que unen sin imán (pasar a menos de `separacion_nodos_min_m` de un nodo, unión cerca del extremo de un tramo, reutilizar un camino paralelo) las aplica el evaluador, en milímetros, también cuando el imán está apagado. El fantasma las muestra porque llama a la misma función.
- **Pilares junto a un camino (TR-cam-008):** `ClosestPointOnAxis` sobre la polilínea muestreada, con el índice por trozo para acotar candidatos, y la tolerancia en milímetros.
- **Primitivas del paso (TR-cam-008, para ADR-0014):** `[decisión del usuario, 2026-12-02; la confirma ADR-0014]` el paso en diagonal mide 2828 mm (2000·√2 redondeado; constante geométrica) y su pendiente es la diferencia de altura entre esa distancia; un muro es una entidad de cara (ADR-0008 D6) y corta el paso que cruza esa cara; un paso en diagonal solo existe si las cuatro caras que tocan la esquina están libres de muro.

### Diagrama
```
 Game (Godot) ── cursor, cámara ──► Presentation (hilo principal)
                                     │ punto resuelto → Mm2 (una vez)
                                     │ D6: fantasma síncrono ──► Simulation.Geometry (puro)
                                     │ D7: captura + PreviewRequest
                                     ▼
                          hilo de vista previa (Presentation)
                                     │ evaluador del dueño (Simulation) sobre lectores de captura
                                     ▼
                          PreviewResult (paso, clases, causas, costes, huella)
                                     │ confirmar: comando + huella → buzón (ADR-0003)
                                     ▼
 Simulation (su hilo), fase 1: mismo evaluador sobre el estado real → aplica o rechaza
```

### Interfaces
Internas, sin versión; nombres orientativos. Nada de esto es `ModApi` (un mod traza con comandos; ADR-0021).
```csharp
namespace TheGrass.Simulation.Geometry;

public readonly record struct Mm2(int X, int Z);                       // millimetres from map origin
public readonly record struct Anchor(AnchorKind Kind, int EntityId);    // None | Node | Segment
public readonly record struct StrokePoint(Mm2 Position, Anchor Anchor, int? HeightTenthMm);
public readonly record struct Primitive(int SagittaMm);                 // 0 = line; signed, left positive
public sealed class Stroke { /* ordered StrokePoint[] and Primitive[] between them */ }

public static class StrokeFitting   { /* free stroke -> lines and arcs, min radius enforced */ }
public static class ArcSampling     { /* halving subdivision, Sqrt only, rounded to mm */ }
public static class JunctionBuilder { /* pieces sharing one vertex list; canonical order */ }
public static class GridResolve     { /* E1 row runs, supercover cells, E2 face chain */ }
public static class AxisQueries     { /* ClosestPointOnAxis */ }

namespace TheGrass.Simulation.Preview;

public interface IPlanEvaluator<TPlan>   // one per owner, stateless, pure
{
    void Evaluate(in TPlan plan, IWorldReaders world, PlanEvaluation result);
}
public sealed class PlanEvaluation      // parts (class, reason code, int params), cost, notes, Fingerprint()
{ }
public sealed class WorldCapture : IWorldReaders { public long Step { get; } }

namespace TheGrass.Presentation.Tools;

public interface IPreviewExecutor { void Submit(PreviewRequest request); bool TryTake(out PreviewResult result); }
```

### Pautas de implementación
**Debe:**
- Toda posición horizontal pública es `Mm2`; toda altura, `int32` en 0,1 mm. El punto resuelto se cuantiza una vez, en `Presentation`.
- Toda decisión discreta de geometría (lado, dentro o fuera, orden, celda, cara, límite) se toma en enteros exactos.
- Todo punto derivado se calcula con `+ − × ÷` y `Sqrt` y pasa por `GeoRound` antes de usarse en una decisión.
- Las piezas de un plano comparten una lista de vértices y se refieren a ellos por índice.
- Formas a celdas o caras, solo con `GridResolve`.
- El manejador de un comando de plano llama en `CanApply` al mismo `IPlanEvaluator` que la vista previa, y compara la huella.
- Un evaluador solo recibe interfaces de lectura y es puro: misma entrada, misma evaluación.
- La consulta de vista previa corre fuera del hilo principal, sobre una `WorldCapture`; el fantasma, en el principal y dentro de su presupuesto.
- Los límites y tolerancias de diseño salen de `data/`, convertidos a enteros al cargar.
- Lo derivado de la red (muestreo, piezas, celdas, índices) se puede reconstruir y no entra en el hash ni en el guardado.

**No debe nunca:**
- Usar `float`, `System.Numerics` de coma flotante simple ni trascendentes de `System.Math` en `Simulation.Geometry` ni en un evaluador.
- Comparar un ángulo o una distancia calculados con trascendentes para decidir algo.
- Reimplementar en `Presentation` o en `Game` una regla de construcción, un límite de unión o una resolución a celdas.
- Leer el estado de la simulación desde la consulta, tomar un cerrojo de la simulación o escribir en lo capturado.
- Enviar en un comando píxeles, `double` o muestras sin ajustar del trazo libre.
- Meter en la huella números internos de un motivo o notas de agua y existencias.
- Entregar un resultado de vista previa por retrollamada fuera del hilo principal.

## Alternativas consideradas
### D1. Dónde vive la geometría
- **A (recomendada): módulo `Simulation.Geometry` en el ensamblado `Simulation`.** Pros: una sola implementación; sin ensamblado nuevo; `Presentation` ya referencia `Simulation`. Contras: la herramienta depende de tipos internos de `Simulation`.
- **B: ensamblado propio `TheGrass.Geometry`.** Pros: frontera nítida y reutilizable por herramientas. Contras: ensamblado nuevo (lo decide el usuario) y `DetMath` tendría que bajar a él o duplicarse. No recomendada ahora; se puede extraer después sin cambiar contratos.
- **C: geometría duplicada en la vista con tests de equivalencia.** Incumple TR-trazado-001 y 009 («el mismo cálculo»). Descartada.

### D2. Números
- **A (recomendada): enteros de milímetro, predicados exactos, `double` solo en derivados con redondeo único.** Pros: mismo resultado en todos los equipos; sin casos casi-degenerados; cumple la decisión del 2026-12-02. Contras: los vértices derivados se mueven hasta 0,5 mm (invisible; el ancho se mide con ≤ 2 % de error en el prototipo); hay que escribir los predicados con cuidado del rango.
- **B: `double` en metros de extremo a extremo** (como el prototipo). Pros: código más directo. Contras: decisiones discretas sobre casi-iguales, tolerancias por todas partes y geometría pública que no es entera. Contradice la decisión del 2026-12-02. No recomendada.
- **C: punto fijo para todo, también los derivados.** Pros: sin `double`. Contras: raíces e intersecciones en punto fijo, más código y más error; ADR-0004 ya permite `double` con `Sqrt`. No recomendada.

### D3. Curvas
- **A (recomendada): rectas y arcos de circunferencia (flecha entera).** Pros: el radio mínimo es una comparación; el borde desplazado de un arco es otro arco (ancho exacto); muestreo solo con `Sqrt`. Contras: la curva de tres puntos y el trazo libre necesitan biarcos.
- **B: Bézier cuadráticas o cúbicas.** Pros: natural para «punto de control». Contras: el radio mínimo y el desplazamiento no son exactos; longitud por integración. No recomendada.
- **C: spline de Catmull-Rom por los puntos.** Mismos contras que B y menos control de tangencia en las uniones. No recomendada.

### D7. Dónde corre la consulta
- **1 (recomendada): hilo de trabajo de `Presentation` sobre una captura de la publicación.** Pros: no puede tocar el estado ni el hash; no gasta tiempo del hilo de simulación (a 50x va saturado y el cierre del día tiene 50 ms); funciona igual en pausa; no cambia la lista de ADR-0002 D7. Contras: todo lo que lee un evaluador debe publicarse; dos familias de lectores (estado y captura) que hay que probar iguales; el resultado va un paso o dos por detrás (lo cubre la huella).
- **2: la simulación atiende la consulta entre dos pasos** (como guardar o calcular el hash). Pros: lee el estado real con los lectores de siempre; nada nuevo que publicar. Contras: añade un cruce de hilos a ADR-0002 D7 (nota en un ADR aprobado); roba tiempo a los pasos justo a velocidades altas; la latencia depende de lo que dure el paso en curso; hay que probar que no muta. Es la **salida de reserva** si el criterio 5 falla o lo publicado no alcanza.
- **3: síncrona en el hilo principal.** Incumple TR-terra-011 y el presupuesto del fotograma con planos de 1 km. Descartada.
- **4: réplica completa de la simulación para la vista previa.** Memoria y complejidad sin beneficio. Descartada.

### D8. Reglas compartidas
- **A (recomendada): un evaluador puro por dueño, llamado por el manejador y por la vista previa.**
- **B: validador ligero en la herramienta y validación completa solo al aplicar.** El jugador vería planos válidos que luego se rechazan; incumple «sin duplicar las reglas». Descartada.

## Consecuencias
### Positivas
- Lo que se ve es lo que se construye: misma función, mismos enteros, mismas causas.
- La geometría es reproducible entre equipos y no añade riesgo al hash.
- La consulta no puede estropear la simulación ni frenarla.
- Los evaluadores se prueban sin hilos ni motor; la herramienta, con el ejecutor en línea.
- El comando de caminos es pequeño y estable frente a cambios del ajuste del trazo libre.

### Negativas (costes aceptados)
- Hay que publicar más (red con piezas, caras con canal, columna en la región de interés) y mantener los lectores de la captura.
- `Presentation` deja de ser de un solo hilo: tiene un hilo de trabajo acotado (nota en ADR-0011).
- Los predicados enteros y el redondeo único exigen disciplina y una batería de tests grande.
- La curva de tres puntos y el trazo libre se convierten en biarcos: la forma puede diferir levemente de la que dibujaría una Bézier.
- La letra de TR-trazado-003 y 004 («doble precisión») cambia.

## Riesgos
- Un evaluador necesita algo que no está publicado → la regla «lo que se lee se publica» más el test de arquitectura; si crece demasiado, alternativa 2 de D7.
- Los lectores de la captura divergen de los del estado → criterio 1 (misma huella sobre los mismos planos) en cada dueño.
- Rechazos «el resultado ha cambiado» frecuentes a velocidades altas por el desfase de la publicación → la huella solo lleva lo estructural; se cuenta la tasa de rechazos en las pruebas de juego.
- El redondeo al milímetro crea piezas degeneradas (aristas de longitud 0, triángulos de área 0) en uniones muy agudas → se eliminan en la forma canónica y los límites de `data/` las alejan; casos degenerados en la batería.
- Desbordamiento en predicados con tres factores → `Int128` y tests en los bordes del mapa de 8 km.
- El coste real del fantasma o de la consulta supera el presupuesto (no medido; el prototipo solo tenía rectas) → criterios 4 y 5 antes de construir las herramientas completas; piezas en caché por versión; reducir el margen de la captura.
- La esquina en diagonal de E2 depende de ADR-0020 → modo apagado hasta entonces; el contrato no cambia.
- La huella de caminos en celdas de 2 m puede no coincidir con lo que caminos quiera como «celda del camino» → pregunta abierta 4.
- Copias de trozos en cada captura generan basura → reutilización por versión y arrays de un conjunto; se mide en el criterio 5.

## Rendimiento
- **CPU, hilo de simulación:** sin coste por paso nuevo, salvo publicar la red y las caras cuando cambian (objeto inmutable, solo al editar) y evaluar en `CanApply` al aplicar un plano (una vez por comando, en la fase 1).
- **CPU, hilo principal:** fantasma ≤ 2 ms (percentil 95) por fotograma en el peor plano; captura ≤ 0,5 ms por consulta. Provisionales, a medir.
- **CPU, hilo de vista previa:** percentil 95 < 100 ms por consulta (CA-83, CE-88); un solo hilo.
- **Memoria:** captura de un plano de 1 km: del orden de 100 a 300 trozos × 4 capas × 1 KB ≈ 0,4–1,2 MB, más la columna completa de esos trozos; piezas en caché del plano, del orden de cientos de KB. Red publicada: un objeto por versión.
- **Carga:** reconstruir lo derivado de la red (muestreo, piezas, celdas) al cargar; proporcional a la longitud de caminos.
- **Guardado:** solo nodos y tramos con sus primitivas enteras; nada derivado.

## Determinismo y mods
- La geometría es función pura de enteros; los derivados usan solo operaciones exactas de IEEE 754 y un redondeo único: mismo resultado en todo equipo. Sin azar, sin reloj.
- La consulta no escribe estado ni entra en el hash; sus resultados no se registran. Lo que entra en una repetición es el comando con sus enteros y su huella.
- El hilo de vista previa no afecta a la reproducibilidad: SimCli y los tests no lo usan.
- Mods: no se expone nada en `ModApi` aquí. Un tipo de plano de un mod necesitaría registrar su evaluador (ADR-0021).

## Migración
No hay código que migrar (`src/` es un esqueleto). El prototipo no entra en `src/`: sirve de referencia para los casos y los umbrales K1–K7.

## Criterios de validación
1. **Misma resolución en vista previa y aplicación:** para cada dueño, un test genera planos (catálogo y propiedades con semilla inyectada), publica el estado, evalúa con los lectores de la captura y con los del estado, y exige **la misma evaluación y la misma huella**; y que aplicar el comando produce exactamente las piezas, celdas y caras que mostraba la vista previa.
2. **Uniones:** batería propia con el catálogo de trazado (T, X, Y, estrella, anillo, lateral, anchos distintos, ladera, uniones compuestas, degenerados): suma de áreas de las piezas = área del contorno, en enteros; cada arista interior usada dos veces en sentidos opuestos; identificadores estables al reconstruir; límites de `data/` como causas.
3. **Determinismo:** hash de piezas, celdas y caras idéntico en dos construcciones, en reconstrucción frente a incremental (red y plano de terraformación), y entre los equipos de la prueba de ADR-0004; vectores dorados del muestreo de arcos y del ajuste del trazo libre.
4. **Coste del fantasma:** percentil 95 ≤ 2 ms por fotograma con el plano de CA-83, medido fuera de la integración continua.
5. **Coste de la consulta:** percentil 95 < 100 ms (CA-83 y CE-88) y captura ≤ 0,5 ms; sin crecimiento de memoria en 1000 consultas seguidas.
6. **Pureza:** el hash del estado no cambia con la herramienta abierta y consultas en curso; test de arquitectura: sin `float` ni trascendentes en `Simulation.Geometry`, evaluadores solo con interfaces de lectura.
7. **Consulta:** con el ejecutor en línea, tests de coalescencia (una en vuelo, última pendiente), descarte por plano y versión, «calculando», error y confirmación con huella distinta.

Si 4 o 5 fallan tras optimizar, se revisa D7 (alternativa 2) antes de aprobar las historias que dependen de ello.

## Propagaciones
Para la sesión principal; este ADR no edita nada más.
- **Registro TR:** TR-trazado-003 y 004, «doble precisión» → «enteros de milímetro con predicados exactos»; TR-terra-011, resto a ADR-0016; TR-cam-008, parcial (el uso del paso, a ADR-0014). `vision-general.md`, fila 15: añadir TR-terra-011 (resto) y quitarlo de la fila 16.
- **ADR-0010 (nota posterior):** publicar la red de caminos con sus piezas y la tabla de caras con canal como objetos inmutables; `ViewInterest` con la región de la herramienta abierta para la columna completa.
- **ADR-0011 (nota posterior):** `Presentation` tiene un hilo de trabajo para la vista previa, que solo toca capturas inmutables; el resto sigue en el principal.
- **ADR-0008 (nota posterior):** la frase de D1 «las posiciones del mundo llegan en `double` en metros» pasa a «en enteros de milímetro» para lo que no va por índice de celda.
- **`interfaz/herramientas-de-trazado` (base y extensión), `/propagate-design-change`:** «Pendiente de arquitectura» resuelto por este ADR; «doble precisión» en «Precisión» y «Geometría de uniones robusta»; parámetro nuevo `tolerancia_trazo_libre_m`; E2 con cadena 4-conexa hasta ADR-0020.
- **`logistica/caminos`:** tipo de curva (rectas y arcos), muestreo y definición de «celda del camino» (pregunta 4).
- **`mundo/terraformacion`:** «cálculo incremental del plano fuera del hilo principal» resuelto aquí.
- **`determinismo.md` y `capas.md`:** el hilo de vista previa y el módulo `Simulation.Geometry`.
- **ADR pendientes que lo usan:** 0014 (primitivas del paso), 0017 (dibujo), 0020 (diagonal).

## Revisión previa (sin subagentes, por las reglas de la sesión)
- **Lente de C# y separación de capas:** no cita APIs de Godot; `Simulation` no conoce `Presentation`; el hilo de trabajo es .NET puro detrás de `IPreviewExecutor`. Nota menor a Riesgos: basura de las capturas. Sin bloqueos.
- **Lente de arquitectura:** cubre los ocho TR encargados (TR-cam-008 parcial, dicho); no contradice ningún ADR aprobado, pero pide tres notas posteriores (0008, 0010, 0011). Veredicto propio: CONCERNS menores, por el coste sin medir (criterios 4 y 5). No sustituye a `/architecture-review`.
- **Sincronía con las especificaciones:** nombres de causas (`cara_ocupada`, `cara_con_canal`) y parámetros (`union_*`, `separacion_nodos_min_m`, `radio_curva_min_m`, `tolerancia_geometrica_m`, `distancia_iman_px`) iguales a los de las especificaciones. Diferencias: «doble precisión» y el parámetro nuevo `tolerancia_trazo_libre_m` (en Propagaciones).

## Recomendación
Aprobar D1–D10 con las recomendadas, y medir los criterios 4 y 5 en la primera historia de la herramienta de caminos antes de construir el resto.

**Decisión del usuario: pendiente.**

## Decisión del usuario
**2026-12-02.** El usuario confirma las diez recomendadas (D1–D10, preguntas 1–10 de abajo). Aprobado el 2026-12-02; las `[PREGUNTA]` que quedan en el cuerpo remiten a estas decisiones, ya cerradas.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D1: ¿módulo `Simulation.Geometry` dentro de `Simulation` (recomendada) o ensamblado propio?
2. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D2: ¿se acepta cambiar «doble precisión» de TR-trazado-003 y 004 por enteros de milímetro con predicados exactos? Recomendada: sí (sigue la decisión del 2026-12-02).
3. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D3: ¿curvas como rectas y arcos, con biarcos para tres puntos y trazo libre (recomendada), o Bézier? Y parámetro nuevo `tolerancia_trazo_libre_m` (0,5 m provisional).
4. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D4: huella de un camino en celdas de 2 m: ¿centros dentro más celdas que atraviesa el eje (recomendada)? La define `logistica/caminos`.
5. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D5: E2 como cadena 4-conexa con la diagonal apagada hasta ADR-0020 (recomendada).
6. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D7: ¿consulta en un hilo de `Presentation` sobre una captura de la publicación (recomendada), o atendida por la simulación entre pasos?
7. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D7: máquina de referencia y presupuestos provisionales (fantasma 2 ms, captura 0,5 ms, consulta 100 ms). Recomendada: los de aquí hasta medir.
8. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D8: en pausa, ¿la vista previa cuenta los planos propios en cola como existentes (recomendada)?
9. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. D10: primitivas del paso (diagonal de 2828 mm, muro como cara, diagonal solo con la esquina libre). Recomendada: sí, a confirmar en ADR-0014.
10. Cerrada (decisión del usuario, 2026-12-02), recomendada confirmada. El comando de acequias lleva las caras ya resueltas y el de caminos los trazos canónicos (recomendada), en vez de puntos de control sin resolver.
11. Abierta (2026-12-21, nota posterior de esa fecha). [PREGUNTA] ¿Los nodos de inicio y fin de las curvas generadas o ajustadas valen también para las acequias, cuyo estado son caras (ADR-0020)? Hasta decidirlo, solo caminos.

## Notas posteriores
- **2026-12-03 (admin, choques del manifiesto; decisión del usuario; sin cambiar el texto anterior).** Los identificadores de entidad son **`long`** (ADR-0006 D1), no `int`. En «Interfaces», `Anchor(AnchorKind Kind, int EntityId)` se lee como `Anchor(AnchorKind Kind, long EntityId)`; lo mismo vale para cualquier identificador de nodo o de tramo de este ADR (anclas, red, comandos y piezas). Los ordinales de contenido y los índices de fila no son identificadores de entidad y no cambian.
- **2026-12-03 (admin, acequias con trazado libre; decisión del usuario; sin cambiar el texto anterior).** La herramienta de acequias usa el **trazo libre de D3** y el resto de modos, con la misma libertad que la de caminos (rectas y arcos tangentes en milímetros, radio mínimo, aquí el del tipo de acequia; guías e imán). Lo que se resuelve en **D5** (E2) es por tanto una curva, no solo segmentos entre puntos de control. La **resolución a caras con el largo real del trazo en cada celda** (opción SC del spike S-7, generalizada) es de **ADR-0020** (pendiente, con el spike S-7c), también lo que lleven el comando y el estado además de la lista de caras de D3 para que la malla siga la curva. El enlace en diagonal de E2 **sigue apagado**.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Cierra la nota anterior (ADR-0020 D2, aprobado el 2026-12-03). (1) **D5:** E2 se resuelve sobre la polilínea en milímetros del trazo canónico (arcos por mitades hasta 10 mm), como cadena 4-conexa, con la **regla de ida y vuelta**: si el trazo vuelve por la cara que acaba de cruzar, se quitan la excursión y sus dos cruces, y su largo sigue contando en `T`. El **largo por cara** es la parte uniforme del trazo, `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm, sin largo mínimo ni fusión de caras. La diagonal sigue apagada. (2) **D3, comando de acequias:** lleva el trazo canónico, el tipo, la pendiente, las soleras fijadas y la lista de caras resuelta; el manejador **resuelve el trazo con la misma función y rechaza el comando si la lista no coincide** (donde D3 dice que la simulación no la vuelve a resolver, vale esto). El largo por cara no viaja. Las soleras fijadas en puntos intermedios no parten el trazo; un cambio de tipo, sí. (3) **Radio mínimo de acequia:** `radio_curva_min_acequia_m` = **2 m** en los dos tipos, rango de validación 2–50 m, en `data/` por tipo.
- **2026-12-07 (admin, ADR-0014 aprobado; sin cambiar el texto anterior).** Las primitivas del paso de **D10 quedan confirmadas** por ADR-0014 D2, con la decisión del usuario del 2026-12-05 (G1): la diagonal junto a una celda ocupada sin muro **sí** se permite.
- **2026-12-07 (admin, decisión del usuario: ADR-0026; sin cambiar el texto anterior).** El parámetro `union_angulo_min_grados` y el motivo de rechazo `union_angulo` son nombres en español; en código y en `data/` se usan `junction_min_angle_deg` y `junction_angle`. La correspondencia está en el [glosario de identificadores](../20-arquitectura/glosario-de-identificadores.md), «Límites de las uniones».
- **2026-12-14 (admin, decisión del usuario D117; sin cambiar el texto anterior).** Lo que la **ficha de un sitio** tiene que pedir a la simulación (velocidad por sentido y su desglose, motivo de paso, uso, escalón abierto, clima) se pide igual que la vista previa de D7: **funciones de consulta puras de cada dueño** en `Simulation`, de solo lectura, sobre la captura, en el hilo de trabajo de `Presentation`, y el resultado se recoge en `OnFrame`. No se publica cada fotograma lo que solo mira una ficha abierta. Lo que una consulta lee sigue la regla de D8 (debe estar publicado, por la región de interés de la ficha abierta) y cada consulta se prueba contra el estado, como los lectores de la captura.
- **2026-12-20 (admin, decisión del usuario: alternativa A del arquitecto, historia herramientas 062; sin cambiar el texto anterior).** El **corte de las piezas y la triangulación del plano ya colocado** (las piezas «guardadas por versión del plano» de D6, segundo punto) se calculan en el **hilo de trabajo de D7** y no en el hilo principal, con el mismo patrón: como mucho una petición en vuelo y una pendiente, la nueva sustituye a la pendiente, el resultado de una versión superada se descarta, la entrega es una casilla que `Presentation` recoge en `OnFrame`, un fallo vuelve como estado y se avisa una vez por versión (no en cada fotograma), y el ejecutor en línea da el mismo resultado para tests y SimCli. Mientras llega el resultado se sigue dibujando el último. D6 mantiene **síncrona en el hilo principal** solo la geometría del **tramo fantasma**. Sigue habiendo **un solo hilo de trabajo**: el corte del plano y la validación de D7 comparten hilo y cola. El ejecutor con hilo dedicado de D7 debe ser un hilo propio (no el grupo de hilos compartido) con cancelación cooperativa y parada al cerrar la herramienta o la partida. Motivo: medido en un plano de 600 m (1858 vértices), el corte y la triangulación cuestan 0,93 ms con la máquina libre, 1,8-2,1 ms en uso normal y 2,5-5,3 ms con carga, frente a los 2 ms de D6 (historia 059, CA-H059-3 parcial).
- **2026-12-21 (admin, decisiones del usuario del 2026-12-21; sin cambiar el texto anterior; TR-cam-008 y TR-trazado-012).** Aplica `production/informes/cambios-de-diseno/impacto-2026-12-21-curvas-automaticas-y-union-de-extremos.md` (revisión técnica CONCERNS atendida) y la regla 11 de `interfaz/herramientas-de-trazado` del mismo día.
  - **D10, enganche del dominio:** además de lo que dice D10, el evaluador une, también con el imán apagado, **el extremo de un trazo cuya superficie toca la de otro camino**. Se comprueba en enteros, `4·d² ≤ (w₁+w₂)²`, con w₁ el **ancho guardado** en mm del tramo existente (D3, red) y w₂ el del tipo del trazo nuevo, y d la distancia del extremo a su pie sobre el eje dado por `ClosestPointOnAxis`; la igualdad cuenta como unión. El punto de unión es ese pie. Si el pie queda a menos de `separacion_nodos_min_m` de un nodo, el extremo se une a ese nodo; si el extremo llega en ángulo rasante, se rechaza con `union_angulo_min_grados` (motivo `union_angulo`, sin motivo nuevo). Un tramo paralelo cuyo extremo no toca sigue siendo solape. No hay parámetro nuevo en `data/`.
  - **D3, nodos de curva:** una curva generada (redondeo de un quiebro del modo recto) o ajustada (modos curva y libre) lleva un nodo donde empieza y otro donde acaba; si la **cuerda** mide menos de `separacion_nodos_min_m` (c² < s², exacto en `long`, sin longitud de arco: D2 y ADR-0004 D6), un solo nodo en el **punto medio del arco**; un recto de menos de `separacion_nodos_min_m` entre un nodo de clic y una curva, o entre dos curvas, no lleva nodo y se funde en la curva. Esos nodos van **como puntos del `Stroke` canónico** que lleva el comando (como el resultado del ajuste en D3): el manejador no los deduce. Están sobre el eje, tienen dos ramas y **no forman plataforma (D4) ni unión compuesta**. Un clic intermedio anclado a un nodo o tramo parte el redondeo: el eje pasa por el nodo y cada lado se redondea aparte.
  - **Guardado y hash:** la red tiene más nodos y tramos por trazo, así que cambian su contenido guardado y su hash para lo trazado desde ahora. Los guardados anteriores, con tramos de varias primitivas, **siguen siendo válidos sin migrar** (D3 ya admite una lista de primitivas por tramo). El criterio 3 exige **vectores dorados nuevos** de los nodos de curva y del quiebro anclado, y el test «reconstruido = incremental» con nodos generados; si SimCli o el soak construyen caminos, cambia su línea base. La historia de los nodos de curva comprueba también ADR-0014 (nodos de tablero de una pasarela ordenados por id de tramo) si un redondeo puede caer en una pasarela.
  - **Esquina interior recta** (decisión del usuario, 2026-12-21): en un quiebro redondeado el eje sigue siendo el arco de radio mínimo; solo el dibujo del borde interior de la banda pasa a una esquina recta de un único ángulo. No cambia D3 ni la red; es forma de las piezas de la superficie.
  - **Acequias:** si los nodos de curva valen también para la subherramienta Acequia (D3 la reutiliza por ADR-0020) queda abierto: [PREGUNTA] (Preguntas abiertas, 11). Hasta decidirlo, solo caminos.
- **2026-12-22 (admin, decisiones del usuario del 2026-12-22; completa la nota del 2026-12-21 sin cambiar su texto; reglas 11 y 15 de `interfaz/herramientas-de-trazado` del mismo día).**
  - **D3, nodos de curva:** donde la nota anterior dice que el recto corto «entre dos curvas» se funde, vale esto: entre dos curvas seguidas separadas por menos de `separacion_nodos_min_m` hay **un único nodo**, en un extremo del recto que las separa, y cada curva queda entera a su lado. Si dos nodos generados seguidos quedan a menos de `separacion_nodos_min_m`, **se dejan juntos en uno** (el plano es construible; las curvas que quedan sin nodo entre ellas forman una sola pieza para borrar). Un nodo generado a menos de `separacion_nodos_min_m` de un nodo ya construido que no es el suyo **se rechaza con `separacion_nodos`**: no se une ni se quita en silencio.
  - **D10, enganche del dominio:** la unión de extremos de la nota anterior **cuenta como enganche** a efectos de `separacion_nodos`: un extremo que se une así a un nodo no se rechaza por estar a menos de `separacion_nodos_min_m` de él.
  - **Editar, borrar una curva:** borrar apuntando a una curva quita la curva completa y deja los rectos de antes y de después (con un solo nodo, sus dos mitades); apuntando a un recto, solo el recto. Borrar no se rechaza por la distancia entre los nodos que quedan. Mover un nodo de una curva **no la rehace**; si el arco baja del radio mínimo, el movimiento se rechaza. Comando provisional `roads.delete_curve` (glosario de identificadores).
- **2027-01-01 (admin, decisión del usuario: historia 036 de calidad de código; sin cambiar el texto anterior).** Precisa dónde vive cada pieza de **D7 y D8**, para que los sistemas y la vista previa no se usen en círculo. No cambia qué se evalúa ni con qué reglas.
  - **`TheGrass.Simulation.Preview`** guarda solo lo común a todos los planos: `IPlanEvaluator`, `PlanEvaluation` (con sus partes, motivos y costes) y `PlanFingerprint`. No usa ningún sistema.
  - **Cada dueño define en su carpeta el contrato de lo que lee su evaluador:** `IRoadPlanReaders` en `Roads` e `ITerraformingPlanReaders` en `World/Terraforming`, con las interfaces de lectura que necesitan. `IPlanEvaluator<TPlan>` pasa a `IPlanEvaluator<TPlan, in TReaders>`: un evaluador recibe solo el contrato de su dueño.
  - **`TheGrass.Simulation.Preview.Captures`** (carpeta `Preview/Captures`) está por encima de los sistemas y reúne lo que los junta: `IWorldReaders`, que hereda los contratos de los dueños, `WorldCapture` y los lectores de la captura. Donde D8 dice que estos viven en `TheGrass.Simulation.Preview`, vale esto. Ningún sistema la usa; solo la raíz de composición (`Session`), `Content` y `Presentation`.
  - **Acequias:** el plano, lo que la vista previa dice de él y las reglas que no leen la captura viven en `HydraulicWorks`. `DitchPlanEvaluator` y sus tres auxiliares leen la captura directamente y no por interfaces, como pide D8; mientras sea así, viven en `Preview/Captures`.
  - Lo vigila `FolderCyclesTests`, sin excepciones para estas carpetas.
- **2027-01-02 (admin, decisión del usuario: historia 024 de calidad de código; sin cambiar el texto anterior).** Excepción a D5 («formas a celdas o caras, solo con `GridResolve`»): la resolución de un trazo de **acequia** a caras vive en `World/Terrain.ChannelResolve`, que pasa a ser su único camino, para que `Geometry` no dependa de canales ni de índices. Las reglas de resolución no cambian. El resto de formas siguen solo en `GridResolve`.
