# Transporte de colonos

Desplazamiento de los colonos por el mapa: tiempo de viaje y andar visible. Lee la Velocidad efectiva de `colonos/atributos-y-habilidades` y el efecto del terreno y de los caminos de `logistica/caminos`. El algoritmo de rutas va a arquitectura.

**Origen:** decisión del usuario del 2026-11-26, a petición de `colonos/atributos-y-habilidades` ([PREGUNTA 5], requisito 7).

Frontera con `logistica/transporte` (fijada el 2026-11-29): este subsistema mueve el cuerpo de cualquier colono (intención, posición, velocidad, ruta y llegada); `logistica/transporte` decide qué mercancía se mueve, quién la lleva, cuánto y el ciclo del viaje.

Ver también la frontera propuesta por `logistica/almacenamiento` con `logistica/transporte` (2026-11-27), que deja el andar de los colonos en este subsistema: [Frontera propuesta con transporte](../../logistica/almacenamiento/especificacion.md#frontera-propuesta-con-logisticatransporte-p).

<!-- indice:inicio -->
| Documento o carpeta | Estado | Fecha | Preguntas abiertas |
|---|---|---|---|
| [Especificación](especificacion.md) | aprobado | 2026-11-29 | 0 |
| [Pruebas](pruebas.md) | aprobado | 2026-11-29 | — |
| [Revisiones](revisiones.md) | borrador | 2026-11-30 | — |
<!-- indice:fin -->
