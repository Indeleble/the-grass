# Propuesta de cambio en pilares: avisos del estado y marcas de trabajo

Documento afectado: `docs/00-vision/pilares.md` (**aprobado**; se aplica en modo admin con el OK del usuario).
Origen: decisiones del usuario del 2026-11-25, al rechazar los avisos predictivos de las pasarelas y la marca persistente de zanja.
Estado de la propuesta: aplicada en modo admin el 2026-11-26. Pilar 5: la marca del sitio del árbol muerto es un elemento del mundo (el árbol muerto o su tocón), no una marca de interfaz (decisión del usuario, 2026-11-26).

## Qué cambia
Dos criterios nuevos dentro del **principio transversal «El estado del mundo se ve en el mundo»**. No es un sexto pilar: protege a los pilares 1 y 2 y precisa el principio transversal.

## Texto propuesto

### 1. Sección «Principio transversal», lista «Qué significa»: añadir al final

> - **Se avisa del estado, no de la predicción** (decisión del usuario, 2026-11-25). Un aviso dice lo que ya pasa (un tramo cortado, un paso intransitable, colonos atrapados), nunca lo que podría pasar (una crecida, un dique, el margen de una pasarela). El jugador descubre cuánto crece un río cuando lo ve, y el mundo puede sorprenderle. Puede haber excepciones: un agente puede plantearlas como pregunta, y las decide el usuario.
> - **Las marcas de trabajo son de la obra, no del mundo** (decisión del usuario, 2026-11-25). Se ven mientras se usa una herramienta o mientras una obra está en ejecución, como referencia visual. Sin obra, lo que queda es el terreno con sus capas, tal como lo dejó el trabajo: no hay marcas persistentes de «aquí se excavó» ni de «aquí se terraformó».

> - **El agua no es una entidad** (decisión del usuario, 2026-11-25). Una charca, un río o un lago son lo que la simulación del agua hace sobre el terreno, no objetos del juego con nombre o avisos propios. El jugador lee el estado de la orografía y del agua y decide en consecuencia.
> - **El juego valida la física, no el estado del agua** (decisión del usuario, 2026-11-25). Lo que la orografía permite se puede planificar; si el agua impide trabajar, los colonos no pueden construir, y eso es una consecuencia de la simulación, no un bloqueo del juego.

### 2. Sección «Principio transversal», «Prueba de diseño»: añadir al final

> Entre avisar de lo que podría pasar y dejar que el mundo lo muestre cuando pasa, elegimos lo segundo. Entre bloquear un plan por el estado del agua y dejar que la simulación decida si se puede ejecutar, elegimos lo segundo.

### 3. Sección «Principio transversal», «Cumple»: añadir

> - Una primavera, el río baja crecido y corta un vado sin aviso previo; el aviso llega cuando el vado ya está cortado.
> - Una ladera aterrazada se lee por sus escalones y sus muros, no por una marca que diga dónde hubo obra.

### 4. Sección «Principio transversal», «No cumple»: añadir

> - Un aviso «esta pasarela se inundará en crecidas ordinarias» al trazarla.
> - Una marca permanente sobre las celdas de una zanja ya terminada.

## Puntos a comprobar al aplicarla
- **Pilar 5:** dice que, si el árbol de un difunto muere, «el lugar queda marcado y se puede replantar» (D36). Si esa marca es un elemento del mundo (el tocón, el sitio), no choca; si es una marca de interfaz permanente, sería una excepción que el usuario debería confirmar.
- **Especificaciones en borrador:** caminos, terraformación, herramientas de trazado y generación se están alineando con estos dos criterios (sesiones del 2026-11-25). Hidrología conserva el nivel de crecida ordinaria para garantías de generación, no para avisos.
- **`descripcion-del-juego.md`:** es del usuario; si quiere recoger el criterio allí, lo hace él.
