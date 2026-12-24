# Historia 100: Cambiar el ancho o la profundidad solo afecta a lo que se dibuja después (el plano)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743, corregida: la versión anterior cambiaba el trazo en curso entero; previa r745: estado intermedio sin la 100b, corte solo lineal, fuente del valor y rehacer tras Esc)

## Decisión tomada (usuario, 2026-12-24)
Pregunta: «Si cambias el ancho o la profundidad a mitad de una zanja, ¿cambia toda la zanja o solo lo que dibujes a partir de ahí?» Respuesta: **«Solo lo nuevo»**. Cambiar la opción con un trazo en curso no toca los puntos ya puestos: ese trazo termina en su último punto y empieza otro desde ahí con los valores nuevos. No es `[PREGUNTA]`.

Parte 2 de 3: aquí, el plano guarda el valor de cada trazo y lo parte; la 099 es el puerto en la simulación y la **100b** lleva esos valores a la consulta, al comando y al dibujo.

**La 100 sola deja el juego en un estado intermedio incorrecto** (previa r745, M3): el corte cambia `Strokes`, y `PlanConfirmation.StrokesSeen` (`PlanConfirmation.cs:167-171`) alimenta ya la consulta, el comando y el dibujo. Con la 100 integrada y la 100b no, P1, P2, ensanchar, P3 da dos partes y dos marcas, las dos con el ancho vigente (también lo ya puesto); en ladera el segundo trazo mide su fondo desde P2 (`TerraformingPlanEvaluator.cs:210`) y se excava otra cosa; en un quiebro se pierde la cuña exterior. Por eso **la 100 y la 100b se integran juntas, o seguidas sin capturas ni partida entre medias**: lo recomendado es encadenarlas en la misma sesión y rama («Cadenas de historias»), y la principal no reparte ni cierra nada visual de terreno entre una y otra.

## Cómo se parte el trazo (decidido aquí)
- El trazo en curso tiene **su** ancho y profundidad (`Size`), fijados al poner su segundo punto (su primer tramo). Con un solo punto aún no tiene nada dibujado y no fija nada.
- Cambiar la opción es el paso de hoy (`OptionAdjusted`): no toca el contenido del plano. **El corte ocurre en el clic siguiente**: si el trazo en curso tiene dos o más puntos y su `Size` no es el vigente, ese clic termina el trazo en su último punto (queda entre los terminados con su `Size`) y empieza otro con ese mismo punto y el punto nuevo, con el valor vigente. Es un solo paso de deshacer.
- **El corte es solo del modo lineal de la zanja** (lo decidido por el usuario: ancho y profundidad). El plano corta solo si la herramienta le da un valor (`Size`); sin valor no corta nunca, tenga el trazo en curso el `Size` que tenga. Un área en curso (089b) nunca se parte: la regla 19 le da una cota única.
- **De dónde sale el valor.** El `ToolPlan` de terreno es uno para todas las subherramientas, así que el valor no puede quedar fijado para siempre por quien se construyó primero: el plano tiene **una sola fuente del valor, sustituible y que puede faltar** (sin fuente, o si la fuente no da valor: sin `Size` y sin corte). En esta historia la única fuente es `TrenchOptions`. La 103, que va después de esta y antes de la 089b y la 088d, sustituye esa fuente por una de `TerrainTool` que solo da valor cuando el plano es de zanja; con un plano de Rellenar o de Muro, ninguno (lo comprueban la 089b y la 088d).
- **El paso guarda su valor.** El paso de punto que fija el `Size` o corta guarda, al crearse, el valor con que se creó; deshacerlo y rehacerlo vuelve a aplicar ese valor, no el vigente en ese momento.
- Por qué en el clic y no al cambiar la opción: así nunca existe un trazo de un solo punto creado por el cambio (ensanchar dos veces, ensanchar y volver, ensanchar y confirmar o salir no dejan nada), y cambiar y deshacer el cambio no parte nada. Lo que el jugador ve es lo mismo: lo ya puesto no cambia y el tramo hasta el cursor va con el valor nuevo.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (Esc deshace el último punto), 6 (pasos y «una opción se aplica a lo que se dibuja desde ese momento») y 9.
**Requisitos**: TR-trazado-008 (lógica de presentación probada sin Godot).
**ADR**: ADR-0016 (aprobado), D2 (trazos del plano).
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `PlanStroke` (`PlanStroke.cs:27-64`) guarda puntos, anclas y tramos; se compara por referencia. `PlanContent` (`:67-113`) lleva el trazo en curso y `Load`/`ClearCurrent`/`CurrentStroke()`.
- `ToolPlan.Place` (`ToolPlan.cs:178-187`) hace un `PointPlaced`; `Adjust` (`:132-144`) un `OptionAdjusted` si el plano tiene contenido.
- `PlanHistory.UndoLastPoint` (`PlanHistory.cs:103-104`) deshace el último `PointPlaced` o `StrokeReopened` aunque haya pasos detrás (Esc, regla 2). `StrokeFinished` (`:40-58`) no guarda un trazo de un solo punto.
- `TrenchOptions` (`TrenchOptions.cs`) guarda un ancho y una profundidad y llama a `ToolPlan.Adjust`.

## Criterios de aceptación
Notación: P1, P2… son clics; 2 m y 4 m, anchos; la profundidad sigue las mismas reglas (un test por cada una donde se indica).
- [ ] CA-H100-1 (`ToolPlanTests`, el corte): P1, P2 con 2 m; ensanchar a 4 m; P3. Queda un trazo terminado (P1, P2) con `Size` de 2 m y el trazo en curso (P2, P3) con `Size` de 4 m. Antes de P3, tras ensanchar: ningún trazo terminado y el trazo en curso sigue siendo (P1, P2) con 2 m. Lo mismo ahondando. Test antes que el cambio (firmas que compilen primero; aserción que falla: hay un trazo terminado con 2 m).
- [ ] CA-H100-2 (sin corte): con el mismo valor, P3 se añade al trazo en curso (ningún trazo terminado). Ensanchar a 4 m y estrechar a 2 m antes de P3: tampoco hay corte, y quedan los dos pasos de opción.
- [ ] CA-H100-3 (un solo punto): P1 con 2 m; ensanchar a 4 m; P2. Queda un trazo en curso (P1, P2) con 4 m y ningún trazo terminado. Ninguna secuencia de cambios de opción, sola o seguida de `FinishStroke`, añade un trazo de menos de dos puntos a `Strokes`.
- [ ] CA-H100-4 (terminar): `FinishStroke` deja el trazo con el `Size` que tenía en curso, no con el vigente: P1, P2 con 2 m; ensanchar; terminar → el trazo terminado tiene 2 m. Ensanchar o ahondar después no cambia el `Size` de ningún trazo terminado.
- [ ] CA-H100-5 (deshacer, regla 6): tras CA-H100-1 hay cuatro pasos (P1, P2, opción, P3). Deshacer una vez: ningún trazo terminado, en curso (P1, P2) con 2 m, opción en 4 m. Otra: opción en 2 m. Rehacer dos veces: el estado de CA-H100-1, con los mismos puntos y valores. Un paso nuevo tras deshacer borra lo rehacible, como hoy.
- [ ] CA-H100-6 (Esc, regla 2): tras CA-H100-1, `TryStepBack(true)` deshace el corte entero: vuelve (P1, P2) con 2 m en curso, sin trazos terminados y con la opción en 4 m; otro Esc quita P2. Con un plano devuelto (`Return`) después de P3, Esc sigue deshaciendo el corte y no toca los trazos devueltos.
- [ ] CA-H100-7 (deshacer «terminar trazo»): el trazo vuelve a estar en curso con su `Size`, no con el vigente; si la opción es otra, el clic siguiente corta como en CA-H100-1. Rehacer lo devuelve terminado con su valor.
- [ ] CA-H100-8: `PlanStroke.Reversed()` conserva `Size`. `ToolPlan.Return` devuelve los trazos con el `Size` que traen.
- [ ] CA-H100-9 (caminos): un `ToolPlan` al que ninguna herramienta da valores no corta nunca y sus trazos llevan `Size` nulo; `ToolPlanTests`, `PlanArcsAndAnchorsTests` y los de `Reopen` siguen en verde sin tocar aserciones. `PlaceArc` no cambia.
- [ ] CA-H100-10 (`TrenchOptionsTests`): `TrenchOptions` da al plano el valor vigente (se registra como fuente en su constructor); en el límite no hay paso ni corte (como hoy).
- [ ] CA-H100-11 (rehacer tras Esc; el paso guarda su valor): tras CA-H100-6 completo (Esc, Esc: queda P1 en curso, la opción en 4 m y, por delante de lo rehacible, P2 y el corte), (a) rehacer, rehacer devuelve el estado de CA-H100-1: (P1, P2) terminado con **2 m**, no con el vigente, y (P2, P3) en curso con 4 m; (b) en vez de rehacer, un P2 nuevo: el trazo en curso (P1, P2) nace con 4 m, sin trazos terminados, y lo rehacible se borra. Dos tests.
- [ ] CA-H100-12 (la fuente se puede quitar): con (P1, P2) en curso a 2 m, se quita la fuente del plano y se pone P3: no hay corte, P3 se añade al trazo en curso y este conserva sus 2 m. Al volver a poner la fuente con 4 m, el clic siguiente corta como en CA-H100-1.

## Archivos
Producción: 4 (≤ 5), contados contra `9c472de5`.
- src/Presentation/Tools/PlanStroke.cs (`Size` opcional en `PlanStroke`, que conserva `Reversed`; el del trazo en curso en `PlanContent`: `Load`, `ClearCurrent`, `CurrentStroke`)
- src/Presentation/Tools/PlanHistory.cs (el paso de punto que fija el valor o corta, con su vuelta atrás; `UndoLastPoint` lo reconoce)
- src/Presentation/Tools/ToolPlan.cs (`Place` decide entre añadir y cortar con el valor que le da la herramienta)
- src/Presentation/Tools/TrenchOptions.cs (da el valor vigente al plano; sin tocar `ValleyView.cs`)
Si hiciera falta `ValleyView.cs` o `TerrainPlanController.cs`: parar y consultar (el controlador es de la 100b).
Tests: `ToolPlanTests.cs`, `TrenchOptionsTests.cs` (y `PlanHistory`, si tiene los suyos).

## Fuera de alcance
- Que la consulta, el comando, el plano devuelto, la región y el dibujo usen el valor de cada trazo: **100b**.
- Seleccionar un trazo de terreno y cambiarle el ancho o la profundidad (regla 15): sin historia aún; lo propone la principal en la épica.
- La cota del relleno (089b): **no sigue esta regla**. Un área tiene una cota única (regla 19) y CA-58 la ajusta con vértices ya puestos; cortar en el clic siguiente dejaría un «polígono» de dos puntos, que la 089b descarta por área mínima, y otro que empieza a mitad. Con Rellenar activa el plano no tiene fuente de valor y no corta. `[PREGUNTA: la decisión del usuario del 2026-12-24 es sobre el ancho y la profundidad de la zanja; aplicada la recomendada: cambiar la cota con un área en curso cambia la cota de esa área entera, como ya dice CA-58, y no la de las áreas ya terminadas]`
- La altura y el material del muro (088d): `[PREGUNTA: no decidido por el usuario; aplicada la recomendada: nada en esta historia; la 088d, que va siempre después de esta y de la 100b, lo recoge en su criterio «Sin corte»: un plano de Muro no tiene valor de `Size` y no corta]`.
- Reabrir un trazo de terreno (`ToolPlan.Reopen` solo lo usa caminos; conserva `Size` por CA-H100-8).

## Dependencias
No depende de la 099 (`Size` es un tipo de Presentation): puede ir en paralelo con ella. En serie con 089b (`ToolPlan.cs`) y con cualquier historia de caminos que toque `PlanHistory.cs` o `PlanStroke.cs` (comprobarlo al repartir). No toca `TerrainPlanController.cs`, `TrenchSight.cs`, `TrenchMarks.cs` ni `TerrainToolNode.cs`.
Desbloquea: 100b, que se integra junto a esta o justo después (ver arriba). **Orden cerrado (previa r745, m5): la 100 y la 100b van antes que la 103, la 088d y la 089b**; no hay orden inverso: esta historia registra `TrenchOptions` como única fuente y no conoce Muro ni Rellenar.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Hash y soak: nada (solo presentación; el soak no dibuja planos). El comando que envía el jugador sí cambia con la 100 sola (dos trazos donde había uno, con el ancho vigente en ambos): es el estado intermedio de arriba, que la 100b corrige.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Cambia lo visible, pero en un estado intermedio que no se captura: la captura es la de la 100b, con las dos integradas. Esta historia no pasa a `Hecha` antes que la 100b.)
- [ ] /revisar-codigo aprobado.
