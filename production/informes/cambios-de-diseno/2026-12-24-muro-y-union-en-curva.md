---
titulo: Cambio de diseño — muro oblicuo, coronación de la presa y unión en curva
sistema: mundo/terraformacion, interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-12-24
relacionados:
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - production/stories/terraformacion/historia-050-cara-de-un-muro-oblicuo.md
---

# Cambio de diseño (2026-12-24)

Decisiones del usuario, con aprobación para cambiar los documentos aprobados en estos puntos. Ningún ADR exige cambiar (buscado en `docs/40-decisiones/` y `docs/20-arquitectura/`).

| Decisión | Contradecía | Cambiado |
|---|---|---|
| A. El muro sigue la línea dibujada | Terraformación, regla 9b y CA-100, CA-129 | Reglas 9 y 9b; CA-100 y CA-129; ficha 050 partida en 050 y 050b (`Lista`); TD-482 |
| B. La unión sigue la curva | Trazado, regla 11 (excepción de contacto) y su fila de CU-05 | Las dos |
| C. Presa: coronación desde el primer punto y muro hasta el suelo | Terraformación, regla 9a y M7 (base más alta, «sigue el terreno» de salida); trazado, regla 23 y CA-101 | Las dos; CA-117 y CA-118 (primer punto en 101,0, mismas cifras); fichas 088d y 002 |

Donde el terreno supera la coronación ya estaba escrito y se mantiene: sin segmento (D101). Donde el muro pasaría del máximo de su material, no construible (D100). Consecuencia: una presa que arranque alta en la ladera y cruce una vaguada honda puede salir `muro_demasiado_alto`.

## Para la sesión que retome la 079b (rama `sesion/r691-079b`)
La ficha vive en su rama y no se ha tocado.
- Decidido: opción (a), **«que la unión siga la curva»**. La rama de la unión continúa por el nodo de curva hasta donde llegue la plataforma. El plano se acepta. El nodo de curva se mantiene.
- La exención de contacto sobra: `CurveNodeContact.cs` y su llamada en `RoadPlanEvaluator.cs` (commit `120ea32a`) no deben integrarse; la ficha, sus criterios, archivos (la unión: `RoadPlanJunctions.cs` y el ensamblador) y tests hay que rehacerlos antes de programar, contados contra `main` (≤ 5).
- Especificación: regla 11 y fila de CU-05 ya actualizadas. La nota antigua «cualquier otro contacto con esa rama es solape» pasa a «un contacto fuera de la unión».
- Siguen valiendo: `separacion_nodos` si el nodo queda a menos del mínimo del cruce, y los casos en contra (contacto con otro camino o fuera de la unión → `overlap`).
- ADR-0016 (D4: una plataforma y una tira por rama, piezas ordenadas por tramo o nodo; nota del 2026-12-21: el nodo de curva no forma plataforma) no lo impide. Si al diseñarlo hace falta decir de qué tramo es la tira que sigue y eso cambia el ADR, se para y se pregunta.
- Comprobar la 090 (partir `RoadPlanJunctions`), que espera a la 079b.
