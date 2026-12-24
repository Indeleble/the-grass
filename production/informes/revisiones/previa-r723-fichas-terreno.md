# Previa de `sesion/r723-fichas-terreno` (r724, solo lectura)

Diff `main...sesion/r723-fichas-terreno` (`8797cbb5`): 5 fichas de herramientas-de-trazado (088b2, 088c, 088e, 089a y 089b). Sin código. Contrastado con `052469a5`. Sin `dotnet`, Godot ni SimCli: no se ha ejecutado ninguna prueba.

Veredicto: APROBADA
Hallazgos abiertos: 0

## Repaso de los arreglos (`8797cbb5..adc3f750`, 5 fichas)
Sin ejecutar pruebas: solo lectura, contra las fichas, la especificación y el código.
1. **Cerrado.** La 088e está `Bloqueada`, cita las reglas 6 y 8 y plantea la `[PREGUNTA]` sin aplicar nada. Explica las dos salidas y que el «sí» exige cambiar antes la especificación. La respuesta es del usuario: no cuenta como hallazgo.
2. **Cerrado.** Al perder el turno, `RoadToolSession` escribe una vez el estado que da `ActivePanelSource`. En la 088c, el terreno escribe al recibir el turno y después de esa despedida, así que no se pisan. La 088b2 sigue en 2 archivos.
3. **Cerrado.** La 088e muestra lo excavado por sustrato; el evaluador ya da un coste por cada uno y la piedra aparte (`TerraformingPlanEvaluator.cs:20-26`). La cifra única del relleno (089a) está marcada y se apoya en la regla 8 de terraformación.
4. **Cerrado.** La 088c cita el hallazgo 17 y lo acepta en H3 con `[PREGUNTA]`. Con el diálogo abierto tampoco cambian la profundidad ni el ancho, y va en serie con la 018b-2c.
5. **Cerrado.** La 089b dice que la 088c no paga TD-534 y evita el borde del mapa en la captura.
6. **Cerrado.** La `[PREGUNTA]` avisa de que el clic sin mensaje se aparta de la especificación. AvPág y RePág no hacen nada con una zanja pendiente, con test.

## Hallazgos de la primera pasada (todos cerrados)
1. **Serio** — `historia-088e…md`, criterios de `CanCancel`, `Cancel()` y cableado: la ficha contradice la especificación aprobada y no lo dice. `herramientas-de-trazado/especificacion.md:198`: «En el modo de validación no hay cancelación de lo confirmado»; lo repiten `:82`, `:207`, `:210` y `:544`. H3 se juega en ese modo (`SessionTerraforming.cs:158`, `ValidationModeExecutor`). Además, fuera de él la regla 6 solo deja cancelar desde la herramienta lo que no ha empezado, con diálogo, y pide que el botón diga qué cancela.
   Escenario: la sesión implementa la 088e tal cual y el código incumple un documento aprobado. Las `[PREGUNTA]` hablan del nombre, del diálogo y de la ficha del encargo, pero el usuario no llega a saber que cambia la regla. El defecto venía de `main`, pero esta rama repasa la ficha y la mantiene `Lista`.
   Corregir: citar las reglas 6 y 8, marcar la contradicción como `[PREGUNTA]` y sacar la ficha de `Lista` hasta que el usuario decida. Si acepta cancelar en H3, la especificación se cambia por `/propagate-design-change`.
2. **Medio** — `historia-088b2…md`, «Cableado» y «Archivos»: la 088b2 pasa a poder hacerse ya, pero entre ella y la 088c nadie escribe el panel de terreno. Hoy, al pasar de caminos a terreno, `RoadToolFeed.Frame` detecta el cambio y `RoadToolSession` escribe un estado vacío (`RoadToolSession.cs:30-46`). Con la ficha, deja de escribir si no es la activa.
   Escenario: plano de caminos con 2 problemas, clic en Terreno. El panel conserva los problemas, el coste y «Descartar» activo de caminos, y el diálogo no descarta nada. Incumple su propio tercer criterio.
   Corregir: al perder el turno, `RoadToolSession` escribe una vez el estado que da `ActivePanelSource` (vacío mientras no haya fuente de terreno). Sigue en 2 archivos.
3. **Medio** — `historia-088e…md`, «Costes legibles», e `historia-089a…md`, CA-18: la regla 5 pide «el balance de tierra por sustrato y la piedra producida». La 088e suma todos los `terraforming_cut:*` en una línea, y la 089a da la tierra necesaria sin sustrato (antes decía «por sustrato»). Es una decisión de diseño sin marcar: la `[PREGUNTA]` de la 088e solo cubre en qué historia entran los textos.
   Escenario: se excava arena y arcilla, y el resumen dice solo «tierra: 40 m³».
   Corregir: mostrar el corte por sustrato o marcar las dos simplificaciones. En el relleno hay motivo: `SegmentVolumes.Fill` no lleva sustrato.
4. **Menor** — `historia-088c…md`, faltan dos cosas:
   - El hallazgo 17 de r322 (`hallazgos-abiertos.md`): el trazo de terreno usa la separación de nodos de los caminos (`ValleyView.cs:218-219`), con destino «primera historia que haga funcionar el terreno», que es esta. La ficha no lo cita. Escenario: un clic a menos de esa distancia se ignora por una regla de caminos. Decir si se acepta en H3 o quién lo arregla.
   - Con el diálogo de descartar abierto solo se bloquea Intro. AvPág y RePág cambiarían la profundidad con el diálogo delante (`camara-y-controles`, regla 15). Extender el criterio a esas teclas y poner la ficha en serie con la 018b-2c, que también toca `ValleyView.cs`.
5. **Menor** — `historia-089b…md`, «Deuda»: dice que TD-534 «debería estar pagada antes por la 088c», y la 088c dice que no la paga y que necesita historia propia. Escenario: se da por pagada y el faldón queda viejo al rellenar en el borde. Citar la historia propia, por crear.
6. **Menor** — `historia-089b…md`, criterio de «una sola acción»:
   - El clic ignorado «no lleva mensaje», pero la especificación (`:513`) pide un mensaje breve cuando un clic se rechaza. La `[PREGUNTA]` no avisa de que se aparta de ella.
   - No dice qué hacen AvPág y RePág en Rellenar con una zanja pendiente. Un `Adjust` de la cota entraría como paso en el historial de la zanja.

## Comprobado y correcto
- **088b2**: los botones no actúan con caminos cerrado (`RoadToolFeed.cs:113-145`), y `ToolPanelState` vive en `Game`. No necesita la 088b para compilar.
- **088c**: `RoadPlanning` no da el evaluador (`SessionRoads.cs:20-21`, `:73-80`) y solo se construye ahí. Los 5 archivos están bien contados y las líneas citadas de `ValleyView.cs` coinciden. `TerraformingPlanEvaluator` ya está en la lista de `ArchitectureTests.cs`. Las teclas de la 088a existen en `controls.jsonc` y Ctrl+rueda no hace zoom. `comprobar-deuda.ps1` da TD-534 como única EXACTA; su disparador se cumple.
- **088e, premisas de código**: el resultado de confirmar es el id, `TakeSettled` entrega una sola vez, solo se cancela sin empezar o empezado, y el talud de cierre mojado se abandona. La publicación no da el estado. Los 5 archivos están bien contados.
- **089a**: 1 archivo. Hoy todo lo que no es zanja lanza `NotSupportedException`, y `ShapeCells` lanza con menos de 3 vértices, así que el criterio del contorno degenerado hace falta.
- **089b**: 5 archivos bien contados. `StrokeFinished` conserva cualquier trazo de 2 puntos o más, así que descartar un área pequeña exige tocar `ToolPlan.cs`. `min_area_m2` y `height_step_m` existen en `data/`.

## Para la principal (no son defectos de la rama)
- Preguntar al usuario si se puede cancelar en H3 (088e). Si dice que sí, antes va `/propagate-design-change`.
- Escribir tres historias que las fichas dejan «por crear»: TD-534 (y sacarla de «Espera»), la separación de puntos propia del terreno (hallazgo 17 de r322, sigue abierto) y el mensaje del clic ignorado (089b).
- Al integrar: filas 088b2, 088c, 088e y 089b de la épica.
- Aviso a la 088b, confirmado: `FakeTerraformingReader` está en `Simulation.Tests` y `Presentation.Tests` no lo enlaza.
