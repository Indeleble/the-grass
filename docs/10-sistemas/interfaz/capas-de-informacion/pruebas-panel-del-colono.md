---
titulo: Pruebas — Panel del colono y lista de colonos
sistema: interfaz/capas-de-informacion
estado: aprobado
fecha: 2026-12-06
relacionados:
  - docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md
  - docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md
  - docs/10-sistemas/colonos/trabajo/pruebas.md
---

# Pruebas — Panel del colono y lista de colonos

- **Automático:** tests de la lógica de presentación (qué se muestra y qué no, F1 necesidad más baja, F3 orden, F4 filtros, F5 suma del desglose, F6 refresco, estados vacíos, validación de `data/`) con una simulación falsa que publica colonos, necesidades, puestos y fallecidos en pasos concretos, y una cámara falsa. La lógica no depende de Godot; dónde viven los tests lo decide un ADR.
- **Captura:** lo visual, revisado por el usuario con la lista «qué se mira» (jerarquía, texto mínimo, contraste, barras con texto, foco, colocación sin tapar tiempo ni avisos), con la paleta por defecto y con la simulación de cada tipo de daltonismo, de día y de noche.
- **Diferido:** depende de una pregunta abierta o de una especificación sin escribir (`partida/opciones-y-mods`); se activa al decidirse.
- **Valores:** `refresco_panel_hz` = 2, `historial_panel_max` = 10, `columnas_extra_max` = 3 (provisionales); los demás, de `data/`.
- Las decisiones del usuario (2026-11-30) están integradas; si cambia alguna, se revalidan los criterios que la citan.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| **Solo lectura y estado actual** | | | |
| CP-01 | GIVEN una partida en curso WHEN se abre, se navega y se cierra el panel y la lista (sin usar acciones) THEN no se emite ningún comando, el hash del estado no cambia respecto de la misma partida sin interacción y no se crea ningún aviso | Reglas 1, 2, 22 | automático |
| CP-02 | GIVEN la ficha y la lista de cualquier colono WHEN se revisa lo que muestran THEN no aparece ningún «tiempo hasta», «se agotará», fecha de parto, años restantes, esperanza de vida, destino de ocio ni duración, hora de llegada, rendimiento esperado, «recomendado», ni tendencias | Regla 2, 7, 8, 23 | revisión |
| CP-03 | GIVEN un colono En carencia WHEN se abre su ficha THEN dice la necesidad, el nivel y el estado en texto y no muestra proyección alguna; sin avisos propios del panel | Reglas 2, 8, 22 | automático |
| CP-04 | GIVEN la ficha, la lista y el resumen WHEN se guarda y se carga la partida THEN no hay panel, lista, ficha mostrada ni filtros abiertos; el guardado no contiene su estado | Regla 1; caso límite 14 | automático |
| **Apertura y selección** | | | |
| CP-05 | GIVEN sin herramienta activa WHEN se selecciona un colono con un clic THEN la ficha se abre con él; WHEN se pulsa «volver» o se hace clic fuera THEN se suelta la selección y se cierra la ficha | Regla 3 | automático |
| CP-06 | GIVEN la lista abierta y ninguna herramienta WHEN se elige la fila de un colono vivo THEN la ficha lo muestra, queda seleccionado en el mundo con contorno y la cámara no se mueve; WHEN se pulsa «Ir a» THEN la vista se lleva hasta él | Reglas 3, 17 | automático |
| CP-07 | GIVEN una herramienta activa WHEN se elige una fila o un enlace THEN la ficha se muestra como consulta y el colono no se selecciona en el mundo | Reglas 3, 17; caso límite 3 | automático |
| CP-08 | GIVEN la partida en pausa, o a 1x, 5x o 50x WHEN se ejecuta `lista_colonos_alternar` THEN se abre sin cambiar la pausa ni la velocidad | Regla 3 | automático |
| CP-09 | GIVEN cada acción nueva (`lista_colonos_alternar`, Atrás, Adelante) WHEN se revisa la asignación por defecto THEN tiene control en pantalla además de tecla, contexto y condición | Regla 3, 14 | revisión |
| CP-10 | GIVEN la lista con foco WHEN se pulsa Esc THEN el foco vuelve al mundo y la lista sigue abierta | Regla 3 | automático |
| **Panel: secciones** | | | |
| CP-11 | GIVEN un colono vivo WHEN se abre la ficha THEN muestra las siete secciones en el orden de `data/` (Identidad, Ahora, Necesidades, Trabajo, Familia, Atributos, Habilidades), plegables, con las tres primeras desplegadas | Regla 5 | automático |
| CP-12 | GIVEN un colono embarazada WHEN se abre su ficha THEN dice «Embarazada» sin fecha de parto | Regla 6; caso límite 20 | automático |
| CP-13 | GIVEN un colono en ocio WHEN se abre su ficha THEN la actividad es el texto de ocio («Paseando», «De paseo, parado» o «Esperando a la puerta (tiempo libre)») y no muestra destino ni duración | Regla 7 | automático |
| CP-14 | GIVEN un colono en movimiento WHEN se abre su ficha THEN muestra motivo, destino y velocidad en m/s con el desglose de F1 de transporte; un colono inalcanzable muestra «inalcanzable» sin hora de llegada | Regla 7 | automático |
| CP-15 | GIVEN un colono sin vivienda WHEN se abre su ficha THEN el refugio dice «Al raso» y no aparece como aviso | Regla 8 | automático |
| CP-16 | GIVEN las cuatro necesidades de un colono WHEN se muestran THEN cada una lleva número entero, barra y estado en texto, en el orden de `data/` | Regla 8 | automático |
| CP-17 | GIVEN un colono con puesto WHEN se abre la sección Trabajo THEN muestra origen, categoría, sitio con enlace, motivo, días, idoneidad, eficiencia con cada factor y su causa en texto («sed ×0,6»), horas de hoy y la jornada de su puesto | Regla 9 | automático |
| CP-18 | GIVEN un colono sin puesto WHEN se abre Trabajo THEN dice la razón en texto («sin puesto», «en ocio», «fijado», «fijado, sin plaza») y ninguna recomendación | Regla 9; caso límite 6 | automático |
| CP-19 | GIVEN un colono con padre fallecido, pareja e hijos WHEN se abre Familia THEN los tres tipos de vínculo son enlaces, el fallecido aparece como «Fallecido»; un enlace abre su ficha sin mover la cámara ni la selección | Regla 10 | automático |
| CP-20 | GIVEN un colono sin pareja ni hijos y con un padre registrado WHEN se abre Familia THEN dice «Sin pareja», «Sin hijos» y «Padre: no consta» | Reglas 10, 20 | automático |
| **Atributos y habilidades** | | | |
| CP-21 | GIVEN cualquier atributo de cualquier colono WHEN se muestra el desglose THEN innato + práctica + edad es exactamente el valor mostrado (F5) y, si el clamp actúa, dice «mínimo» | Regla 11; F5 | automático |
| CP-22 | GIVEN Fuerza con innato 55, +15 de práctica y 54,6 efectivo a los 60 años WHEN se muestra THEN dice 54 y el desglose «55 innato, +15 práctica, −16 por la edad» | Regla 11; caso límite 11 | automático |
| CP-23 | GIVEN el valor efectivo de un atributo WHEN se muestran número, barra y desglose THEN salen de una sola lectura (no hay dos lecturas distintas en el mismo fotograma) | Regla 11 | automático |
| CP-24 | GIVEN un colono con el foco del teclado en un atributo WHEN se enfoca (o se pulsa «Ver desglose») THEN se muestra el desglose sin puntero | Regla 11, 19 | automático |
| CP-25 | GIVEN habilidades con horas hoy, sin horas y con oficio previo WHEN se muestran THEN los estados son «Practicando», «Sin practicar desde hace N días» (y «desde ‹estación› del año A» desde un año) y «Oficio previo …», con plurales, de mayor a menor | Regla 12 | automático |
| CP-26 | GIVEN un colono que nunca ha trabajado y sin oficio previo WHEN se muestran las habilidades THEN dice «Aún no ha trabajado» | Regla 12; caso límite 5 | automático |
| CP-27 | GIVEN un atributo o categoría que añade un mod de datos WHEN se abre la ficha, la lista y los filtros THEN aparece sin cambiar código | Regla 21; caso límite 10 | automático |
| **Fallecidos** | | | |
| CP-28 | GIVEN un colono fallecido WHEN se abre su ficha THEN muestra fecha, edad y causa, Familia, Atributos (desglose congelado), Habilidades sin estado de práctica y el estado de su árbol; no muestra Ahora, Necesidades ni Trabajo | Regla 13 | automático |
| CP-29 | GIVEN la ficha de un fallecido WHEN se observa el botón «Seguir» THEN está desactivado con el texto «Fallecido: no tiene cuerpo» | Regla 13 | automático |
| CP-30 | GIVEN la ficha de un colono vivo abierta WHEN muere THEN en el siguiente paso publicado pasa a la de un fallecido, sin cerrarse y sin aviso | Regla 17; caso límite 1 | automático |
| **Acciones** | | | |
| CP-31 | GIVEN un colono vivo seleccionado WHEN se pulsa «Seguir» o G THEN la cámara lo sigue (acción de cámara) y no se emite comando de simulación | Regla 14 | automático |
| CP-32 | GIVEN la sección plegada de asignación manual WHEN se pulsa «Fijar a…» THEN lista destinos válidos y, para cada uno inválido, la causa en texto (aforo, capacidad, dominio) | Regla 14 | automático |
| CP-33 | GIVEN la asignación manual WHEN se fija, se quita o se quita una exclusión THEN el panel envía el comando correspondiente y luego muestra el estado real que publica trabajo (p. ej. «fijado, sin plaza») | Regla 14; caso límite 7 | automático |
| CP-34 | GIVEN la ficha de un difunto con árbol muerto o tocón WHEN se pulsa «replantar» THEN se registra la orden y la ficha muestra el estado resultante | Regla 14 | automático |
| CP-35 | GIVEN varias fichas visitadas WHEN se pulsa «Atrás» y «Adelante» THEN recorre el historial hasta `historial_panel_max` | Regla 14 | automático |
| CP-36 | GIVEN la colonia sin ninguna interacción con paneles WHEN se simulan días THEN la colonia funciona igual (el hash no depende de que se hayan abierto o no) | Regla 22; trabajo, regla 23 | automático |
| **Lista** | | | |
| CP-37 | GIVEN la lista con los filtros por defecto WHEN se abre THEN muestra solo los vivos con las columnas del MVP de `data/` | Regla 15 | automático |
| CP-38 | GIVEN la lista WHEN se añaden columnas de atributo o habilidad THEN admite hasta `columnas_extra_max`; la siguiente se rechaza con un texto | Regla 15 | automático |
| CP-39 | GIVEN la lista ordenada por una columna WHEN se invierte, se cambian valores iguales o hay vacíos THEN los vacíos van al final en los dos sentidos y el desempate es el ID del colono (F3) | Regla 16; F3 | automático |
| CP-40 | GIVEN varios filtros WHEN se activan THEN se combinan con Y entre filtros y con O entre valores del mismo filtro; el recuento dice «Mostrando N de M» con plurales (F4) | Regla 16; F4 | automático |
| CP-41 | GIVEN el filtro de estado en «Fallecidos» o «Todos» WHEN se muestra la lista THEN los fallecidos aparecen con «—» en las columnas que no les aplican y «Fallecido» en Actividad | Reglas 15, 16 | automático |
| CP-42 | GIVEN un colono con varias necesidades en distinto estado WHEN se calcula «Necesidad más baja» THEN es la de mayor gravedad; a igual gravedad, la de menor nivel; a igual nivel, la primera del orden de `data/` (F1) | Regla 8; F1 | automático |
| CP-43 | GIVEN un filtro por rango de valor de un atributo WHEN se aplica THEN usa el valor efectivo entero que muestra la ficha | Regla 16 | automático |
| CP-44 | GIVEN filtros que no dejan ninguna fila WHEN se muestra la lista THEN dice «Ningún colono con estos filtros» y ofrece «Quitar filtros» | Caso límite 16 | automático |
| CP-45 | GIVEN cientos de colonos y miles de fallecidos WHEN se ordena y se filtra THEN la lista solo pinta las filas visibles (nº de filas creadas ≤ filas en pantalla + margen) y ordenar y filtrar caben en el presupuesto de fotograma que fije el ADR de rendimiento | Caso límite 8 | automático (rendimiento; umbral diferido al ADR) |
| CP-66 | GIVEN un colono con vivienda y otro al raso WHEN se abre «Ahora» THEN muestra el hogar con enlace (o «Al raso») y «Mínima de hoy» solo como valor del día publicado, sin previsión | Regla 7; propuesta 10 | automático |
| CP-67 | GIVEN la ficha de un fallecido y la de un vivo WHEN se muestran fechas THEN usan el calendario de `partida/tiempo` («Primavera, año 3, día 7») y nunca un contador interno | Regla 6 | automático |
| CP-68 | GIVEN una ficha abierta desde la lista o un enlace, sin selección del mundo WHEN se pulsa «Cerrar» THEN la ficha se cierra y no cambia ninguna selección del mundo | Regla 3 | automático |
| CP-69 | GIVEN la lista abierta WHEN se ejecuta `lista_colonos_alternar` THEN la cierra; con ella cerrada la abre con el foco en ella | Regla 3 | automático |
| CP-70 | GIVEN una cifra del resumen que no es de colonos (existencias, consumo de ayer, vacantes) WHEN se activa THEN no abre filtro alguno (solo texto) | Regla 23 | automático |
| **Resumen** | | | |
| CP-46 | GIVEN el resumen de la colonia WHEN se revisa THEN contiene solo las cifras de la regla 23, con unidad, y no contiene «días de comida», esperanza de vida ni «próximos nacimientos» | Regla 23 | revisión |
| CP-47 | GIVEN una cifra del resumen (por ejemplo «En carencia de sed: 3») WHEN se activa THEN abre la lista con ese filtro y el recuento coincide | Regla 23 | automático |
| **Frescura y refresco** | | | |
| CP-48 | GIVEN una ficha abierta a 50x WHEN la actividad cambia muchas veces por segundo THEN el texto cambia como máximo `refresco_panel_hz` veces por segundo y siempre muestra el último valor publicado (F6) | Regla 18; F6; caso límite 13 | automático |
| CP-49 | GIVEN la partida en pausa WHEN pasa el tiempo real THEN la ficha no cambia | Regla 18; caso límite 12 | automático |
| CP-50 | GIVEN un valor que cambia WHEN se resalta THEN el resalte es un contorno estático, sin parpadeo, y se omite con «reducir movimiento» | Reglas 18, 19 | captura |
| CP-51 | GIVEN el modo adaptativo de la cámara activo WHEN se mira la velocidad de un colono THEN la ficha da la velocidad real de mundo en m/s, no la de pantalla | Regla 18 | automático |
| CP-52 | GIVEN todos los campos de una ficha WHEN se renderiza un fotograma THEN todos salen del mismo paso publicado | Regla 18 | automático |
| **Accesibilidad** | | | |
| CP-53 | GIVEN el panel, la lista y el resumen WHEN se revisan THEN no hay información solo en color (barras con número y estado en texto; estados con texto e icono) | Regla 19 | revisión |
| CP-54 | GIVEN cada texto de las pantallas WHEN se mide THEN tiene `texto_min_px` o más y contraste ≥ 4,5:1 con su fondo (F2), de día y de noche | Regla 19; F2; caso límite 18 | captura |
| CP-55 | GIVEN el panel y la lista WHEN se recorren solo con teclado THEN se llega a cada sección, atributo, habilidad, fila, cabecera de orden, filtro y acción, y Esc vuelve al mundo | Regla 19 | automático |
| CP-56 | GIVEN una fila de la lista WHEN se expone como texto THEN es una frase completa (nombre, edad, etapa, actividad o puesto, necesidad más baja) | Regla 19 | automático |
| CP-57 | GIVEN el panel y la lista WHEN se revisan THEN no hay destellos de más de 3 por segundo y ningún movimiento obligatorio | Regla 19 | captura |
| CP-58 | GIVEN el panel y la lista WHEN se abren THEN no tapan los controles de tiempo, la lista de avisos, el selector de capas ni la leyenda | Regla 4 | captura |
| **Datos, estados vacíos y mods** | | | |
| CP-59 | GIVEN el panel y la lista WHEN se revisa el texto visible THEN todo sale de claves de traducción (incluidos los plurales y los textos con números) | Reglas 19, 21 | automático |
| CP-60 | GIVEN secciones, columnas o estados con un campo sin texto traducible, sin tipo o sin estado vacío WHEN se validan los datos al arrancar THEN la validación falla y el mensaje nombra la sección o la columna | Regla 21 | automático |
| CP-61 | GIVEN un mod de código que declara una sección sin estado vacío WHEN se validan los datos THEN el juego no arranca y el mensaje nombra el mod y la sección | Regla 21; caso límite 19 | automático |
| CP-62 | GIVEN un enlace de familia a un colono inexistente WHEN se abre la ficha THEN dice «No consta» y el panel no falla | Reglas 10, 20; caso límite 4 | automático |
| CP-63 | GIVEN una partida recién cargada o iniciada sin ningún paso publicado WHEN se abre un panel THEN dice «Sin datos aún» | Regla 20; caso límite 14 | automático |
| CP-64 | GIVEN dos colonos con el mismo nombre WHEN se muestran en la lista y en el historial THEN se distinguen por la edad y por el ID, y el orden es estable | Caso límite 9 | automático |
| CP-65 | GIVEN el panel y la lista con la partida a cualquier hora del ciclo de luz WHEN se ven THEN conservan luminosidad propia y contraste | Caso límite 18 | captura |
| CP-66 | GIVEN un colono de cada sexo, y con cada una de las tres orientaciones WHEN se abre su ficha THEN la sección Identidad muestra su sexo (mujer u hombre) y el texto concuerda con él; en ningún sitio del panel ni de la lista aparece la orientación (decisión del usuario, 2026-12-06, S5). CP-12 no cambia de comportamiento | Regla 6; caso límite 20 | automático |

## Diferido

- Paleta de alto contraste y «reducir movimiento» (CP-50, CP-54): se activan al decidirse `partida/opciones-y-mods`.
- Vista por oficio, tarjetas y ánimo: aplazadas; sin pruebas hasta que se especifiquen.
- Lector de pantalla completo: aplazado (CP-56 comprueba solo la estructura de texto).
