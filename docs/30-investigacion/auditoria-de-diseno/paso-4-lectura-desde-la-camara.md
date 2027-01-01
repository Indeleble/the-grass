---
titulo: Paso 4, el cambio se lee desde la cámara (V2)
sistema: investigacion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-4-rastros-del-valle.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
---
# El cambio se lee desde la cámara

¿Se distinguen erial, primer verde y arboleda a la distancia de juego? **No cambia nada todavía.** Los documentos citados están aprobados; su cambio iría por `/propagate-design-change`. [cálculo]: hecho a mano con las fórmulas y valores aprobados. **Nadie ha mirado aún una imagen:** aquí se prepara la prueba, no se da por pasada.

## En corto
1. De cerca y a media distancia debería leerse: los árboles ocupan bastantes píxeles.
2. **De lejos hay un hueco.** Cuando los árboles dejan de dibujarse, solo queda el color del suelo, y ese color, tal como está escrito, solo cuenta la hierba. La arboleda desaparecería justo en la vista del valle entero.
3. **La cobertura sola no separa un prado de una arboleda.** Hay que mostrar por separado hierba y copas.

## Ya decidido
- El estado de un sitio se lee por la **cobertura**; las manchas salen solas y no son señal (respuesta 18).
- A cualquier distancia se distingue el color del estado de la vegetación (cámara, requisitos visuales).
- La hierba se pinta como color del terreno, sin briznas (ADR-0018, D2).
- En grava puede crecer algo, pero no se cubre de verde; y para el primer hito el aspecto actual basta (decisiones del usuario). Esto es para cuando haya árboles.

## Qué tamaño tienen las cosas en pantalla
Campo de visión de 50° y pantalla de 1080 píxeles de alto, con la fórmula de cámara F3 [cálculo]. Son tamaños de frente; en el suelo, mirando inclinado, se ven más cortos.

| | Al empezar (150 m) | Media (1.000 m) | Lejos (4.000 m) | Valle entero (6.369 m) |
|---|---|---|---|---|
| Un píxel son | 0,13 m | 0,9 m | 3,5 m | 5,5 m |
| Chopo adulto, 15 m de alto | 116 px | 17 px | 4 px | 3 px |
| Su copa, 8 m de ancho | 62 px | 9 px | 2 px | 1 px |
| Retama, 2 m de ancho | 15 px | 2 px | menos de 1 | menos de 1 |
| Franja verde de 4 m junto al agua | 31 px | 5 px | 1 px | menos de 1 |
| Arboleda de 100 m | 772 px | 116 px | 29 px | 18 px |

**Lectura:** a partir de unos 1.000 m, un matorral ya no se ve como plantas; a 4.000 m, un árbol suelto tampoco. Lo que se ve de lejos es la **mancha de color**. Una franja junto a una acequia no se leerá en la vista del valle entero, y es correcto: el primer verde es una recompensa de cerca.

## Los tres estados en números
Propuesta para preparar las imágenes [supuesto]; no son umbrales del juego ni se enseñan.

| Estado | Hierba verde | Copas | Cobertura total |
|---|---|---|---|
| Erial | Menos de 0,1 | Matas sueltas | Menos de 0,1 |
| Primer verde | 0,3 a 0,6 | Alguna retama o árbol joven | 0,3 a 0,6 |
| Arboleda | Lo que deje la sombra | 0,45 o más | 0,8 o más |

**El problema, con un ejemplo** [cálculo, en buen suelo y con agua]: un prado pleno tiene cobertura 1. Un soto de chopos adultos plantados cada 8 m tiene 0,47 de copas y, con la hierba que crece a su sombra, 0,88 en total. Con una sola escala de verde, **el soto se vería menos verde que el prado**. El jugador que ha tardado más de diez años en levantarlo vería lo contrario de lo que ha logrado.

## Propuesta
- **Dos tonos en el color del terreno.** La hierba, verde claro; las copas, verde oscuro. Cuando los árboles dejan de dibujarse, su tono ya está debajo y no hay salto.
- **Sin inventar datos:** la cobertura de las copas ya se calcula por separado de la hierba (vegetación, F7). Falta publicarla así y subirla al dibujo; el coste está sin medir.
- **Se lee también sin color:** la arboleda es más oscura que la hierba, y el erial, el más claro. De cerca, además, tiene altura y sombra.
- **En verano** el prado se vuelve pajizo y el soto sigue verde: es cuando mejor se distinguen. La paja no debe confundirse con la tierra desnuda.
- **En invierno** chopo, sauce y taray pierden la hoja y el soto se aclara. Debe parecer ramas pardas, no erial ni árboles muertos. Cómo, lo fija el art-director (ya escrito en vegetación).

## La prueba
**Las imágenes.** El mismo sitio, con limo, agua cerca y una ladera detrás; misma cámara, hora y luz. Tres estados, y las plantas puestas a mano, sin esperar a que crezcan.

| Juego de imágenes | Distancia | Estación | Qué se exige |
|---|---|---|---|
| 1 | 150 m, a 45° | Primavera | Ordenar los tres sin dudar |
| 2 | 1.000 m | Primavera | Ordenar los tres sin dudar |
| 3 | Valle entero | Primavera | Separar la arboleda de 100 m del prado y del erial |
| 4 | 1.000 m | Verano | Ordenar los tres; no confundir paja con tierra |
| 5 | 1.000 m | Invierno | No tomar el soto sin hoja por erial ni por árboles muertos |

**Cómo se pregunta:** a alguien que no conoce el juego se le dan las tres imágenes desordenadas: «Ponlas de la que está peor a la que está mejor». Sin decir qué son. Después, los juegos 1 y 2 otra vez en blanco y negro.

**Comparación útil:** el juego 3 con un tono y con dos. Si con uno también se distingue, no hace falta el cambio. **Si falla:** primero, más contraste entre los dos tonos; después, copas más densas o dibujar los árboles hasta más lejos, que cuesta rendimiento. No propongo iconos ni contornos: el estado se ve en el mundo.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| ADR-0018, D2 (hierba como color del terreno) y ADR-0017, D3 | Añadir el tono de las copas. Hoy D2 dice que de lejos «la cobertura se lee en el tinte», pero ese tinte solo lleva hierba verde y seca |
| `ecologia/vegetacion`, datos que necesita la vista | Publicar la cobertura de copas aparte de la total |

## Preguntas abiertas
1. [PREGUNTA] ¿El color del terreno distingue hierba y árboles?
   - **A (recomendada):** sí, dos tonos: claro para la hierba y oscuro para las copas, si la prueba confirma que con uno no basta.
   - B: un solo verde según la cobertura. Más simple, pero un prado parecería mejor que un bosque.
2. [PREGUNTA] ¿Cuándo se hacen las imágenes?
   - **A (recomendada):** dentro de la prueba técnica de la ecología, con plantas puestas a mano. Así no retrasa el agua ni las acequias.
   - B: antes, en un prototipo de aspecto aparte. Se sabe antes, pero es otro trabajo que abrir.
