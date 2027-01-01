---
titulo: Revisión previa de r1271-015h
sistema: produccion
estado: borrador
fecha: 2027-01-01
relacionados:
  - production/stories/obras-hidraulicas/historia-015h-acequia-a-nivel.md
---
# Revisión previa: r1271-015h (obras 015h, acequia a nivel)

> Sesión independiente `r1277-revision-015h`, solo lectura · diff `main...sesion/r1271-015h` (`610304ee7`..`56afc0602`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

> Veredicto tras el repaso del final. La primera revisión (`56afc0602`) dio CON DEFECTOS, con 3 hallazgos abiertos; lo que sigue hasta «Repaso» es su texto.

El cálculo del fondo, el motivo del rechazo y la orden que se envía están bien. Fallan dos casos poco corrientes del botón: un trazo que cruza un hueco y rehacer tras retroceder.

## Filtro
- `comprobar-antes-de-revisar.ps1`, 0 avisos; `comprobar-historia.ps1`, sin problemas; `comprobar-deuda.ps1`, nada. Test antes que implementación, con aserciones que fallan: sí. `git merge-tree` con `main`: sin conflictos.
- Repetidos sobre `56afc0602`: rápidas de Presentation, 3.994 en verde; `DitchPlanEvaluatorTests` y `HydraulicWorks`, 322 en verde.
- No repetidos, los cita la ficha: el resto de rápidas de Simulation, las lentas de `Session` y `SimCli`, y el hash con río (sin cambios). Nada probado en el juego: el botón en pantalla es de la 016.

## Hallazgos
1. **[MEDIO] En un trazo que cruza un hueco, tocar la toma solo quita «a nivel» a una de las dos acequias.**
   - **Dónde**: `src/Simulation/Preview/DitchPlanEvaluator.cs`, `DitchesOf`, borra la toma elegida de las acequias que no tienen la punta alta. Después, `IsLevelByItsEnds` (`DitchDirection.cs:93`) la ve sin tocar y las pone a nivel.
   - **Escenario**: un trazo cruza una zanja y sube por los dos lados. Las dos acequias salen a nivel y el botón, puesto. Se pulsa «toma más honda»: una sigue el terreno y la otra se queda a nivel, con el botón quitado. Si antes se había puesto «a nivel» con el botón, el mismo gesto lo quita en las dos.
   - **Comprobado** con un test de usar y tirar: `[False, True]` sin haber pulsado el botón; `[False, False]` habiéndolo pulsado.
   - **Incumple** la decisión de la ficha: si el jugador ha elegido la toma o la pendiente, manda su elección, y tocarlas con «a nivel» puesto lo quita. Con la pendiente sí funciona, porque vale para las dos.
   - **Arreglo** en `DitchesOf`: si el trazo trae toma elegida y `AtLevel` es nulo, dar `AtLevel = false` a las acequias que pierden la toma. Test antes. No añade archivos.
2. **[MENOR] Rehacer pierde un cambio si se retrocedió hasta el primer punto de un segundo trazo.**
   - **Dónde**: `src/Presentation/Tools/PlanHistory.cs:303-306`. `Leave` guarda las opciones en el primer punto. Al rehacerlo, `WorkOut` (`:324-327`) lo toma como origen, y los `BedChanged` que quedan por rehacer llevan el origen anterior y se ignoran (`:336`).
   - **Escenario**: con una acequia ya terminada, trazar otra, poner «a nivel», quitarlo, deshacer una vez, retroceder los dos puntos y rehacerlo todo. El último paso se rehace sin efecto y la acequia queda a nivel. Por el mismo camino se perdería un cambio de toma o de pendiente hecho tras pulsar el botón (visto en el código, no ejecutado).
   - **Comprobado** con un test de usar y tirar: falla en el segundo trazo; en el primero pasa.
   - **Arreglo**: que lo guardado por el primer punto de un trazo que no empieza el plano dé las opciones sin cambiar `_source`. Test antes.
3. **[MENOR] Comentario atrasado en `PlanHistory.cs:254-256`** (resumen de `PlanBeds`): dice que las opciones solo las ponen el paso que empieza el plano, un corte y un trazo reabierto. Ahora también puede ponerlas el primer punto de cualquier trazo. Corregirlo con el arreglo 2.

## Archivos de producción: 7, ¿era evitable?
- **Los archivos, no.** La elección tiene que viajar por las opciones, el historial, el controlador y el evaluador. `DitchDirection.cs` es donde se fija la toma desde la 015g. `BuildDitchHandler.cs` da la cadena de caras que hace falta para señalar la más honda: son tres llamadas y no cambia lo que la orden acepta.
- **La historia de 7, sí.** Se podía partir en dos: simulación (`DitchPlanEvaluator`, `DitchDirection`, `BuildDitchHandler`) y presentación (las otras 4). La lista de la ficha no contó `DitchDirection.cs`, que nació en la 015g.
- **Norma**: con más de 6 archivos, `CLAUDE.md` pide parar y consultar. La ficha justifica los dos de más, pero no consta la consulta. Partirla ahora no aporta nada: **la principal debe pedir el visto bueno del usuario** antes de integrar.

## Mirado y descartado
- **`Chain` ya no es nulo en algunos rechazos**: el manejador y el evaluador solo lo leen sin hallazgos. `ToldByItsDeepestFace` lo usa con motivos que siempre traen cadena.
- **Cambiar el motivo de la toma por `ditch_too_deep`**: a nivel, la toma nunca puede quedar corta, porque el hondo mínimo (0,2 m) supera la toma mínima (0,05 m).
- **Sentido de la acequia**: «sale puesto» da lo mismo en los dos sentidos, y con las puntas igual de altas no sale.
- **La elección al cortar, terminar, reabrir o vaciar el plano**: no pasa al trazo siguiente y el terminado conserva la suya.
- **Subir la toma y volver a dejarla igual al hondo** hace que «a nivel» salga puesto otra vez. Es coherente con la decisión anterior de que esa toma cuenta como sin tocar.

## Pendiente, no son hallazgos
- Las seis `[PREGUNTA: aplicada la recomendada]` de la ficha, para el usuario.
- Tras los arreglos: el hash con río una vez (el 1 toca `src/Simulation`) y el repaso de lo cambiado.

## Repaso (2027-01-01)
> Sesión `r1280-repaso-015h`, solo lectura · solo lo posterior a la revisión: `f710f0ab3` (tests), `9d17103a6` (arreglo) y `4eaa0ae44` (ficha)

1. **Cerrado.** `DitchesOf` da `AtLevel = false` a las acequias que pierden la toma elegida, salvo que el jugador haya elegido con el botón. La acequia de la punta alta conserva la toma. Lo cubre `Evaluate_AcrossAHole_WithTheIntakeChosen_NoneComesOutLevel`.
2. **Cerrado.** El primer punto de un trazo guarda sus opciones en `_starts` y las devuelve sin pasar a ser el origen, así que los cambios que quedan por rehacer se aplican. Lo cubre `AChangeUndoneBeforeSteppingBack_IsRedoneToo`, con el primer trazo y con el segundo, e incluye el cambio de toma que la revisión no había ejecutado.
3. **Cerrado.** El resumen de `PlanBeds` ya dice lo que hace el primer punto de los demás trazos.

Sin hallazgos nuevos. Leído también, sin ejecutarlo: deshacer tras rehacer, empezar otro trazo después de retroceder, y el trazo sin hueco o con una sola acequia.

- **Pasado sobre `4eaa0ae44`**: rápidas de Presentation, 3.996 en verde; `DitchPlanEvaluatorTests` y `HydraulicWorks`, 323 en verde; `comprobar-historia.ps1`, sin problemas; `git merge-tree` con `main`, sin conflictos. El commit de tests va antes que el arreglo.
- **No repetido, lo cita la ficha**: el fallo inicial de los dos tests, el resto de rápidas de Simulation y el hash con río (sin cambios). Nada probado en el juego.
- **Sigue pendiente del usuario, no son hallazgos**: el visto bueno a los 7 archivos de producción, que hace falta antes de integrar, y las seis `[PREGUNTA]` de la ficha.
