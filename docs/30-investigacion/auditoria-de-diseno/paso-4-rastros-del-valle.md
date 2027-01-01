---
titulo: Paso 4, los rastros del valle (M2)
sistema: investigacion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-4-ficha-del-sitio.md
  - docs/30-investigacion/sequia-por-especie.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---
# Los rastros del valle

Por cada amenaza, qué deja en el mundo lo que **ya ha pasado**. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. [cálculo]: hecho a mano con las fórmulas escritas, fuera del juego.

## Ya decidido
- Una lista de rastros por amenaza, siempre de algo ya ocurrido (respuesta 10). Ni avisos ni pronósticos.
- El agua no es un objeto: no hay marcas de «charca a punto de secarse» (`pilares.md`, principio transversal).
- Las obras terminadas no dejan marca (`pilares.md`). Un rastro lo deja el agua, el frío o la sed, nunca una herramienta.
- Cada especie aguanta la sed a su manera, y la que rebrota queda como cepa viva (`sequia-por-especie.md`).

## Tres reglas para que un rastro no sea un aviso
1. **Aparece después.** Si el hecho no ha ocurrido, no hay rastro.
2. **Dice dónde y cuánto, no qué pasará.** La línea de una crecida dice hasta dónde llegó aquella, no hasta dónde llegará la próxima.
3. **Se borra solo**, o lo tapa otro hecho. No se pulsa ni lleva icono. Los iconos sobre colonos que ya están aprobados siguen igual.

## La lista

| Amenaza | Qué se ve después | Cuánto dura | Quién lo aporta | ¿Escrito? |
|---|---|---|---|---|
| Crecida | Barro donde hubo agua | 10 días de juego | Hidrología, requisitos visuales | Sí |
| Crecida | **Línea de ramas y hierba seca** hasta donde llegó | Pregunta 3 | Hidrología | **No** |
| Baja el río o la charca | La orilla retrocede y deja barro; la arcilla se agrieta; el lecho queda a la vista | Barro, 10 días de juego; lo demás, mientras dure | Hidrología | Sí |
| Alguien toma agua arriba | Abajo, lo mismo que en la fila anterior, y el soto amarillea | Mientras dure | Hidrología y vegetación | Sale de las reglas; comprobarlo es M5 |
| Baja el agua del subsuelo | Baja el pozo; sufren sauces y chopos lejos de la orilla | Mientras dure | Obras hidráulicas; vegetación | Propuesto (`paso-3-agua-guardada.md`) |
| Sed de las plantas | Hoja amarilla, después copa rala, después ramas secas | De días a años | Vegetación | A medias: ver abajo |
| Muerte por sed | Ramas secas en pie; si rebrota, brotes al pie cuando vuelve el agua | Años | Vegetación | Cepa viva: decidida, sin escribir |
| Año seco | Hierba pajiza a rodales; verde solo junto al agua | Hasta que llueva | Vegetación | Sí |
| Helada | Escarcha esa mañana | Hasta mediodía | Clima | Sí |
| Helada o calor que daña | **Brotes y hojas quemados** | Hasta recuperarse | Vegetación, cultivos | **No** en plantas; el campo perdido, sí |
| Exceso de agua en la raíz | Agua en el sitio y copa rala | Mientras dure | Hidrología y vegetación | Sí |
| Suelo agotado | Tierra clara y polvorienta | Años | Suelo | Sí |
| Ladera lavada | La ladera palidece y su pie se oscurece | Años | Suelo | Propuesto (`paso-3-lavado-de-ladera.md`) |
| Talar demasiado | Tocones y cepas que ya no brotan | Años | Vegetación | Sí |
| Plaga del nopal | Motas blancas en las palas | Hasta que muere o se arranca | Vegetación, regla 30 | Sí |
| Hambre | Pila baja o vacía; fruta pocha en el montón; icono y texto sobre quien pasa hambre | Mientras dure | Necesidades; fruta pocha, `paso-2-comida-que-se-estropea.md` | Sí, salvo la fruta |
| Frío | Pila de leña baja, montón de ceniza, icono y texto | La ceniza queda | Necesidades | Sí |
| Enfermedad | Cojera o tos, e icono sobre la persona y su casa | Mientras dure | Salud | Sí |

**Cumple lo pedido:** ninguna amenaza queda sin rastro y ningún rastro anuncia nada. Faltan dos por escribir (línea de la crecida y hoja quemada) y uno no sale como se esperaba.

## El que no sale: la hoja amarilla
`sequia-por-especie.md` cuenta con que el chopo amarillee el mismo verano en que pierde el agua. Con los valores decididos, no se vería:
- El amarillo sale hoy del **vigor** (vegetación, requisitos visuales), que es el daño acumulado.
- Un chopo que pierde el agua al empezar el verano tarda 39 días naturales en sufrir y acaba el verano con el vigor en 0,85 de 1 [cálculo]. Está casi sano a la vista.
- El sauce acaba en 0,70 [cálculo]: se notaría algo.

**Propongo dos señales con dos ritmos:**
- **Color: lo que le pasa hoy.** La hoja amarillea en cuanto le falta agua y reverdece si vuelve.
- **Copa: lo que lleva pasado.** Ralea con el daño acumulado y tarda en cerrarse.

Así una planta amarilla y frondosa acaba de quedarse sin agua, y una rala y verde se está recuperando. Las dos se leen también sin color: la hoja con sed cuelga.

**Otro número para revisar jugando:** el vigor se recupera unas siete veces más deprisa de lo que el chopo lo pierde. Si el invierno moja el sitio, un verano entero de sed se borra en unos ocho días naturales [cálculo]. Entonces solo moriría el árbol al que el agua no le vuelve nunca. No lo toco: ya está decidido ajustarlo al jugar.

## La línea de la crecida
Cuando el agua se retira de un sitio inundado, deja una línea fina de ramas y hierba seca en el borde más alto al que llegó. Es dibujo: no se recoge ni suma material, para no inventar masa (pilar 3). Una crecida mayor deja otra más arriba; una menor no borra la alta. La capa de agua sigue sin señalarla (capas, caso límite 1): se ve en el mundo o no se ve.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| `agua/hidrologia`, requisitos visuales y datos por sitio | Línea de restos: recordar en cada sitio cuándo fue el borde de una crecida |
| `ecologia/vegetacion`, requisitos visuales | Color por la sed de hoy y copa por el vigor; hoja quemada; cepa viva |
| ADR-0018, D2 | El dato que recibe cada planta dibujada lleva hoy el vigor, no la causa de hoy: ver cómo cabe |

## Preguntas abiertas
1. **Decidido (2027-01-01): en cuanto le falta agua, pero muy sutil;** la copa rala queda para el daño acumulado. Lo deseable es además que las hojas se vean decaídas: hacerlo al dibujar las plantas (dato de falta de agua de hoy por planta y deformación en el sombreador, sin animación por hoja), y medir su coste.
2. [PREGUNTA] ¿El daño de una helada o del calor se distingue del de la sed?
   - **A (recomendada):** sí, con brotes y hojas pardos, quemados. Si no, el jugador regará una planta helada.
   - B: no; copa rala para todo y la causa, en la ficha.
3. [PREGUNTA] ¿Cuánto dura la línea de restos de una crecida?
   - **A (recomendada):** se borra poco a poco en unos dos años, lo que tardan en pudrirse los restos vegetales (vegetación, parámetros).
   - B: hasta la siguiente crecida, aunque pasen muchos años.
