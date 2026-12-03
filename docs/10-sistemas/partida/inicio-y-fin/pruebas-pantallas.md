---
titulo: Pruebas — Pantallas de creación y de final de partida
sistema: partida/inicio-y-fin
estado: aprobado
fecha: 2026-11-30
relacionados: [./pantallas.md, ./especificacion.md, ./pruebas.md]
---

# Pruebas — Pantallas de creación y de final de partida

Los criterios de las reglas de simulación están en `pruebas.md` (CA-01 a CA-28); aquí solo los de presentación. «Captura» = captura con godot-mcp-runtime y revisión del usuario.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|----|--------------------------------|-------|------|
| PA-01 | GIVEN la pantalla de creación recién abierta WHEN se mira THEN el campo muestra una propuesta de `semilla_propuesta_longitud` caracteres del alfabeto sin ambiguos, seleccionada y con el foco; el tamaño aparece como «4 km» de solo lectura; no hay controles de colonos, recursos, dureza ni mods | Reglas 1 y 2 | captura + automático |
| PA-02 | GIVEN la pantalla abierta WHEN se pulsa «Otra semilla» THEN el campo recibe una propuesta distinta con el mismo formato; con una fuente de azar inyectada la propuesta es la esperada | Reglas 2 y 3 | automático |
| PA-03 | GIVEN un texto con espacios y Unicode en el campo WHEN se pulsa «Copiar semilla» THEN el portapapeles contiene el texto idéntico (sin normalizar) y aparece «Copiada» durante `confirmacion_copiada_s` | Regla 1.3 | automático |
| PA-04 | GIVEN el campo vacío o con «   » WHEN se pulsa «Crear» THEN no se envía ningún comando de creación, el campo recibe una propuesta nueva con el foco y no aparece ningún error | Regla 5; caso 1 | automático (+ captura) |
| PA-05 | GIVEN el campo con «abc» WHEN se pulsa «Crear» o Intro en el campo THEN se envía un solo comando con «abc» y el tamaño fijo, y la pantalla pasa a Creando | Regla 6 | automático |
| PA-06 | GIVEN la pantalla en Creando WHEN avanza la secuencia THEN se ve una línea con la fase actual en el orden de la regla 4 de inicio-y-fin, sin porcentaje ni tiempo restante ni botón de cancelar, y los controles están bloqueados; un segundo «Crear» se ignora | Regla 7; caso 5 | automático (+ captura) |
| PA-07 | GIVEN una creación con un fallo forzado (datos inválidos o generación) WHEN termina THEN se vuelve a la pantalla de creación con la causa legible en la banda de error, la semilla escrita conservada y ninguna partida a medias | Regla 8; casos 6 | automático (+ captura) |
| PA-08 | GIVEN una creación correcta WHEN termina THEN no queda ninguna pantalla encima, la fecha es año 1, primavera, día 1, 06:00, el tiempo está En pausa a 1x y no hay ningún texto de bienvenida ni aviso | Regla 8; CA-09 | automático (+ captura) |
| PA-09 | GIVEN una partida en curso WHEN se pulsa «Crear» THEN aparece el diálogo con «Cancelar» con foco; Esc y clic derecho cancelan; «Descartar y crear» descarta y crea; el diálogo ofrece además «Guardar y crear» | Regla 9; caso 13 | automático |
| PA-10 | GIVEN el campo de semilla con foco WHEN se pulsa Esc THEN el texto vuelve al que tenía al entrar; con el foco fuera del campo, Esc vuelve al menú; los atajos de velocidad y capas no actúan | Regla 10 | automático |
| PA-11 | GIVEN un texto de más de `semilla_max_caracteres` pegado WHEN se pega THEN se admiten solo hasta el límite, el contador es visible (desde `semilla_contador_desde_caracteres`, oculto por debajo) y no se recorta en silencio; un salto de línea pegado se sustituye por un espacio | Regla 4; casos 1 y 2 | automático |
| PA-12 | GIVEN una extinción a cualquier velocidad (incluida 50x) WHEN ocurre THEN en ese paso el tiempo queda En pausa y aparece el panel de final con el título «La colonia se ha extinguido», sin mover la cámara | Regla 11; CA-24, CA-27 | automático |
| PA-13 | GIVEN el panel de final WHEN se lee THEN contiene, en este orden, último colono (nombre y edad), fecha, días vividos, población máxima, nacidos, fallecidos, semilla y tamaño, con los valores de los estados de la simulación; no hay puntuación, nota, causa de muerte, comparación ni consejo | Reglas 12 y 13; inicio-y-fin regla 12 | automático (+ captura) |
| PA-14 | GIVEN una colonia extinguida WHEN se leen «nacidos» y «fallecidos» THEN `num_colonos_iniciales` + nacidos − fallecidos = 0 con nacidos sin fundadores | Regla 13.5; Fórmulas | automático |
| PA-15 | GIVEN todos los colonos muertos en el mismo paso o un hijo pendiente WHEN aparece el panel THEN nombra una sola vez al último colono de menor identificador y no cuenta al hijo no creado | Casos 9 y 10; CA-26 | automático |
| PA-16 | GIVEN el panel de final WHEN se abre THEN el foco está en «Seguir observando»; Esc equivale a esa opción; espacio y 1 a 5 no reanudan el avance; un clic fuera no hace nada | Reglas 14 y 16; CA-27 | automático |
| PA-17 | GIVEN el panel recién aparecido WHEN se pulsa una opción antes de `pantalla_final_gracia_ms` THEN se ignora; después, actúa | Regla 17 | automático |
| PA-18 | GIVEN el panel de final WHEN se elige «Seguir observando» THEN el panel se cierra, el tiempo sigue En pausa hasta que el jugador lo reanude, aparece el rótulo «Partida terminada · fecha» con el botón «Resumen», las herramientas de construcción, trazado, zonas y órdenes están ocultas, y cámara, capas y tiempo funcionan; al reanudar, el estado sigue Terminada y el resumen no cambia | Reglas 14 y 15; CA-28 | automático (+ captura) |
| PA-19 | GIVEN el modo observando WHEN se pulsa «Resumen» THEN se reabre el mismo panel con los mismos datos | Regla 15 | automático |
| PA-20 | GIVEN el panel de final WHEN se elige «Salir al menú» THEN, con la partida con cambios, aparece la confirmación de descartar con «Guardar y salir»; «Cancelar» vuelve al panel con el foco en «Seguir observando»; confirmar vuelve al menú | Regla 14; caso 14 | automático |
| PA-26 | GIVEN el panel de final WHEN se elige «Nueva partida» THEN se abre la creación (con propuesta nueva) sin confirmación y con la partida Terminada intacta; «Volver» devuelve al panel con el foco en «Seguir observando»; «Crear», con la partida con cambios, pide una única confirmación («Esta partida terminada se descartará», con «Guardar y crear») y «Cancelar» deja la creación como estaba | Reglas 9 y 14; caso 14 | automático |
| PA-27 | GIVEN el modo observando (panel cerrado) WHEN se pulsa Esc THEN se abre el menú de pausa con las ocho entradas de `partida/guardado`, regla 1, en su orden; «Salir al menú» con cambios muestra un solo diálogo, el de la regla 14; las herramientas que modifican el mundo siguen ocultas | Regla 15; guardado reglas 1 y 18 | automático |
| PA-21 | GIVEN una partida Terminada guardada WHEN se carga THEN se ve el panel de final en pausa con los mismos datos y opciones (el estado «observando» no se guarda) | Regla 18; casos 13 | automático |
| PA-22 | GIVEN ambas pantallas WHEN se verifica la accesibilidad THEN el texto ≥ `texto_min_px`, contraste ≥ 4,5:1 sobre fondo propio, nada solo con color, foco visible, todo operable solo con teclado (Tab, Mayús+Tab, Intro, Esc) y todos los textos salen de claves de traducción | Regla 19 | captura + automático |
| PA-23 | GIVEN un nombre de último colono muy largo y la resolución mínima de soporte (1280×720, `resolucion_min_soporte_px` de `camara-y-controles`) WHEN aparece el panel THEN el nombre se parte en dos líneas, el panel no tapa el centro del encuadre y el texto no baja de `texto_min_px` | Casos 11 y 12 | captura |
| PA-24 | GIVEN el código de las dos pantallas WHEN se revisa THEN el azar de la propuesta está solo en `src/Game`, todos los valores de la tabla de parámetros vienen de `data/`; y una revisión del usuario de todos los textos de ambas pantallas confirma que ninguno anticipa lo que podría pasar (ni estimaciones ni consejos) | Reglas 2 y 20; Parámetros | automático (test de arquitectura) + revisión de textos |
| PA-25 | GIVEN un portapapeles no disponible WHEN se pulsa «Copiar semilla» THEN aparece «No se pudo copiar» y el campo queda seleccionado | Caso 15 | automático |
| PA-28 | GIVEN una partida sin cambios (guardado, regla 17), en curso o Terminada WHEN se pulsa «Crear», o «Salir al menú» desde el final THEN no aparece ningún diálogo y la acción ocurre | Reglas 9 y 14; guardado regla 19 | automático |
| PA-29 | GIVEN el diálogo con «Guardar y crear» o «Guardar y salir» y la partida sin guardado actual WHEN se elige y se cancela «Guardar como…», o el guardado falla THEN no se crea ni se sale y la partida sigue intacta; si el guardado termina bien, la acción ocurre | Reglas 9 y 14; guardado reglas 9 y 24 | automático |
