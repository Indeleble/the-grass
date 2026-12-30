---
titulo: Toma de agua y tamaño libre de las acequias — propuesta de cambio con su impacto
sistema: transversal
estado: borrador
fecha: 2026-12-29
relacionados: [docs/10-sistemas/agua/obras-hidraulicas/especificacion.md, docs/10-sistemas/agua/obras-hidraulicas/pruebas.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/40-decisiones/adr-0001-metodo-del-agua.md, docs/40-decisiones/adr-0008-rejilla-del-terreno.md, docs/40-decisiones/adr-0017-render-del-terreno.md, docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md, docs/30-investigacion/zanjas-estrechas-2026-12-29.md, production/epics/obras-hidraulicas.md]
---

# Toma de agua y tamaño libre de las acequias

Etiquetas: **[código]** leído hoy en `f9405ab6e`; **[cálculo]** cuenta hecha aquí; **[análisis]** razonamiento sin medir. No se ha ejecutado nada. Origen: sesión r1134-toma. Las `[PREGUNTA]` llevan aplicada la recomendada y se repiten al final.

## 1. Qué se decide y qué sale

**Decisiones del usuario:** (1) ancho y hondo libres, cada uno entre 0,2 y 1 m, con botones; (2) el hondo se mide desde el terreno por el que corre la acequia, y solo entra agua si la superficie del origen queda por encima del fondo de la acequia en la toma.

1. **La regla cabe en F1 con un cambio pequeño:** en la cara donde la acequia se abre a un hueco (zanja o cauce) cuenta el terreno del lado de tierra, no la menor de las dos celdas. En el resto, F1 no cambia.
2. **El solver necesita un arreglo antes de recibirla.** Hoy, una solera más alta que el fondo de la celda de origen da un nivel de agua falso en la gemela, y la GPU la rechaza (§3).
3. **Consecuencia en la partida:** el cauce del valle tiene 0,5 m de hondo y lleva 2–10 cm de agua. **Con 0,3 m de hondo ninguna acequia tomará del río sin una presa;** hacen falta unos 0,45–0,5 m (§2, caso B).
4. **Con 0,2 m el agua conserva el volumen exacto,** pero el modelo no cuenta el roce de las paredes: una acequia de 0,2 × 0,2 llevaría el doble de lo real, y una de 0,2 × 1, cinco veces más (§4).
5. **El dibujo actual no sirve por debajo de unos 0,3 m;** hay una salida sin gastar más memoria, por probar (§5).

## 2. La regla nueva

**Boca:** cara en la que la acequia se abre a un hueco, que es una celda de una zanja excavada o del cauce del río. Solo puede ser la primera cara del trazo, la última o ambas.

- `terreno_i` = la menor de las dos celdas (como hoy); **en una boca, la celda de tierra**.
- `solera_0 = terreno_0 − hondo` (o `terreno_0 − hondo_toma`, si el jugador ajusta la toma) y `solera_i = mín(solera_{i−1} − pendiente × L_i, terreno_i − hondo)`, como hoy. El tope de 1,2 m se mide contra `terreno_i`.
- **La herramienta recorta el trazo en la boca:** si el jugador empieza o acaba dentro del hueco, el trazo se corta en la celda del hueco pegada a la orilla. Así no se excava una acequia en el fondo del río, que es lo que hoy arrastra la solera hacia abajo.
- **Si el trazo cruza un hueco, salen dos acequias** en el mismo plano: una que entra y otra que sale.
- El manejador no adivina: el comando dice si el primer y el último extremo son bocas. No depende del agua de hoy, solo del terreno.
- **Agua:** no hay regla de «permitir o prohibir». El agua pasa si su superficie supera la solera de la boca, y pasa más cuanto más la supere.

Descartadas: medir siempre desde la celda más alta (en una ladera en diagonal, la celda baja queda sin hondo y el agua se sale); distinguir la orilla por un umbral de pendiente (falla en laderas); medir desde la superficie del agua (cambia cada día y no es igual en GPU y gemela).

### Comprobación con números [cálculo]
Terreno a 10,00 m, pendiente 0,003, caras de 2 m (la solera baja 6 mm por cara).

| Caso | Hoy | Regla nueva |
|---|---|---|
| **A. Zanja de 1 m con 0,5 m de agua** (fondo 9,00, agua 9,50) | solera 8,70; a la segunda cara, 1,306 m de hondo: rechazada | hondo 0,3: solera 9,70, **no entra**. 0,50: 9,50, justo a ras, no entra. **0,51: entra con 1 cm.** 0,60: 10 cm, unos 13 L/s con 0,5 m de ancho |
| **B. Río del valle** (escalón de 0,5 m, fondo 9,50; agua 2–3 cm en verano y 6–10 en primavera) | hondo 0,3: solera 9,20, el campo queda cortado 0,8 m y siempre coge | 0,3: 9,70, **nunca**, salvo en crecida o con una presa que suba el agua 0,2 m. 0,45: solo con más de 5 cm. 0,5: a ras del lecho, coge siempre que corra. 0,6: 10 cm bajo el lecho, puede llevárselo casi todo |
| **C. Orilla en pendiente** (9,50 · 9,70 · 9,85 · 10,00) | hondo 0,3: 9,20 | 0,3: boca a 9,40, coge; más arriba el corte llega a 0,61 m porque el terreno sube. Con la toma a 0,1: 9,60, no coge hasta 10 cm de agua |
| **D. Cauce poco hondo** (0,25 m con 0,10 de agua; fondo 9,75, agua 9,85) | hondo 0,2: 9,55 | 0,2: 9,80, entra con 5 cm |
| **E. Entrada en una zanja de 1 m**, tras 20 caras con hondo 0,3 | la última cara baja a 8,70 y su celda de tierra guarda 1,3 m³ que no se ven | llega a 9,58 y **cae**: 0,28 m si la zanja tiene 0,3 m de agua. Si la zanja sube de 9,58, remansa la acequia |
| **F. Cruza una zanja de 1 m** | rechazada (caso A) | dos acequias; la segunda no recibe hasta que la zanja tenga 0,70 m de agua (28 m³ si mide 2 × 20 m). Para pasar sin llenarla haría falta un acueducto, fuera del MVP |
| **F bis. Hondonada natural** de 0,4 m | sigue, y a la salida corta 0,71–0,75 m | igual: es terreno por el que corre. Una de 0,95 m se rechaza por el tope |
| **G. Terreno que sube** | tope 1,2 m | igual. El margen es `1,2 − hondo − 0,003 × largo`: con hondo 0,3 y 100 m, sube como mucho 0,6 m |
| **H. Rama de otra acequia** (principal 0,5 de hondo, 0,2 de agua: superficie 9,70) | la rama ya nace a su hondo | igual, sin boca: rama de 0,3, nada; de 0,4, 10 cm. Una rama que llega más alta, cae |

**Aviso sobre el tope de 1,2 m [cálculo].** La solera siempre baja, así que en llano una acequia tiene un largo máximo: 333 m con hondo 0,2; 233 con 0,5; 133 con 0,8 y **67 m con 1 m**. Con pendiente 0,001 el largo se triplica.

**Orilla del río [código].** El generador talla la orilla en una sola celda (pared posible de 0,66 m para un cauce de 0,5; `BankSection`), así que hoy el caso normal es el B; el C aparece si el jugador retoca el terreno. El calado del río sale de Manning con n = 0,035, 4 m de ancho y pendiente 0,0005–0,003: 1,5–2,6 cm con 0,006 m³/s y 6–10 cm con 0,06.

**Altura de la toma.** Un segundo par de botones, «toma», cambia solo la solera de la primera cara (de 0,05 a 1,2 m bajo el terreno, por defecto igual al hondo). Más alta hace de vertedero: solo entra lo que sobra. Más baja hunde toda la acequia, porque la solera nunca sube. Es el «fijar la solera de un punto» que la especificación ya tiene (regla 3), limitado al primer punto: el comando y el guardado ya llevan esa lista (`Pins`), hoy rechazada. `[PREGUNTA 2]`

## 3. Lo que hay que cambiar en el agua [código]

- **Nivel falso en la celda de origen.** `DitchCells.Update` toma como fondo la solera más baja de las caras. En una celda de zanja a 9,00 con su única cara a 9,70, el fondo queda **por encima** de la celda y `DitchLevel.Surface` calcula una capacidad negativa: suma agua que no existe. Arreglo: el fondo nunca es más alto que la celda (`mín(fondo, celda)`); entonces la capacidad es 0 y el nivel, el correcto.
- **Signo en la GPU.** La fila guarda la solera «bajo la cota de la cara», y en una boca sale negativa (−7.000 unidades). La tabla del terreno y la gemela lo admiten; `GpuChannelRecords` lo rechaza y lo empaqueta en 16 bits sin signo. Arreglo **sin memoria nueva**: en esa palabra, 8 bits de ancho (hasta 200 cm) y 24 de solera con signo. No basta con 16 con signo (±3,28 m): se pueden excavar zanjas de 5 m.
- **Caída libre.** Al caer a una zanja, el caudal usa todo el desnivel como pendiente y corre de más: con 10 cm de agua y 0,5 m de caída, unos 0,32 m²/s frente a 0,10 del caudal crítico. Arreglo, solo en caras con la solera por encima de una de sus celdas: el nivel de abajo no cuenta por debajo de la solera, como en el conducto de D5 (baja a unos 0,14). `[análisis; se mide en la 037]`
- **Ocupación.** Hoy una cara ocupa su celda más baja; en una boca sería la del río. Debe ser la de tierra (`FaceChannels.TakesUp`). Las dos siguen con la columna bloqueada: no se puede ahondar la zanja junto a una toma sin demoler la acequia.

## 4. Simular 0,2 × 0,2 m

| Aspecto | Cuenta | Juicio |
|---|---|---|
| Volumen por cara | 0,08 m³ = 800 unidades en recto; 564 a 45° | suficiente |
| Escalón mínimo de nivel | 1 unidad = 0,25 mm (0,35 a 45°; 0,10 con 0,5 m de ancho) | la caída entre celdas es de 6 mm con 0,003 y 2 mm con 0,001: 24 y 8 escalones. En horizontal puede temblar: medir |
| Redondeo del caudal | cada cara guarda su resto (2⁻³⁰ de unidad): 1 L/s no se pierde | balance exacto por construcción |
| Subpasos por paso de 60 s (cara de 1,41 m) | 71 con 0,2 m de agua; 111 con 0,5; 157 con 1 | el ancho no influye; el hondo sí |
| Tope por subpaso (¼ del agua de la celda) | con 71 subpasos limita a 0,41 m/s | normal a 0,003: 0,2–0,3 m/s. Con pendiente ≥ 0,02 puede frenar: medir |
| Coste por metro y memoria | iguales a los de 0,5 m (mismas caras y registro) | sin cambio |

**El río no paga los subpasos.** ADR-0020 da por gratis los de la acequia «con río», pero aquí el río lleva 2–10 cm (28–50 subpasos). **Una acequia de 1 m llena los sube a 157 en todo el mapa**, tres veces más; una zanja excavada con 1 m de agua ya cuesta 158 hoy. No es un problema nuevo, pero los hondos de 1 m lo harán frecuente. Va en los criterios de la 010 y la 012a. **Corrección (2026-12-30, revisión de la 012a):** esas cifras olvidan la charca de inicio, que sube N a 189 en unas 3 horas de juego; una diagonal llena de 1 m pide 197.

**Falta el roce de las paredes.** `SurfaceFlux.Inertial` usa la altura del agua como radio hidráulico: vale para un río, no para un surco. Exceso de caudal frente a Manning con paredes **[cálculo]**:

| Sección llena | Modelo | Con paredes | Exceso |
|---|---|---|---|
| 0,2 × 0,2 | 21 L/s | 10 L/s | ×2,1 |
| 0,5 × 0,3 | 105 | 62 | ×1,7 |
| 1 × 0,3 | 210 | 154 | ×1,4 |
| 1 × 1 | 1.565 | 752 | ×2,1 |
| 0,2 × 1 | 313 | 63 | ×4,9 |

Los spikes no lo vieron porque su rejilla de referencia tampoco tenía paredes. Arreglo: radio `ancho × altura / (ancho + 2 × altura)` en el rozamiento del canal, en la gemela y la GPU. Cambia las referencias de `ChannelFidelityTests`. `[PREGUNTA 4]`

**Uniones de tamaños distintos.** Una celda con dos acequias tiene un solo fondo, el más bajo, para toda su superficie. Rama de 0,2 × 1 m saliendo de una de 0,5 × 0,5: guarda 1,2 m³ frente a unos 0,7 reales. Es una celda y solo retrasa la llegada; se mide en la 032.

### Medida que lo demuestra (historia 034, criterios fijados antes de medir)
Prueba lenta con la gemela sobre `ChannelTestSolver`, sin prototipo aparte: el código real ya admite cualquier ancho. Secciones 0,2 × 0,2, 0,2 × 1, 0,5 × 0,3 y 1 × 1; pendientes 0, 0,001, 0,003 y 0,02; a 0° y 45°; caudales del 5, 25 y 80 % de la sección llena; 200 m y 2 h.

| Criterio | Pasa si |
|---|---|
| Caudal en régimen a 50, 100 y 150 m | ± 5 % del aporte |
| Altura en régimen, con pendiente > 0 | ± 10 % de Manning con paredes (hoy no lo cumplirá: es el fallo inicial de la 036) |
| Temblor de la lámina en los 300 últimos pasos | ≤ 2 mm o el 5 % de la altura, lo mayor |
| Llegada a 150 m | ± 15 % frente a la misma prueba con 8 veces más subpasos |
| Balance, celdas negativas y hash con 1 y 16 hilos | 0, 0 e igual |
| Courant con el planificador de la 010 | ≤ 1 en todas las caras |
| Peor caso del agua en la GPU, en el valle, con 200 m de 1 × 1 llenos | ≤ 4 ms por fotograma (`gpu_budget_ms_per_frame`) |

Si 0,2 m falla en temblor o llegada, el mínimo sube a 0,3 m y se pregunta al usuario; no se ajustan las tolerancias.

## 5. Dibujo por debajo de 0,5 m [código y cálculo]

El campo guarda cada 0,25 m la distancia al borde y la interpola. Entre dos muestras, el eje de una acequia queda a 0,125 m de ambas: con 0,2 m de ancho las dos dicen «fuera» y **la acequia desaparece a trozos**. Además, el pie del talud entra 0,15 m por lado, más que los 0,10 de medio ancho; y el rayo avanza hasta 0,10 m por paso, que puede saltarse el surco.

| Opción | Memoria (512 teselas) | A favor y en contra |
|---|---|---|
| **A. Distancia al eje con signo (izquierda o derecha)**, con el ancho y el hondo en el mismo texel | **68 MB, como hoy** (cuatro canales de 16 bits en vez de dos de 32) | en tramo recto interpola exacto con cualquier ancho; en curva de 2 m se desvía 4 mm. Riesgo: uniones y puntas, donde cambia el signo |
| B. Muestra de 0,125 m en todo | 271 MB | sencilla; cuesta cuatro veces más y rehacer teselas, también |
| C. Muestra de 0,125 m solo en teselas con acequias de menos de 0,5 m | 68 MB más 0,53 por tesela fina | reserva de A; dos texturas y dos caminos en el sombreador |
| D. Pintarla sin relieve por debajo de 0,3 m | sin cambio | reserva final; se pierde el hueco |

**Recomendada: A, con C de reserva.** Pie del talud proporcional (`mín(0,15 m, 0,3 × ancho)`), pendiente del talud según el hondo y avance del rayo ≤ ¼ del ancho. **Prototipo (042):** 0,2, 0,3, 0,5 y 1 m, rectas a 0°, 20° y 45°, arco de 2 m, T, cruz y puntas. Pasa si no hay cortes ni dientes, el borde se desvía ≤ 3 cm, la tesela se rehace en ≤ 2 ms y el terreno cabe en 2,5 ms de GPU. De lejos, 0,2 m bajan de un píxel antes: 017j.

La 017e (en curso, r1132) sigue valiendo para 0,5 y 1 m; no hace falta pararla.

## 6. Datos, comando, guardado y publicación

- **Datos:** un solo tipo, `earth`, sustituye a `narrow` y `wide`: `min_ditch_width_m` 0,2, `max_ditch_width_m` 1, `min_ditch_depth_m` 0,2, `max_chosen_ditch_depth_m` 1, y ancho y hondo por defecto. Sigue `max_ditch_depth_m` 1,2 (tope del corte), la pendiente y el radio. Los pasos de los botones van en `data/game/tools/drawing.jsonc`: 0,1 m para ancho y hondo, 0,05 para la toma. Los tipos quedan para los mods. `[PREGUNTA 3: por defecto 0,5 × 0,5]`
- **`ditches.build`, versión 2:** gana `WidthCm`, `DepthUnits`, `OpensAtStart` y `OpensAtEnd`; de `Pins` admite uno en la cara 0 (la toma). Rechazos nuevos al final de la lista: ancho o hondo fuera de rango, toma fuera de rango y boca sin hueco (la celda de fuera no está más baja).
- **Guardado:** `ditches` pasa a versión 2 con ancho, hondo y bocas; las filas de cara no cambian de forma. No hay herramienta publicada, así que ninguna partida real tiene acequias: la versión 1 se lee solo si está vacía. Cambian el hash del contenido y puede cambiar el punto del día 1; se renueva una vez, en la 035.
- **Publicación:** ya da el ancho y las soleras absolutas; `DitchPublisher` debe seguir calculándolas con la menor de las celdas, que es la referencia de la fila. Se añade el hondo elegido.

## 7. Textos antiguo → nuevo (los aplica la principal con permiso del usuario)

| Documento | Antiguo | Nuevo |
|---|---|---|
| Obras hidráulicas, Resumen | «canales de 0,5–1 m» | «canales de 0,2–1 m de ancho y de hondo» |
| Ídem, Frontera | «acequia de 0,5 o 1 m» | «acequia de 0,2 a 1 m» |
| Ídem, regla 2 | «`ancho` (0,5 o 1 m, según el tipo)» | «`ancho` (de 0,2 a 1 m, elegido por el jugador dentro del rango de su tipo)» |
| Ídem, regla 3 (añadido) | — | «El jugador elige ancho y hondo. El hondo se mide desde el terreno por el que corre. **Boca:** donde la acequia se abre a una zanja excavada o al cauce, cuenta el terreno de la orilla, no el fondo del hueco. El trazo se recorta en la boca, y si cruza un hueco son dos acequias. El jugador puede subir o bajar la toma.» |
| Ídem, regla 3, Ocupación | «la celda de menor cota […] (la que fija `cota_terreno_i`)» | «la celda de menor cota […]; en una boca, la de tierra» |
| Ídem, F1 | «`cota_terreno_i` es la menor de las cotas de las dos celdas de la cara.» | «… de la cara; en una boca, la de la celda de tierra. Con la toma ajustada, `solera_0 = cota_terreno_0 − hondo_toma`.» |
| Ídem, F1, variables | `profundidad_acequia` 0,1–1, data/; `ancho` 0,5–1, por tipo | ambos 0,2–1, el jugador, dentro de los rangos del tipo |
| Ídem, F2 | «`profundidad_acequia`» | «el hondo elegido de la acequia» |
| Ídem, regla 9 y caso límite 1 | la solera «por encima del agua de arranque» | añadir el ejemplo: «canal de 1 m con 0,5 m de agua: con 0,50 m de hondo no entra; con 0,51, sí» |
| Ídem, Parámetros | `ancho_acequia_m` 0,5 / 1; `profundidad_acequia_m` 0,3 | mínimos, máximos y valores por defecto de §6 |
| `pruebas.md` | CA-10: «con solera bajo la superficie del río» | añadir CA: casos A, B, E y F de §2, y CA de rango (0,19 y 1,01 se rechazan) |
| Extensión de trazado, reglas 28, 31 y 32 | «tipo (estrecha de 0,5 m y ancha de 1 m)» | «ancho, hondo y altura de la toma, con botones; se recuerdan entre trazos» |
| ADR-0001 D7 (nota) | «Acequias de 0,5–1 m» | «de 0,2–1 m» |
| ADR-0008 D4 (nota) | `channelBed` «bajo la cota de la cara» | «… con signo: negativo en una boca, donde la solera queda por encima de la celda baja» |
| ADR-0020 D1 (nota) | ancho «del tipo (50 o 100)»; «fondo = la solera más baja de sus caras» | «el elegido (20–100)»; «… y nunca por encima de la celda» |
| ADR-0020 D2 (nota) | el comando lleva «trazo, tipo, pendiente, soleras y caras»; «tramos de tipo (ancho) distinto son trazos distintos» | añadir ancho, hondo y bocas; «tramos de ancho o hondo distinto son trazos distintos» |
| ADR-0020 D3 y D4 (nota) | palabra de cara 16 + 16 bits; «gratis con río» | 8 bits de ancho y 24 de solera con signo; «gratis solo si el río es más hondo: no en el valle actual» |
| ADR-0020 (nota nueva) | sin roce de paredes; sin salida libre en caras abiertas | radio hidráulico en el canal; salida libre en las bocas |
| ADR-0017 D5 (nota) | «acequia de 0,5 y 1 m»; «distancia al pie del talud» | «de 0,2 a 1 m»; la opción que gane el prototipo 042 |
| Glosario | `narrow` y `wide` | `earth` y las claves de §6 |

## 8. Historias

**Hechas que cambian** (con historia nueva; no se reabren): 001 (datos) → 035; 003 (F1) → 037; 004 y 005 (estado y comando) → 039 y 040; 007 y 009 (nivel y caudal) → 036 y 037; 011 y 012 (GPU) → 036 y 038; 017b, 017c y 017d (campo) → 043. La 006, la 008 y la 013 siguen valiendo; la prueba de la 006 en el valle toma del río con hondo 0,3 y sin boca, y pasa a usar boca y 0,5.

**Pendientes afectadas:**

| Historia | Qué cambia |
|---|---|
| 010 y 012a | añadir los hondos de 1 m y el río poco hondo; el código previsto no cambia |
| 012b | tras la 038: misma palabra de cara y misma capacidad 0 en la boca |
| 014 | evalúa ancho, hondo y toma; el recorte y la división van en la 041 |
| 015a y 015 | pasos y botones de ancho, hondo y toma en lugar de «estrecha / ancha» |
| 016 | muestra ancho, hondo y toma; comprobar en el valle que con 0,3 el río no entra y con 0,5 sí |
| 017e | sigue; solo vale para 0,5 y 1 m hasta la 043 |
| 017g, 017h y 017j | la cinta usa el ancho publicado; añadir 0,2 m; en la boca acaba en caída |
| 031 | rehacer con los casos A, E y F; sobra su pregunta de subir el tope para salir de la zanja por defecto |
| 032 | añadir uniones de tamaños distintos (§4) y la tabla con 0,2 m |
| 033 | en la boca, la celda del hueco no suma paredes; añadir 0,2 × 0,2 |

**Nuevas, en orden** (producción ≤ 5 archivos):

| Id | Historia | Archivos | Depende de |
|---|---|---|---|
| 034 | Medir 0,2–1 m en la gemela (§4) | 0 (pruebas) | 010 |
| 035 | Un tipo con rangos | 4: `ditch_types.jsonc`, su esquema, `DitchType.cs`, `DitchTypeBinding.cs` | nota a la especificación |
| 036 | Roce de las paredes, gemela y GPU | 3: `ChannelFlux.cs`, `SurfaceFlux.cs`, `water_step.glsl` | 034; pregunta 4 |
| 037 | La boca en F1 y en la gemela: solera, fondo, caída y ocupación | 4: `DitchBed.cs`, `DitchCells.cs`, `ChannelFlux.cs`, `FaceChannels.cs` | 036 |
| 038 | La boca en la GPU | 2: `GpuChannelRecords.cs`, `water_step.glsl` | 037 |
| 039 | Estado y guardado con ancho, hondo y bocas | 4: `IDitchReader.cs`, `Ditches.cs`, `Ditches.Saving.cs`, `BuildDitchHandler.cs` | 035 |
| 040 | `ditches.build` versión 2, con toma ajustable | 5: `BuildDitchCommands.cs`, `BuildDitchCodecs.cs`, `BuildDitchHandler.cs`, `DitchBed.cs`, `DitchReasons.cs` | 037, 038, 039 |
| — | Después: 031, 032 y 012b, y luego 014 | — | 040 |
| 041 | Recortar en la boca y partir al cruzar un hueco | 3–4: `DitchMouths.cs` (nuevo), `DitchPlanEvaluator.cs`, `WorldCapture.cs`, `CaptureBuilder.cs` | 014 |
| — | Después: 015a, 015 y 016 | — | 041 |
| 042 | Prototipo del dibujo de 0,2 m (§5) | 0 (`prototypes/`) | 017e |
| 043 | El campo con el eje y el ancho | ≤ 5: `DitchField.cs`, `DitchShape.cs`, las texturas de teselas, `ditch_field.gdshaderinc`, `terrain_view.jsonc`; si salen más, se parte | 042 |

Son 9 historias y 1 prototipo. 042 y 043 pueden ir en paralelo con el agua. La épica pasa de 32 fichas a 41 (+28 %): toca `/scope-check` (práctica 2 de épica).

**Sin comprobar:** de dónde saca la herramienta qué celdas son cauce. La captura publica lo excavado (`PublishedEarthworks`), pero no lleva el cauce (`InitialStaticWater`). Lo resuelve la 041 al contar archivos; si no cabe, se parte.

## 9. Preguntas abiertas (solo el usuario)

1. `[PREGUNTA 1]` **Con esta regla, una acequia de 0,3 m no coge agua del río del valle; necesita unos 0,5 m o una presa. ¿Te vale?** Recomendada: sí. Da sentido a la presa y es tu principio tal cual. Alternativa: cauce menos hondo o con más agua, que cambia el mapa.
2. `[PREGUNTA 2]` **¿Botones para subir o bajar la toma ya en la primera versión?** Recomendada: sí. Cuesta poco y permite tomar solo lo que sobra del río.
3. `[PREGUNTA 3]` **¿Tamaño por defecto?** Recomendada: 0,5 × 0,5 m, el primero que coge agua del río sin presa.
4. `[PREGUNTA 4]` **¿Contamos el roce de las paredes?** Recomendada: sí, antes de seguir. Sin él, una acequia estrecha y honda lleva hasta cinco veces más agua de la real.
5. `[PREGUNTA 5]` **¿Se mantiene el corte máximo de 1,2 m?** Una acequia de 1 m de hondo solo podría medir 67 m en llano. Recomendada: subirlo a 1,5 m (166 m en llano). Es solo un dato, dentro de su rango (0,5–3).
6. `[PREGUNTA 6]` **Si el trazo cruza una zanja, ¿dos acequias?** Recomendada: sí; el agua cae en la zanja y la segunda recibe cuando se llena. Alternativa: no dejar cruzar.

## Respuestas del usuario
- **Pregunta 1 (2026-12-29):** sí. Coger agua del río exige una acequia de unos 0,5 m de hondo o una presa.
- **Pregunta 2 (2026-12-29):** sí, botones «toma» desde la primera versión.
- **Pregunta 3 (2026-12-29):** tamaño por defecto 0,5 × 0,5 m.
- **Pregunta 4 (2026-12-29):** sí, se cuenta el rozamiento de las paredes antes de seguir.
- **Pregunta 5 (2026-12-29):** acequias sin pendiente por defecto, con botones para inclinarlas (`default_ditch_slope_m_m` = 0); el mínimo de 0,1 mm de lámina no cambia; corte máximo `max_ditch_depth_m` = 1,5 m (solo cuenta en terreno que sube).
- **Pregunta 6 (2026-12-29):** sí, al cruzar una zanja quedan dos acequias.

## Aplicación y correcciones por la respuesta 5 (2026-12-29, sesión r1137)
Aplicado con permiso del usuario a la especificación, `pruebas.md`, la extensión de trazado, el glosario y las notas de ADR-0001, 0008, 0017 y 0020. Lo de arriba queda como se escribió; **con pendiente 0 y tope de 1,5 m, estas cuentas lo sustituyen** `[cálculo]`:

| Dónde | Decía (pendiente 0,003) | Ahora |
|---|---|---|
| §2, A: caudal con 0,60 | unos 13 L/s | depende del largo: 8,3 L/s con 20 m, 5,4 con 50 y 3,8 con 100. Lo que entra y lo que no, igual |
| §2, C | corte de 0,61 m | 0,60 |
| §2, E | llega a 9,58; cae 0,28 m | llega a 9,70; cae 0,40 m con 0,3 m de agua en la zanja; remansa si pasa de 9,70 |
| §2, F bis | corta 0,71–0,75 m; una de 0,95 se rechaza | corta 0,70; con hondo 0,3 se admite hasta 1,2 m de hondonada |
| §2, G y aviso del tope | `1,2 − hondo − 0,003 × largo`; 67 m con 1 m | `1,5 − hondo − pendiente × largo`. Sin pendiente no hay largo máximo en llano; con 0,003, 166 m con 1 m de hondo, 333 con 0,5, 400 con 0,3 y 433 con 0,2 |
| §4, criterio de altura «con pendiente > 0» | ± 10 % de Manning | igual con pendiente; **con pendiente 0, ± 10 % de la curva de remanso calculada desde la salida**, y «sección llena» es el mayor caudal que cabe en 200 m |
| §4, duración de 2 h | — | en llano, hasta que el caudal a 150 m cambie < 1 % en 30 min (tope 12 h): una de 0,2 × 0,2 tarda 2–3 h solo en llenarse |
| §4, escalón mínimo | «en horizontal puede temblar» | es el caso por defecto: se mide primero |

Caudal máximo con fondo plano, paredes y salida libre, en L/s con 50, 100 y 200 m: 0,2 × 0,2 → 6,2 / 4,4 / 3,1; 0,5 × 0,3 → 44 / 31 / 23; 0,5 × 0,5 → 108 / 78 / 56; 1 × 1 → 899 / 673 / 493; 0,2 × 1 → 88 / 63 / 45.

Dos cosas que §3 y §8 no contaban y salen al mirar el código: la fila de cara **sí** cambia (marca de boca; historia 044) y el campo nuevo del dibujo son más de 5 archivos (se parte en 043 y 045).
