---
titulo: Paso 3, la lluvia lava la ladera desnuda (C3 y N4)
sistema: investigacion
estado: borrador
fecha: 2026-12-31
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/hoja-de-ruta-de-diseno.md
  - docs/30-investigacion/auditoria-de-diseno/preguntas-abiertas.md
  - docs/30-investigacion/auditoria-de-diseno/base-cientifica-de-la-ecologia.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-permacultura-del-valle.md
  - docs/10-sistemas/mundo/suelo/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/00-vision/pilares.md
---
# La lluvia lava la ladera desnuda

C3 y N4 son la misma regla: la decisión y su desarrollo. **No cambia nada todavía.** Las especificaciones citadas están aprobadas; su cambio iría por `/propagate-design-change`. Las cuentas marcadas [cálculo] salen de las fórmulas escritas, hechas a mano fuera del juego.

## Ya decidido
- **Lavado mínimo** (respuesta 2b): el suelo desnudo en pendiente pierde materia orgánica con la lluvia y se deposita abajo. El relieve no cambia.
- Es lo que pide el ejemplo del pilar 1: talar la ladera daña lo de debajo.
- Las costras del suelo no son un sistema propio, pero pueden ser un factor de esta regla (`auditoria-de-simulacion-ecologica.md`, 2).

## Antes, un problema: la ladera no suelta agua
Con los números aprobados, casi toda la lluvia entra en el suelo, también en el desnudo. De 298 mm al año corren [cálculo]:

| Suelo desnudo | Regla aprobada | Con la propuesta |
|---|---|---|
| Ladera (grava sobre roca) | 4 mm | 91 mm |
| Llano (limo) | 0 mm | 91 mm |

El motivo es que una tormenta de 1 a 3 horas puede infiltrar lo que el suelo admite en un día entero (hidrología, F2). En la realidad, el golpe de la lluvia sella el suelo desnudo y el agua corre; en parcelas de España central, cinco tormentas hicieron el 85 % del daño [L1].

**Sin arreglar esto, no hay nada que lave la ladera ni lluvia que recoger con medias lunas o zanjas.** Es la primera pregunta de este paso.

## La regla, para el jugador
1. **La tierra desnuda se sella.** En una tormenta solo admite unos 10 mm; el resto corre ladera abajo. Cubierta de hierba, hojas secas o ramas, admite 40, más que cualquier tormenta normal.
2. **El agua que corre se lleva lo fértil.** Una ladera empinada y desnuda pierde cerca del 8 % de su materia orgánica en un año normal. Con media cubierta, la mitad. En llano, nada.
3. **Lo que baja se queda en el primer sitio que lo frena:** el pie de la ladera, un bancal, una zanja, una franja de hierba o el fondo de una charca. Lo que llega al río sale del valle con él.
4. **Se ve:** la ladera palidece y el pie de la ladera se oscurece. Sin avisos.

### Números de partida

| Dato | Valor | Fuente |
|---|---|---|
| Lluvia que admite el suelo desnudo, por tormenta | 10 mm | [supuesto], para que corra un 30 % de la lluvia del año |
| La que admite cubierto del todo | 40 mm | [supuesto] |
| Pérdida por cada mm que corre, en pendiente fuerte y desnuda | 0,09 % de la materia orgánica | [cálculo], para llegar al 8 % al año |
| Pendiente en la que empieza / en la que es máxima | 3° / 12° | [supuesto]; la ladera natural llega a 20° |
| Franja en la que se reparte al llegar al llano | 20 m | [supuesto] |

Dos avisos sobre estos números:
- **El 8 % es a propósito decenas de veces más rápido que lo medido** en la parcela de [L1] [cálculo]. El juego reparte la materia orgánica en un metro de suelo, y al ritmo real no se notaría en una partida.
- **Que corra un 30 % de la lluvia es alto** para esa misma parcela. Sirve para empezar; hay que ajustarlo al probarlo.

## El caso de prueba
Una ladera de 100 m de largo que tuvo bosque (materia orgánica 1 %, salud 25) sobre una vega con salud 20. Se tala, se retiran los restos y se mantiene desnuda tres años [cálculo]:

| | Antes | Tres años después |
|---|---|---|
| Ladera | salud 25 | salud 19 |
| Los 20 m de vega al pie | salud 20 | salud 39 |
| Materia orgánica por cada m² de ladera | 13 kg | 10,1 kg; los 2,9 que faltan, 2,0 en la vega y 0,9 salidos por el río |

La cuenta cuadra. Supone que el 30 % acaba en el río [supuesto].

**Matiz que conviene conocer:** talar no basta por sí solo. Si quedan los restos o vuelve la hierba, la ladera está protegida. El daño viene de talar **y** dejar el suelo pelado. Es lo que ocurre en la realidad y da al jugador una forma de evitarlo.

**Un beneficio con trampa:** la vega gana. Es correcto (así se hicieron las vegas), pero solo una vez: una ladera sin suelo ya no da nada.

## Qué habría que cambiar

| Documento aprobado | Cambio |
|---|---|
| `mundo/suelo`, reglas 7 y 12, F3 y pregunta 4 | «Erosión y deposición» deja de estar aplazada en su forma mínima: nueva pérdida y nuevo depósito; se añade la cuenta de conservación |
| `agua/hidrologia`, regla 5, F2 (infiltración de la tormenta) y regla 18 | Tope de lluvia admitida por tormenta según la cubierta; «sin erosión» pasa a «sin cambio de relieve» |
| `ecologia/vegetacion`, regla 19 y F7 | Publicar también la **cubierta muerta** (hierba seca, restos), aparte de la verde |
| `mundo/suelo`, `k_desnudo`, y `agua/obras-hidraulicas`, regla 11 | Revisar: el suelo desnudo ya se empobrecía; que no se cobre dos veces. El fango no ciega las acequias |
| ADR-0013 (humedad) y ADR-0001 (método del agua) | Comprobar el efecto: habrá bastante más agua corriendo en las tormentas, que es lo más caro de calcular |

## Preguntas abiertas
1. **Decidido por el usuario, 2027-01-01: A**, con la condición de medir y valorar bien qué se aplica antes de cambiar nada (coste del agua en las tormentas y cifras de 10 y 40 mm). ¿Hacemos que la tierra desnuda se selle con la lluvia y el agua corra? Hoy, sobre el papel, casi toda se la traga.
   - **A (recomendada):** sí, con 10 mm por tormenta en suelo desnudo y 40 en suelo cubierto. Sin esto, ni el lavado ni las obras para recoger lluvia funcionan.
   - B: no; el lavado dependería solo de cuánto llueve, y las medias lunas y zanjas de ladera quedarían sin sentido.
2. **Decidido por el usuario, 2027-01-01: A**, con el ritmo ajustable en `data/`; se mide y se termina de ajustar en pruebas y jugando. ¿A qué ritmo se estropea la ladera?
   - **A (recomendada):** que se vea en unos tres años, aunque sea decenas de veces más rápido que en la realidad.
   - B: ritmo real; el daño solo se vería tras décadas.
3. **Decidido por el usuario, 2027-01-01: A.** ¿Dejar las ramas y la hierba seca en el suelo lo protege?
   - **A (recomendada):** sí, igual que la planta viva. El jugador elige entre llevarse la leña menuda o proteger la ladera.
   - B: no, solo protege lo verde. Más simple, pero cada verano dejaría el valle entero sin protección.
4. **Decidido por el usuario, 2027-01-01: A.** ¿Qué pasa con la tierra fértil que llega al río?
   - **A (recomendada):** se va del valle con el agua, salvo la que se posa detrás de una presa o en una charca, que se puede recuperar excavando.
   - B: se reparte por las orillas cuando el río se desborda. Más bonito y más caro; puede añadirse después.

## Fuentes
- [L1] García-Estringana et al. (2013), *Catena* 102, parcelas en España central seguidas varios años: en la desnuda, cinco tormentas causaron el 85 % de la erosión (37,5 t/ha); con el matorral ya crecido, un 95-99 % menos que mientras arraigaba. https://agris.fao.org/search/en/records/65dfd13963b8185d9caf286f (visto en extracto de buscador el 2026-12-31; no se ha leído entero).
- Infiltración, restos y formación del suelo: claves [C3], [C4] y [C11] de `base-cientifica-de-la-ecologia.md`.
