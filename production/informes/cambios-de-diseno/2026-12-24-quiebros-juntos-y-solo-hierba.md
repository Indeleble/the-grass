---
titulo: Cambio de diseño — quiebros muy juntos y solo hierba en el MVP
sistema: interfaz/herramientas-de-trazado, ecologia/vegetacion
estado: borrador
fecha: 2026-12-24
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - production/stories/herramientas-de-trazado/historia-068-dos-quiebros-muy-cerrados-no-dan-tira-invertida.md
---

# Cambio de diseño (2026-12-24)

Decisiones del usuario, aplicadas en modo admin.

## A. Quiebros muy juntos: «Curvas más cerradas»
| Contradecía | Cambiado |
|---|---|
| Ficha 068, CA-H068-1 (opción aplicada: rechazar en vez de repartir) | Trazado, regla 11 y pregunta 21; su fila en `pruebas.md`; ficha 068 |

El redondeo recto usa ya el radio mínimo del tipo (`StraightStroke.cs`, `Biarc.cs`). Cerrar más las curvas las dejaría por debajo, así que se aplica la salvedad del usuario: vale lo que ya decía la especificación (No construible). **Con las reglas de hoy la decisión no hace construible ningún plano**, salvo que se permita bajar del mínimo (pregunta 21).

**Cierre (2026-12-24), respuesta del usuario: «Curvas sin limite».** Las dos curvas bajan del radio mínimo sin tope y el plano se puede construir; solo en ese caso. Cambiado: trazado (regla 11, preguntas 21–25) y sus `pruebas.md` (I6, CU-05); caminos, regla 2; ficha 068 (solo las piezas), ficha nueva 068b (la excepción, 5 archivos) y la tabla de la épica. Pendientes con la recomendada aplicada: preguntas 22–25.

## B. Vegetación del MVP: «Para MVP solo hierba»
Cambiado: especificación y pruebas de vegetación; mapa de sistemas; generación (regla 8 y pruebas); ciclo de vida (F7); recolección.

Consecuencias sin decidir (vegetación, pregunta 32):
- El MVP se queda sin origen de leña (calor mínimo), madera y residuo vegetal (construcción, pasarela, compost).
- Sin nopalera no hay comida puente hasta la primera cosecha.
- El árbol del difunto no tiene especie.
- El principio del 2026-12-22 («una pequeñísima población de árboles resistentes») y la meta «alguna vegetación que necesita agua todo el año» quedan, en el MVP, a cargo de la hierba.

## Sin tocar, para propagar después
- Especificaciones que dan por hecha la leña o la madera y no llevan nota: `colonos/necesidades`, `produccion/recursos-y-materiales`, `logistica/almacenamiento`, `colonos/atributos-y-habilidades` (trasmocho).
- `production/epics/vegetacion.md` y `production/stories/vegetacion/` (sesión r760).
- Historias ya escritas de generación y de `data/` que coloquen o validen plantas: sin revisar.
- ADR y arquitectura: sin revisar.
