# Previa de `sesion/r728-ficha-td462` (r729, solo lectura)

Diff `main...sesion/r728-ficha-td462` (`06088baf`): ficha nueva `herramientas-de-trazado/historia-093` y fila TD-462 de `deuda-tecnica.md`. Revisión por lectura del código en `3a6dfe3d`; no he ejecutado `dotnet`, Godot ni SimCli.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4

## Hallazgos
1. **Medio: `CommandOf` haría el cálculo caro en el hilo principal.** Ficha, «Reglas» («una sola función… usada por `CommandOf`») y «Dependencias» («la 088b la recibe sin cambios»).
   Hoy `CommandOf` solo resuelve celdas (`TerraformingPlanEvaluator.cs:76-80`). Con la 093 tendría que llamar además a `world.Terraforming.Evaluate` (taludes, muros, segmentos). ADR-0016 D9 exige que eso se calcule «en el hilo de trabajo, nunca en el principal».
   Escenario: la 088b sigue el patrón de caminos, que arma el comando en `Poll` → `Settle` → `Send` (`PlanConfirmation.cs`), en el hilo de la vista. Caminos no repite la evaluación: usa la huella ya calculada, `answer.Fingerprint` (`PlanConfirmation.cs:200`). Una zanja larga repetiría la evaluación en ese fotograma (TD-464 ya avisa de su coste).
   Corregir: decir dónde se calcula la huella y cómo llega al comando (por ejemplo, que la consulta la devuelva y `CommandOf` la reciba). Después, volver a contar archivos y revisar la frase sobre la 088b.
2. **Medio: la huella se aparta de un ADR aprobado con un motivo que no es cierto.** Ficha, primera `[PREGUNTA]`: deja fuera los volúmenes porque «un cambio de material… cambia el trabajo».
   No lo cambia: todo corte cuenta como tierra (`WorkOrderValidation.cs:359-365`) y el trabajo sale solo del volumen. ADR-0016 D8 y la regla 4 de la especificación incluyen el «coste necesario (trabajo y material)», y la vista ya lo muestra por sustrato y piedra (`TerraformingPlanEvaluator.cs:106-117`).
   Escenario: dos evaluaciones con el mismo trabajo y las mismas celdas, pero distinto reparto de tierra y piedra, dan la misma huella. El dueño aceptaría un material distinto del visto.
   Corregir: incluir los volúmenes por sustrato y roca. El manejador puede sacarlos sin el catálogo de ids: `WorkOrderValidation` ya expone `Terrain` y `Substrates` (`:73-75`) para `SegmentVolumes.Of`. Si se prefiere dejarlos fuera, la pregunta debe decir que se aparta de D8 y esperar al usuario. Falta también el criterio que lo pruebe.
3. **Menor: falta un test afectado.** Ficha, «Tests» y criterio 5.
   `TrenchFromTheRiverTests.cs:155` llama a `CommandOf` con unos lectores sin `Terraforming` (`:244-249`), y el valor por defecto lanza `NotSupportedException` (`IWorldReaders.cs:63-64`).
   Escenario: si `CommandOf` evalúa, este test de cruce falla. Es `Slow`, así que la batería rápida no lo muestra.
   Corregir: añadirlo a la lista y pedir las lentas de `Terraforming`, o resolverlo con el hallazgo 1.
4. **Menor: falta el orden con la 088d y la 089a.** Ficha, «Dependencias».
   Las dos están `Lista` y tocan `TerraformingPlanEvaluator.cs` (088d:37, 089a:36). La 093 solo las nombra en «Fuera de alcance», y ninguna de las dos fichas pide la huella.
   Escenario: la 093 y la 089a se reparten a la vez y chocan, o el relleno sale sin huella. Como es opcional, nada lo rechaza ni avisa.
   Corregir: ponerlas en serie con la 093 y añadir a cada una el criterio «su comando lleva huella», o dejarlo en el informe para la principal.

## Comprobado y correcto
- **El escenario se da:** el comando no lleva huella (`ConfirmWorkOrder.cs:12-27`, versión 5) y `Validate` solo mira si es construible (`ConfirmWorkOrderHandler.cs:12-16`). La publicación va por detrás del paso en que se aplica (ADR-0016, D7, opción 1). ADR-0003 D7 y su pauta («**Debe** llevar huella…») la piden.
- **Citas archivo:línea:** correctas, también `BuildRoadHandler.cs:34-39`, `BuildRoadCodecs.cs:32-50` y `CaptureEarthworksReader.cs:43-44`.
- **Por qué no sirve `PlanEvaluation.Fingerprint()`:** cierto; el comando lleva celdas resueltas y no trazos.
- **Archivos:** 5 de producción, dentro del límite. Hay que recontarlos si cambia el hallazgo 1.
- **Guardado:** añadir la huella al final con la versión 6 es compatible; el códec ya lee por versión (`ConfirmWorkOrderCodec.cs:20-50`).
- **Hash:** sin campos nuevos en el estado. No hay ningún uso del comando en `tools/`, así que el punto del día 1 12:00 no debería cambiar; la ficha pide comprobarlo.
- **Huella opcional:** marcada `[PREGUNTA]`. Es compatible con ADR-0003, que solo la exige a lo que nace de una vista previa.
- **Orden del rechazo:** igual que en caminos. Un plano no construible que no ha cambiado conserva su motivo, porque el motivo entra en la huella.
- **Deuda:** la fila TD-462 sigue el formato del registro. `comprobar-deuda.ps1` con los 5 archivos solo da EXACTA TD-462.

## Para la principal (no son hallazgos de la rama)
- El trabajo incluye preparar acopios automáticos, que depende del sitio libre en los acopios (`WorkOrderValidation.cs:347`, `:368-369`). Si ese sitio cambia entre la vista y la aplicación, puede salir «el resultado ha cambiado» sin que cambie el terreno. Ya ocurre en la huella de la vista (087). La regla 4 dice que las existencias no cuentan, así que conviene preguntarlo al usuario.
- La terraformación 021 sigue `Lista` y nombra `TerraformingPlanEvaluator.cs`, que ya existe: revisar su ficha, como propone r728.
