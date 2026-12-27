# Revisión previa de `sesion/r899-041b` (herramientas 041b)

Fecha: 2026-12-27 · Sesión: r902-previa-r899 · Alcance: `git diff main...sesion/r899-041b` (`fa62893f`..`87dd8cf5`, 3 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Los cuatro (2 medios, 2 menores) quedan arreglados en la rama (ver «Repaso»). Los hallazgos de abajo describen el código anterior a los arreglos.

## Repaso de los arreglos (r905-repaso-r899, 2026-12-27)
Commits `a8a69af66`, `5e2fee470` y `79d333aa3`. Solo lectura, sin compilar: el verde es el que anota la ficha.
- **M1, cerrado.** `PlanSilhouette.TryRenew` compara por referencia solo las marcas «Ajustada», sin asignar, y `DrawSilhouette` sale si son las mismas. La marca del fantasma es siempre «Sin evaluar» (`PlanGhost.cs`, `CutWith`), así que mover el cursor no vuelve a cortar la silueta. Con tests en `Presentation`: mismas marcas, otra marca y marca quitada.
- **M2, cerrado.** Piezas en -3 y silueta en -2; los textos vuelven a las prioridades de Godot (0 y -1) y el imán sigue en 1. El agua (`RenderPriorityMin`) queda debajo.
- **m1, cerrado.** Cada guion se parte en trozos no mayores que el paso de muestreo, con test.
- **m2, cerrado.** Párrafo vuelto a partir.
- **TDD.** El test va antes (`a8a69af66`), con firmas y fallo anotado en la ficha (3 de 16, por aserción).
- **Marcas «en cola» sobre el plano: aceptable.** Con prioridad 0 pasan a pintarse siempre encima de piezas y silueta; antes, con la misma prioridad que las piezas, el orden dependía de la distancia a la cámara. Son una banda discontinua y translúcida de medio azulejo, solo coinciden en los cruces con un plano ya confirmado y los textos del plano (sin profundidad) no dependen de ellas. La especificación consultada no fija el orden. El marcador del pivote (`PivotMarker.cs`, prioridad 0) queda igual, encima del plano.

## Filtro sin modelo
- `comprobar-premisas.ps1` y `comprobar-historia.ps1 -Rama`: sin hallazgos. `comprobar-deuda.ps1 -Rama`: 17 de CARPETA (`src/Content`), ninguna EXACTA. `git merge-tree` con `main`: sin conflictos.
- No he compilado, pasado tests ni abierto el juego (lo pide el encargo). El verde es el que anota la ficha; lo de abajo sale de leer el código.

## Hallazgos

### M1 · medio · la silueta se vuelve a cortar y a apoyar en el terreno cada vez que se mueve el fantasma
- `src/Game/Tools/PlanDrawing.cs:122` llama a `DrawSilhouette` en todo `Redraw`. Con un trazo en curso, `RoadToolNode._Process` llama a `Redraw([.. marks, ghost.Mark], …)` (`RoadToolNode.cs:163`) cada vez que cambia el fantasma, es decir, al mover el cursor, aunque las marcas ya puestas sean las mismas.
- Escenario: un plano con 500 m de trazos «Ajustada» y otro trazo en curso. Cada fotograma con el cursor en movimiento crea la lista de `PlanSilhouette.Of` (unos 670 guiones, con sus ampliaciones), consulta unas 1.300 alturas, hace otras tantas llamadas a Godot y sube la malla otra vez, para dibujar lo mismo. Crece con el largo del plano y va en el hilo del juego; la malla de las piezas se corta en otro hilo y tiene caché.
- Con el cursor quieto no hay coste: `RoadToolNode` compara referencias.
- Arreglo: guardar las marcas ajustadas ya dibujadas y salir si son las mismas instancias de `PlanMark`. No sirve comparar la lista, que es nueva en cada llamada. Conviene que la comparación quede en `Presentation`, con su test.

### M2 · medio · las prioridades nuevas cambian qué texto queda encima
- La silueta pasa a prioridad 1 (`PlanMaterials.cs:20`) y los textos del plano a 2 y 3 (`PlanDrawing.cs:273-274`). Los demás textos siguen con las de Godot (0, y -1 el contorno): el del imán (`MagnetMarker.cs:49`), los avisos de la zanja (`TerrainToolNode.cs:255`) y los de «en cola» (`QueuedPlanMarks.cs:139`). El anillo y el icono del imán están en 1 (`MagnetMarker.cs:22`).
- Escenario a: al enganchar cerca de una parte ajustada, los guiones se pintan sobre el texto del imán, que no usa profundidad.
- Escenario b: donde coinciden una etiqueta del plano y el imán, la etiqueta tapa ahora su icono y su texto. Antes el icono (1) iba sobre la etiqueta (0).
- La ficha solo protege los textos del propio plano.
- Arreglo: dejar los textos como estaban y bajar lo del plano: silueta en -2 y rellenos y bordes en -3. El agua usa `RenderPriorityMin` y sigue debajo. Todo queda en `PlanMaterials.cs` y sobran las dos líneas de `NewLabel`.

### m1 · menor · el esquema admite guiones que se hunden en el relieve
- `drawing.schema.json` admite `dash_length_m` hasta 5, pero `DrawSilhouette` solo apoya los dos extremos de cada guion, a 0,12 m del suelo. El comentario de `PlanDrawing.cs:125-126` («short enough to follow the slope») solo es cierto con el valor actual.
- Escenario: con guiones de 5 m, en una loma el centro del guion queda bajo el terreno y no se ve. Las piezas y las marcas «en cola» sí se parten por `StepM`.
- Arreglo: partir cada guion por el paso de muestreo, que ya llega en `PlanDrawingSetup`, o bajar el máximo del esquema a un valor que lo garantice, con su caso de rechazo en `PlanViewDataTests`.

### m2 · menor · comentario sin ajustar
- `PlanDrawing.cs:26` mide 198 caracteres: se añadió la frase sin volver a partir el párrafo.

## Lo que pedía mirar el encargo
- **6 archivos frente a 4.** Justificado y anotado en la ficha. `PlanSilhouette.cs` saca el corte a código sin Godot, que se puede probar, y `PlanMaterials.cs` lleva el material. No pasa del límite de 6. M1 y M2 caben en archivos ya tocados.
- **Asignaciones por fotograma.** Ver M1. En la zanja no pasa: su fantasma va en otro `PlanDrawing` sin marcas.
- **Valores en `data/`.** Guion y hueco, en `data/`, con esquema, obligatorios y tipados. Quedan en código `SilhouetteLiftM`, `MinPieceM` y las prioridades: valores técnicos, comentados. El archivo es de presentación y no entra en el hash.
- **`[PREGUNTA]` 1, guion de 0,5 m y hueco de 0,25 m.** Razonable de cerca. Van en metros del mapa: con más de 0,25 m por píxel el hueco baja de 1 px y la línea parece continua, y se puede trazar hasta 1 m por píxel (`max_layout_m_per_px`). La especificación pide un tamaño mínimo en píxeles para los patrones. Decide el usuario con la captura, también con la vista lejana.
- **`[PREGUNTA]` 2, silueta solo en la clase «Ajustada».** Coherente con la regla 3 y con CA-12b, que da a «No construible» rayado e icono. Consecuencia que debe saber el usuario: un trazo con un quiebro abierto y otra parte no construible no enseña su silueta, porque la marca toma la peor clase.

## Comprobado y correcto
- **Corte.** El ritmo sigue al doblar la esquina y empieza en cada trazo. Un punto repetido no divide por cero y no salen guiones de largo nulo; hay test de cada caso.
- **Malla.** Sin guiones no se abre superficie. El nodo es `TopLevel`, así que no se mueve cuando `DrawMesh` recoloca el plano, y su origen propio conserva la precisión.
- **Plano pendiente.** El material entra en `_opacities` y se atenúa con el resto.
- **Otra forma de hacer guiones.** `QueuedPlanMarks` los hace con una textura repetida. No es duplicación que haya que quitar: allí es una banda con el patrón de `data/`, aquí una línea con medidas propias.
- **TDD.** Test (`fa62893f`) antes que implementación (`45bb6850`), con firmas que compilan. En los datos falla una aserción; en `PlanSilhouetteTests`, los diez por `NotImplementedException`, no por aserción.

## Pendiente del usuario (no es un hallazgo)
- Captura CA-H041-4: quiebros de 90° y 45°, de cerca y de lejos, y con el imán junto a la parte ajustada (M2). Conviene mirar también un cruce con un plano «en cola».
