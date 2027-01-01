# Historia 016g: Jugar las acequias en el valle y medir su coste

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); obras hidráulicas, regla 3; extensión de trazado, reglas 29 y 32
> **Estado**: Bloqueada (015e, 015g, 015h, 015i, 016b a 016f y 017i)
> **Capa**: Presentación
> **Tipo**: Visual (comprobación jugada; sin código de producción)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada al partir la 016)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). Junta lo que solo se puede juzgar jugando, con la herramienta completa y el agua a la vista.
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), regla 3 y casos 20 a 24; `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 29 y 32.
**Pruebas**: CA-71, CE-103 y CE-104 en el juego.
**Requisitos**: TR-agua-015 y TR-trazado-009.
**ADR**: ADR-0020 (aprobado), «Criterios de validación» 1.
**Ensamblados**: ninguno.

## Criterios de aceptación
Todos con el MCP, valle con semilla 1, y con una captura cada uno para el usuario.
- [ ] **Del río a un campo más alto**: dibujada desde el río o desde el campo, sale a nivel y el agua llega al campo. Al trazarla con «A nivel» quitado, el campo queda seco, sin aviso.
- [ ] **Continuar una acequia construida** por cualquiera de sus dos puntas: el agua pasa por la unión en los dos sentidos.
- [ ] **Tomar del río**: con el fondo por encima del agua no entra; por debajo, sí, y llega al final con el fondo plano. Con el fondo por encima y una presa que suba el agua, también. Ningún aviso dice si va a entrar. Los hondos (la 016 decía 0,3 y 0,5 m) se fijan con el nivel del río que haya entonces: la sesión r1219 lo está cambiando.
- [ ] **Desaguar**: una acequia que acaba en una ladera con la celda siguiente más baja que su fondo derrama el agua sin llenarse; tras rellenar esa celda, deja de hacerlo. Ni el plano ni el panel lo avisan (046).
- [ ] **Cruce de una rambla o zanja poco profunda** (041): donde la orilla de abajo no queda más alta que el fondo, la acequia pasa por dentro sin cortarse (9 % de los cruces de rambla y 1,3 % de los del río). El usuario decidió el 2026-12-31 dejarlo así y revisarlo aquí; si no lo acepta, historia de arreglo.
- [ ] **Coste del agua en el valle real** (revisión de la 012): con 0 y con 200 acequias, el sobrecoste del agua en la GPU no pasa del 5 % (los topes de la 012 y de ADR-0020). La máquina, en reposo; se anota cuál. La 012 midió terreno irregular; con terreno liso salió +76 %.
- [ ] **Texto junto al cursor** (previa r1287): cerca del panel o del borde derecho se lee entero; hoy queda tapado o cortado. Si sigue así, historia de arreglo. Con él, las capturas de los botones (016d) y del fantasma (016c).

## Preguntas para el usuario, con su captura
- `[PREGUNTA]` (de la 015f) **Cambiar el ancho dentro de una zanja y salir.** El trozo de dentro se conserva y se lleva la toma elegida; la acequia que sale toma a su hondo. El botón de la toma enseña ese valor nuevo. Recomendada: dejarlo así si al jugarlo se entiende; si no, historia de arreglo.
- `[PREGUNTA: aplicada la recomendada]` (de la 015i) Una acequia que continúa a otra del mismo plano, sin construir: se mira si el resultado sorprende según se confirme antes o después.
- `[PREGUNTA]` (de la 015e) Reabrir una acequia cortada y doblarla a menos de 45° sobre sí misma la separa de la que nació del corte, sin aviso. ¿Se acepta? Si no, historia de arreglo.

## Archivos
Producción: 0 (≤ 5). Si algo falla, no se arregla aquí: historia propia con sus archivos contados.
Las 200 acequias de la medida se ponen con órdenes desde el MCP, sin código en `src/`.

## Fuera de alcance
- Cómo se ve la acequia de cerca y de lejos (017f, 017i y 017j).

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 015e, 015g, 015h, 015i, 016b, 016c, 016d, 016e, 016f y 017i (sin ella no se ve el agua).
- Conviene después de integrar r1219 (caudal del río).

## Evidencias
**Tipo**: Visual · **Exigido**: una captura por criterio, revisada por el usuario, y la tabla de la medida.
**Fallo inicial**: N/A (Visual, sin código).
**Verde final**: N/A (Visual, sin código).
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (N/A: sin código.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado. (N/A: sin código.)
