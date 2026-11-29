# Decisiones del usuario, 2026-11-29: primeras revisiones y prototipos de caminos

Todas las recomendadas, salvo J2 y J3. Las preguntas y sus opciones están en cada especificación («Preguntas abiertas») y en su `revisiones.md`.

## Jornada y trabajo (`colonos/trabajo`; afecta a `colonos/necesidades`, `colonos/ocio`, `construccion/edificios`)
- **J1:** una jornada por zona urbana, compartida por todas sus casetas (los genéricos la heredan de ella).
- **J2 (cambia la recomendada): la jornada no tiene límites; la decide el jugador.** Hay una jornada **por defecto de 09:00 a 18:00**, que el jugador ajusta. Sustituye los rangos propuestos (inicio 05:00–10:00; duración 4–8 o 4–10 h).
  - **Ajuste del usuario, 2026-11-29: 09:00–18:30** (con la comida de 1,5 h dentro quedan 8 h de trabajo, igual que `jornada_referencia_h`). Si una jornada no cabe en el día, manda necesidades: se recorta el trabajo por el final, nunca el sueño ni las comidas.
- **J3 (cambia la recomendada): quien cambia de puesto a las 00:00 estrena la jornada nueva ese mismo día** (orden de la regla 21 de trabajo, como proponía el systems-designer).
- **T19–T23:** las recomendadas (identidad de puestos genéricos por zona urbana, zona de explotación, proceso y número de orden, con puesto «sin destino»; recálculo al cubrir un puesto de proceso; campamento y construcción por prioridad y encaje al cubrir vacantes; marca de aprendiz hasta graduarse; `pedido_gen` descontando lo manual, rondas en zona compartida, construcción pide plazas de obra).

## Edificios (`construccion/edificios`)
- **E20–E23:** las recomendadas (jornada guardada en cada edificio, comando desde su ficha, rige… según J3; obras en huella más anillo; puerta en la celda del lado más cercana al camino, siguiente libre, no se tapa; despeje celda a celda).

## Ocio (`colonos/ocio`)
- **O14–O15:** las recomendadas (cola de rutas con tope por paso en transporte; tope de 2× lo estimado).

## Minería (`produccion/mineria`)
- **M28–M30:** las recomendadas (consulta de solo lectura a terraformación; montón en la celda libre más cercana fuera de las elegibles; pila de material marcable como local del campamento).

## Ciclo de vida (`colonos/ciclo-de-vida`)
- **C16–C19:** las recomendadas.

## Recolección (`produccion/recoleccion`)
- **R21–R27:** las recomendadas. R21: rehacer F5 con todos los días de frío del año 1 y proponer el ajuste a necesidades y generación (leña de arranque).

## Caminos (prototipos `geometria-uniones` y `alineacion-trazado`)
- **U1:** la plataforma de una unión en ladera sigue la pendiente (horizontal de lado, en rampa en el sentido de la ladera).
- **U2:** dos uniones a menos de la distancia mínima se fusionan en una unión compuesta.
- **A1:** el ángulo de una guía se mide contra el tramo donde empieza el trazo; si empieza libre, contra el norte.
- **A2:** la distancia de la paralela se bloquea con K.
- **A3:** las líneas de guía se limitan a unas decenas de metros.
- **A4:** escribir un valor abre un campo de texto propio.
- Enfoque de uniones: C (híbrido), con los límites provisionales del prototipo para `data/`.

## Revisiones
- La skill `design-review` pasa a modo graduado: `focal` (1–2 especialistas) en la primera revisión de un sistema núcleo, `lean` en re-revisiones y sistemas pequeños, `/review-all-gdds` antes de la arquitectura.
