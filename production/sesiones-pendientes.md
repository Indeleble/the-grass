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
Arranque técnico: lee prototypes/catalogo.md y prototypes/base/README.md; copia la base v1 (plantilla godot/ y cargas/valle/ si te sirve) con prototypes/base/scripts/nuevo-spike.ps1 a prototypes/geometria-uniones/; no modifiques la base (si mejoras una pieza, proponlo en el informe).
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
Arranque técnico: lee prototypes/catalogo.md y prototypes/base/README.md; copia la plantilla godot/ de la base v1 con prototypes/base/scripts/nuevo-spike.ps1 a prototypes/alineacion-trazado/; no modifiques la base (si mejoras una pieza, proponlo en el informe).
Resultado esperado: un prototipo jugable en Godot (terreno plano o suave y unos caminos de ejemplo), capturas y una lista de cambios propuestos a la especificación de herramientas de trazado, como propuesta y no como edición. Prototipo desechable: nada entra en `src/`. Hipótesis y criterios se fijan con el usuario antes de construir. No escribas `prototypes/indice.md`: propón su fila en el informe.
Límites: escribe solo en tus rutas. Commits con `git commit -- <rutas>` en tu rama. Al terminar: árbol limpio e «Informe de sesión» de sesiones.md, con el veredicto PROCEED / PIVOT / KILL.
```

**Interpretación de «sin pasarse».** Se ha leído como «con precisión, sin desviarse». Si el usuario quería decir otra cosa, ajustar la hipótesis del prototipo de alineación antes de lanzarlo.

## Base reutilizable de spikes y prototipos (aprobada por el usuario, 2026-11-27)

**Cuándo:** después de integrar `spike-agua-2`, para extraer de los dos spikes a la vez, y **antes** de lanzar los prototipos de caminos, que serán sus primeros usuarios. La lanza la principal sin ventana, con Sonnet, en `main` (escribe `.claude/skills/` y `prototypes/base/`, que solo escribe la principal).

**Decisión:** opción C + D del estudio del 2026-11-27. Una base con versión que **se copia** al crear cada spike (nunca se referencia en vivo) y un catálogo de piezas. Se comparten la infraestructura (banco de medida, andamiaje Godot) y las cargas de prueba (valle mínimo); **no** las soluciones candidatas (agua 2D, red 1D, caminos), que solo se copian a propósito desde el catálogo, sabiendo sus defectos.

Prompt (para `claude -p --model sonnet`, en `C:\GameDev\The Grass`):

```
Eres la sesión principal de The Grass, en main, sin ventana. El usuario ha aprobado esta tarea (2026-11-27): aplícala sin pedir confirmación. No toques docs/ (salvo lo que se dice abajo), src/, data/ ni la memoria. Escribe los ficheros solo con Edit o Write, nunca con cat, echo, heredoc ni redirecciones por shell.

Tarea: crear la base reutilizable de spikes y prototipos y el catálogo de piezas, y ajustar las skills `spike` y `prototype` para usarlos.

1. prototypes/base/ (código desechable de prototipo: no entra en src/, sin TDD, cada fichero con la cabecera «SPIKE — NO PARA PRODUCCIÓN / Pieza de la base vN»):
   - README.md: qué contiene, versión (v1), cómo se usa (se copia con scripts/nuevo-spike.ps1, nunca se referencia en vivo), reglas (un spike no modifica la base; la ficha anota la versión; una carga de prueba no se usa si el spike mide esa carga), limitaciones conocidas de cada pieza.
   - CAMBIOS.md: v1, de dónde sale cada pieza.
   - banco/: arnés de medida para consola .NET 8 sin Godot, extraído y generalizado de prototypes/spike-terreno-agua-caminos/sim y de prototypes/spike-agua-metodo-unico (si existe): lectura de argumentos, registro con los datos de la máquina (hilos, runtime, GC), calentamiento, repeticiones, mediana y máximo, salida en resultados/ con fecha, hash de determinismo de arrays, RNG con semilla inyectada (sin Random ni DateTime globales en la simulación), carga de parámetros desde JSON. Un .csproj y un Directory.Build.props propios que no importen el de la raíz.
   - cargas/valle/: el generador mínimo de valle (Terrain.cs y sus parámetros) en la versión más correcta de los dos spikes, con sus límites escritos en el README (por ejemplo, cauce de pocas celdas y lecho no monótono si sigue así).
   - godot/: plantilla de proyecto Godot 4.7.2 mono (versión en docs/90-referencias/godot/version.md): project.godot, .csproj con Godot.NET.Sdk, Directory.Build.props sin TreatWarningsAsErrors ni analizadores, escena con terreno de altura, cámara orbital sencilla y utilidad de captura, y ejecución sin pantalla con el _console.exe. Toma lo común de prototypes/duracion-del-dia, prototypes/guarda-pausa-auto y prototypes/spike-terreno-agua-caminos/godot. Compila con dotnet build y comprueba que importa sin pantalla.
   - scripts/nuevo-spike.ps1 (copia la base, o las partes pedidas, a prototypes/<slug>/ y escribe en un BASE-VERSION.txt la versión copiada; rutas literales, sin variables construidas en la ruta salvo el parámetro del slug) y scripts/instalar-terrain3d.ps1 (descarga la versión fijada de Terrain3D a la carpeta del spike; no se versiona).
   Comprueba que banco y la plantilla Godot compilan (dotnet build -c Release).
2. prototypes/catalogo.md: una fila por pieza reutilizable de los spikes y prototipos existentes (incluidas las soluciones candidatas que NO entran en la base: agua 2D, red 1D, agua en GPU, caminos, banco de edición de Terrain3D, canal): qué es, ruta, spike de origen, en qué es fiable, defectos conocidos y si está en la base.
3. .claude/skills/spike/SKILL.md y .claude/skills/prototype/SKILL.md: añade, sin quitar nada, que antes de construir se lee prototypes/catalogo.md y se arranca con prototypes/base/scripts/nuevo-spike.ps1 (copia, nunca referencia); la ficha o el informe anota la versión de la base; un spike no modifica la base y, si mejora una pieza, lo propone en su informe para que la principal la promocione (versión nueva en CAMBIOS.md); y la regla de no usar una carga de prueba que el propio spike mide.
4. .gitignore: que no se versionen los bin/, obj/ ni .godot/ de prototypes/base ni addons de terceros descargados.
Commits pequeños con git commit -- <rutas> (ficheros nuevos: git add -- <ruta> antes), terminando el mensaje con:

Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>
Claude-Session: https://claude.ai/code/session_01SdWVFBxTEvaDzr1jSjNP8E

Informe breve en español: commits, qué piezas entraron en la base y cuáles quedaron solo en el catálogo, y si compila.
```

**Después:** la principal añade a los prompts de `proto-uniones` y `proto-alineacion` que arranquen desde la base (plantilla Godot) y lean el catálogo.

## Segundo spike del agua: método único (decisión del usuario, 2026-11-27)

**Contexto.** El primer spike (`docs/30-investigacion/spike-terreno-agua-caminos.md`, resultado PARCIAL) mostró que el agua 2D en rejilla dispersa cabe justa a 1x en un portátil de gama alta, no cabe a 5x ni a 50x, y que el asentamiento explícito tarda 340 s frente a los 60 s pedidos. Usar un método de agua distinto según la velocidad chocaría con `partida/tiempo` (aprobada): la partida debe dar el mismo resultado a cualquier velocidad. Por eso este spike busca **un solo método para todas las velocidades**.

**Decisión del usuario:** la velocidad 50x no es crítica. Se puede eliminar, o poner otro tope, si los datos lo piden. El cambio de velocidades en `partida/tiempo` irá después por `/propagate-design-change`.

**Propuestas a confirmar con el usuario al fijar los criterios** (fase 4 de la skill):
- máquina de referencia: un PC de gama media actual, de unos 8 núcleos y 16 hilos, con una gráfica media. Se puede medir en el portátil del usuario limitando los hilos;
- presupuesto del agua: como mucho un 25 % de la CPU a la velocidad máxima;
- la duración del paso del mundo (`paso_mundo_s`, sin decidir; el primer spike supuso 60 s).

### Sesión spike-agua-2

Arranque: `tools\claude-grass.cmd spike-agua-2`

```
Eres la sesión en paralelo «spike-agua-2» (.claude/rules/sesiones.md). Primero reclama tus rutas desde tu worktree:
powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-agua-2\tools\reclamos.ps1" -Accion reclamar -Tarea "Segundo spike del agua: método único para todas las velocidades" -Rutas 'docs/30-investigacion/spike-agua-metodo-unico.md,prototypes/spike-agua-metodo-unico/*'

Tarea: /spike "¿Qué método de agua, el mismo a cualquier velocidad de juego, cabe en el presupuesto en la máquina de referencia, con qué fidelidad, y cuál es la velocidad máxima que permite?" (spike transversal: ficha en docs/30-investigacion/spike-agua-metodo-unico.md y código en prototypes/spike-agua-metodo-unico/). Sigue las fases de la skill, incluida la aprobación de las métricas y del plan antes de medir; el tiempo máximo lo fija el usuario.

Punto de partida obligatorio: lee la ficha del primer spike, docs/30-investigacion/spike-terreno-agua-caminos.md (resultado PARCIAL), y su código en prototypes/spike-terreno-agua-caminos/. Puedes copiar de allí lo que necesites a tu carpeta (no lo referencies). No repitas lo ya medido salvo para comparar en la máquina de referencia.

Restricción de diseño que manda: `partida/tiempo` (aprobada) exige que la partida dé el mismo resultado a cualquier velocidad. Por eso no vale un método de agua distinto por velocidad: el método es uno solo y la velocidad solo cambia cuántos pasos se simulan por segundo real. Decisión del usuario (2026-11-27): la velocidad 50x no es crítica; se puede eliminar o poner otro tope si los datos lo piden. Tu resultado debe decir qué velocidad máxima cabe con cada opción.

Partes, en este orden (la primera puede descartar opciones de las demás):
A. Método único. Candidatas: (1) red 1D en todo el mapa más 2D solo donde el agua se desborda o se embalsa (la opción de TR-agua-001 de hidrología); (2) rejilla 2D dispersa con celda de 2 m; (3) 2D con paso de tiempo mayor o esquema implícito, si hay base. Mide el coste por paso y la velocidad máxima que cabe en el presupuesto (1x, 5x, 10x, 20x y 50x). Mide la fidelidad frente a una referencia 2D fina: corrige antes el defecto del primer spike (el cauce de 2 celdas con lecho no monótono que retenía agua), con un cauce de al menos 3 celdas o un lecho monótono. Fidelidad: caudal en los puntos de control, extensión inundada en una crecida y nivel de una charca y de un embalse tras un terraplén.
B. Asentamiento no explícito. Calcular el estado inicial del agua sin simular día a día: llenado de depresiones (por ejemplo, priority-flood) más el caudal base, en 60 s o menos en un mapa de 4 km (TR-agua-010), y comparar el resultado con el asentamiento explícito del primer spike.
C. Cantidades enteras. Conservación exacta del agua con cantidades discretas enteras (TR-agua-007), su coste frente a float32 y el determinismo (mismo hash entre ejecuciones y con distinto número de hilos).
D. Tormenta sobre todo el mapa. Coste con el método elegido y estrategias para que quepa (activación, reparto entre pasos) sin romper el mismo resultado a cualquier velocidad.
E. GPU dispersa: solo si ninguna candidata de A cabe; si no, NO MEDIDO con su motivo.

Criterios que debes fijar con el usuario antes de medir (propuestas: confírmalas o cámbialas con él): máquina de referencia, un PC de gama media actual de unos 8 núcleos y 16 hilos con una gráfica media (puedes medir en su portátil limitando los hilos y anotarlo); presupuesto del agua, como mucho un 25 % de la CPU a la velocidad máxima; duración del paso del mundo (`paso_mundo_s`, sin decidir; el primer spike supuso 60 s). Si alguno queda sin decidir, informa el dato medido y deja el criterio como [PREGUNTA].

Requisitos que lo motivan: TR-agua-001, 003, 004, 007, 009 y 010, TR-mapa-001 y 002, TR-determinismo-001. Lee antes las secciones «Pendiente de arquitectura», «Fórmulas» y «Parámetros» de agua/hidrologia y la regla de velocidades de partida/tiempo. Las especificaciones aprobadas no se editan: lo que el spike demuestre que hay que cambiar (velocidades de tiempo, asentamiento de hidrología, resolución de generación) va en el informe como hallazgo con su dato.

Restricciones: código de simulación en un proyecto de consola .NET sin referencia a Godot; nada entra en src/; sin valores de balance en el código; el spike informa y no decide.
Límites: escribe solo en tus rutas; lo compartido o aprobado, como propuesta en el informe. Instalar un paquete pide OK. Commits con `git commit -- <rutas>` en tu rama; los resultados en bruto, en commits aparte. Al terminar: árbol limpio e «Informe de sesión» de sesiones.md, con el resultado (CONCLUYENTE, PARCIAL o NO CONCLUYENTE) por parte, la velocidad máxima que cabe con cada candidata, la recomendación, los ADR que propone y los cambios de diseño que piden los datos.
```
