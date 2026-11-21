---
titulo: Revisión del árbol de sistemas y de la trazabilidad
sistema: vision
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/10-sistemas/
  - docs/10-sistemas/trazabilidad-borradores.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
---

# Revisión del árbol de sistemas (creative-director, 2026-11-21)

> Resumen del informe del creative-director. El hook de alcance no le deja escribir en `docs/30-investigacion/`, así que esta versión breve la guarda la sesión principal a partir de lo que devolvió el agente.

**Veredicto: CONCERNS.** Los 12 sistemas y los 43 subsistemas encajan con la descripción. Ningún README contradice D5, D12, D14, D20 ni D25. No hay hallazgos que bloqueen. Las contradicciones están en los borradores que alimentan los subsistemas.

## CONVIENE

| # | Hallazgo | Propuesta |
|---|---|---|
| C-1 | La descripción §6 (D9) pone el ánimo con decoración autónoma "para después", y el árbol lo mete en el núcleo. | El usuario añade una decisión nueva a la descripción. |
| C-2 | `colonist-mood.md`, "Intervención directa" (descanso individual, reasignar a tarea preferida), choca con §9 "sin microgestión" y depende de afinidades aplazadas. Lo mismo, en menor grado, con la cuarentena por colono. | Anotarlo en la trazabilidad. |
| C-3 | `medicine.md` (líneas ~47, 90, 200) habla de agua contaminada sin anotar D12/D13. `ecology.md` (~12) y `medicine.md` (~308, 318) describen una "contaminación residual" que es un indicador global oculto. | Anotar y decidir si existe contaminación local no hídrica (pilares, P3). |
| C-4 | El "Concepto Central" de `ecology.md` dice "victoria informal" (D4), "planeta muerto" (D10) y "hito central". La trazabilidad solo anota D14. | Ampliar la nota. |
| C-5 | Lore 8.3 está `descartado (D20, lore 12.4)` sin decisión que lo respalde; debería ser `aplazado (D22)`. Lore 8.4 mezcla semillas de ruinas (D20, vigentes) con especies extinguidas (D6, fuera). | Corregir la fila. |
| C-6 | Nadie es dueño del catálogo de recursos, ítems y materiales, que D17 exige. | `produccion/procesos-y-subproductos` o un subsistema nuevo. |
| C-7 | No hay sitio para enseñar el juego (ayuda, enciclopedia, explicación causal), más necesario en un sandbox sin objetivos (D4). | `interfaz/ayuda`. |
| C-8 | Lore 12.3 solo se aplica a `estado-ecologico`, y lore 6.2 no llega a `agua/hidrologia` ni a `mundo/clima`, aunque lore 12.2 pone la simulación ambiental en prioridad 1. | Ampliar destinos. |
| C-9 | Los bosques funerarios de `ecology.md` llevan un "+10 de biodiversidad" plano y no prevén que el árbol muera (D24). | Pilares, P5. |
| C-10 | `colonos/animo` y `colonos/necesidades` se solapan en el "tiempo libre". | `necesidades` es dueño del hueco y `animo` define las actividades. |
| C-11 | No está claro si el carbón es vegetal o mineral, y `world-generation.md` no genera carbón mineral. De eso depende la tensión de `vapor-y-carbon`. | Pilares, P7. |

## MENOR

- M-1: filas con estado incoherente (especialización, reglas de desarrollo y curva de aprendizaje).
- M-2: destinos secundarios que faltan (molinos de agua, editor de zona, lore 5.2).
- M-3: lore 6.5 "microorganismos" roza D6.
- M-4: `energia/mecanica` duplica la fuerza humana y animal.
- M-5: `clima` no menciona sequías ni eventos extremos.
- M-6: faltan ajustes y gestor de mods de cara al jugador.
- M-7: MD-12 amapola roza las adicciones de §9.
- M-8: `docs/00-vision/` y `borradores/` no tienen README.
- M-9: faltan las fronteras entre `terraformacion`, `obras-hidraulicas` y `herramientas-de-trazado`.

## Fusiones y sobras

No recomienda fusiones ni quitar ningún subsistema.

## Riesgos de alcance con la identidad

- Proteger: suelo, clima y microclima, hidrología, ecología, el ciclo agrícola cerrado, necesidades y ciclo de vida.
- Recortar primero: el detalle de tecnologías, la electricidad, el hospital y el quirófano, la taberna y la fermentación, el ferrocarril y la decoración del jugador.
- La decoración autónoma puede derivar en un simulador de vida de colonos.
- Si se simplifica la simulación por rendimiento, hay que bajar el detalle, no el carácter local y visible del efecto (pilar 1).
- `estado-ecologico` no debe convertirse en una puntuación (D4).
