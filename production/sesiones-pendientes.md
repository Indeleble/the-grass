---
titulo: Sesiones pendientes de lanzar
sistema: produccion
estado: borrador
fecha: 2026-11-27
relacionados: [../docs/10-sistemas/logistica/caminos/especificacion.md, ../docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md]
---

# Sesiones pendientes de lanzar

Prompts listos para pegar, preparados y no lanzados todavía. Cuando se lance uno, anótalo aquí con su fecha. Cada sesión se abre en una terminal nueva con `tools\claude-grass.cmd <nombre>` y reclama sus rutas al arrancar.

## Prototipos de la herramienta de caminos (decisión del usuario, 2026-11-27)

**Contexto.** El usuario quiere que la herramienta de caminos sea sofisticada. Tras repasar `logistica/caminos` y `interfaz/herramientas-de-trazado` (aprobadas), decidió:
- Sin drenaje: solo pasarelas y, en el futuro, puentes. El jugador improvisa su drenaje con terraformación y pasarelas.
- La variedad del MVP (solo camino de tierra; el ancho solo cambia el coste y el aspecto) está bien así por ahora.
- Interesa mucho la **geometría inteligente**: no solo la forma del spline, también la malla y el shader que forman lo que el jugador ve, sobre todo en las uniones. Los límites de las uniones (ángulo mínimo, máximo de ramas, distancia entre uniones, ramas de distinto ancho) están aplazados desde el 2026-11-22 para decidirlos probando.
- Herramientas de **alineación**, además de la brocha de trazado libre: paralelas, perpendiculares y ángulos concretos, con precisión.

**Reparto entre simulación y shader.** La forma de una unión (el polígono que une varias ramas) la define la simulación, de forma determinista, porque fija las celdas, el coste y la huella. El shader solo pinta lo que la simulación define.

**Enfoques de uniones a comparar:** A) malla por polígonos; B) campo de distancias a la red dibujado por el shader del terreno; C) híbrido (forma de A, aspecto de B).

**Después de los prototipos.** Si salen PROCEED: `/propagate-design-change --propuesta` sobre caminos y herramientas de trazado (aprobadas), tanda admin con aprobación del usuario, y cerrar los límites de las uniones con los valores del prototipo como provisionales para `data/`. Las filas de `prototypes/indice.md` las escribe la principal.

**Nota para el spike de terreno.** Falta medir el coste de la vista previa en vivo (camino fantasma: forma, coste y validez, con la terraformación de cortes, rellenos y muros recalculada en cada fotograma). Encaja en las partes B y C del spike `spike-terreno-agua-caminos`. Comunicárselo a esa sesión cuando termine su primera parte, o añadirlo a su informe.

### Sesión proto-uniones

Arranque: `tools\claude-grass.cmd proto-uniones`

```
Eres la sesión en paralelo «proto-uniones» (.claude/rules/sesiones.md). Primero reclama tus rutas desde tu worktree:
powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\proto-uniones\tools\reclamos.ps1" -Accion reclamar -Tarea "Prototipo de la geometría y el aspecto de las uniones de caminos" -Rutas 'prototypes/geometria-uniones/*'
Tarea: /prototype sobre esta pregunta de diseño: ¿se puede conseguir que las uniones de caminos (T, X, Y, de 3 a 5 ramas, de distinto ancho y ángulo) se vean limpias y «crecidas con el valle», sin huecos, solapes ni saltos de altura, y qué enfoque da mejor resultado?
Enfoques a comparar, en el mismo terreno de prueba y con los mismos casos: A) malla por polígonos (contorno por rama, esquinas redondeadas, triangulación); B) campo de distancias a la red dibujado por el shader del terreno; C) híbrido (forma de A, aspecto de B). Casos mínimos: T a 90° y a 30°, X en oblicuo, Y de tres ramas, ramas de 2 y 4 m, camino que se une por el lateral de otro, anillo, y un cruce sobre ladera de 10°.
Contexto no negociable (docs aprobados, no los edites): la forma de la unión la define la simulación, de forma determinista (qué celdas ocupa, coste, huella); el shader solo pinta. Caminos de tierra únicamente. Superficie horizontal de lado, bordes que se integran con el terreno y la vegetación, sendero como desgaste con piedras en los bordes. Léete antes la regla 1 de `docs/10-sistemas/logistica/caminos/especificacion.md` y su pregunta abierta sobre los límites de las uniones (ángulo mínimo, máximo de ramas, distancia entre uniones, ramas de distinto ancho).
Resultado esperado: capturas por enfoque y caso (godot-mcp con la ruta de tu worktree), y una propuesta concreta de los límites de las uniones basada en lo que se vio, como valores provisionales para `data/` y no como regla. Prototipo desechable: nada entra en `src/`. Hipótesis y criterios de «se ve bien» se fijan con el usuario antes de construir. No escribas `prototypes/indice.md`: propón su fila en el informe.
Límites: escribe solo en tus rutas. Commits con `git commit -- <rutas>` en tu rama. Al terminar: árbol limpio e «Informe de sesión» de sesiones.md, con el veredicto PROCEED / PIVOT / KILL.
```

### Sesión proto-alineacion

Arranque: `tools\claude-grass.cmd proto-alineacion`

```
Eres la sesión en paralelo «proto-alineacion» (.claude/rules/sesiones.md). Primero reclama tus rutas desde tu worktree:
powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\proto-alineacion\tools\reclamos.ps1" -Accion reclamar -Tarea "Prototipo de las herramientas de alineación del trazado" -Rutas 'prototypes/alineacion-trazado/*'
Tarea: /prototype sobre esta pregunta de diseño: ¿las guías de alineación (paralela a un camino a una distancia, perpendicular a un tramo en un punto, ángulo fijo por pasos o escrito, bloqueo de ángulo o distancia con una tecla) hacen que trazar con precisión sea rápido y se entienda, conviviendo con el trazo libre y el imán, sin ruido visual?
Hipótesis a probar: con las guías, un jugador traza en menos de 20 s un camino paralelo a otro a 6 m, uno perpendicular a un tramo y uno a 45° sin errores, y entiende qué guía está activa sin leer texto. Cómo se activan las guías, cuál gana si hay varias, y cómo conviven con el imán a nodos y tramos son lo que hay que averiguar.
Contexto no negociable (docs aprobados, no los edites): las guías son de interfaz, no estado del juego: solo se ven con la herramienta abierta. Respetan el radio mínimo de curva, la separación mínima de nodos y la prioridad de alturas de `logistica/caminos` (reglas 1 a 4). Conviven con el trazo libre (brocha). Léete antes las reglas 10 a 12 de `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (subherramientas, Trazar, imán, Alzado) y `interfaz/camara-y-controles` (teclas y contextos). Dónde caben en las acciones y las teclas existentes, y qué choca, va en el informe.
Resultado esperado: un prototipo jugable en Godot (terreno plano o suave y unos caminos de ejemplo), capturas y una lista de cambios propuestos a la especificación de herramientas de trazado, como propuesta y no como edición. Prototipo desechable: nada entra en `src/`. Hipótesis y criterios se fijan con el usuario antes de construir. No escribas `prototypes/indice.md`: propón su fila en el informe.
Límites: escribe solo en tus rutas. Commits con `git commit -- <rutas>` en tu rama. Al terminar: árbol limpio e «Informe de sesión» de sesiones.md, con el veredicto PROCEED / PIVOT / KILL.
```

**Interpretación de «sin pasarse».** Se ha leído como «con precisión, sin desviarse». Si el usuario quería decir otra cosa, ajustar la hipótesis del prototipo de alineación antes de lanzarlo.
