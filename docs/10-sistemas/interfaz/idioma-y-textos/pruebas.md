---
titulo: Pruebas — Idioma y textos
sistema: interfaz/idioma-y-textos
estado: borrador
fecha: 2026-12-08
relacionados: [./especificacion.md]
---

# Pruebas — Idioma y textos

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN los idiomas `en` y `es` instalados y un mod con un tercero WHEN se abre Opciones → Juego THEN el selector lista los tres, cada uno con el nombre de su archivo de idioma | Regla 2 | captura |
| CA-02 | GIVEN una partida en curso con un aviso abierto WHEN el jugador cambia de idioma THEN las pantallas, el aviso y el historial se recomponen al instante, sin reiniciar, y el hash de estado y el de datos no cambian | Reglas 2 y casos 13 | automático |
| CA-03 | GIVEN un primer arranque sin ajuste y el idioma del sistema `es` WHEN arranca el juego THEN usa `es` sin preguntar; con un idioma del sistema que el juego no tiene usa `en` | Regla 3; caso 14 | automático |
| CA-04 | GIVEN el idioma del sistema `es-MX` WHEN se elige el idioma por defecto THEN se usa `es`; con `pt_BR` y un idioma `pt-BR` instalado se usa `pt-BR`, y con solo `pt` se usa `pt` (el código de carpeta `pt_BR` se normaliza a `pt-BR`) | Regla 3 | automático |
| CA-05 | GIVEN una clave ausente, vacía o `#, fuzzy` en `es` y presente en `en` WHEN se muestra THEN sale el texto en inglés sin marca y hay un diagnóstico | Regla 4; caso 1 | automático |
| CA-06 | GIVEN una clave ausente en `es` y en `en` WHEN se muestra THEN sale `[[clave]]`, hay un diagnóstico y no se lanza ninguna excepción | Regla 4; caso 2 | automático |
| CA-07 | GIVEN dos idiomas cuyos `language.fallback` forman un ciclo WHEN arranca el juego THEN ambos se rechazan, no salen en el selector y el motivo aparece en el diagnóstico | Caso 3 | automático |
| CA-08 | GIVEN dos mods que definen el mismo idioma WHEN se cargan THEN se funden por clave y gana el último en el orden de carga | Caso 5 | automático |
| CA-09 | GIVEN un mod que cambia el nombre de un recurso sin repetir su género WHEN se compone una frase con él THEN usa el género anterior y la fila del mod muestra una advertencia con el detalle | Regla 14; caso 6 | automático + captura |
| CA-10 | GIVEN un mod con una entrada de significado incorrecto (plural sin `other`, o un parámetro que el juego no entrega) WHEN se carga THEN la entrada se descarta, se usa el texto anterior y la fila del mod muestra una advertencia; un archivo mal formado marca el mod entero | Regla 14; casos 7 y 16 | automático |
| CA-11 | GIVEN un colono mujer y otro hombre con el mismo suceso («ha muerto») WHEN se compone la frase en español THEN la mujer y el hombre concuerdan con su sexo, y en inglés no cambia la forma | Regla 7 | automático |
| CA-12 | GIVEN un colono con nombre de la lista neutra WHEN se compone una frase THEN concuerda con su sexo, no usa la rama `other` | Regla 7 | automático |
| CA-13 | GIVEN un aviso sobre tres colonos de ambos sexos WHEN se compone en español THEN la plantilla de grupo no usa `X_sex` ni ningún adjetivo o participio concertado con «colonos» (comprobación estructural sobre la plantilla); un grupo de un solo colono usa la misma plantilla | Regla 7; caso 9 | automático |
| CA-14 | GIVEN un colono cuyo sexo no se puede obtener WHEN se compone su frase THEN usa la rama `other` y no concuerda | Regla 7; caso 8 | automático |
| CA-15 | GIVEN un colono llamado `O'Neil {x}` WHEN se compone una frase con su nombre THEN el nombre sale tal cual, sin interpretarse como parte de la frase | Caso 10 | automático |
| CA-16 | GIVEN el panel del colono WHEN se abre el de cualquier colono THEN muestra su sexo, y en `data/locale/` no existe ninguna clave que mencione la orientación (comprobación sobre las claves) | Regla 7 | automático + captura |
| CA-17 | GIVEN el idioma activo `es` o `en` y cualquier formato de número del sistema WHEN se muestra 1234.5 THEN se escribe `1,234.5` | Regla 9 | automático |
| CA-18 | GIVEN el día 12 de primavera a las 14:30 WHEN se muestra la fecha THEN sale «Día 12, Primavera · 14:30» en `es` y «Day 12, Spring · 14:30» en `en`, sea cual sea el formato de hora del sistema | Regla 11 | automático |
| CA-19 | GIVEN una cantidad con unidad WHEN se muestra THEN usa el símbolo SI sin traducir y un espacio que no se parte entre número y unidad | Reglas 6 y 10 | automático |
| CA-20 | GIVEN el pseudoidioma de prueba con `text_growth_margin_pct` = 40 WHEN se muestra cada pantalla del juego THEN ningún texto se superpone a otro control ni sale de la pantalla | Regla 12; fórmula | automático + captura revisada por el usuario |
| CA-21 | GIVEN un nombre propio que no cabe en su control WHEN se muestra THEN se recorta con puntos suspensivos y la descripción emergente enseña el nombre completo; en una lista no se parte en dos líneas | Casos 11 y 12 | captura |
| CA-22 | GIVEN la tipografía del juego WHEN se comprueban todos los caracteres de los textos de `en` y `es` y de las tres listas de nombres THEN todos tienen glifo | Regla 13 | automático |
| CA-23 | GIVEN las escenas y el código de `Game` y `Presentation` WHEN se analizan THEN no hay ningún texto visible escrito a mano | TR-idioma-005 | automático |
| CA-24 | GIVEN todas las claves del idioma `en` WHEN se compara con `es` THEN `es` las tiene todas | Reglas 1 y 4 | automático |
| CA-25 | GIVEN un error de carga de datos WHEN se informa THEN el texto está en inglés y no pasa por el sistema de traducción | Regla 16 | automático |
| CA-26 | GIVEN un ajuste guardado con un idioma de un mod que ya no está WHEN arranca el juego THEN usa el idioma por defecto y no borra el ajuste; al volver el mod, vuelve ese idioma | Regla 15; caso 15 | automático |
| CA-27 | GIVEN cantidades 1 y 3 WHEN se muestran «colono» y «settler» THEN salen «1 colono», «3 colonos», «1 settler» y «3 settlers» | Regla 9 | automático |
| CA-28 | GIVEN los textos de `en` WHEN se pasa la lista de ortografías americanas conocidas (color, center, meter…) THEN no hay ninguna coincidencia | Regla 5 | automático |
| CA-29 | GIVEN el historial de avisos con varios avisos WHEN se cambia de idioma THEN todos se recomponen en el nuevo idioma | Regla 2; caso 13 | automático |
| CA-30 | GIVEN la fila «Idioma» del selector WHEN se recorre con teclado y mando THEN se puede elegir sin ratón | Requisitos de interfaz | captura |
| CA-31 | GIVEN el recurso agua (femenino con «el») y el recurso leña WHEN se componen en español las frases con un nombre de contenido («agotada», cantidades) THEN ninguna frase lleva artículo delante del nombre («Agua agotada», «Leña agotada») y una clave `<clave>.article`, si existe, es la única fuente de un artículo | Regla 8 | automático |
| CA-32 | GIVEN un idioma elegido distinto del por defecto WHEN el jugador pulsa Restablecer en Opciones → Juego THEN el idioma vuelve al de la regla 3 (el del sistema o inglés) y el ajuste guardado se borra | Regla 2 | automático |
| CA-33 | GIVEN un mod que declara un idioma cuyo respaldo cierra un ciclo con otro idioma WHEN arranca el juego THEN ese mod se marca con error, su aportación al respaldo se ignora y los idiomas del juego base siguen disponibles | Caso 3 | automático |
| CA-34 | GIVEN la fecha del día 12 de primavera del año 3 WHEN se muestra la fecha corta y el panel de calendario THEN la fecha corta no lleva año y el panel muestra «Año 3» / «Year 3» | Regla 11 | automático |
| CA-35 | GIVEN mods cuyo `language.po` quita géneros a un idioma del juego, se los da a uno sin géneros, quita una categoría de plural, trae un separador no válido o un respaldo erróneo WHEN arranca el juego THEN el juego arranca, esos metadatos se descartan y quedan los del juego base (o el último valor válido anterior), el informe del mod lo lista con archivo, línea y clave y ninguna frase del juego base se culpa; un mod que solo añade géneros o categorías de plural se aplica | Caso 17 | automático |

> Nota 2026-12-08: CA-35 se añade con el caso límite 17 (metadatos de idioma erróneos de un mod; textos-traducibles 024).

Sin criterios pendientes de preguntas abiertas: las decisiones de CA-03, CA-04 y CA-26 las confirmó el usuario el 2026-12-06.
