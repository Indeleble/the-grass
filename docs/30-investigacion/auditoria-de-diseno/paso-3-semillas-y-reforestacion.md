---
titulo: Paso 3, semillas y reforestación (N2)
sistema: investigacion
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-permacultura-del-valle.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/arco-de-la-partida.md
---
# Semillas y reforestación

**No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. `ecologia/reforestacion` no tiene especificación: esto es su punto de partida. Vale para cuando haya árboles y colonos.

## Ya decidido
- **Tres caminos** (respuesta 3): primero ejemplares viejos escondidos; después, las aves, cuando haya fauna; y alguna ruina como sorpresa. Clonar, quizá mucho más adelante.
- Las especies húmedas hay que merecerlas (D24). Plantar no comprueba si el sitio sirve: si no sirve, la planta muere (vegetación, regla 17).
- Las plantas del valle ya se extienden solas (vegetación, regla 16).
- Sin avisos ni hitos.

## La regla, para el jugador
1. **En el valle quedan unos pocos árboles viejos** de especies que ya no se ven, en los rincones donde aún pueden vivir. Nadie los señala: se encuentran mirando.
2. **La semilla se recoge a mano** de un árbol adulto, una vez al año. Cuanto más sano, más da.
3. **El vivero** es un bancal a la sombra y con agua. Un colono siembra, riega y cuida. En un año da plantones.
4. **Plantar** gasta un plantón. El sitio decide si vive: el primer verano es la prueba.
5. **Un árbol adulto en buen sitio se multiplica solo.** El vivero sirve para empezar o para llegar a otra ladera.
6. **Se puede perder una especie.** Si muere el último ejemplar y no quedan semillas ni plantones, solo volverá si la traen las aves o aparece en una ruina.

## Qué especie llega por dónde

| Especie | Camino | Dónde quedaría el árbol viejo |
|---|---|---|
| Encina, algarrobo, pino, olivo | Árbol viejo | Umbrías y pies de ladera; 3 de las 4 en cada valle |
| Aliso, morera | Árbol viejo | Junto a agua que no falta; 1 de las 2 en cada valle |
| Espino albar | Aves (tiene fruto) | — |
| Haya, roble | Ruinas o exploración | No sobrevivirían en el valle seco del principio |

Así cada valle empieza con especies distintas (respuesta 9c). El reparto exacto sale de la semilla de la partida.

## Números de partida

| Dato | Valor | Fuente |
|---|---|---|
| Árboles viejos por especie | 1 a 3 | [supuesto] |
| Distancia al inicio | 300 m o más; al menos una especie a menos de 1 km | [supuesto] |
| Semilla buena por árbol sano y año | 40 | [supuesto] |
| La semilla guardada vale | 1 año | [supuesto]; una bellota real no aguanta mucho más |
| De semilla a plantón | 6 de cada 10, en 1 año | [supuesto] |
| Trabajo en el vivero | 0,5 h por plantón y año | [supuesto] |
| Superan los tres primeros años: a pleno sol y sin riego | 2 de cada 10 | Encina en el suroeste de España [R1] |
| Al abrigo de un arbusto | 5 de cada 10 | [R1] |
| Al abrigo y con riego el primer verano | 8 de cada 10 | [supuesto] |

Las tres últimas filas **no son una tirada de dados**: son el resultado que deben dar las reglas de sed y sombra (`paso-3-permacultura-del-valle.md`, plantas nodriza).

**El proyecto de una década** [cálculo], con dos encinas viejas (48 plantones al año):

| | Encinas vivas tras 10 años plantando |
|---|---|
| A pleno sol | unas 95 |
| Entre retamas | unas 240 |
| Entre retamas y regadas el primer verano | unas 385 |

Cuesta unas 24 horas de vivero al año, más plantar y regar. El límite no es el trabajo: son las semillas y los sitios buenos. Se nota pronto que preparar el sitio multiplica el resultado por dos o por cuatro.

## Cumple lo pedido
- **Una especie exigente puede establecerse sin exploración:** sí, encina o aliso desde un árbol viejo.
- **Puede perderse para siempre:** casi. Las aves o una ruina podrían devolverla, sin garantía.

**Riesgo:** que el jugador tale el último ejemplar sin saber lo que era. La ficha de la planta dice la especie; no propongo aviso ni prohibición, que irían contra lo decidido.

## Qué habría que cambiar

| Documento | Cambio |
|---|---|
| `ecologia/reforestacion` (sin escribir) | Especificación nueva: recoger semilla, vivero, plantar por zonas |
| `ecologia/vegetacion`, reglas 2, 5, 16, 17 y 29 | Las especies «en el catálogo sin colocar» pasan a tener ejemplares viejos; plantar gasta un plantón (hoy no cuesta semilla); faltan los datos de esas nueve especies |
| `mundo/generacion-del-mapa`, regla 8 | Nuevo grupo de plantas: ejemplares viejos, con su sitio y su número, y una prueba de que sobreviven sin ayuda |
| `produccion/recursos-y-materiales` y `recoleccion` | Semillas y plantones como recursos; recoger semilla sin dañar el árbol |
| `produccion/zonas` y `colonos/trabajo` | Zona de vivero y su trabajo |

**Una duda que resolver con números:** un aliso solo puede quedar donde el agua no falte ni en un año seco, y en un año seco el río no trae agua en verano. Puede que solo viva junto a la charca o el meandro viejo.

## Preguntas abiertas
1. **Decidido por el usuario, 2027-01-01: A.** ¿Se puede perder una especie para siempre?
   - **A (recomendada):** sí; solo las aves o una ruina podrían devolverla. Hace valiosos esos árboles.
   - B: no; siempre queda al menos un ejemplar que no muere.
2. **Decidido por el usuario, 2027-01-01: A.** ¿Cómo encuentra el jugador los árboles viejos?
   - **A (recomendada):** mirando el valle. Son grandes y distintos, y se ven desde lejos.
   - B: un colono que sale a explorar vuelve con la noticia.
3. **Decidido por el usuario, 2027-01-01: A.** ¿Qué especies hay en cada valle?
   - **A (recomendada):** cambia de una partida a otra, con cuatro o cinco especies cada vez.
   - B: siempre las mismas seis.
4. **Decidido por el usuario, 2027-01-01: A.** ¿Hace falta vivero para plantar?
   - **A (recomendada):** no. La semilla también se puede sembrar directamente, pero prende mucho menos; el vivero es la forma segura.
   - B: sí, siempre se planta desde vivero.

## Fuentes
- [R1] Bellotas de encina sembradas en el suroeste de España: superan tres años cerca del 20 % al descubierto y más del 50 % bajo arbustos (2015). https://agris.fao.org/search/es/records/679cb6f6640d3c929e701e3c (visto en extracto de buscador el 2026-12-31; es un terreno con contaminación, así que las cifras son orientativas).
- Setos, posaderos y fracaso de plantar en seco: [C8], [C10], [C20] y [C32] de `base-cientifica-de-la-ecologia.md`.
