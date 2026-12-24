# Historia 100: Cambiar el ancho o la profundidad solo afecta a lo que se dibuja después (el plano)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743, corregida: la versión anterior cambiaba el trazo en curso entero)

## Decisión tomada (usuario, 2026-12-24)
Pregunta: «Si cambias el ancho o la profundidad a mitad de una zanja, ¿cambia toda la zanja o solo lo que dibujes a partir de ahí?» Respuesta: **«Solo lo nuevo»**. Cambiar la opción con un trazo en curso no toca los puntos ya puestos: ese trazo termina en su último punto y empieza otro desde ahí con los valores nuevos. No es `[PREGUNTA]`.

Parte 2 de 3: aquí, el plano guarda el valor de cada trazo y lo parte; la 099 es el puerto en la simulación y la **100b** lleva esos valores a la consulta, al comando y al dibujo. Hasta la 100b nada cambia en pantalla.

## Cómo se parte el trazo (decidido aquí)
- El trazo en curso tiene **su** ancho y profundidad (`Size`), fijados al poner su segundo punto (su primer tramo). Con un solo punto aún no tiene nada dibujado y no fija nada.
- Cambiar la opción es el paso de hoy (`OptionAdjusted`): no toca el contenido del plano. **El corte ocurre en el clic siguiente**: si el trazo en curso tiene dos o más puntos y su `Size` no es el vigente, ese clic termina el trazo en su último punto (queda entre los terminados con su `Size`) y empieza otro con ese mismo punto y el punto nuevo, con el valor vigente. Es un solo paso de deshacer.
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
- [ ] CA-H100-10 (`TrenchOptionsTests`): `TrenchOptions` da al plano el valor vigente (se registra en su constructor); en el límite no hay paso ni corte (como hoy).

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
- La cota del relleno (089b) y la altura y el material del muro (088d): cuando existan, siguen la misma regla con el mismo `Size` (lo anota quien las haga).
- Reabrir un trazo de terreno (`ToolPlan.Reopen` solo lo usa caminos; conserva `Size` por CA-H100-8).

## Dependencias
No depende de la 099 (`Size` es un tipo de Presentation): puede ir en paralelo con ella. En serie con 089b (`ToolPlan.cs`) y con cualquier historia de caminos que toque `PlanHistory.cs` o `PlanStroke.cs` (comprobarlo al repartir). No toca `TerrainPlanController.cs`, `TrenchSight.cs`, `TrenchMarks.cs` ni `TerrainToolNode.cs`.
Desbloquea: 100b.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación, y hasta la 100b nadie lee `Size`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible llega con la 100b.)
- [ ] /revisar-codigo aprobado.
