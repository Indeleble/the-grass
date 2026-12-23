# Previa de `sesion/r720-terreno-088b` (r730, solo lectura)

Diff `main...sesion/r720-terreno-088b` (`03df413e..44eaf822`): historia 088b, 3 archivos de producción nuevos, 4 de test nuevos, `ArchitectureTests.cs`, un enlace en el `.csproj` de tests y la ficha. Filtro: `comprobar-premisas.ps1` sobre `src/Presentation` y `src/Simulation` de la rama, sin hallazgos (sus reglas solo miran `Simulation` y `ModApi`); `comprobar-historia.ps1 -Rama`, sin problemas. No he ejecutado `dotnet`: los resultados de tests son los que declara la sesión y los dos hallazgos salen de leer el código.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Repaso de los arreglos (`32aa839d..e3888dce`, 2026-12-23)
Leído solo lo cambiado, sin ejecutar `dotnet`: la batería en verde es la que declara la sesión. El commit `test(...)` va antes que el `fix(...)`, con los dos fallos por aserción anotados en la ficha. La fusión de prueba con `main` no da conflictos.
- **Hallazgo 1, corregido.** La caja se amplía con medio ancho, `MaxBatterWidthM` y una celda. `Batters.Reach` lee como mucho unos 53 m por eje desde el centro de la celda del borde; la caja da 52 m más medio ancho y el margen de un trozo absorbe la diferencia. El test falla sin el arreglo: el trozo 7 está más allá del margen.
- **Hallazgo 2, corregido.** `Frame` recoge la confirmación antes de `RefreshRegion()`. La segunda recogida, dentro de `_controller.Frame()`, no puede devolver otro plano: las órdenes solo se leen al tomar una publicación. Con la herramienta cerrada se sigue recogiendo.
- **Menor nuevo, descartado:** `TerrainPlanControllerTests.cs:29`, el comentario «A polyline needs two points…» ha quedado encima del test nuevo y no de `AStrokeOfOnePoint_IsNotEvaluated`. Es solo un comentario de un test, sin efecto; se recoloca en la próxima historia que toque el archivo.
- **`[PREGUNTA]` del ancho y la profundidad:** del usuario, no es un hallazgo.
- **Para la 088c:** `Game` debe pasar el `MaxBatterWidthM` de los datos; con 0 volvería el hallazgo 1 sin que falle ningún test. Conviene que sea un criterio de esa historia.

## Hallazgos (primera pasada, ambos corregidos)
1. **Medio** — `src/Presentation/Tools/TerrainPlanController.cs:210-231` (y el comentario de `:136-137`, «the margin around them, which holds the batters»): la región declarada no contiene los taludes largos.
   - **Causa:** la caja se amplía con medio ancho de la banda y el resto se confía al margen, que es de 1 trozo (`terraforming.jsonc:37`): 16 celdas × 2 m = 32 m. Un talud puede medir hasta `max_batter_width_m` = 50 m (`terraforming.jsonc:30`). `Batters.Reach` lee el terreno celda a celda hasta pasar de ese tope (`Batters.cs:70`, `:135`), y una celda de un trozo no capturado lanza `InvalidOperationException` (`WorldCapture.cs`, `Chunk`), que `PreviewQuery` convierte en consulta fallida.
   - **Escenario:** una zanja en una ladera tan empinada como el talud de su sustrato o más (25-40° en los que no son roca), con el borde de arriba a menos de unos 18 m del límite de su trozo. El talud no aterriza y la lectura sale de la región. El jugador ve «no se ha podido comprobar el plano» en vez de la parte en rojo con «el talud no aterriza». Lo mismo con un talud válido de entre 32 y 50 m: ese plano se podría construir y no se puede confirmar. Repetir no lo arregla, porque la región no cambia.
   - **Por qué no lo ven los tests:** el arnés usa `FakeTerraformingReader` y terreno llano; ninguno evalúa taludes sobre una captura.
   - **Criterio:** «declara la región de la banda de la zanja (con sus taludes…)». La ficha propone el margen de los datos como medio, pero con los valores actuales no basta.
   - **Corregir:** ampliar la caja también con el alcance del talud, recibido de los datos (`MaxBatterWidthM`, por ejemplo en `TerrainToolWorld`) más una celda, porque la celda se lee antes de comprobar la distancia. Test antes: con ese alcance, un trazo a menos de 18 m del límite declara también el segundo trozo. Subir `tool_region_margin_chunks` a 2 también lo cubre, pero cambia el contenido canónico y agranda la región de caminos.

2. **Menor** — `src/Presentation/Tools/TerrainToolFeed.cs:105-110` con `TerrainPlanController.cs:96-107`: el fotograma en que vuelve un plano rechazado consulta con la región vieja.
   - **Causa:** `Frame` declara la región y después `PollConfirmation` devuelve el plano, que cambia de versión. `RegionArrived()` compara todavía la región anterior, vacía si la herramienta estaba sin plano, y da verdadero. `Ask` monta la captura con trozos que la réplica ya ha olvidado y la consulta falla.
   - **Escenario:** confirmar en pausa y reanudar; el dueño rechaza la orden. Con la herramienta abierta, el resumen dice «no se ha podido comprobar el plano» junto al motivo del rechazo hasta que llega la publicación con la región. Si el jugador confirma en ese intervalo, no se envía nada. Se corrige solo, pero contradice el comentario de `:94-95`.
   - **Corregir:** recoger la confirmación antes de `RefreshRegion()` en `TerrainToolFeed.Frame`. Test antes: enviar, un fotograma y una publicación con la región vacía, rechazo; en el fotograma siguiente `IsCalculating` es verdadero y no hay resumen fallido.

## Desviaciones de la ficha
- **Textos de un encargo devuelto (`TerrainRejectionTexts` en vez de `StatusOf`): correcta.** Los códigos 1 y 2 de terraformación son también los de caminos (`BuildRoadRejections`), así que `StatusOf` daría un motivo falso. Retirado, `ResultChanged` y los códigos desconocidos siguen por `StatusOf`. El código 11 (`wall_too_low`, ya en `main`) queda cubierto por `IdOf` al integrar.
- **Trazo de un punto sin evaluar: correcta.** Sus trozos sí se declaran.
- **AvPág sube el fondo y la profundidad mínima es un paso: correcta.** Lo primero ya venía en la ficha; lo segundo cumple «no la deja en 0 ni negativa».
- **El plano devuelto toma el ancho y la profundidad actuales: aceptable, a decidir por el usuario.** El plano solo tiene un ancho y una profundidad, y la vista previa enseña el resultado antes de confirmar.
- **Parte duplicada de `PlanConfirmation`: descartada como hallazgo.** La ficha permite sacarla en otra historia y el archivo no estaba reclamado.
- **`WorkOrderRejections` en la lista de arquitectura** (la ficha la dejaba a la 088b3): hace falta aquí por los textos; solo son valores.

## Comprobado y correcto
- **Confirmación:** termina el trazo en curso, revalida sobre una captura nueva y arma el comando con los mismos lectores que la revalidación. Un cambio de plano, ancho o profundidad entre medias la anula por versión. No envía si cambia la clase, un código o el coste (huella); sí si solo cambia un número.
- **Dos feeds sobre una `CaptureBuilder`:** cada publicación se aplica una vez. `OrderTracker` compartido: la segunda lectura no encuentra la orden y no hace nada. El arreglo de `SetInterest` es correcto y tiene su test.
- **Hilos:** el evaluador no guarda estado y cada consulta recibe su propia captura.
- **Opciones:** pasos, topes y deshacer como piden CA-58 y CA-59b; en el tope no hay `Adjust`. Límites desde `data/`, sin valores de diseño en el código.
- **TDD:** los dos commits `test(...)` van antes que `feat(...)`, y este solo toca `src/`.
- **Encaje con `main`:** la fusión de prueba (`git merge-tree`) no da conflictos.

## Para la principal (no son hallazgos de la rama)
- **Caminos:** `RoadToolFeed.Frame` y `RoadPlanController.Frame` tienen el mismo orden que el hallazgo 2. Conviene revisar también si sus taludes pueden salir de la región. Es anterior a esta rama; apuntarlo en `hallazgos-abiertos.md`.
- **Regla 6 de la especificación:** «una opción se aplica a lo que se dibuja desde ese momento». La ficha y `TerraformingPlan` dan un solo ancho y profundidad a todo el plano, así que cambiarlos afecta a los trazos ya dibujados. Decisión del usuario, junto con la del plano devuelto.
- **Región por caja:** la ficha la pide así; una zanja larga en diagonal declara todos los trozos de su caja (500 × 500 m: unos 324 con el margen, y más con el alcance del talud). Medirlo en la 088c.
- **Refactor de `TerrainConfirmation` y `PlanConfirmation`:** necesita historia propia.
