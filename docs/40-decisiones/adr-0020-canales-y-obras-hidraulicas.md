---
titulo: ADR-0020 — Canales y obras hidráulicas en el solver del agua
sistema: transversal
estado: aprobado
fecha: 2026-12-03
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/agua-nucleo.md, docs/20-arquitectura/vision-general.md, docs/30-investigacion/spike-esquina-canales.md, docs/30-investigacion/spike-coste-canales.md, docs/30-investigacion/spike-acequias-libres.md, docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/pruebas.md, docs/10-sistemas/agua/riego/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md, docs/40-decisiones/adr-0004-numeros-exactos.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0012-guardado-y-carga.md, docs/40-decisiones/adr-0013-humedad-y-acuifero.md, docs/40-decisiones/adr-0016-geometria-compartida.md]
sustituye:
---

# ADR-0020 — Canales y obras hidráulicas en el solver del agua

## Resumen
Fija cómo el solver del agua (ADR-0001, rejilla de 2 m) lleva las obras hidráulicas del MVP: la acequia de trazado libre como escalera de caras con el largo `T/n` de su trazo, su formato en memoria y su planificador, el conducto bajo muro, la compuerta y el contrato de extracciones con traslados que sustituye al de `agua-nucleo.md` §8. Decidido por el usuario el 2026-12-03: las recomendadas, salvo la carga de estrés, que pasa a criterio ≤ 10 % con el spike S-7d.

## Fecha de la decisión
2026-12-03 (decisión del usuario).

## Última verificación
2026-12-03: contrastado con ADR-0001, 0002, 0004, 0008, 0012, 0013 y 0016 (aprobados), con las especificaciones aprobadas de obras hidráulicas, riego, hidrología y extensión de trazado, y con los spikes S-7, S-7b y S-7c. No usa APIs de Godot nuevas.

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|-----------------|-----------|------------------------|
| TR-agua-015 | Almacenamiento de los canales de cara en la GPU; caber en memoria y mantener el hash | D3: marca por trozo y registro empaquetado de 16 B (TF recomendada, PF alternativa); 1–7 MB a 4 km; mismo hash que el formato de S-7 |
| TR-agua-016 | Canal en diagonal: corregir el largo | D2: largo uniforme por trazo `T/n` (U), a cualquier ángulo y en curva; D4: planificador SCp con la cara corta |
| TR-agua-018 | Extracción de los pozos al acuífero | D8: solo cita. Sigue fuera del solver (ADR-0013 D6); el comando es de obras hidráulicas y ADR-0003 |
| TR-agua-019 | Cara con canal bajo una celda más alta (desagüe de fondo) | D5: se admite, como enlace que salta la celda de muro con pérdida local y salida libre (C3KF) |
| TR-agua-020 | Extracción mayor que el agua que hay: contrato del núcleo | D7: lista por entrada con traslados (BT), reparto a igual fracción, lo servido vuelve con el resumen. Sustituye el contrato de `agua-nucleo.md` §8 |
| TR-ohid-001 | Canal por cara y orden estable de `ChannelEdits` | D1: se mantiene ADR-0008 D4 y se añaden el largo, la apertura y la marca de conducto |
| TR-riego-003 | Extracciones a lámina desde una celda de acequia en la fase 2 | D7: son entradas corrientes de la lista; el agua del canal es agua de la celda |
| TR-trazado-009 | Resolución de puntos a caras (E2), mismo cálculo en herramienta y simulación | D2: E2 sobre la polilínea del trazo, con la regla de ida y vuelta; la diagonal sigue apagada |
| TR-trazado-012 | Ajuste del trazo libre con el radio mínimo | D2: `radio_curva_min_acequia_m` por tipo en `data/` (propuesta 2 m, rango 2–50 m) |
| Premisas de `CLAUDE.md` | `Simulation` en C# puro y determinista; valores en `data/`; mods por comandos | D9, D10 y «Determinismo y mods» |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono solo en el adaptador de GPU (`TheGrass.WaterGpu`, ADR-0001 D13); lo demás, no aplica |
| Ensamblado | Simulation (contrato, gemela, geometría, planificador); WaterGpu (núcleos); Game no cambia |
| Capa | Núcleo |
| APIs de Godot usadas | Ninguna nueva: las de `RenderingDevice` ya verificadas para ADR-0001 (nota del 2026-12-02), con sus salvedades M1–M3 |
| Verificación | Sin verificar de nuevo. Los núcleos de S-7, S-7b y S-7c corrieron en 4.7.2 con dispositivo local (`atomicAdd`, ramas por trozo, `precise`): medido, no documentado |
| Qué probar antes de dar por buena la decisión | Los mismos núcleos en el dispositivo **principal** con render y con activación dispersa de trozos (S-9); el coste de un `ChannelEdit` con TF |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0001, ADR-0002, ADR-0003, ADR-0004, ADR-0006, ADR-0008, ADR-0012, ADR-0013, ADR-0016 (todos aprobados) |
| Permite | ADR-0017 (malla visible de la acequia a partir del trazo); la historia de extracciones del agua; las épicas de obras hidráulicas y riego |
| Bloquea | La historia de extracciones del agua (TR-agua-020) y las historias de acequia, compuerta, conducto y shaduf |
| Nota de orden | Al aprobarse pide notas posteriores en ADR-0008 D4 y ADR-0016 D3 y D5 (modo admin) y propagaciones a especificaciones aprobadas (ver «Migración»). No contradice ninguna decisión aprobada salvo los dos choques tratados en D1 y D2, resueltos alineándose con lo aprobado |

## Contexto
### Problema
ADR-0001 D7 decidió que una acequia de 0,5–1 m es un canal en las caras de la celda, y ADR-0008 D4 le dio un estado canónico disperso (ancho y solera por cara). Quedaba sin decidir casi todo lo demás: cómo se corrige el largo cuando el trazo no va alineado con la rejilla (TR-agua-016), cómo se guardan los canales en la GPU sin encarecer el paso (TR-agua-015), si el solver admite un conducto bajo un muro (TR-agua-019), cómo se sirven las extracciones cuando no hay agua para todas (TR-agua-020, que bloquea una historia) y qué lleva el estado de una acequia de trazo libre para que la obra visible siga la curva.

### Restricciones (técnicas, de rendimiento, de las premisas)
**Decisiones del usuario que no se reabren (2026-12-03):**
- Las acequias se trazan con la misma libertad que los caminos: trazo libre, rectas y arcos, guías; geometría en milímetros (ADR-0016 D3).
- El agua las ve como **escalera de caras de celda con el largo corregido**. El enlace en diagonal (modo de E2, ADR-0016 D5) **sigue apagado**.
- Radio mínimo por tipo de acequia en `data/`; las guías de acequia toman también los caminos; `radio_curva_min` es una causa «ajustada»; no hay edición de nodos de acequia en el plano por ahora.
- Agua: estudiar antes de decidir (por eso S-7, S-7b y S-7c).

**De los ADR aprobados:**
- ADR-0001: D4 enteros de 0,1 L y balance 0; D7 canal en caras sin bajar la celda; D11 mismo hash en la misma máquina y con el mismo solver, tolerancia entre GPU y gemela; D13 la GPU solo implementa `IWaterSolver`; D15 umbral de 5 % de «ganancia significativa»; D16 se guardan los caudales por cara; notas: R = 8 y `float32` del caudal por cara como única exención de `float`.
- ADR-0002: el agua es la fase 2 (2a `agua.entradas`, 2b `agua.paso`, 2c `agua.publicacion`); la simulación va hasta R pasos por delante del solver, que se atiende por la cola del agua.
- ADR-0004: enteros; ningún `float` fuera de la exención.
- ADR-0008: D4 caras este y sur, índice `2i + d`, tabla dispersa con `channelWidth` (cm) y `channelBed` (0,1 mm bajo la cota de la cara); N1 (el bloqueo de columna se deriva de que alguna cara tenga canal); D5 trozos de 16 × 16; D9 capas dispersas guardadas.
- ADR-0012: la rejilla guarda sus capas dispersas, **canales incluidos**; el solver guarda lámina, caudales por cara, R resúmenes y entradas acumuladas; lo derivable no se guarda.
- ADR-0013 D6: el acuífero y los pozos se resuelven en la CPU en el cierre del día.
- ADR-0016: D2 milímetros enteros y `GeoRound`; D3 solo rectas y arcos, muestreo por mitades hasta 10 mm, **el comando de acequias lleva la lista de caras resuelta**; D5 E2 como cadena 4-conexa; nota del 2026-12-03: el largo por cara y lo que lleven comando y estado son de este ADR.

**De las especificaciones aprobadas:** obras hidráulicas (reglas 2–13, F1, F2, parámetros, CA-26 y CA-39 a 41), riego (regla 9), hidrología (regla 12 y el caso límite «misma fracción de lo que pidió», sin depender del orden de llegada), extensión de trazado (regla 32).

### Spike
Tres fichas, todas en una sola máquina (portátil i7-13700HX, RTX 4070 Laptop): los tiempos valen para ella.
- **S-7** (`spike-esquina-canales.md`, PARCIAL). La escalera sin corregir almacena un 40–56 % de más y llega un 45–70 % tarde; con el largo corregido (SC), −4 a +0,5 % y 0–10 %. El enlace en diagonal no aporta. El conducto con agua en la celda de muro (ranura, Preissmann) oscila; como enlace que salta el muro con pérdida K = 1,5 y salida libre (**C3KF**) vacía en 56,1 min, dentro de la banda del orificio (44,5–74,2). La compuerta por ancho (F2) funciona, pero **a media apertura deja pasar el 100 % del caudal** (+6 mm de lámina). El contrato de `agua-nucleo.md` §8 (recorte por celda) **crea 497 m³ en 1.000 pasos**; la lista por entrada con traslados (**BT**) da balance 0, reparto exacto y el mismo resultado entero en GPU y gemela, en 0,07–0,12 ms. Pozos: balance 0 fuera del solver.
- **S-7b** (`spike-coste-canales.md`, SUFICIENTE). Marca «tiene canales» por trozo + registro de 16 B: +1,4 a +3,0 % en la GPU sin acequias y con 200 (40 km de acequia), mismo hash. Con 2.000 acequias (400 km, estrés) ninguna cumple ≤ 10 %: TF +10,7 %, PF +13,4 %, gemela +14 %. Planificador **SCp**: igual a SC* cuando la acequia es el agua más profunda y gratis con río.
- **S-7c** (`spike-acequias-libres.md`, SUFICIENTE). El largo **uniforme por trazo** (`U = T/n`) cumple en rectas de 0–45°, arcos de 2–50 m de radio, giro de 90° y trazo mixto; el largo exacto por celda (EM, EMf) y por primitiva (UP) desbordan. El agua no pide radio mínimo en 2–50 m. Regla nueva de **ida y vuelta** en E2 (3 de 2.000 trazos). Resolver 2.000 acequias cuesta 69 ms con un hilo.
- **Lo que no cumple en ninguna ficha:** la llegada con w = 1 m cuando la acequia arranca en seco y es el agua más profunda del mapa (+20 %: 12 min frente a 10), también con el canal alineado a 0°. Es del retardo R = 8, no del canal (ver «Riesgos»).

## Decisión
**Decidida por el usuario el 2026-12-03**, pregunta a pregunta: D1–D10 con las recomendadas, salvo la pregunta 1 (carga de estrés), que pasa a **criterio ≤ 10 %** con el spike S-7d.

### D1. El canal en la rejilla: campos por cara
Se mantiene ADR-0008 D4: tabla dispersa de clave natural por índice de cara (`2i + d`), en la rejilla, escrita solo por su interfaz de edición. La fila pasa a tener:

| Campo | Tipo | Unidad | Notas |
|---|---|---|---|
| `channelWidth` | `ushort` | cm | Ancho **nominal** del tipo (50 o 100). Ya en ADR-0008 D4 |
| `channelBed` | `int32` | 0,1 mm bajo la cota de la cara | Solera, de F1. Ya en ADR-0008 D4 |
| `channelLength` | `ushort` | mm | **Nuevo.** Largo de la cara: `L_k` del reparto `T/n` (D2). 2.000 en recta alineada |
| `opening` | `ushort` | milésimas (0–1000) | **Nuevo.** Apertura de la compuerta de la cara; 1000 sin compuerta. Valor técnico de codificación: las aperturas son de `data/` (F2) |
| `conduit` | marca | — | **Nuevo.** La cara es una de las dos de un conducto bajo muro (D5) |

- **Hay canal mientras existe la fila**, no mientras el ancho efectivo sea mayor que 0. Una compuerta cerrada deja la fila con `opening` = 0: la cara sigue contando para N1 (bloqueo de columna) y para `cara_con_canal`. Sin esto, cerrar una compuerta desbloquearía la columna.
- **Ancho efectivo** (F2) = ⌊`channelWidth` × `opening` / 1000⌋ cm. Lo usa el caudal; el almacenamiento de la zanja usa el nominal (la zanja sigue ahí con la compuerta cerrada) **(a contrastar: S-7 no lo aisló)**.
- **Zanja de una celda (derivada, no es estado):** fondo = la solera más baja de sus caras con canal; superficie en planta = ½ · Σ (`channelWidth` × `channelLength`) de sus caras con canal, o ancho × largo de su única cara en un extremo. En una celda de cadena es ancho × media de los dos largos (S-7); en una unión de tres o más caras es la misma fórmula, **sin medir con agua**. Superficie libre: `η = fondo + V / superficie` mientras cabe en la zanja; por encima, la de la celda.
- **`ChannelEdits`** pasa a (cara, ancho, solera, largo, apertura, marca de conducto), por índice de cara. Quitar la fila es un `ChannelEdit` de borrado. Al cerrar una compuerta (`opening` → 0), `apply_edits` pone a 0 el caudal de canal de la cara (S-7 P3: si no, al reabrir recupera el caudal viejo).
- **Estado y hash.** La tabla de caras sigue siendo **estado**: entra en el hash y en el guardado de la rejilla, como dicen ADR-0008 D9 y ADR-0012 D4. (Pregunta 6, decisión del usuario 2026-12-03: estado.) S-7c recomendaba derivarla entera del trazo; eso choca con esos dos ADR aprobados y además la solera depende del terreno del momento del plano. Se aplica la salida (1) de la skill: alinearse con lo aprobado. Lo que sí se deriva del trazo es la cadena de la acequia (D2).

### D2. Del trazo a las caras; qué guardan el comando y el estado
**Resolución (función pura de `Simulation.Geometry`, la misma para la herramienta y el manejador; todo en enteros salvo el largo de cada segmento):**
1. Trazo canónico de ADR-0016 D3 (rectas y arcos) → polilínea en mm; los arcos, por mitades hasta 10 mm de flecha.
2. `T` = suma de los segmentos, cada uno redondeado al mm una sola vez con `GeoRound`.
3. Recorrido de la polilínea con celdas semiabiertas [2000·k, 2000·k + 2000): cada cruce con una línea de la rejilla es una cara; los cruces se ordenan por su fracción exacta (comparación en `long`). En una esquina exacta, la regla de D5 (la celda cuyo centro queda más cerca; en empate, menor índice). **Ida y vuelta:** si el trazo vuelve por la cara que acaba de cruzar, se quitan la excursión y sus dos cruces; su largo sigue contando en `T`.
4. Con n caras, `L_k = ⌊T·(k+1)/n⌋ − ⌊T·k/n⌋` mm. La suma es `T` exacta. **Sin largo mínimo ni fusión de caras** (S-7c: empeoran el agua).
5. Solera por F1 con esos `L_k`.

- **Extremos:** nada especial; la celda del extremo almacena el largo de su única cara. **Giros** entre rectas y arcos: el recorrido es continuo. **Uniones:** una acequia que nace de otra es otro trazo, con su propio `T`; la celda común se deriva de la tabla (D1). Compartir cara sigue siendo `cara_con_canal`, también si es el mismo trazo el que vuelve a pasar.
- **Un trazo se reparte entero.** Tramos de tipo (ancho) distinto son trazos distintos. (Pregunta 8, decisión del usuario 2026-12-03.) Una acequia con **soleras fijadas en puntos intermedios es un solo trazo**: las soleras fijadas son la altura de sus puntos de control (ADR-0016 D3 ya la prevé) y F1 corre entre ellas; partirla daría largos distintos a cada lado, que es lo que falló con UP en S-7c.
- **Estado de una acequia** (entidad de obras hidráulicas, tabla de ADR-0006): **el trazo canónico**, el tipo, la pendiente y las soleras fijadas, además del estado de obra de sus tramos. Entra en el hash y en el guardado. La **cadena de caras de la acequia** (qué caras son suyas y en qué orden) es **derivada**: se reconstruye al cargar con la misma función (test «reconstruido = incremental») y se comprueba contra la tabla de caras de la rejilla; si no cuadran, el guardado es corrupto.
- **Comando.** Lleva el trazo canónico, el tipo, la pendiente, las soleras fijadas y la lista de caras ya resuelta (ADR-0016 D3, sin cambio). El manejador resuelve el trazo con la misma función y **rechaza el comando si la lista no coincide**. El largo por cara no viaja: es `T/n`. (Pregunta 9, decisión del usuario 2026-12-03.)
- **Radio mínimo.** (Pregunta 7, decisión del usuario 2026-12-03.) `radio_curva_min_acequia_m` = **2 m para los dos tipos**, rango de validación **2–50 m**, en `data/` por tipo. El agua no lo pide (cumple con 2 m); por debajo de 2 m no hay medida.
- **Vista:** la malla de la zanja sigue el trazo publicado (ADR-0017); el agua está en las celdas de la cadena.

### D3. Formato en memoria y presupuesto
- **Estado canónico:** la tabla dispersa de D1, en la CPU. La forma del búfer del solver no cambia ese contrato ni el resultado (S-7b K7: los cinco formatos dan el mismo hash).
- **Una sola cuantización para los dos solvers:** ancho en cm, solera y fondo en 0,1 mm, largo en cm (el mm de la tabla se redondea a cm al subir: ≤ 0,5 cm por cara). La hace una función de `Simulation` y la reciben igual la gemela y la GPU. En la GPU, la decodificación va marcada `precise`.
- **GPU** (pregunta 2, decisión del usuario 2026-12-03; PF de recambio si editar con TF sale caro): **TF** — sin índice por celda; por trozo, 48 B (base de sus registros, máscara de 256 bits, recuentos previos y la marca «tiene canales») y, por celda con canal, un **registro de 16 B** (zanja; cara este; cara sur; una palabra con los tres largos en cm, 9 bits cada uno, y las marcas) más 8 B de caudal de canal (este y sur). La marca se pone si hay alguna celda con registro a ≤ 2 celdas del trozo (alcance del enlace de conducto). **Un trozo sin marca ejecuta el núcleo sin canales.** La celda con conducto lleva además un registro extendido (techo, pérdida, celda de destino).
- **Gemela:** la misma marca por trozo sobre la tabla dispersa (en la CPU el registro no pesa: S-7b K2).
- **Presupuesto** (sobrecoste del paso del agua frente al núcleo sin canales, a 4 km, en la GPU y en la gemela):
  - Sin acequias: **≤ 5 %** (medido +1,6 % TF; gemela +1,7 a +2,3 %).
  - 200 acequias de 200 m (40 km, dispersas o agrupadas): **≤ 5 %** (medido +1,4 a +1,6 % TF; +2,6 a +3,0 % PF).
  - 2.000 acequias (400 km, 5 % de las celdas): **criterio ≤ 10 %** (decisión del usuario, 2026-12-03, pregunta 1; la recomendada era «dato»). Medido +10,7 % con TF: **no cumple todavía**. Un spike **S-7d** optimiza el núcleo TF (activación por trozos, empaquetado, lectura agrupada) antes de la historia de acequias, que queda bloqueada hasta que se cumpla.
  - Memoria: 0,7 / 1,3 / 6,7 MB con 0 / 200 / 2.000 acequias a 4 km (sustituye los 32 MB densos de `agua-nucleo.md` §2); 27 MB a 8 km con 8.000.
  - `apply_sources` con la lista de D7: ≤ 0,15 ms con 10.000 entradas (medido 0,12).
- **ADR-0001 D15** («sin optimizaciones de núcleo por ahora») no se toca: la marca y el registro son la forma de una función nueva, y además superan su umbral (sin acequias, +8,4 % → +1,7 %).

### D4. Planificador SCp
- El resumen por trozo gana **`maxChannelDepth`**: la mayor lámina sobre el fondo de zanja entre las celdas con zanja del trozo, en entero de 0,1 mm (sin exención de `float`).
- `WaterSubstepPlanner` calcula N = máx(N₁, N₂):
  - N₁, como hoy: con `lado_celda` y el mayor `maxDepth` del resumen k − R.
  - N₂: con **el largo de cara de canal más corto** de la tabla de caras (ya cuantizado a cm) y el mayor `maxChannelDepth` del resumen k − R. Sin canales, N₂ = 0.
- Es la forma **global** que midió S-7b. Hacerlo por trozo sería menos conservador y no está medido.
- El largo más corto se lee de la tabla en la CPU en el propio paso (estado determinista); la lámina, del resumen retrasado, como todo lo demás.
- Con el reparto U, la cara más corta de una recta es 1,414 m: el coste es como mucho +36 a +41 % de subpasos **solo cuando una acequia es el agua más profunda del mapa**; con río, 0.
- Los R resúmenes que guarda ADR-0012 llevan el campo nuevo sin más.

### D5. Conducto bajo muro (C3KF)
- **Se admite** (obras hidráulicas, regla 13; CA-26 pasa a poderse probar).
- La cadena cruza el muro por dos caras seguidas y alineadas: A | M y M | B, con M la celda de muro. Las dos filas llevan la marca `conduit`. En el solver **no son dos canales de cara**: son **un enlace de canal de A a B** que salta M, de largo 2 × `lado_celda`, con:
  - techo: la lámina que conduce se limita a la altura del conducto;
  - pérdida local K en el denominador semiimplícito del caudal;
  - salida libre: ningún extremo cuenta por debajo de media altura del conducto al calcular la pendiente.
- La celda M no se toca: ni zanja ni agua del conducto (guardar agua en M es lo que hacía oscilar a C1 y C2).
- El enlace tiene su caudal propio (estado del solver, como el de cara) y entra en el tope del donante de A y de B: con un enlace más, el tope de esas dos celdas pasa de 1/4 a 1/5.
- Ancho del enlace: el menor de los anchos efectivos de sus dos caras; así una compuerta en cualquiera de las dos es la toma del embalse.
- (Pregunta 3, decisión del usuario 2026-12-03.) **K y la altura del conducto son datos del tipo de acequia** en `data/agua/obras-hidraulicas/`: `perdida_local_conducto` = 1,5 (rango 1,0–2,8, que es la banda C_d 1,0–0,6 de S-7) y `altura_conducto_m` = 0,5 (rango 0,2–1, sin medir fuera de 0,5).
- (Pregunta 10, decisión del usuario 2026-12-03.) **Solo se admite el cruce recto de un muro de una celda de grueso.** Un muro más grueso o un giro dentro del muro siguen siendo `conducto_no_admitido`: no están medidos.
- (Pregunta 11, decisión del usuario 2026-12-03.) Si se demuele el muro de encima, las dos caras pasan a ser canal abierto (un `ChannelEdit` que quita la marca): la zanja ya estaba cavada bajo el muro.

### D6. Compuerta
- F2 tal cual: el ancho efectivo de la cara es ancho × apertura (D1), por `ChannelEdits` en la fase 1 del paso siguiente. Nada nuevo en el núcleo.
- (Pregunta 4, decisión del usuario 2026-12-03: F2 tal cual y mini-spike de pérdida local antes de la historia de compuertas.) Medido: **la apertura media casi no regula** (pasa el 100 % del caudal). Se aplica F2 porque es lo aprobado y lo medido; la alternativa (pérdida local según la apertura, como el conducto) no está medida. El registro extendido de D3 ya tiene sitio para una pérdida por cara, así que adoptarla después no cambia el formato.

### D7. Contrato de extracciones (BT). Sustituye el de `agua-nucleo.md` §8
- `CellDeltas` desaparece. `WaterStepInput` lleva tres listas, cerradas en 2a `agua.entradas`:

| Lista | Contenido | Orden canónico |
|---|---|---|
| `Withdrawals` | (celda, sistema, quien pide, unidades) | celda, ordinal del sistema, identificador de quien pide |
| `Transfers` | (celda de toma, celda de descarga, sistema, quien pide, unidades) | el mismo, por la celda de toma |
| `Deposits` | (celda, unidades), ya sumados por celda | celda |

- **`apply_sources`, antes del primer subpaso:**
  1. Por cada celda con peticiones (extracciones y tomas de traslado juntas): pedido = suma; servido = mín(pedido, agua de la celda **al empezar el paso**, antes de lluvia, aportes y descargas de este paso) **(a contrastar con el prototipo)**.
  2. Reparto a igual fracción: cada entrada recibe ⌊su pedido × servido / pedido⌋ (producto en 64 bits); las unidades que sobran, una a cada entrada en orden canónico hasta agotarlas. Ninguna recibe más de lo que pidió ni difiere en más de una unidad (0,1 L) de su fracción.
  3. Lo servido a cada traslado se suma a su celda de descarga en el mismo `apply_sources`.
  4. Se suman lluvia y aportes.
- **Lo servido por entrada vuelve con el resumen del paso** (R pasos después), en el mismo orden. La simulación ajusta entonces el saldo de agua retirada de cada sistema (hidrología, regla 12). `clippedExtraction` por trozo desaparece del resumen.
- **El shaduf es un traslado** (toma → descarga): no crea agua aunque la toma se recorte y no hay agua en tránsito. Su saldo se cierra en el acto, como pide obras hidráulicas (regla 8).
- **Riego y colonos** (TR-riego-003): extracciones corrientes de la lista, también desde una celda de acequia.
- Capacidad fija de las listas; si un paso trae más, se aplican en lotes en el subpaso 0, **cortando solo entre celdas** (todas las entradas de una celda van en el mismo lote).
- Las peticiones aún sin respuesta (hasta R pasos) son estado de la simulación y se guardan con las «entradas acumuladas» de ADR-0012.
- En la GPU: un hilo por celda pedida, aportes y traslados con `atomicAdd`. Enteros: **idéntico bit a bit a la gemela** (medido).

### D8. Pozos
Fuera del solver. ADR-0013 D6: acuífero por tramo en la CPU, en el cierre del día, pozos en orden de identificador, pozo seco con histéresis. S-7 P5 lo comprobó (balance 0, 120 días). Este ADR no añade nada.

### D9. Determinismo y tolerancia
- Todo lo de D2 (resolución, `T`, `L_k`, soleras) es entero: **igual en todos los equipos**.
- El caudal de canal y el del enlace de conducto son `float32` de almacén, como el caudal de cara. (Pregunta 5, decisión del usuario 2026-12-03: se amplía.) Se guardan **dentro de los tipos ya exentos** (`WaterState`), sin tipos nuevos en la lista nominal; la gemela calcula en `double` con `DetMath` y redondea al guardar. Es ampliar el alcance de la exención de ADR-0004 y eso pide decisión del usuario.
- Mismo hash: gemela con 1 y con 16 hilos; GPU entre pasadas y con el paso repartido en fotogramas (medido en los tres spikes).
- **GPU frente a gemela (ADR-0001 D11):** tolerancia en la lámina (medido: volumen entre 10⁻⁶ y 9·10⁻³, mayor donde el flujo es caótico: vaciado por conducto); **igualdad bit a bit en lo entero** (extracciones, traslados y lo servido).
- Los caudales de canal y de conducto entran en el hash por sus bits y en el guardado (ADR-0001 D16).

### D10. Datos
En `data/agua/obras-hidraulicas/`, por tipo de acequia: `radio_curva_min_acequia_m`, `perdida_local_conducto`, `altura_conducto_m`, además de los ya previstos. Nada de esto en el código. Valores técnicos internos, con comentario: la codificación en milésimas de la apertura, los 10 mm del muestreo (ADR-0016) y los tamaños del registro.

### Diagrama
```
herramienta (Presentation)                 Simulation
  trazo canónico ──comando──▶ manejador: resuelve trazo → caras, L = T/n, F1
  + lista de caras             │  compara con la lista; valida
                               ▼
        obras hidráulicas: acequia = trazo + tipo + pendiente + soleras fijadas  (estado)
                               │ al terminar cada tramo de obra
                               ▼
        rejilla: tabla de caras (ancho, solera, largo, apertura, conducto)       (estado)
                               │ TerrainChangeSet → ChannelEdits (2a)
                               ▼
   2a agua.entradas: ChannelEdits · Withdrawals · Transfers · Deposits · Rain
   2b agua.paso:     N = máx(N₁(Δx, maxDepth), N₂(L_min, maxChannelDepth)) del resumen k−R
                               ▼
   IWaterSolver (gemela | GPU): apply_edits → apply_sources (BT) → step_fused × N → summarize
        trozo sin marca → núcleo sin canales      trozo con marca → + canal de cara, + enlace de conducto
                               ▼
   2c agua.publicacion: resumen k−R (maxDepth, maxChannelDepth, volumen, servido por entrada)
```

### Interfaces
Internas de `src/Simulation` (no son ModApi). Nombres propuestos.

```csharp
namespace TheGrass.Simulation.Terrain;

// Sparse row keyed by face index (ADR-0008 D4), extended.
public readonly record struct ChannelFace(
    ushort WidthCm,        // nominal width of the ditch type
    int BedBelowFace,      // 0.1 mm below the face elevation (F1)
    ushort LengthMm,       // L_k = share of the stroke length (T/n)
    ushort OpeningPermille, // gate opening, 1000 when there is no gate
    bool Conduit);         // one of the two faces of a conduit under a wall

namespace TheGrass.Simulation.Geometry;

public readonly record struct ResolvedFace(FaceIndex Face, ushort LengthMm);

public static class GridResolve
{
    // E2 over a canonical stroke: 4-connected chain, backtrack removal, uniform length.
    public static bool TryResolveChannel(Stroke stroke, IList<ResolvedFace> faces, out int strokeLengthMm);
}

namespace TheGrass.Simulation.Water;

public readonly record struct Withdrawal(CellIndex Cell, int SystemOrdinal, long RequesterId, int Units);
public readonly record struct Transfer(CellIndex Intake, CellIndex Outlet, int SystemOrdinal, long RequesterId, int Units);
public readonly record struct Deposit(CellIndex Cell, int Units);

// WaterStepInput: ChannelEdits (face, ChannelFace or removal), Withdrawals, Transfers, Deposits, Rain, ...
// WaterChunkSummary: + MaxChannelDepth (0.1 mm) per chunk; + served units per entry of the step, in input order.

public static class WaterSubstepPlanner
{
    public static int Plan(WaterChunkSummary laggedSummary, int shortestChannelFaceCm, WaterSolverParameters parameters);
}
```
`IWaterSolver` no cambia de forma. La ModApi no gana nada: los mods trazan y extraen con comandos.

### Pautas de implementación
- La existencia de un canal **debe** ser la existencia de su fila en la tabla de caras. **No debe nunca** deducirse de que el ancho efectivo sea mayor que 0.
- El largo de una cara **debe** salir solo de `GridResolve` (`L_k` del reparto `T/n`). **No debe nunca** calcularse por celda, por primitiva ni con un largo mínimo.
- La herramienta y el manejador **deben** llamar a la misma función de resolución. El manejador **debe** rechazar un comando cuya lista de caras no sea la que sale de su trazo.
- El enlace en diagonal de E2 **no debe** encenderse.
- La acequia **debe** guardar su trazo canónico; su cadena de caras **no debe** guardarse y **debe** tener su test «reconstruido = incremental».
- Toda geometría de canal que recibe un solver **debe** pasar por la única función de cuantización, la misma para la gemela y la GPU.
- Un trozo sin marca **debe** ejecutar exactamente el núcleo sin canales. La marca **debe** cubrir toda celda con registro a ≤ 2 celdas del trozo.
- El formato del búfer **no debe** cambiar el resultado: test de hash igual entre formatos y frente a la gemela de referencia.
- Un conducto **no debe nunca** guardar agua en la celda de muro ni modificar su cota.
- Al pasar una apertura a 0, `apply_edits` **debe** poner a 0 el caudal de canal de la cara.
- Las extracciones **deben** ir por entrada (celda, sistema, quien pide). **No deben nunca** sumarse por celda antes del núcleo ni recortarse por trozo.
- Un traslado **debe** sumar a la descarga exactamente lo servido en la toma, en el mismo `apply_sources`.
- El reparto **debe** hacerse en enteros con el producto en 64 bits y **debe** dar el mismo resultado con las entradas en cualquier orden de llegada (se ordenan en 2a).
- El planificador **debe** usar solo el resumen k − R, la tabla de caras y los parámetros.
- K, la altura del conducto, el radio mínimo y las aperturas **deben** estar en `data/`.
- Todo cambio de estos núcleos **debe** hacerse a la vez en la gemela y en la GPU (ADR-0001).

## Alternativas consideradas
### Largo de la cara (D2)
- **U, uniforme por trazo (aplicada).** Pros: cumple en todos los ángulos y radios; suma exacta; sin caras cortas; el largo no viaja en el comando. Contras: ignora dónde está cada metro (medido: no importa, trazo mixto).
- **UP, uniforme por primitiva.** Pros: más local. Contras: falla con radios de 3–5 m (+21 a +29 %, 7–16 m³ al campo). Sin ventaja.
- **EM / EMf, largo exacto por celda, con o sin fusión.** Pros: es «el largo real dentro de la celda», lo que dice la letra de obras hidráulicas. Contras: +10 a +36 % de almacenado y desbordes en la carga aislada; caras de 0,29 m que multiplican los subpasos por 5. Descartadas por los datos. **La letra de la especificación («largo real del trazo dentro de su celda») hay que ajustarla** (ver «Sincronía»).
- **S, 2 m por cara.** La más simple; falla desde 5°.
- **Enlace en diagonal (D, DC).** No se reabre (decisión del usuario); además no mejora a SC y estrangula el arranque.

### Estado de la acequia (D1, D2)
- **Trazo en la entidad + tabla de caras como estado de la rejilla (aplicada).** Pros: no toca ADR-0008 ni ADR-0012; la solera no depende de reconstruir el terreno de entonces; la malla sigue la curva. Contras: el largo y la pertenencia son redundantes con el trazo (8 B por cara: 1,5 MB con 2.000 acequias); hace falta la comprobación de coherencia al cargar.
- **Solo el trazo; la tabla de caras, derivada (recomendación literal de S-7c).** Pros: una sola fuente; guardado mínimo (24 B por primitiva). Contras: pide sustituir o anotar ADR-0008 D4 y D9 y ADR-0012 D4; la solera debería poder recalcularse igual al cargar; la tabla dejaría de entrar en el hash.
- **Solo las caras con su largo.** Contras: la obra visible no puede seguir la curva tras cargar (CA-41).

### Comando (D2)
- **Trazo + lista de caras, con comprobación (aplicada).** No cambia ADR-0016 D3; detecta una herramienta y una simulación que no resuelven igual. Contras: dato redundante; un mod tendría que resolver igual.
- **Solo el trazo.** Más simple y como los caminos. Contras: cambia la letra de ADR-0016 D3 (nota posterior).

### Formato en la GPU (D3)
- **TF, por trozo con máscara y marca (aplicada).** Pros: el más rápido (+1,4 a +1,6 %; +10,7 % en estrés) y 1–7 MB. Contras: insertar o quitar una celda con canal reordena los registros de su trozo (como mucho 4 KB; **sin medir**).
- **PF, por índice con marca.** Pros: más simple de editar (el registro se añade al final). Contras: +0,4 a +2,7 puntos y un índice por celda (15 MB a 4 km, 61 MB a 8 km).
- **S7F, registro de 272 B con marca.** Cumple sin acequias, no con 200 (+5,9 a +6,6 %).
- **Denso.** +61 % siempre. Descartado.

### Planificador (D4)
- **SCp (aplicada).** Estable en la carga aislada; gratis con río.
- **SC\*, la cara corta para todo el mapa siempre.** +26 a +41 % de subpasos en todo el mapa.
- **SC, sin tocar.** Courant 1,2–1,7 y 11–53 m³ al campo cuando la acequia es el agua más profunda.

### Conducto (D5)
- **C3KF (aplicada).** Dentro de la banda del orificio, sin oscilar. Contras: un tipo de enlace más; medida una sola geometría.
- **C0, no admitido.** Nada nuevo; el embalse solo sale por coronación y CA-26 «no aplica». Contradice la decisión del usuario del 2026-11-30 (conducto permitido) salvo que el solver no pudiera, y puede.
- **C1 ranura, C2 Preissmann.** Oscilan y vacían a la mitad de velocidad. Descartadas.
- **K y altura fijos en el código** en vez de `data/`: contra la premisa de datos.

### Compuerta (D6)
- **F2, ancho × apertura (aplicada).** Aprobada, medida, sin núcleo nuevo. Contras: la posición media es casi decorativa.
- **F2 + pérdida local según la apertura.** Pros: la media regularía como un orificio real. Contras: sin medir; cambia F2 (especificación aprobada) y añade parámetros.

### Extracciones (D7)
- **BT (aplicada).** Balance 0, reparto exacto, GPU = gemela, 0,07–0,12 ms.
- **B, sin traslados.** Balance 0, pero el shaduf vierte 8 pasos después y lleva agua en tránsito con saldo propio.
- **A, la de `agua-nucleo.md` §8.** Crea agua con el shaduf y no puede repartir el recorte entre sistemas. Descartada.

## Consecuencias
### Positivas
- Cierra TR-agua-016, 019 y 020 y desbloquea la historia de extracciones.
- El canal es invisible en coste en una colonia realista y casi no usa memoria.
- CA-26 se puede probar; `conducto_no_admitido` queda solo para lo no medido.
- La acequia curva se ve lisa y el agua se comporta como en un canal recto del mismo largo.
- El shaduf no puede crear agua por construcción.

### Negativas (costes aceptados)
- El núcleo gana dos caminos (con y sin canales) y un tipo de enlace: más superficie que mantener a la vez en gemela y GPU.
- Quien pide agua sabe cuánta recibió R = 8 pasos después.
- El largo de cada cara no es el de su celda sino la media del trazo: F1 y CA-39 cambian de letra.
- La posición media de la compuerta casi no regula hasta que se decida la pregunta 4.
- Con 2.000 acequias el paso del agua cuesta un 11–14 % más.
- Redundancia entre el trazo y la tabla de caras, con su comprobación al cargar.

## Riesgos
- **Arranque en seco con R = 8 y w = 1 m: llegada +20 %** (12 min frente a 10) cuando la acequia es el agua más profunda; en los 2R primeros pasos el Courant llega a 1,7–3,9 y lo absorbe el tope del donante (sin negativos, balance 0). Pasa igual a 0°. → Se acepta como dato para el MVP: es el primer llenado de una acequia aislada y con río no ocurre. Se revalida en la primera historia de acequias con el núcleo real. Mitigación posible, sin medir: planificar con la zanja llena durante R pasos tras un `ChannelEdit`.
- **Uniones de tres o más caras y acequia que nace de otra: sin medir con agua.** → Criterio de validación 3; si falla, se revisa la fórmula de la zanja de D1 antes de la historia de uniones.
- **Conducto medido en una sola geometría.** → D5 limita lo admitido a esa (muro de una celda, cruce recto); criterio 4 antes de ampliarlo.
- **Coste de un `ChannelEdit` con TF sin medir.** → Criterio 5; PF es el recambio y no cambia contrato ni hash.
- **Costes medidos sin activación dispersa de trozos ni render.** → Criterio 1 con el núcleo real (S-9).
- **Estrés (2.000 acequias) por encima del 10 %.** → Es dato (pregunta 1); si una partida real se acerca, leer el registro de la vecina solo si tiene zanja (sin medir).
- **El embalse que se vacía por un conducto tiene Courant 1,42–1,44 en la superficie** (velocidad, no lámina). Ya estaba «a contrastar» en `agua-nucleo.md` §4; lo absorbe el tope del donante. → Se revisa con la historia del conducto.
- **Reparto contra el agua del inicio del paso** (D7) y **zanja con el ancho nominal bajo compuerta cerrada** (D1): interpretaciones no aisladas en S-7. → Se fijan con el primer test de la gemela.
- **Una sola máquina.** → Los presupuestos se repiten en la máquina de referencia cuando exista.

## Rendimiento
- **CPU (gemela):** −0,8 a +3,8 % con 0–200 acequias (ruido de ±3 puntos); +14 % con 2.000. Resolver un trazo: ~35 µs (69 ms las 2.000). Planificador: un máximo más.
- **GPU:** +1,4 a +1,6 % (TF) con 0–200 acequias a 4 km y +0,8 a +1,4 % a 8 km; +10,7 % y +11,6 % en estrés. `apply_sources`: 0,07–0,12 ms.
- **Subpasos:** sin cambio con río; hasta +41 % solo mientras una acequia sea el agua más profunda del mapa.
- **Memoria de GPU:** 1–7 MB a 4 km (antes 32 MB previstos).
- **Carga:** reconstruir las cadenas, 7–69 ms con 2.000 acequias.
- **Guardado:** +4 B por cara en la tabla (largo y apertura) y 24 B por primitiva de trazo; menos de 2 MB sin comprimir con 2.000 acequias.

## Determinismo y mods
- Determinismo: D9. Nada usa reloj ni azar. La resolución del trazo es entera e igual en todos los equipos; el agua del canal hereda D11.
- Mods de datos: tipos de acequia con su ancho, radio mínimo, K y altura de conducto, validados por rango al arrancar. Mods de código: solo comandos; no ven el solver ni las listas de D7.
- El guardado no cambia de estructura: más campos en secciones que ya existen.

## Migración
No hay código en `src/`. Al aprobarse, en modo admin o con `/propagate-design-change`:
- **`agua-nucleo.md`:** §2 (por cara: `channelBed` en 0,1 mm, largo, apertura; por trozo: marca y registros, `maxChannelDepth`, fuera `clippedExtraction`; entradas: las tres listas en vez de `CellDeltas`; memoria), §3 (`apply_sources` y el camino sin canales), §4 (SCp), §6 (largo `T/n`, conducto admitido, coste real), §8 (contrato BT y su `[PREGUNTA]` cerrada).
- **ADR-0008 D4** (nota posterior): campos nuevos de la fila y «hay canal mientras existe la fila».
- **ADR-0016** (nota posterior): D5, E2 sobre la polilínea con la regla de ida y vuelta; D3, el comando de acequias lleva también el trazo y el manejador lo resuelve para comprobar la lista.
- **ADR-0004 y ADR-0001** (nota posterior): la exención de `float32` cubre también el caudal de canal y el de conducto.
- **ADR-0002** (nota posterior): 2a cierra las tres listas, no `CellDeltas`.
- **Obras hidráulicas:** regla 2 y regla 3 («largo real dentro de su celda» → «parte igual del largo del trazo»), F1 (`L_i = T/n`), regla 13 y «Pendiente de arquitectura», parámetros (`radio_curva_min_acequia_m`, `perdida_local_conducto`, `altura_conducto_m`), caso límite 18; `pruebas.md`: CA-26 sin condicional, CA-39 (± 1 mm sobre `T/n`), CA-40 (rango 2–50 m).
- **Extensión de trazado:** regla 32 y pregunta 1 (radio); causa `conducto_no_admitido` (solo muro grueso o giro).
- **Hidrología:** «Pendiente de arquitectura» de la regla 12 (lo cumple BT; el saldo se ajusta R pasos después).
- **Registro TR:** TR-agua-015, 016, 019, 020 y TR-riego-003 a resuelto; TR-ohid-001 con los campos nuevos.

## Criterios de validación
1. Con el núcleo real (dispositivo principal, activación dispersa, render): sobrecoste ≤ 5 % sin acequias y con 200, en GPU y gemela. El de 2.000, anotado.
2. Rectas de 0–45°, arcos de 2–50 m, giro y trazo mixto con río: caudal ≤ 5 %, llegada ≤ 10 %, almacenado ≤ 10 %, sin agua de más en el campo, Courant ≤ 1 en régimen, 0 celdas negativas, balance 0 (los de S-7c, como tests de la gemela).
3. Unión de tres caras y acequia que nace de otra, con agua: los mismos criterios y balance 0.
4. CA-26: el embalse se vacía por el conducto con t50 dentro de la banda del orificio; nada de agua en la celda de muro.
5. `ChannelEdit` con el formato elegido: 100 ediciones en un paso dentro del presupuesto del subpaso 0 (cifra por fijar con la historia).
6. Extracciones: balance 0 con saldos; cada entrada recibe su fracción ± 1 unidad; mismo resultado con las entradas barajadas; GPU = gemela bit a bit.
7. Suma de `L_k` = `T` en todo trazo; CA-39 con el trazo de centro a centro; cadena reconstruida = incremental; mismo hash antes y después de guardar y cargar con acequias, compuertas y un conducto.
8. Hash igual con 1 y 16 hilos y con el paso repartido en fotogramas; igual entre formatos de búfer.
9. /soak-test con semilla fija, con acequias y shadufs, sin regresiones.

## Revisión antes de escribir
Sin agentes (el encargo pide no lanzarlos); las dos revisiones de la skill, hechas por esta sesión.

**Especialista (Godot 4.7 y C#, separación Simulation/Game).**
- Separación: todo lo nuevo es de `Simulation` (tabla, geometría, planificador, gemela) o del adaptador, que sigue sin reglas ni datos (ADR-0001 D13). `Game` no cambia. Sin bloqueos.
- C#: registros de valor sin `float`; `ushort` para largo (≤ 65 m; el mayor medido, 3,57 m) y apertura. El producto del reparto necesita 64 bits: en el sombreador depende de `int64` o de una multiplicación en dos mitades; S-7 lo hizo, el modo no está documentado aquí → riesgo menor, lo cubre el criterio 6.
- Godot: `atomicAdd`, ramas uniformes por grupo y `precise` funcionaron en dispositivo local; en el principal, sin verificar (tabla de compatibilidad).
- Nota menor: el tope del donante 1/5 en las celdas con enlace de conducto es deducción propia de la regla de S-7 para enlaces (1/(4 + enlaces)); confirmar con el código del prototipo.

**Dirección técnica (coherencia y cobertura): CONCERNS, sin bloqueos.**
- Cobertura: todos los TR de la fila 19 de `vision-general.md` tienen decisión; TR-agua-018 solo se cita, como estaba previsto.
- Dos choques con ADR aprobados, resueltos alineándose: tabla de caras como estado (D1, frente a S-7c) y lista de caras en el comando (D2). Ambos son preguntas.
- Preocupaciones: (a) cinco puntos sin medir que se aplican como recomendados (uniones, edición con TF, conducto fuera de una geometría, reparto contra el agua inicial, zanja bajo compuerta cerrada); (b) la exención de `float` se amplía; (c) la compuerta media no cumple lo que el jugador espera de «media».
- Este ADR lo ha escrito y revisado la misma sesión: la revisión independiente es `/architecture-review` en otra sesión.

**Sincronía con las especificaciones — AVISO: hay diferencias de letra.**
- Obras hidráulicas (reglas 2 y 3, F1) dice «largo real del trazo **dentro de su celda**»; aquí el largo es la **parte igual** `T/n` del trazo. A 45° coinciden (1,414 m); en los demás ángulos, no. Cambio a proponer con `/propagate-design-change`.
- CA-39 pide 1,414 m ± 0,001: se cumple con el trazo de centro a centro; con un trazo que no acaba en un centro U da 1,415–1,416.
- `agua-nucleo.md` §2 dice `channelBed` en cm; vale ADR-0008 D4 (0,1 mm).
- `CellDeltas` y `clippedExtraction` (`agua-nucleo.md`, ADR-0002) desaparecen; `channelWidth`, `channelBed` y `ChannelEdits` se conservan. `apertura_media`, `radio_curva_min_acequia_m` y `conducto_no_admitido` se usan con su nombre.
- Parámetros nuevos sin nombre en la especificación: `perdida_local_conducto`, `altura_conducto_m` (propuestos aquí).

## Decisión del usuario
**2026-12-03**, pregunta a pregunta. Confirma las recomendadas de las preguntas 2 a 11. **Pregunta 1: exige ≤ 10 % con 2.000 acequias** (no la recomendada «dato»); el ADR se aprueba con ese criterio y un spike S-7d optimiza el núcleo TF antes de la historia de acequias, que queda bloqueada hasta que se cumpla. Aprobado el 2026-12-03.

## Preguntas abiertas
Todas cerradas el 2026-12-03 (ver «Decisión del usuario»).
1. **Carga de estrés (2.000 acequias, 400 km en 4 km²): ¿debe cumplir ≤ 10 % o basta como dato?** Cerrada: **criterio ≤ 10 %** (decisión del usuario; la recomendada era «dato»); spike S-7d.
2. **Formato en la GPU: ¿TF o PF?** Recomendada: **TF** (más rápido y casi sin memoria), con la edición medida en la primera historia; PF queda de recambio sin cambiar nada más.
3. **Conducto: ¿K y altura como datos del tipo de acequia en `data/`?** Recomendada: **sí**, `perdida_local_conducto` = 1,5 (1,0–2,8) y `altura_conducto_m` = 0,5 (0,2–1).
4. **Compuerta: ¿debe la posición media regular de verdad?** Recomendada: **por ahora F2 tal cual** (aprobada y medida) y **medir la pérdida local según la apertura antes de la historia de compuertas**, porque tal cual la media deja pasar todo el caudal.
5. **¿Se amplía la exención de `float32` al caudal de canal y al de conducto?** Recomendada: **sí**, dentro de los tipos ya exentos; son la misma clase de dato que el caudal de cara.
6. **Tabla de caras: ¿estado de la rejilla (como en ADR-0008 y ADR-0012) o derivada del trazo (S-7c)?** Recomendada: **estado**; el trazo se guarda además en la acequia y su cadena se deriva.
7. **`radio_curva_min_acequia_m`.** Recomendada: **2 m en los dos tipos, rango 2–50 m**; el agua no pide más y se puede subir por aspecto sin coste.
8. **Acequia con soleras fijadas en puntos intermedios: ¿un trazo o varios?** Recomendada: **un trazo**; las soleras son alturas de sus puntos. Solo el cambio de tipo parte el trazo.
9. **Comando: ¿trazo y lista de caras, o solo el trazo?** Recomendada: **los dos, con comprobación** (no cambia ADR-0016 D3). Menor.
10. **Conducto: ¿solo muro de una celda y cruce recto en el MVP?** Recomendada: **sí**, hasta medir más geometrías. Menor.
11. **Demoler el muro sobre un conducto.** Recomendada: **queda canal abierto**; no se prohíbe. Menor.
- Pendiente técnico (no es pregunta de diseño). Interpretaciones técnicas no aisladas en S-7: el reparto se hace contra el agua del inicio del paso (D7) y la zanja conserva su ancho nominal con la compuerta cerrada (D1). Se fijan con el primer test de la gemela.

## Notas posteriores

### 2026-12-03: S-7d, núcleo TFx (D3 y «Rendimiento»). Decisión del usuario
Fuente: [`spike-nucleo-canales.md`](../30-investigacion/spike-nucleo-canales.md) (SUFICIENTE, una sola máquina).
- **Se adopta TFx.** La marca por trozo lleva además el bit **«extendida»** (hay alguna celda extendida a ≤ 2 celdas del trozo). Un trozo marcado **sin** ese bit recorre solo los enlaces **E y S** (y sus entrantes); con él, los seis. Sin memoria nueva y sin cambiar el formato de D3. El bit se calcula donde se calcula la marca, también en cada `ChannelEdit` que cree o quite una celda extendida.
- **Mismo resultado:** hash igual que TF en los casos de S-7b y S-7c, determinista y balance 0.
- **Rendimiento (GPU, 4 km, frente al núcleo sin canales):** 2.000 acequias **+2,9 %** (TF +10,8 % en la misma tanda): **cumple el ≤ 10 % exigido**; 200 dispersas +0,5 %, agrupadas +2,7 %; sin acequias +1,4 %. Gemela con activación por celda (PFc), +1,1 y +6,2 % con 2.000 (ruido de ±5 puntos).
- Sin acequias, TFx quedó 0,6 puntos sobre TF, con un margen propio del spike de 0,5. Es el mismo camino de código y parece ruido: **la medida se repite en la historia**.
- **La historia de acequias deja de estar bloqueada.** Donde D3 y «Rendimiento» dicen «no cumple todavía» o «+10,7 %», vale esta nota.

### 2026-12-03: S-7e, compuerta de fondo GR (D6). Decisión del usuario
Fuente: [`spike-compuerta.md`](../30-investigacion/spike-compuerta.md) (CONCLUYENTE, una sola máquina y una geometría de acequia). **Sustituye a «F2 tal cual» de D6** y, para la compuerta, al «ancho efectivo» de D1.
- La compuerta es una **compuerta de fondo** en la cara (C3KF aplicado a una cara): la apertura limita la lámina que conduce la cara a `apertura × profundidad_acequia_m`, con la pérdida local `perdida_compuerta` (dato, 2,7; rango 2,0–4,0) y salida libre, **solo mientras la hoja toca el agua**; si no, la cara es canal abierto.
- El ancho de la cara no cambia. Cerrada (0), por el canal no pasa agua, y la fila sigue contando como cara con canal (D1); `apply_edits` pone a 0 su caudal.
- El registro extendido de D3 lleva techo, pérdida y la marca de salida libre con un valor más («compuerta»). No cambia el formato.
- `apertura_media` = **0,5 = hoja a media altura**: no deja pasar la mitad del caudal, sino el **82–90 %** desde una toma con 22 cm de carga. Es lo físico.
- Medido: a media apertura la toma pasa 0,0298 m³/s, el 82 % de su caudal abierto (referencia de orificio, 0,0285–0,0314), y con caudal fijo la lámina sube 2,5 cm (referencia, 1,7–3,3); balance 0; mismo hash en gemela y GPU; +0,2–0,55 % de coste con 200–2.000 compuertas. A apertura 0,1 queda un 24 % por debajo de la banda.
- **Fuera de lo medido:** al reabrir de golpe el Courant llega a 1,02–1,21 (en las tres opciones del spike) y un depósito profundo con aporte o aliviadero oscila. Los estudia **S-7f** (en curso), antes de las historias del agua.
- [PREGUNTA] Compuerta en una cara de conducto (D5 toma «el menor de los anchos efectivos»): con GR la apertura ya no cambia el ancho y el spike no midió compuerta con conducto. Cerrada, el enlace no lleva agua; qué hace la posición media está sin decidir.

### 2026-12-03: compuerta en una cara de conducto (D5 y D6). Decisión del usuario
Cierra la `[PREGUNTA]` de la nota de S-7e.
- Una compuerta sobre una cara de conducto está **solo abierta o cerrada** hasta que se mida el conjunto: en el MVP **no se ofrece la posición media** en una cara de conducto.
- Abierta, el enlace es el de D5; cerrada, no lleva agua.
- En las demás caras de acequia no cambia nada: la compuerta de fondo mantiene sus tres posiciones.

### 2026-12-04: S-7f y S-7g, estabilidad del núcleo (D4–D6). Decisión del usuario
Fuentes: [`spike-estabilidad-agua.md`](../30-investigacion/spike-estabilidad-agua.md) y [`spike-remedio-agua.md`](../30-investigacion/spike-remedio-agua.md) (PARCIAL, una sola máquina).
- El Courant > 1 al reabrir una compuerta (S-7e) era la **oscilación del depósito**, no la velocidad de la compuerta. Se corrige con la nota de ADR-0001 de la misma fecha (`factor_cfl_2d` 0,8 y `theta_difusion` 0,9, solo en la superficie).
- Con ella, GR queda en Courant del canal ≤ 0,97 (S1) y 0,83 (S2), con G1 (0,0298 m³/s) y G4 (0,025 m) dentro de su banda; C3KF vacía el embalse con t50 = 59 min (banda del orificio, 44,5–74,2), sin cambios de signo y con un caudal punta de 0,94 m³/s (antes 2,2, que era la oscilación).
- **SCp (D4) no cambia:** no lleva la velocidad ni ve la edición, y el factor del planificador de superficie no se aplica al del canal.
- Cierra el «Fuera de lo medido» de la nota de S-7e.

### 2026-12-12: activación de trozos con conductos (revisión adversaria del agua, H2). Sin cambiar ninguna decisión
Fuente: `production/informes/revisiones/codigo-agua-adversaria-2026-12-12.md`, H2.
- La regla de activación supone que el agua cruza **una cara por subpaso**. El enlace de conducto salta la celda de muro (2 celdas), y los enlaces extendidos de TFx son diagonales.
- Con conductos, validar al montar el solver que **periodo de activación (`cadencia_activacion_subpasos`) × salto máximo ≤ lado del trozo** (`lado_trozo_celdas`), con salto 2. Si no, el agua sale de los trozos activos y se pierde.
- La historia de canales añade la prueba de un conducto en el borde de un trozo.

### 2026-12-29: registro de la zanja y memoria en la GPU (D3). Con permiso del usuario
Fuente: obras-hidraulicas 008 y 011; `production/informes/revisiones/previa-r1110-acequia-gpu.md`.
- El tercer «largo» del registro de 16 B guarda los bits bajos de la **superficie de la zanja**, no un largo: la superficie llega exacta a la GPU, como la usa la gemela (D9). El hondo se guarda en 22 bits.
- El caudal de canal y su resto son 32 B más por registro (dos copias), 48 B en total.
- Memoria medida a 4 km: 0,79 / 1,81 / 10,96 MB con 0 / 200 / 2.000 acequias (referencia de D3: 0,7 / 1,3 / 6,7); con los búferes crecidos, hasta 21,14 MB, por debajo de los 32 MB densos que D3 descartó.

### 2026-12-29: tamaño libre, bocas y roce de las paredes (D1 a D4). Con permiso del usuario; sin cambiar el texto anterior
Fuente: `docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md` y sus seis respuestas. Lo que sigue manda sobre D1 a D4 donde difiera. Las cifras son cálculo; las mide la historia 034.
- **D1, ancho.** `channelWidth` es el ancho **elegido** por el jugador, de 20 a 100 cm, no el de un tipo de 50 o 100. El juego trae un solo tipo, `earth`, con rangos.
- **D1, fondo de la zanja.** Es la solera más baja de sus caras con canal **y nunca por encima de la celda**. En la celda de hueco de una boca la zanja tiene capacidad 0 y el nivel es el de la celda.
- **Boca.** Cara en la que la acequia se abre a una zanja excavada o al cauce; solo puede ser la primera del trazo, la última o ambas. En F1 cuenta la celda de tierra. `channelBed` sigue midiéndose bajo la cota de la cara (la menor de las dos celdas), así que ahí puede ser **negativo**. La fila de la cara lleva una marca de boca: con el signo no basta, porque una acequia más honda que el hueco da una solera positiva y su celda ocupada también debe ser la de tierra (historia 044).
- **D2, comando y estado.** Se añaden el ancho, el hondo y qué extremos son bocas; de las soleras fijadas se admite la de la primera cara (la toma). Tramos de ancho o hondo distinto son trazos distintos.
- **D3, palabra de cara.** En vez de 16 bits de ancho y 16 de solera sin signo, 8 bits de ancho (hasta 200 cm) y 24 de solera con signo. Sin memoria nueva.
- **D4.** «Gratis con río» solo vale si el río es más hondo que la acequia. En el valle actual el río lleva unos 14 cm en primavera (medido el 2026-12-31, con el caudal nuevo; la estimación anterior era 2–10 cm y de ella salen los 28–50 subpasos) y una acequia llena de 1 m los sube a unos 157 en todo el mapa.
- **Roce de las paredes.** El rozamiento de las caras con canal usa el radio hidráulico `ancho × altura / (ancho + 2 × altura)`, igual en la gemela y en la GPU. Sin él, una acequia de 0,2 × 0,2 llevaría el doble de lo real y una de 0,2 × 1, cinco veces más. Los spikes S-7 a S-7g se midieron sin él: sus caudales de referencia cambian.
- **Salida libre en las bocas.** En una cara con la solera por encima de una de sus celdas, el nivel del agua de esa celda no cuenta por debajo de la solera, como en el conducto de D5.
- **Pendiente por defecto 0 y corte máximo 1,5 m** (decisión del usuario). Con fondo plano la única pendiente es la de la superficie del agua: el temblor de la lámina en horizontal pasa a ser el caso normal y se mide primero.

### 2026-12-29: desagüe de los extremos (D1 a D3). Con permiso del usuario; sin cambiar el texto anterior
Fuente: decisión del usuario del 2026-12-29 (obras hidráulicas, regla 3, «Desagüe de los extremos»; CA-58 a CA-61). La implementa la historia 046. Sin medir.
- **Qué pasaba.** La última celda de una cadena solo tiene canal en una cara. Por las demás, el agua pasa como lámina sobre la más alta de las dos celdas: la zanja no vaciaba hasta llenarse, aunque tuviera un barranco al lado.
- **Cara abierta (derivada, no es estado).** Cara sin fila de una celda de extremo (una sola cara con canal) o de esquina, cuya otra celda tiene la cota efectiva **por debajo del fondo de la zanja**. Solo cuentan las celdas que comparten cara. Se excluye la celda del hueco de una boca. No distingue lo natural de lo excavado.
- **Esquina.** Celda con dos caras con canal en ángulo recto, si ninguna de sus dos vecinas en la acequia es también un giro. Los escalones de una diagonal van siempre seguidos y no cuentan. `[PREGUNTA: aplicada la recomendada]`
- **Para el agua es un canal más:** ancho y largo de la cara con canal de su celda y solera igual al fondo de la zanja (negativa bajo la cota de la cara, como en una boca). Valen la salida libre y el remanso de la nota anterior. Su caudal y su resto son estado del agua, como los de cualquier cara con canal.
- **Dónde se calcula:** al formar los `ChannelEdits`, a partir de la rejilla, cuando cambian las caras o la cota de las celdas. La gemela y la GPU reciben lo mismo; ni el formato de D3 ni el sombreador cambian.
- **Superficie de la zanja:** la cara abierta no suma en la fórmula de D1; si sumara, abrir un extremo agrandaría la zanja. En la celda baja, si no tiene otro canal, la capacidad es 0, como en el hueco de una boca.
- **Lo que no toca:** la tabla de caras de la rejilla, la ocupación y el bloqueo de columna (N1), F1 y el comando.

### 2026-12-29: factor propio del canal en SCp (D4). Decisión del usuario

Fuente: obras-hidraulicas 010; `production/informes/revisiones/previa-r1136-subpasos.md`.
- N₂ usa α · `cfl_channel_factor` (0,8, en `data/water/core`): N₂ = ⌈Δt_paso · √(g · h) / (α · 0,8 · L_min)⌉. El factor de la superficie sigue sin aplicarse al canal. Matiza la nota del 2026-12-04 («SCp no cambia»): SCp sigue sin llevar la velocidad, y este factor es su margen.
- Motivo: con α = 0,85 a secas, la oscilación de una acequia cerrada de 1 m llega a Courant 1,12 y echa 191 L al campo en 2 h; con 0,8, Courant 0,80 y 0 L.
- Coste: un 25 % más de subpasos sobre N₂, solo cuando la acequia manda. Con caras de 1,414 m, el sobrecoste máximo de D4 (+36 a +41 %) pasa a +70 a +76 % `[cálculo]`.

### 2026-12-29: largo mínimo de cara para el cálculo del agua (D2 a D4). Decisión del usuario

Fuente: obras-hidraulicas 010, hallazgo 1 de `production/informes/revisiones/previa-r1136-subpasos.md`.
- Una cara más corta que `min_channel_face_length_m` (en `data/water/core`) entra en el agua con ese largo. Se aplica al cuantizar la fila, así que vale igual para el flujo, los subpasos y los dos solvers. La fila de la rejilla y el trazo no cambian: se puede trazar lo que se quiera (caso límite 18).
- Motivo: N₂ usa la cara más corta de todo el mapa; una de 1 cm llevaría unos 24.000 subpasos.
- Valor 1 m, medido en obras 048 y dado por bueno por el usuario (2026-12-30): quita entre un 1,2 y un 4,9 % de caudal en el montaje del test y hasta un 16 % en cadenas de muchas caras cortas (`previa-r1143-caras-cortas.md`).

### 2026-12-30: la acequia nueva cuenta en SCp desde el paso en que se construye (D4). Decisión del usuario

Fuente: `production/informes/revisiones/previa-r1159-boca.md`; obras-hidraulicas 051.
- Desde el paso de la edición y hasta que el resumen la trae, N₂ cuenta el largo de las caras nuevas y el hondo que pueden llegar a tener. Después, como antes. Sin acequias no cambia nada.
- Motivo: con el retardo del resumen, abrir una boca echa agua fuera (hasta 11,5 m³ con 50 caras de 1 m; unos 200 L contando la acequia desde el principio).
- El margen extra por velocidad se mide en la 051 y no se decide aquí.

### 2026-12-31: pared, compuerta de borde y hueco en el muro (D1, D5 y D6). Decisión del usuario; sin cambiar el texto anterior

Fuente: `production/informes/cambios-pendientes-2026-12-31.md`, bloque A; obras hidráulicas, reglas 3, 6 y 13. Sin medir.
- **Pared (D1).** Matiza la nota del 2026-12-29 («nunca por encima de la celda»): con pared, el fondo puede quedar por encima de la celda. La celda cuenta para el agua como un muro bajo con la zanja en lo alto. **Por comprobar con agua antes de programarlo.**
- **Desagüe de los extremos.** Excepción a la nota del 2026-12-29: una esquina con pared no es una cara abierta. Los extremos no cambian.
- **Compuerta de borde (D6).** Una cara lateral con compuerta es una cara abierta con apertura. A diferencia de la del extremo, su apertura es estado: entra en el guardado y en el hash.
- **Hueco abierto (D5).** Si el borde de la acequia llega a la coronación, el muro se abre en esa celda y el agua pasa a cielo abierto; si queda por debajo, es el conducto cubierto de D5. El límite de una celda de grueso y cruce recto se mantiene, porque es lo medido.

### 2026-12-31: tipos de acequia, acequia sobre un muro y muro sobre una acequia (D1 y D5). Decisión del usuario; sin cambiar el texto anterior

Fuente: `production/informes/cambios-de-diseno/impacto-2026-12-31-acequias-que-riegan.md`, C3, C4 y C6. Sin medir.
- **Tipos (D1).** El juego trae dos, `earth` y uno de piedra (id por fijar en su historia de datos). Sustituye al «un solo tipo» de la nota del 2026-12-29; el ancho y el hondo los sigue eligiendo el jugador.
- **Acequia sobre un muro (D5).** El límite de una celda y cruce recto vale al **atravesar** el muro, con la solera bajo la coronación. Con pared y la solera a la altura de la coronación o más alta, la acequia corre por encima, sin límite de celdas ni de giros, y no es un conducto. Entra en la prueba con agua de la pared.
- **Muro sobre una acequia.** El bloqueo de columna de N1 no impide levantar un muro sobre una cara con canal; vale lo que admite D5.

### 2026-12-31: el lado alto lo decide el terreno (D2). Decisión del usuario; sin cambiar el texto anterior

Fuente: `production/informes/sentido-del-agua-2026-12-31.md`; obras hidráulicas, regla 3 y F1.
- La **primera cara** del comando `ditches.build` es la del **lado alto** del trazo, no la del primer punto dibujado. Quien arma la orden da la vuelta al trazo si hace falta; el manejador, el estado, el guardado y el hash no cambian.
- «A nivel» viaja como una toma en esa primera cara y pendiente 0: el formato de la orden no cambia.
- El cálculo del agua no usa este orden: el caudal va del nivel alto al bajo y puede cambiar de sentido.

### 2026-12-31: las caras con canal se reparten el agua de la zanja (D1 y D3). Decisión del usuario; sin cambiar el texto anterior

Fuente: obras-hidraulicas 054.
- **D1, tope del donante.** Una cara con canal saca en un subpaso, como mucho, 1/n del agua que hay en la zanja de su celda más un cuarto de la que está por encima del terreno. n son sus caras con canal por las que pasa agua: ni compuertas cerradas ni caras del borde del mapa. Una cara sin canal saca como mucho un cuarto de la que está por encima del terreno. Si n es 0, el agua de la zanja no sale. Sustituye, solo en las celdas con zanja, al cuarto de toda el agua. Las cuatro caras nunca sacan más de lo que hay.
- **D3, registro.** n va en los bits 29 a 31 de la palabra de los largos. Sin memoria nueva.
- **Motivo.** El cuarto frenaba el agua y la acequia inclinada iba entre un 18 y un 66 % más llena (pendientes 0,01 y 0,02, paso de 60 s). Ahora, ± 5 %, sin añadir subpasos ni coste medible.
- **Límite.** SCp sigue sin contar la velocidad. Por encima de media cara por subpaso, el tope vuelve a frenar: a pendiente 0,05, con la acequia como única agua honda del mapa, va entre un 28 y un 41 % más llena (antes, entre un 104 y un 126 %).

### 2026-12-31: la zanja de una celda no es mayor que la celda (D1). Sin cambiar el texto anterior

Fuente: obras-hidraulicas 055 (hallazgo de la 032).
- **D1, superficie en planta.** La fórmula de la superficie en planta de la zanja se acota a la superficie de la celda (40.000 cm² con celdas de 2 m), en uniones y en extremos. Por debajo del tope no cambia.
- **Motivo.** Un trazo en zigzag daba a las caras más largo del que cabe en la celda: una cruz de 1 m llegaba a 98.800 cm² y guardaba más agua de la que cabe.
- **Alcance.** Se aplica en la zanja derivada: no rechaza ningún trazo, vale para las acequias ya guardadas y la gemela y la GPU reciben el mismo valor. El hash solo cambia si alguna celda pasaba del tope.

### 2027-01-02: dónde se resuelve el trazo a caras (D2). Decisión del usuario; sin cambiar el texto anterior

Fuente: calidad de código 024; ADR-0016, nota del 2027-01-02.
- Donde D2 y las interfaces dicen `GridResolve` para el trazo de acequia a caras y su largo `L_k`, vale `World/Terrain.ChannelResolve`, como único camino. Las reglas no cambian.
