---
titulo: Pruebas — Capas de información
sistema: interfaz/capas-de-informacion
estado: borrador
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
- Las preguntas abiertas aplicadas con la recomendada (1–11) se cubren con la opción recomendada; cada criterio afectado lo dice, y las alternativas, si se eligen, cambian esos criterios.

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

<!-- fin-parte-1 -->
