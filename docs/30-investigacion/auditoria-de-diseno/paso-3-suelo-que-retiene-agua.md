---
titulo: Paso 3, el suelo vivo retiene agua (C4)
sistema: investigacion
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-lavado-de-ladera.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-agua-guardada.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
---
# El suelo vivo retiene agua

**No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. [cálculo]: hecho a mano con las fórmulas escritas, fuera del juego. Las obras para guardar agua están en `paso-3-agua-guardada.md`.

## Ya decidido
La materia orgánica sube **un poco** la retención de agua, y se adelanta (respuesta 4b). Debe tener techo (`oportunidades-de-diseno.md`, O-A3).

## La regla, para el jugador
1. **La tierra oscura guarda más agua.** Cada punto de materia orgánica añade unos 7 litros por metro cuadrado, hasta un tope del 4 %.
2. **También se la bebe mejor.** Un suelo vivo no se sella con la tormenta como uno pobre: aunque esté desnudo, admite unos 25 mm en vez de 10.
3. **Si el suelo se empobrece, lo pierde.**

La cuenta parte de lo que tiene cada terreno al empezar, así que el valle del primer día no cambia.

| Dato | Valor | Fuente |
|---|---|---|
| Agua de más por punto de materia orgánica | 7 mm en un metro de suelo | [S1]: 11,6 mm por punto de *carbono*, unos 6,7 por punto de materia orgánica [cálculo] |
| Tope | 4 %, donde la salud ya es máxima | Suelo, `mo_optima_pct` |
| Lluvia que admite un suelo desnudo y rico | 25 mm por tormenta | [supuesto] |

Dos fuentes coinciden: la cifra de la FAO ya citada (+3,7 % por punto, [C3]) da en limo casi lo mismo.

## Qué consigue

**Bancal bien regado al que se le corta el agua en verano**, con plantas [cálculo]:

| Terreno | Pobre: guarda / aguanta verde | Rico (4 %): guarda / aguanta verde |
|---|---|---|
| Ladera de grava | 40 mm / 12 días naturales | 67 mm / 19 días |
| Vega de limo | 180 mm / 52 días | 202 mm / 58 días |

**Terreno que solo recibe lluvia**, desnudo, días con humedad para la hierba de los 60 del año [cálculo, con la tierra que se sella]:

| | Pobre | Rico, solo guarda más | Rico, guarda más y se sella menos |
|---|---|---|---|
| Ladera | 31 | 34 | 40 |
| Vega | 37 | 37 | 44 |

Tres lecturas:
- **En la ladera pobre se nota mucho; en la vega, poco.** Coincide con la ciencia: el efecto es mayor en suelos gruesos [S1]. Encaja con el juego, porque es en la ladera donde falta agua.
- **Guardar más no sirve si no hay agua que guardar.** En la vega sin riego, la parte 1 sola no da ni un día. Por eso propongo las dos partes juntas.
- **No se desboca.** Con tope del 4 %, la grava pasa de 40 a 67 mm y ahí se queda; nunca llega a ser limo.

**Cumple la aceptación** (dos bancales iguales, el rico aguanta más): sí, 7 días naturales más en ladera y 6 en vega. El ejemplo de O-A3, «dos semanas más», no sale con números reales.

**El tiempo manda:** solo con plantas, un suelo tarda décadas en enriquecerse (suelo, pregunta 17). Quien quiera verlo antes tendrá que abonar, acolchar o frenar la tierra que baja de la ladera.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| `mundo/suelo`, regla 11 y pregunta 3 | «La materia orgánica no cambia la hidráulica» pasa a: cambia la retención y lo que se admite por tormenta, con tope. La compactación sigue aplazada |
| `agua/hidrologia`, regla 7, F2, F3 y las dos tablas que lo niegan | La retención de cada sitio suma lo que dé la materia orgánica; se conserva el agua si la retención baja (el exceso queda en superficie, como al excavar) |
| `ecologia/vegetacion`, F2 | Comprobar: las plantas leen la humedad en porcentaje. Con más capacidad y la misma agua, el porcentaje baja un poco |
| ADR-0013 | La retención deja de ser fija por terreno. Es la parte con más consecuencia técnica |

## Preguntas abiertas
1. **Decidido por el usuario, 2027-01-01: A.** ¿El suelo rico, además de guardar más agua, deja correr menos lluvia?
   - **A (recomendada):** sí, las dos cosas. Es real y es lo que hace que se note en todo el valle.
   - B: solo guarda más. Más sencillo, pero en una vega sin riego no se notaría.
2. **Decidido por el usuario, 2027-01-01: A.** ¿Efecto real o exagerado?
   - **A (recomendada):** el real (7 litros por punto). En la ladera ya se ve claramente.
   - B: el doble. Se nota también en la vega, pero acerca el suelo a ser la solución para todo.
