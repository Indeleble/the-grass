---
titulo: Pruebas — Capas de información
sistema: interfaz/capas-de-informacion
estado: aprobado
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
  - docs/10-sistemas/interfaz/avisos/pruebas.md
  - docs/10-sistemas/interfaz/camara-y-controles/pruebas.md
---

# Pruebas — Capas de información

- **Automático:** tests de la lógica de capas (catálogo, clasificación F1, agrupación F2, validación de paletas F3 y de contraste F4, exclusividad de vistas, «sin datos», qué se publica y qué no) con una simulación falsa que publica estados por celda y por tramo en pasos concretos, y una cámara y un cursor falsos. La lógica se diseña sin depender de Godot; dónde viven estos tests lo decide un ADR.
- **Captura:** lo visual, revisado por el usuario con la lista «qué se mira». Cada vista se captura con la paleta por defecto y con la simulación de cada tipo de daltonismo, de día y de noche.
- **Diferido:** depende de una pregunta abierta o de una especificación sin escribir (`partida/opciones-y-mods`); se activa al decidirse.
- **Valores:** `clases_por_vista` = 5, `opacidad_capa` = 0,6 y los demás valores provisionales de Parámetros; los límites de clase de las vistas son los de `data/`.
- Las decisiones del usuario del 2026-11-30 (1–11 de la especificación) están integradas en los criterios; no quedan preguntas abiertas.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| **Catálogo y datos** | | | |
| CA-01 | GIVEN el catálogo del juego WHEN se carga THEN contiene exactamente las capas y vistas de la tabla de la regla 3, cada vista con ID de texto estable, tipo (relleno o contorno), unidad (si es numérica), clases con rango o nombre, patrón, paleta y textos traducibles | Reglas 3, 22 | automático |
| CA-02 | GIVEN una vista numérica sin unidad, o con límites no ordenados, o con una clase sin patrón o sin texto WHEN se validan los datos al arrancar THEN la validación falla y el mensaje nombra la vista y el campo | Reglas 9, 22; caso límite 12 | automático |
| CA-03 | GIVEN un mod que declara una capa sin patrón en alguna clase WHEN se validan los datos THEN el juego no arranca y el mensaje nombra el mod y la capa | Regla 22 | automático |
| CA-04 | GIVEN el catálogo del juego WHEN el usuario lo revisa THEN no contiene ninguna vista de crecida ordinaria, riesgo, previsión, rendimiento esperado, días hasta la cosecha, vida restante de una planta, viabilidad de plantar ni clima futuro, y no hay capa de clima ni de microclima | Reglas 2, 3, 17, 18, 19 | revisión |
| CA-05 | GIVEN el catálogo del juego WHEN se carga THEN no existe ninguna vista que nombre, cuente, mida o liste charcas, lagos, ríos o manantiales como objetos ni cuencas o áreas de captación | Reglas 15, 19 | automático |
| **Solo lectura** | | | |
| CA-06 | GIVEN una partida en curso WHEN se activa, se cambia y se apaga cualquier capa y vista THEN no se emite ningún comando, el hash del estado de la simulación no cambia respecto de la misma partida sin interacción con capas y no se crea ningún aviso | Regla 1, 7 | automático |
| CA-07 | GIVEN una partida con una capa activa WHEN se guarda y se carga THEN el guardado no contiene la capa activa y al cargar no hay capa de relleno ni de contorno activa | Regla 1; caso límite 10 | automático |
| **Activación** | | | |
| CA-08 | GIVEN ninguna capa activa WHEN se ejecuta `capa_alternar_agua` THEN la capa Agua queda activa en su vista Estado; GIVEN ya activa WHEN se ejecuta de nuevo THEN se apaga | Regla 5 | automático |
| CA-09 | GIVEN la capa Agua activa en Estado WHEN se ejecuta `capa_vista_siguiente` THEN pasa a Profundidad, luego a Flujo, Humedad y Acuífero, y después vuelve a Estado; `capa_vista_anterior` recorre el orden inverso | Regla 5 | automático |
| CA-10 | GIVEN una vista de relleno activa WHEN se ejecuta `capa_alternar` de otra capa de relleno THEN la vista anterior se desactiva y la nueva queda activa (nunca dos de relleno a la vez) | Regla 4; caso límite 7 | automático |
| CA-11 | GIVEN la capa Zonas y una vista de relleno activas WHEN se ejecuta `capa_ninguna` THEN el relleno se apaga y Zonas sigue activa; cuando se ejecuta `capa_alternar_zonas` THEN Zonas se apaga | Reglas 4, 5; caso límite 8 | automático |
| CA-12 | GIVEN la partida en pausa, o a 1x, 5x o 50x WHEN se activa una capa THEN se activa sin cambiar la pausa ni la velocidad | Regla 5 | automático |
| CA-13 | GIVEN cada acción de capas WHEN se revisa la asignación por defecto THEN tiene un control en pantalla además de su tecla, un contexto declarado y una condición | Regla 5, 11 | revisión |
| CA-14 | GIVEN una herramienta de trazado abierta WHEN se activa o se cambia una capa THEN la capa se muestra y la vista previa de la herramienta se dibuja por encima | Regla 6 | captura |
| CA-15 | GIVEN la herramienta de zonas abierta y la capa Zonas inactiva WHEN se observa el mapa THEN los contornos de las zonas existentes se ven, y al cerrar la herramienta desaparecen | Regla 6, 16 | captura |
| **Clasificación (F1, F2)** | | | |
| CA-16 | GIVEN una vista con límites 0; 0,05; 0,3; 1; 3; 10 WHEN v = 0,05 THEN clase 1; WHEN v = 0,3 THEN clase 2 (el límite inferior pertenece a su clase); WHEN v = 10 THEN clase 4 | F1 | automático |
| CA-17 | GIVEN la misma vista WHEN v = −0,1 THEN clase 0 rotulada «< 0»; WHEN v = 25 THEN clase 4 rotulada «≥ 10»; en ambos casos el cuadro del cursor da el valor exacto | F1 | automático |
| CA-18 | GIVEN un bloque 3×3 con valores 0,1; 0,2; 0,3 en tres celdas y sin dato en seis WHEN se agrupa THEN el valor del bloque es 0,2 (media solo de las celdas con dato) | F2 | automático |
| CA-19 | GIVEN un bloque categórico con tres Secas y tres Húmedas WHEN se agrupa THEN gana la clase de menor índice en `orden_empate`, y el resultado es el mismo en cualquier ejecución | F2 | automático |
| CA-20 | GIVEN un bloque sin ninguna celda con dato WHEN se agrupa THEN es «Sin datos» | F2; regla 14 | automático |
| CA-21 | GIVEN una celda Inundada aislada entre celdas Secas WHEN el zoom agrupa 4×4 THEN el bloque se pinta Seco y el cuadro del cursor dice «promedio de 4×4 celdas»; GIVEN el zoom que ya no agrupa THEN la celda aparece Inundada | F2; caso límite 6 | automático |
| CA-22 | GIVEN bloques de flujo con celdas de sentidos opuestos WHEN se agrupa THEN la dirección es la del vector suma y la velocidad, la media de las celdas con agua en movimiento | F2; regla 12 | automático |
| **Lectura: cursor, escala y leyenda** | | | |
| CA-23 | GIVEN una vista numérica activa WHEN el cursor pasa por una celda de profundidad 0,35 m THEN el cuadro dice «Profundidad: 0,35 m» con su clase, con texto y número con unidad | Regla 8 | automático |
| CA-24 | GIVEN la vista Flujo WHEN el cursor pasa por una celda con agua en movimiento THEN el cuadro dice la dirección escrita (de dónde a dónde) y la velocidad con unidad, y la flecha nunca es el único indicador | Regla 12 | automático |
| CA-25 | GIVEN una vista activa WHEN se cambia el zoom, la cámara o la velocidad THEN el color de un mismo valor no cambia (escala absoluta) y el cuadro del cursor da el valor de la celda | Reglas 9, 13; caso límite 15 | automático |
| CA-26 | GIVEN el cuadro del cursor y la leyenda WHEN se revisa con captura THEN llevan altura de letra ≥ `texto_min_px`, fondo propio y contraste ≥ 4,5:1 (F4) | Regla 11; F4 | captura |
| CA-27 | GIVEN una vista de relleno activa WHEN se despliega la leyenda THEN dice capa, vista, unidad, y para cada clase muestra color y patrón, rango o nombre, más la entrada «Sin datos» y la nota «Datos de hoy» o «Ahora» según el paso de su dato | Reglas 10, 13 | captura |
| CA-28 | GIVEN la leyenda WHEN se pliega o se despliega THEN no tapa los controles de tiempo ni la lista de avisos, y con solo contornos activos enseña la leyenda de contornos | Regla 10; caso límite 11 | captura |
| **Sin datos** | | | |
| CA-29 | GIVEN la vista Sustrato y una celda bajo agua profunda WHEN el cursor pasa por ella THEN dice «Sin datos: bajo el agua» y se pinta con la clase «Sin datos», sin valor interpolado | Regla 14; caso límite 4 | automático |
| CA-30 | GIVEN la capa Cultivos y una celda fuera de una zona `cultivo` WHEN el cursor pasa por ella THEN dice «Sin cultivo: fuera de una zona de cultivo» | Regla 14; caso límite 5 | automático |
| CA-31 | GIVEN una celda bajo un edificio, una pila o una obra WHEN la capa está activa THEN el relleno se dibuja bajo el objeto, que sigue visible encima, y el cuadro del cursor da el valor del terreno | Caso límite 3 | captura |

| **Accesibilidad y daltonismo** | | | |
| CA-32 | GIVEN cada vista de relleno numérica WHEN se validan sus clases contiguas con la simulación de protanopia, deuteranopia y tritanopia THEN toda pareja contigua supera `delta_color_min_cvd` en las tres | F3; regla 11 | automático |
| CA-33 | GIVEN cada vista categórica WHEN se validan sus clases THEN **toda** pareja de clases (no solo las contiguas) supera `delta_color_min_cvd` en las tres simulaciones | F3 | automático |
| CA-34 | GIVEN una paleta de una vista que no pasa F3 WHEN se validan los datos THEN la validación falla y el mensaje nombra la vista y el par de clases | F3; regla 22 | automático |
| CA-35 | GIVEN cada vista WHEN se captura con la paleta por defecto y con cada simulación de daltonismo THEN el usuario distingue todas las clases por patrón y luminosidad, y la lectura no depende solo del color | Regla 11 | captura |
| CA-36 | GIVEN una vista numérica WHEN se revisan sus clases THEN la luminosidad crece (o decrece) de forma monótona con el valor y cada clase lleva un patrón de densidad creciente | Regla 11 | revisión |
| CA-37 | GIVEN la opción de patrón desactivada (diferido) WHEN se activa una vista THEN las clases siguen distinguiéndose por luminosidad y el cursor da texto; la opción y la paleta de alto contraste se cubren en las pruebas de `partida/opciones-y-mods` (reglas 10, 11 y 12) | Regla 11; caso límite 14 | diferido |
| CA-38 | GIVEN cualquier vista WHEN se activa con la luz del día, de noche y con la luz fija THEN la leyenda y los patrones mantienen su contraste y la paleta no cambia | Caso límite 13; requisitos visuales | captura |
| CA-39 | GIVEN el activar, cambiar o apagar una vista WHEN se graba la secuencia de fotogramas THEN no hay más de 3 destellos por segundo y no hay ningún movimiento obligatorio (flechas estáticas, fundido corto) | Reglas 11, 12 | captura |
| CA-40 | GIVEN el selector de capas, la leyenda y el cuadro del cursor WHEN se recorren con teclado o con mando THEN todo es alcanzable con foco, el foco se ve con contorno y el cuadro sigue al cursor de teclado | Regla 11 | automático |
| CA-41 | GIVEN todos los textos de las capas WHEN se cambia el idioma THEN no queda ninguno sin traducir, incluidos los que llevan números | Regla 11 | automático |
| **Qué enseña cada capa** | | | |
| CA-42 | GIVEN una celda en cada estado de hidrología WHEN se activa Agua/Estado THEN cada una se pinta con la clase y el patrón de su estado (Seco, Húmedo, Con agua, Inundado) y el cursor dice el estado en texto | Reglas 3, 19 | automático |
| CA-43 | GIVEN un tramo del cauce cortado WHEN se activa Agua/Estado THEN el tramo se marca con su contorno y su patrón, el cursor dice «Tramo del cauce cortado» y no se crea ningún aviso | Reglas 7, 15, 19; caso límite 2 | automático |
| CA-44 | GIVEN una crecida en curso WHEN se activa Agua THEN las vistas muestran los valores actuales y ninguna muestra el nivel de crecida ordinaria, la orilla más `margen_inundacion_m`, la altura máxima previa ni la prevista | Reglas 2, 19; caso límite 1 | automático |
| CA-45 | GIVEN un acuífero con varios tramos WHEN se activa Agua/Acuífero THEN cada tramo se pinta con su nivel y estado actuales en sus celdas de superficie, y el cursor da el valor de su tramo sin nombre ni lista de tramos y sin tendencia | Reglas 15, 19 | automático |
| CA-46 | GIVEN una charca o un lago WHEN se activa cualquier vista de Agua THEN solo hay valores por celda (profundidad, flujo, humedad, estado): no hay etiqueta, nombre, volumen ni contador de la masa de agua | Regla 15 | revisión |
| CA-47 | GIVEN cada vista de Suelo WHEN se activa THEN muestra `MO`, salud (0–100), `pH`, capa fértil (sí/no) o sustrato de la capa activa con su escala y unidad, y no sugiere ninguna enmienda ni cultivo | Reglas 3, 20 | automático |
| CA-48 | GIVEN la vista Humedad WHEN se abre desde Agua y desde Suelo THEN es la misma vista con el mismo dato (decisión del usuario, 2026-11-30) | Regla 20 | automático |
| CA-49 | GIVEN la capa Vegetación WHEN se activa Cobertura o Herbácea THEN muestra la cobertura por celda y la herbácea verde y seca, y no muestra viabilidad, especie recomendada, edad ni esperanza de vida | Reglas 3, 18 | automático |
| CA-50 | GIVEN celdas de cultivo vacía, en cada fase y madura WHEN se activa Cultivos/Estado THEN cada una se pinta con su clase (Vacía, fase, Madura) y el cursor dice cultivo, fase y vigor de hoy | Reglas 3, 17 | automático |
| CA-51 | GIVEN una celda de cultivo madura con ventana de cosecha abierta WHEN se activa cualquier vista de Cultivos THEN no se muestra rendimiento esperado, cosecha prevista, días hasta la cosecha, fin de la ventana ni indicador de «a tiempo / tarde» | Regla 17 | automático |
| CA-52 | GIVEN la capa Zonas WHEN se activa THEN dibuja contornos, etiquetas de nombre y tipo y subzonas, y se cierra a voluntad sin crear ningún aviso; las celdas inválidas aparecen solo con la herramienta abierta o con la obra en curso | Reglas 7, 16 | captura |
| CA-53 | GIVEN la capa Caminos con tramos normal, en obra, cortado e intransitable WHEN se activa THEN cada tramo se dibuja con su estado (color, patrón de trazo y texto al cursor, por ejemplo «Cortado: agua 0,7 m sobre el tablero»), sin vista de uso (decisión del usuario, 2026-11-30) | Reglas 3, 16 | captura |
| **Lo que no se muestra y otros límites** | | | |
| CA-54 | GIVEN cualquier capa activa WHEN se observa el mapa THEN no hay marcas propias de riesgo, de aviso ni de «aquí pasará algo»; las marcas de los avisos siguen siendo las de `interfaz/avisos`, haya o no capa activa | Reglas 2, 7 | captura |
| CA-55 | GIVEN una capa activa WHEN el jugador busca decidir algo THEN ninguna capa pide una acción ni recomienda (sin «corrige esto» ni «conviene») y el juego sigue siendo jugable sin abrir ninguna capa | Regla 21 | revisión |
| CA-56 | GIVEN el cuadro del cursor en cualquier vista WHEN se abre THEN no sustituye a la ficha de «consultar un sitio», que sigue funcionando con la capa activa; un clic con una capa activa no abre la ficha por sí solo (decisión del usuario, 2026-11-30) | Regla 8 | automático |
| CA-57 | GIVEN las vistas Agua/Estado y Humedad (cadencia `diaria`) y Agua/Profundidad y Flujo (cadencia `paso`) WHEN se activan THEN las dos primeras dicen «Datos de hoy» y las otras «Ahora», la cadencia de cada vista viene de `data/` y todo el relleno de una vista sale del mismo paso publicado; GIVEN un tramo que se corta a media jornada THEN Profundidad lo refleja en el paso siguiente y Estado en el paso diario | Regla 13 | automático |
| CA-58 | GIVEN la partida en pausa con una capa activa WHEN se mira la capa THEN muestra el último paso publicado y se actualiza al reanudar | Caso límite 9 | automático |
| CA-59 | GIVEN el panel del colono y la lista de colonos WHEN se revisan los criterios de las capas THEN no hay ninguno que los cubra: los criterios están en la prueba propia del panel (`panel-del-colono.md`, regla 23; cambio admin 2026-11-30) | Regla 23 | revisión |
| CA-63 | GIVEN la herramienta de edificios abierta y la capa Zonas inactiva WHEN se observa el mapa THEN los contornos de las zonas urbanas existentes se ven (como con la herramienta de zonas, CA-15), y al cerrar la herramienta desaparecen | Regla 6 (extensión de trazado, regla 43; cambio admin 2026-11-30) | captura |
| CA-64 | GIVEN la cabecera de la lista de colonos con el resumen de la colonia WHEN se revisa el selector y la leyenda de las capas THEN no hay panel global de datos del mundo y el resumen cuenta solo colonos y existencias ya publicados (`panel-del-colono.md`, regla 23) | Requisitos de interfaz («Sin panel global») | revisión |
| CA-65 | GIVEN la capa del agua (Profundidad o Flujo) activa a 50x con `capa_agua_refresco_hz` = 2 WHEN la lámina cambia en cada paso THEN la capa y el cursor releen la lámina como máximo 2 veces por segundo de reloj real y muestran el último valor publicado; con la capa apagada no hay ninguna lectura de la lámina | Regla 13 (ADR-0010, P5) | automático |
| CA-62 | GIVEN el cuadro del cursor y la leyenda de cualquier vista WHEN se revisan sus textos THEN no contienen tendencia, previsión ni recomendación (ni «subirá», ni «se secará», ni «conviene»), y la leyenda indica la cadencia de la vista | Reglas 2, 13, 21 | revisión |
| CA-60 | GIVEN una capa de clima (si algún día la hubiera) WHEN la hora es anterior a `hora_muestra_minima` o `hora_muestra_maxima` THEN la vista dice «sin datos aún» y nunca el valor del día | Regla 3; caso límite 16 | diferido |
| CA-61 | GIVEN el selector de capas WHEN se revisa con captura THEN el botón activo se distingue con un contorno y no solo con color, y el selector no tapa los controles de tiempo ni la lista de avisos | Reglas 5, 11 | captura |
| CA-66 | GIVEN cada vista de relleno, a zoom cercano y a un zoom que agrupa WHEN se toman capturas THEN no se ven casillas ni bloques cuadrados, las clases siguen distinguiéndose y el cuadro del cursor da el valor exacto de la celda (lo revisa el usuario) | Requisitos visuales; D46 | captura |

## Lista «qué se mira» (captura)

1. Cada vista con la paleta por defecto, de día y de noche, y con protanopia, deuteranopia y tritanopia simuladas: ¿se distinguen todas las clases?
2. La leyenda y el cuadro del cursor: ¿se leen, no tapan nada y dicen unidad y valor?
3. Las flechas de flujo: ¿se entiende dirección y velocidad sin animación?
4. Una crecida en curso: ¿la capa enseña solo lo que hay y nada de lo que vendrá?
5. Una celda bajo un edificio o una obra: ¿se ve el terreno y el objeto?
6. El selector de capas junto a los controles de tiempo y a la lista de avisos: ¿conviven?
7. Con una herramienta abierta: ¿manda la vista previa de la herramienta?
