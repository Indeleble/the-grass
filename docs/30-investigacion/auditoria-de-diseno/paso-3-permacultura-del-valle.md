---
titulo: Paso 3, la permacultura aplicada al valle (N5)
sistema: investigacion
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/permacultura-y-agricultura-sintropica.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-agua-guardada.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-lavado-de-ladera.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-suelo-que-retiene-agua.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
---
# La permacultura aplicada al valle

Convierte el estudio de `permacultura-y-agricultura-sintropica.md` (sus fuentes no se repiten aquí) en reglas del mundo y muy pocas herramientas. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. [cálculo]: hecho a mano con las fórmulas escritas, fuera del juego.

## Ya decidido
- **Reglas del mundo, no edificios** (respuesta 5a; D42). El jugador las descubre y las combina.
- La mezcla de especies aguanta mejor, sin un número de biodiversidad (respuesta 13b).
- Lo que no tiene base científica (la línea clave, la poda como motor) no recibe efecto propio: solo lo que haga el agua. Es lo que recomienda el estudio.

## Tres reglas y dos gestos

### Regla 1. El arbusto cría al árbol (plantas nodriza)
> Un arbolito a pleno sol muere el primer verano seco. A la sombra de una retama, aguanta.

- Una planta **recién nacida** sufre la sed el doble de rápido a pleno sol: si no hay nada de humedad, muere en 50 días naturales, medio verano. A la sombra, tarda 100 y llega al otoño [cálculo con vegetación, F5].
- Cuando crece, la sombra le estorba, como ya dicen las reglas. Entonces conviene aclarar el arbusto.
- **Hoy no sale solo:** el arbusto se bebe casi toda el agua que ahorra con su sombra (hidrología, F3), así que la protección real es mínima.
- Objetivo para ajustar los números: 2 de cada 10 vivas al sol y 5 de cada 10 al abrigo (`paso-3-semillas-y-reforestacion.md`).

### Regla 2. Lo que cubre el suelo lo protege, vivo o muerto
> La hierba seca, las hojas y las ramas dejadas en el suelo frenan la lluvia, evitan que la tierra se selle y guardan la humedad.

- Cubierto del todo, el suelo pierde un 30 % menos de agua al aire. Lo medido va del 8 % en suelo arenoso al 27 % en franco ([C16]), así que en grava habrá que bajarlo.
- Se pudre en uno o dos años y pasa a ser suelo.

### Regla 3. El agua que se frena se queda
Es la suma de la lluvia que corre por la tierra desnuda (`paso-3-lavado-de-ladera.md`), el suelo que la guarda (`paso-3-suelo-que-retiene-agua.md`) y las raíces que alcanzan la de abajo (`paso-3-agua-guardada.md`).

### Gesto 1. Acolchar
Una zona donde los colonos extienden restos: 1 kg por m². Es material que sale de otro sitio: hacen falta unos 3 m² de hierba seca por cada m² acolchado [cálculo]. Compite con el compost.

### Gesto 2. Trazar a nivel
- **Zanja de infiltración:** una acequia que sigue la misma altura, sin entrada ni salida. Solo falta que la herramienta sepa seguir la curva del terreno.
- **Medias lunas:** se pinta una ladera y la herramienta reparte los huecos. Nunca de uno en uno. Cada una: 4 m de ancho, 15 cm de hondo, unos 20 minutos en el sitio [cálculo].

Todo lo demás ya existe: terrazas, muros, acequias, presas, compost, plantar.

## Dónde gana cada una
Días con humedad para la hierba, de los 60 del año, en terreno desnudo que solo recibe lluvia [cálculo, año normal]:

| | Ladera de grava | Llano de limo |
|---|---|---|
| Sin hacer nada | 31 | 37 |
| Acolchado | 42 | 48 |
| Medias lunas (recogen 4 veces su superficie) | 42 | 47 |
| Zanja a nivel (recoge 8 veces) | 48 | 48 |

La zanja y la media luna solo mejoran su propio hueco y la franja de al lado; el acolchado, todo lo que cubre.

**El límite, y es importante:** ninguna salva el verano. La humedad media de verano se queda entre el 3 % y el 23 %, porque en tres meses llueven 18 mm y el aire pide 640. Alargan la primavera y adelantan el otoño. **Para tener verde en agosto hace falta el río, agua guardada o raíces hondas.** Así el agua del río sigue siendo valiosa y las obras de ladera no la sustituyen.

| Sitio | La mejor técnica | Por qué |
|---|---|---|
| Junto al río | Acequia y presa que infiltra | Hay agua; lo que se infiltra alimenta el soto |
| Ladera alta | Zanja a nivel y, en ella, arbustos que críen árboles | El agua del río no sube; la lluvia corre y se puede atrapar |
| Llano pobre lejos del río | Acolchado, compost y leguminosas | La lluvia no corre en llano: hay que evitar que se pierda al aire |
| Meandro viejo | Llenarlo y dejarlo ser humedal | Su arcilla ya retiene el agua |
| Ladera con tocones vivos | No tocarla | Rebrota sola; excavar haría daño |

**Cumple lo pedido por V3:** en tres tipos de sitio, al menos, gana una técnica distinta. Es sobre papel; falta la prueba de la ecología.

## Una ladera, paso a paso
1. **Año 1:** zanjas a nivel. Tras la primera tormenta hay agua en ellas.
2. **Años 1-3:** hierba y retamas en la franja húmeda. La ladera deja de palidecer.
3. **Años 3-6:** encinas de vivero al abrigo de las retamas.
4. **Años 6-15:** las encinas asoman; se aclaran las retamas y sus restos quedan en el suelo.
5. **Después:** el suelo ya frena la lluvia sin las zanjas.

Los plazos son una hipótesis para probar.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| `ecologia/vegetacion`, regla 9, F5 y F7 | Más sed para la plántula a pleno sol; cubierta muerta publicada aparte de la verde |
| `agua/hidrologia`, F4 | La cubierta muerta reduce la evaporación, sin pasar el tope del 80 % que ya existe |
| `mundo/suelo`, F3 | La cubierta muerta cuenta como protección en `k_desnudo` |
| `produccion/zonas` y `procesos-y-subproductos` | Zona de acolchado; los restos pueden ir al suelo sin pasar por el compost |
| `interfaz/herramientas-de-trazado` y su extensión | Seguir la curva de nivel; patrón de medias lunas |
| `agua/obras-hidraulicas`, reglas 3 y 9 | Dejar dicho que una acequia puede no tener origen ni salida |
| `mundo/terraformacion` | Las medias lunas son más pequeñas que sus celdas de 2 m: ver si caben como acequia corta |

## Lo que se deja para después
Podar y dejar la poda en el sitio; plantar varias especies de una vez; que las terrazas abandonadas se caigan. Las tres son reales y ninguna queda cerrada por lo que se propone aquí.

## Preguntas abiertas
1. **Decidido por el usuario, 2027-01-01: A.** ¿El arbusto protege al arbolito con una regla propia?
   - **A (recomendada):** sí: la planta recién nacida sufre más la sed a pleno sol. Convierte el matorral en aliado.
   - B: no; que baste con la sombra y la humedad actuales. Sobre papel, casi no se notaría.
2. **Decidido por el usuario, 2027-01-01: A**, como ajuste de la zona de plantación: se activa o no que los colonos la acolchen. ¿Acolchar es un trabajo que el jugador puede pedir?
   - **A (recomendada):** sí, pintando una zona, con hierba seca o restos.
   - B: no; solo protege lo que cae de las propias plantas.
3. **Decidido por el usuario, 2027-01-01: A.** ¿Las medias lunas entran como patrón que se pinta en una ladera?
   - **A (recomendada):** primero solo la zanja a nivel, que casi está hecha y rinde igual o más; las medias lunas, después, si se echan en falta.
   - B: las dos desde el principio.
4. **Decidido por el usuario, 2027-01-01: A.** ¿Aceptas que ninguna obra de ladera dé verde en pleno verano?
   - **A (recomendada):** sí; para agosto hacen falta río, agua guardada o árboles de raíz honda.
   - B: no; hacer que las obras de ladera basten también en verano.

## Fuentes
- Las de `permacultura-y-agricultura-sintropica.md`, sección «Fuentes», y [C8], [C16], [C17] y [C18] de `base-cientifica-de-la-ecologia.md`.
