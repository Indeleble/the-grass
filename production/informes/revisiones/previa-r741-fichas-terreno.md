# Previa de `sesion/r741-fichas-terreno` (r742, solo lectura)

Diff `main...sesion/r741-fichas-terreno` (`58600b56`): cuatro fichas nuevas, 094 a 097. Contrastadas con el código de `61e283c5`, la regla 7, CA-03, CA-03d y CA-03e. Sin `dotnet` y sin ejecutar el juego.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6

## Hallazgos

**M1 (medio). La zanja sigue sin verse en Terreno con otra subherramienta, y la 096 lo consolida.**
- **Dónde:** `src/Presentation/Tools/TrenchSight.cs:65`; ficha 096, «Qué hay hoy» y CA-H096-2; informe de r741, pregunta 4 (no está en ninguna ficha).
- **Escenario:** zanja sin confirmar, se elige Nivelar o Rellenar: desaparece. Con la 096 hecha se vería tenue desde Caminos y nada desde su propia herramienta.
- **No es una pregunta abierta:** la regla 7 dice que el plano de la herramienta activa «se ve como plano», y la 089b ya exige que con Rellenar «el plano pendiente sigue visible», sin contar `TrenchSight.cs` entre sus 5 archivos.
- **Parte ligada:** `TerrainPlanController.View` (`TerrainPlanController.cs`, `HasEvaluatedPlan`) da null si la subherramienta no es Excavar. La zanja saldría gris, de clase desconocida, también desde Caminos en el caso de CA-H096-2.
- **Arreglo:** criterio en la 096 (con cualquier subherramienta de Terreno se ve como plano y conserva su clase; el fantasma, solo con Excavar) y `TerrainPlanController.cs` como tercer archivo. Decir que cambia el test `WithAnotherSubTool_NothingIsDrawn` (`TrenchSightTests.cs`), que hoy fija lo contrario.

**M2 (medio). La 097, puesta antes de la 089b y la 088d, puede dejarlas en 6 archivos.**
- **Dónde:** ficha 097, CA-H097-2. La etiqueta junto al cursor pasa a `TrenchOverlay.cs`; la 089b y la 088d ya cuentan 5 y ponen «teclas y etiqueta» en `TerrainToolNode.cs`.
- **Escenario:** si el nodo nuevo saca el texto de `TrenchSight.SizeText`, como hoy `FollowCursor`, la cota y la altura del muro obligan a tocarlo: sexto archivo y parada.
- **Arreglo:** fijar en CA-H097-2 que `TrenchOverlay` recibe del nodo el texto y si debe verse, sin conocer la subherramienta.

**m1 (menor). CA-H095-1 se contradice.** «Cada marca lleva como texto solo la clave» y «una vez en todo el plano, en la primera marca». Con dos trazos salen dos tests distintos. Debe decir: la primera marca lleva solo esa clave y las demás ninguna. La 096 («la única marca de texto») ya es clara.

**m2 (menor). Faltan pruebas lentas en la 095.** Dice pasar solo las de `Content`; `sesiones.md` pide también `Session` y `SimCli` si cambia `data/`.

**m3 (menor). La 094 y la 095 no dicen que `PlanMarkModel.cs` ya tiene 323 líneas.** Las dos le añaden código; la 095 solo avisa de `PlanDrawing.cs` (325). Es el mismo umbral que motiva la 097: anotar un tope o la extracción prevista (por ejemplo, `PieceCutter`, clase anidada).

**m4 (menor). El requisito citado no es el suyo.** 094, 095 y 096 citan solo TR-trazado-010 (consulta de la vista previa pura). Lo que hacen es lógica de presentación probada sin Godot, TR-trazado-008, y dibujo del plano, TR-trazado-007 (095 y 096).

## Comprobado y correcto
- **Archivos:** 2, 5, 2 y 4; todos existen salvo los dos nuevos de la 097. La 096 pasa a 3 con M1.
- **094:** `PlanMarkModel` no mira el selector y `ValleyView.RoadToolSetupOf` ya lo tiene. `RoadToolNode` redibuja al cambiar la referencia de las marcas, así que ocultar y volver no exige tocarlo. El parámetro opcional deja compilar los tests actuales.
- **095:** avisa bien de que `PlanDrawing` no rehace la malla si las piezas son las mismas. El resultado de caminos se conserva con la herramienta cerrada, así que la clase no se pierde. `tools.mark.pending_plan` no existe aún. TD-519 es EXACTA en `PlanDrawing.cs`, pero su disparador (los colores de la interfaz) no se cumple.
- **CA-03d y CA-03e:** cubiertos entre las tres fichas. El clic en Terreno sobre el plano de caminos ya lo resuelve `RoadToolInput`.
- **Test antes:** 094, 095 y 096 nombran la aserción que falla. La 097 es refactor puro y lo justifica: no hay `Game.Tests`, la red es la batería y la captura.
- **097, líneas (estimado sobre el código):** de `ValleyView.cs` salen 87 (`:218-304`): 333 → unas 246. De `TerrainToolNode.cs` salen unas 78: 359 → unas 290 con el cableado. Basta, con poco margen en el nodo.
- **097, comportamiento:** exige el mismo orden de nodos, montaje y llamadas, y no pide ningún cambio visible. `_planMarks`, que se asigna dentro de lo que se mueve, se recupera de `RoadToolSetup.Marks`.
- **Orden:** 094 → 095 → 096 es correcto. La 097 es independiente, en serie con 094 y 096 por archivos.

## Para la principal
- Al integrar, añadir «tras 097» a la 089b y la 088d: hoy solo lo dice la 097.
- Las tres preguntas con recomendada aplicada (095 y 096) siguen siendo del usuario; no cuentan como hallazgo.
- Ajeno a esta rama: la 088e cita `src/Game/Tools/TerrainToolSession.cs`, que la 088c no creó. Hay que recontarla.
