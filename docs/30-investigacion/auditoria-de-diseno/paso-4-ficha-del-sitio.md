---
titulo: Paso 4, la ficha del sitio cuenta la causa (M3 y V5)
sistema: investigacion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/paso-4-rastros-del-valle.md
  - docs/30-investigacion/sequia-por-especie.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md
---
# La ficha del sitio cuenta la causa

Qué dice la ficha, en qué orden, y una prueba en papel para saber si se entiende. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. [cálculo]: hecho a mano con las fórmulas escritas, fuera del juego.

## Ya decidido
- La ficha se abre al consultar un sitio o una planta; la capa de información no la abre (capas, regla 8).
- Dice especie, etapa, estado y, si sufre hoy, por qué (vegetación, requisitos de interfaz).
- Nunca dice cuánto vivirá, cuánto crecerá ni qué conviene plantar (vegetación, regla 23; capas, reglas 18 y 20).
- El clima, solo el de hoy y solo lo que ya ha pasado (clima, requisitos de interfaz).

## El problema
Cada sistema aporta sus datos: humedad, suelo, clima, paso, planta. Sumados son más de quince valores, y la causa es uno más. Está todo y no se entiende nada.

## La regla, para el jugador
**Primero una frase; los números, debajo y plegados.**

1. **Qué es y cómo está.** «Chopo adulto. Amarillea.»
2. **Por qué, hoy.** Una sola causa, la que más pesa: «Le falta agua.»
3. **Desde cuándo.** «Sufre desde el verano del año 5.»
4. **En qué se nota.** El dato que lo demuestra, con lo que esa planta pide: «El sitio más húmedo que alcanzan sus raíces está al 12 %. Pide al menos 40 %.»
5. **Más detalle** (plegado): suelo, agua, clima de hoy y paso, como ya están escritos.

Si está bien, lo dice y acaba: «Romero adulto. Sano.»

**Por qué una sola causa es honesto.** Las reglas ya funcionan así: manda el factor más limitante, no una mezcla (vegetación, F3). La ficha enseña el mismo. La helada, el calor y el exceso de agua dañan aparte; si han quitado más vigor que la falta de agua, la frase es la suya.

## Qué dice en cada caso

| Consulto… | Frase |
|---|---|
| Planta con sed | «Chopo joven. Amarillea. Le falta agua desde el verano del año 5.» |
| Planta pequeña en sitio pobre | «Chopo joven. Sano, pero crece poco: el suelo es pobre.» |
| Arbolito bajo un arbusto | «Encina joven. Sana. Crece poco: le falta luz.» |
| Planta helada | «Nopal adulto. Hojas quemadas por la helada de esta noche.» |
| Copa seca con cepa viva | «Chopo. La copa murió de sed en el verano del año 6. La cepa sigue viva.» |
| Muerta en pie o tocón | «Romero. Murió de sed en el año 4.» |
| Tierra sin hierba | «Grava desnuda. Hoy la hierba no crece: falta agua.» |

**Cuidado con el texto.** «La cepa sigue viva» es un hecho; «rebrotará si la riegas» es un pronóstico y no se escribe. Se dice lo que pide una planta que ya está ahí, no lo que pediría otra.

## Lo que hay que recordar
Hoy la simulación sabe la causa del día, no desde cuándo. Para la frase 3 haría falta guardar, **solo en plantas**, la fecha en que empezó la mala racha y cuánto daño ha hecho cada causa; al morir, la causa y la fecha se quedan hasta que desaparece el tocón. La racha acaba cuando la planta recupera todo el vigor.

En la hierba no lo propongo: serían datos para cada uno de los cuatro millones de sitios del valle, y la memoria de esas capas ya está casi llena (`spike-ecologia-viva.md`, H9). La hierba dice solo lo de hoy; su historia se ve en el color.

## V5: el caso de prueba
**La escena, en una hoja.** Principio del verano del año 6, ladera de grava. Una acequia seca baja por el dibujo. Junto a ella, a 9 m, un chopo con la copa seca. Más arriba, una acequia nueva con agua sale del mismo río. Además:
- una línea de ramas de la crecida de la primavera del año 5, que pasa por debajo del chopo sin tocarlo;
- dos retamas sanas al lado;
- un chopo verde en la orilla del río.

**La ficha:** «Chopo. La copa murió de sed al empezar el verano del año 6. Sufría desde el verano del año 5. La cepa sigue viva. El sitio más húmedo que alcanzan sus raíces está a 9 m, al 10 %. Pide al menos 40 %.»

**Cuadra con las reglas:** si el agua se corta al empezar el verano del año 5, la planta empieza a sufrir a los 39 días naturales y la copa muere a los 375, poco más de un año después [cálculo, con los valores de `sequia-por-especie.md`]. Supone que ni la lluvia de invierno moja bastante la grava [supuesto].

**Cómo se hace:**
1. A una persona ajena al juego se le enseña el dibujo **sin** ficha: «¿Qué le ha pasado a este árbol?».
2. Después, con la ficha: «¿Y por qué le faltó?».
3. Con otra persona, el mismo dibujo y una ficha de helada, para comprobar que se lee y no se contesta «sed» por costumbre.

**Pasa si** dice «le faltó agua» con la ficha y señala la acequia seca sin ayuda. Si además señala la toma nueva, la cadena entera se entiende. **Falla si** culpa a la crecida o pregunta qué significa un número. Con una persona basta para empezar (es lo que pide la hoja de ruta); con tres se ve mejor si fue suerte. **Sin hacer:** falta el dibujo y la persona.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| `interfaz/herramientas-de-trazado`, regla 16 | Orden de la ficha: frase, causa, desde cuándo, dato, detalle plegado |
| `ecologia/vegetacion`, requisitos de interfaz y estado de la planta | Inicio de la mala racha, daño por causa, y causa y fecha de la muerte. Van al guardado |
| `mundo/suelo`, `agua/hidrologia` y `mundo/clima`, consulta de un sitio | Nada se quita: pasan al detalle plegado |

## Preguntas abiertas
1. **Decidido (2027-01-01): sí,** una fecha y una causa por planta. **Pendiente de diseñar (idea del usuario):** esa información solo se obtiene si un colono con la especialización suficiente ha intervenido o investigado esa planta; el conocimiento se liga a la tecnología y a las capacidades de la colonia (con colonos/maestría y técnicas).
2. [PREGUNTA] ¿Hasta dónde llega la explicación?
   - **A (recomendada):** hasta lo que le falta a la planta y dónde está el sitio más húmedo que alcanza. Quién se llevó el agua lo descubre el jugador mirando.
   - B: hasta el origen («la acequia se secó al abrir otra arriba»). Más claro, pero resuelve el misterio y obliga a seguir el agua hacia atrás.
