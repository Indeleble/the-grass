---
titulo: Revisión previa de r1221-015d
sistema: produccion
estado: borrador
fecha: 2026-12-31
relacionados:
  - production/stories/obras-hidraulicas/historia-015d-opciones-de-la-acequia-por-trazo.md
---
# Revisión independiente (r1223), `main...sesion/r1221-015d` hasta `3509db2bb`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (2026-12-31), hallazgo 5: leído `48f86a7a0` (presentación, 10 líneas): `CutsStroke` cubre `StrokeCut` y `TwoArcsPlaced`; la sesión probó todas las secuencias de hasta 7 acciones. Cerrado.

Primera ronda, hasta `3509db2bb`: con defectos, 4 hallazgos. Segunda, hasta `65d09ce58`: los 4 cerrados y uno nuevo (ver «Repaso»).

## Filtro sin modelo
- `comprobar-antes-de-revisar.ps1 -SinCompilar`: premisas, deuda, ficha y documentos sin hallazgos. Un aviso, código posterior a la ficha: es `3509db2bb`, que solo quita un `using` de un test; sin efecto. Los `using` sin uso no se han comprobado aquí (esa parte escribe `.editorconfig` en el worktree ajeno).
- Pruebas en su worktree: Presentation `Tools` rápidas, 1637 en verde; Simulation Release `~Ditch`, 561 en verde.
- No repetido: rápidas de la solución y hash con río (la ficha anota `53c88b320adbd892`, igual que la referencia).

## Hallazgos
Los tres primeros se han reproducido sobre los ensamblados compilados de la rama, con los valores de `DitchOptionsTests`.

1. **Medio. Retroceder tras un corte pierde la toma del primer trazo.** `src/Presentation/Tools/DitchOptions.cs:115` (`FollowingTheDepth`) y `:141`.
   - `TryStepBack` (Esc, `PlanHistory.UndoLastPoint`) saca el corte de debajo de un cambio de toma posterior, y cada paso repone el valor que guardó, no el que toca.
   - Escenario: toma a 0,45; puntos 0 y 10; ensanchar; punto 20 (corta); bajar la toma (0,55); Esc: vuelve el primer trazo con 0,45. Deshacer: su toma pasa a «igual al hondo» (0,50), sin que el jugador la tocara. Rehacer dos veces: la segunda acequia queda a 0,50 y no a 0,55.
   - Arreglo: que el valor en vigor se deduzca de los pasos hechos, como `PlanLevels`, o que el corte no toque la opción por captura. Test antes, con `TryStepBack`; `FillOptionsCombinationsTests` ya prueba esas combinaciones para el nivel y sirve de modelo.

2. **Medio. Reabrir un trazo terminado le cambia la toma y la pendiente.** `src/Presentation/Tools/ToolPlan.cs:288` (`Current`) y `src/Presentation/Tools/PlanStroke.cs:275` (`Load`).
   - `Load` recupera el tamaño del trazo, pero no su `Bed`, y `Current` le pone la opción en vigor. Contradice «los trazos terminados no cambian», marcado como hecho.
   - Escenario: trazo terminado con toma 0,45 y pendiente 0,001; se eligen 0,40 y 0,002 para el siguiente; `Reopen` y `FinishStroke` sin añadir nada: queda con 0,40 y 0,002. En las áreas no pasa: `StrokeReopened` lleva `OwnLevel`.
   - Hoy no se ve en el juego (falta la 015), pero `RoadToolInput.TryContinue` llama a `Reopen` y es la entrada que la 015 reutiliza.
   - Arreglo: al reabrir, poner en vigor la toma y la pendiente del trazo dentro del mismo paso, y reponerlas al deshacer. Test antes.

3. **Menor. Con un hondo nuevo sin clic todavía, subir la toma baja la del trazo en curso.** `src/Presentation/Tools/DitchOptions.cs:75` y `:140`.
   - Escenario: trazo en curso de hondo 0,5; se elige 0,4; un paso de bajar la toma la deja en 0,45, y uno de subirla vuelve a 0,40, que es el hondo nuevo y se guarda como «sin tocar»: el trazo en curso pasa de 0,45 a 0,50 mientras la opción muestra 0,40.
   - La ficha declara como límite que los botones parten del hondo nuevo, no este salto al revés. Tiene arreglo: con un trazo en curso de dos puntos o más, partir y comparar con el hondo de ese trazo.

4. **Medio. El criterio pendiente no tiene destino seguro.** `historia-015d…md`, «Pendiente».
   - Está bien sin marcar, explicado y con el texto propuesto para la regla 32 y para obras hidráulicas. Pero nada lo recoge: ni la épica ni la 015 lo citan, y la ficha no nombra historia ni disparador. Al cerrar la 015d se perdería una decisión del usuario.
   - Arreglo: ficha nueva (por ejemplo, 015e), `Bloqueada` por `/propagate-design-change`, con el criterio, su test y los archivos por contar, enlazada desde la 015d. La fila en la épica la pone la principal.

## Comprobado y sin defecto
- **Arquitectura y determinismo:** `Simulation` sin Godot; estado, comando y códecs sin cambios. En el manejador solo cambia que un rechazo diga también el terreno de la primera cara.
- **Toma desde la orilla:** `DitchPlanEvaluator.Surveyed` hace un primer examen para saber el terreno y otro con la cota; en una boca usa la celda de tierra. El rango lo comprueba `DitchBed`, igual para la vista y el comando. El primer examen no añade motivos al resultado final.
- **Hueco cruzado:** la toma va solo a la primera acequia.
- **Datos:** ningún valor de balance en el código; los límites y los pasos entran por el constructor. El paso más fino (0,0001) cabe exacto en millonésimas.
- **TDD:** `86da7d1f1` y `d08f49b13` (test) van antes de `91845fa2e` (feat); el fallo inicial es de aserción.
- **Alcance:** 6 archivos de producción, dentro del tope de `CLAUDE.md`; el sexto está justificado en la ficha.

## Repaso (r1226), `3509db2bb..65d09ce58`
Pruebas en su worktree: Presentation `Tools` rápidas, 1644 en verde. Los arreglos no tocan `src/Simulation`: no se repiten sus pruebas ni el hash.

1. **Cerrado.** La toma y la pendiente en vigor se deducen de los pasos hechos (`PlanBeds`, `PlanHistory.cs`). El escenario es `SteppingBackOverACut_…`, y `DitchOptionsCombinationsTests` recorre las secuencias de hasta 7 acciones.
2. **Cerrado.** `Reopen` pone en vigor la toma y la pendiente del trazo, y deshacer repone las elegidas (`AReopenedStroke_…`, por los dos extremos).
3. **Cerrado.** Los botones parten del hondo del trazo en curso (`DitchOptions.DepthOfTheIntake`; `WithANewDepthWaitingForItsClick_…`).
4. **Cerrado.** La 015e recoge el criterio, `Bloqueada` por `/propagate-design-change`, y la 015d la enlaza. Falta su fila en la épica, que es de la principal. Sus dos preguntas son del usuario y no cuentan como hallazgo.

### Hallazgo nuevo, introducido por el arreglo del 1
5. **Medio. Si el clic que corta es una curva de dos arcos, la acequia nueva hereda la toma ajustada.** `src/Presentation/Tools/PlanHistory.cs`, `PlanHistory.Do` (`step is StrokeCut`).
   - `ToolPlan.PlaceCurve` envuelve el corte en un `TwoArcsPlaced`, así que `Do` no lo reconoce. Antes la toma se soltaba dentro del propio `StrokeCut` (leído en `3509db2bb`, no ejecutado).
   - Reproducido sobre los ensamblados de la rama: hondo 0,5 y toma a 0,45; puntos 0 y 10; hondo a 0,6; curva. Con un arco, la nueva sale con la toma igual a su hondo (0,60); con dos, con 0,45. Incumple «otra acequia […] con su propio hondo y la toma igual a él».
   - Se verá con la 015: las acequias admiten curvas (regla 32) y `RoadToolInput.Add` llama a `PlaceCurve` con dos arcos.
   - Arreglo: que `Do` reconozca también el corte que va dentro de `TwoArcsPlaced` (por ejemplo, que cada paso diga si corta). Test antes, con `PlaceCurve` de dos partes, y deshacer y rehacer: las combinaciones solo ponen puntos rectos.
