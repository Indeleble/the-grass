---
titulo: Revisión de alcance del mapa de sistemas
sistema: transversal
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/00-vision/pilares.md
  - docs/00-vision/descripcion-del-juego.md
---

# Revisión de alcance del mapa de sistemas

Revisión del producer sobre `docs/10-sistemas/mapa-de-sistemas.md` (2026-11-21), con las respuestas del usuario del mismo día. Es análisis: lo decidido se aplica al mapa de sistemas.

## Veredicto

**CON AJUSTES.** Un MVP de 28 subsistemas es realista si se entiende como un "valle jugable mínimo", con especificaciones agrupadas y ligeras. No lo es como 28 especificaciones completas. El riesgo principal no es el número de subsistemas, sino que el bloque fundacional depende de tres spikes que aún no se han hecho: R-01 (mapa), R-04 (agua) y R-06 (render del terreno).

## Hallazgos que bloquean

1. **El bloque fundacional se diseñaría a ciegas.** La resolución de celda, el coste de cada edición del terreno y el tamaño del mapa salen del spike conjunto de R-01, R-04 y R-06. Propuesta: las especificaciones fundacionales se escriben como "intención y contratos", y las cifras las fija el ADR que salga del spike.
2. **La cadena R-04 → R-06 → terraformación completa es el mayor riesgo de bloqueo.** Si el terreno no aguanta ediciones rápidas o los canales salen con dientes de sierra, se frena la fantasía central.

## Incoherencias en el orden de diseño

- `interfaz/herramientas-de-trazado` (puesto 5) depende de zonas, edificios y canales, que se diseñan después. Propuesta: una base (caminos y terreno) y una extensión posterior.
- `mundo/suelo` (puesto 10) debería diseñarse junto a hidrología por el acoplamiento R-05.
- `interfaz/avisos` y `interfaz/capas-de-informacion` dependen de subsistemas del vertical slice. En el MVP cubrirían solo hambre, sed, agua y muerte.
- La duración del día y del año (D18) bloquea `partida/tiempo`, y con él clima, suelo y cultivos. Conviene un `/prototype` temprano.
- La persistencia de la terraformación y del agua debe resolverse en arquitectura desde el MVP, aunque la pantalla de guardado llegue en el vertical slice.

## Pilar 3 en el MVP

Con procesos mínimos, el ciclo agrícola no se cierra. Propuesta: un único subproducto con destino en el MVP, el compost.

## Hitos propuestos entre el bloque fundacional y el MVP

- **H1:** valle sin colonos; mismo hash en dos ejecuciones con la misma semilla.
- **H2:** un canal cambia el caudal aguas abajo.
- **H3:** la vegetación sigue al agua tras un año simulado.
- **H4:** 20 colonos sobreviven un año.
- **H5:** el ciclo completo (riego, cosecha, comida y compost) aguanta 10 años, con nacimientos y muertes.

Con la respuesta 3 (compost más adelante), H5 pierde el compost. Los hitos son propuesta: no se han aprobado.

## Otras propuestas

- Recortes dentro de cada subsistema para el MVP (por ejemplo, de 3 a 5 especies vegetales y 2 o 3 cultivos).
- Especificaciones que conviene diseñar juntas o dejar ligeras (por ejemplo, riego dentro de obras hidráulicas).
- Mapa del MVP de 2 a 4 km de lado. **Nota de la sesión principal:** D1 fija el mapa en 4–8 km, así que 2 km queda fuera de la descripción. Se propuso 4 km.

## Respuestas del usuario (2026-11-21)

| # | Pregunta | Respuesta | Dónde se aplica |
|---|---|---|---|
| 1 | ¿Spike conjunto R-01/R-04/R-06 antes de cerrar las especificaciones fundacionales? | Autorizado | Mapa: bloque fundacional y orden de diseño |
| 2 | ¿Mapa del MVP de 4 km de lado? | Sí, 4 km | Mapa: resumen; especificación de generación del mapa |
| 3 | ¿Compost como subproducto mínimo del MVP? | No, más adelante | Mapa: partes aplazadas |
| 4 | ¿Dividir herramientas de trazado en base y extensión? | Sí | Mapa: tabla y orden de diseño |
| 5 | ¿Diseñar suelo junto con hidrología? | No; la humedad será un parámetro | Mapa: ciclo 2 y acoplamientos |
| 6 | ¿`/prototype` temprano de la duración del año (D18)? | Sí | Mapa: orden de diseño y pregunta 4 |

## Pendiente

- Hitos H1–H5: sin aprobar.
- Alcance de avisos y capas en el MVP (hambre, sed, agua y muerte): sin decidir.
- Persistencia del terreno y del agua desde el MVP: para la fase de arquitectura.
- Recortes por subsistema: se deciden en cada `/design-system`.
