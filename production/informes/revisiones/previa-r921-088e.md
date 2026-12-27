# Revisión previa de `sesion/r921-088e` (herramientas 088e)

Fecha: 2026-12-27 · Sesión: r926-previa-r921 · Alcance: `git diff main...sesion/r921-088e` (`bdd008a78`..`f56cffd8d`, 5 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

M1 y m1 están cerrados (ver «Repaso»). Las secciones desde «Filtro sin modelo» son las de la primera pasada.

## Repaso de los arreglos (2026-12-27, sesión r927-repaso-r921)
Alcance: `3514f6f57..863367580` (`1adaa4a47` tests, `a6f83fc00` arreglo, `863367580` ficha), solo lectura y sin compilar.
- Sin modelo: `comprobar-historia.ps1 -Rama` sin problemas; `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` sin hallazgos; `comprobar-deuda.ps1 -Rama` solo TD-479 (CARPETA, sin cambios). Árbol de r921 limpio; `git merge-tree` con `main`, sin conflictos. Fallo inicial y verde final (924 de 924) son los que anota la ficha.
- **M1 · cerrado.** `CanCancel` es `false` mientras se revalida una confirmación (`IsRevalidating`) o hay una orden de `terrain` en cola (`TerrainOrderCancel.cs:37`, `:89-100`). Cubre también el tramo anterior a la cola, que el hallazgo no pedía. Entre revalidar y encolar no queda hueco, y si el plan cambia y la revalidación se descarta, vuelve a `true`. Dos tests, uno con el rechazo de B.
- Entre leer la publicación que aplica B y recogerla en `PollConfirmation`, B ya no está en cola ni recordada. No se puede alcanzar: el botón sigue gris desde la confirmación hasta que `Frame` recuerda B.
- **m1 · cerrado.** `Forget` apunta el último número de cancelación enviado y `Poll` ignora los rechazos de ese número o anteriores (`:44`, `:81`). El test rechaza las dos órdenes en la misma publicación y comprueba el motivo de B. Vale también si «Confirmar» no envía nada, como ya recoge la ficha en sus decisiones.
- TDD: el test va antes que el arreglo, en commits separados. Sin asignaciones nuevas por fotograma. La ficha recoge el criterio nuevo, las evidencias y la decisión.
- Sin hallazgos nuevos. La 088e2 ya tiene el texto único del motivo, que vale también para el caso en cola.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: sin problemas. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: solo TD-479 (CARPETA); su disparador no se cumple.
- Árbol de r921 limpio; `git merge-tree` con `main`, sin conflictos.
- No se ha compilado ni pasado ningún test (lo pide el encargo). Fallo inicial y verde final son los que anota la ficha.

## Hallazgos

### M1 · medio · con un encargo en cola, «cancelar el último» cancela el anterior · CERRADO (`a6f83fc00`)
- `TerrainOrderCancel.cs:31` (`CanCancel`) y `:50` (`Cancel`): solo miran el último encargo **aplicado**. Nada tiene en cuenta que haya otro confirmado y en cola.
- Escenario: la zanja A está aplicada y a medias bajo el agua. El jugador pausa, traza B y la confirma: queda en cola hasta reanudar (regla 8). Pulsa «Cancelar el último encargo» pensando en B. `CanCancel` es `true` por A, así que se cancela A, sin diálogo y sin vuelta atrás, y B se excava al reanudar.
- Incumple la regla 6 de `interfaz/herramientas-de-trazado`: «se puede cancelar el último encargo de la herramienta de terreno, y solo ese». La ficha dice «último confirmado y aceptado», pero no contempla la cola.
- Arreglo: `CanCancel` es `false` mientras quede en la cola una orden de `TerrainPlanController.ToolId`. Si B se rechaza, A vuelve a ser cancelable; si se aplica, lo es B. Retirar B de la cola es otra función (regla 8) y no entra aquí.
- Test antes: aceptar A, confirmar B sin respuesta; `CanCancel` es `false` y `Cancel()` no envía nada; con B rechazada, `CanCancel` vuelve a `true`. Conviene añadirlo al criterio de `CanCancel` de la ficha.

### m1 · menor · el rechazo de una cancelación anterior a la confirmación se muestra después de ella · CERRADO (`a6f83fc00`)
- `TerrainOrderCancel.cs:65-80` (`Poll`) guarda el rechazo con la versión del plano de **ese momento**, aunque el jugador ya haya confirmado otra cosa. `Forget()` solo borra un rechazo ya llegado.
- Escenario: se pide cancelar A en el paso en que A termina y se confirma B antes de la respuesta. Las dos salen juntas de la cola. `PollConfirmation` atiende primero a B y luego fija el rechazo de A con la versión ya cambiada. Si B vuelve rechazada, «No cancelado…» tapa su motivo (`TerrainToolFeed.Status` da preferencia a la cancelación) hasta que cambie el plano.
- Es poco probable, pero incumple «hasta la siguiente confirmación» y oculta el único texto que explica por qué ha vuelto el plano.
- Arreglo: que `Forget()` recuerde el último número de cancelación enviado (`_given`) y `Poll` no muestre rechazos de ese número o anteriores (el número va en `OrderLabel`). Test: cancelar A, confirmar B, rechazar las dos en la misma publicación; el estado es el motivo de B.

## Las tres decisiones propias
1. **Sin reintento tras un rechazo: correcta.** El dueño solo rechaza con `NotCancellable` (`CancelWorkOrderHandler.cs:46-51`): no existe, ha terminado, se está cerrando o está Bloqueado. Los tres primeros no vuelven atrás. Bloqueado sí, pero hoy ningún código de producción pone un encargo en ese estado, y terraformación 025 (CA-65c) lo hace cancelable en la misma historia.
2. **El rechazo tiene preferencia y se quita al pulsar «Confirmar»: correcta**, salvo el caso m1. Quitarlo aunque no se envíe nada es lo que se espera: el estado pasa a hablar de la confirmación.
3. **Textos: correctos.** Dicen lo que ha pasado, sin predecir, y valen también para rellenos y muros. Están en `en` y `es`.

## Lo que deja a la 088e2
- El reparto es bueno: aquí queda toda la lógica y allí el botón y los costes. `Frame` ya devuelve `true` cuando cambia `CanCancel` o el rechazo, y `TerrainToolNode.Frame` reescribe entonces el panel. El rechazo sale por `Status`, que el panel ya pinta: la 088e2 no tiene que tocarlo.
- **Le falta un detalle:** pide el botón gris «con su motivo», pero `CanCancel` es un `bool` y no distingue por qué (no hay encargo, ha terminado, ya se pidió cancelar o, con M1, hay otro en cola). Ya tiene 5 archivos de producción. Recomendado: un solo texto que valga para todos, por ejemplo «No hay ningún encargo de terreno que se pueda cancelar ahora», escrito en la ficha.
- Hasta la 088e2 no cambia nada para el jugador: nadie llama a `Cancel()`. La ficha y la épica ya dicen que H3 no se cierra sin las dos.

## Comprobado y sin hallazgo
- **Encargo recordado.** `Remember` solo se llama con la orden aplicada y su `ResultValue`; un rechazo conserva el anterior. `CheckShape` exige ids mayores que 0, así que 0 vale como «ninguno».
- **Publicación.** `PublishedEarthworks` es inmutable y no usa el pool: guardarla tras soltar la publicación es seguro (`CaptureBuilder` ya lo hace). Un encargo de terreno terminado deja de publicarse y `CanCancel` pasa a `false`.
- **Herramienta cerrada.** Órdenes y rechazos se siguen recogiendo; `CanCancel` y `Cancel` no actúan.
- **Buzón.** El id `terrain_cancel` es propio: `TerrainConfirmation` no recoge las cancelaciones ni al revés. Un fotograma sin nada pendiente no reserva memoria.
- **Cruce.** El modo de validación aplica cada corte en el paso siguiente, así que lo que sigue sin terminar tras dos miradas de 10 pasos está retenido de verdad. Comprueba el solape antes, el estado Cancelado, las celdas libres y la nueva confirmación. Lleva `Slow`.
- **TDD.** `bdd008a78` (tests y firmas) va antes de `38096b975`; el fallo inicial incluye la aserción que pide la ficha.
- **Alcance.** Los 5 archivos previstos; Presentation sin Godot, identificadores en inglés. Solo cambian textos en `data/`: no hacen falta hash ni soak.

## Deuda que queda apuntada
Ninguna de esta rama.

## Para la principal
- `sesion/r921-088e` se puede integrar. La fila de la 088e en la épica se actualiza al integrar.
