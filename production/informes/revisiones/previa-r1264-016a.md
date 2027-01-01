---
titulo: Revisión previa de r1264-016a
sistema: produccion
estado: borrador
fecha: 2026-12-31
relacionados:
  - production/stories/obras-hidraulicas/historia-016a-trazar-y-confirmar-una-acequia.md
---
# Revisión previa: r1264-016a (obras 016a, trazar y confirmar una acequia)

> Sesión independiente `r1266-revision-016a`, solo lectura · diff `main...sesion/r1264-016a` (`27a6b2e16`..`6c4895894`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

> Tras el repaso del 2027-01-01 (al final). La primera pasada, que sigue tal cual, dio «con defectos»: 4 hallazgos y 1 deuda.

La cadena de publicaciones, la región, la confirmación, el turno del panel y el montaje están bien. Falla cuándo se dibuja la franja.

## Filtro
- `comprobar-antes-de-revisar.ps1` sobre la rama: 0 avisos (sin `using` sobrantes, premisas limpias). Test antes que implementación, con aserciones que fallan: sí.
- Repetidos: `DitchToolFeedTests` (14), y `BaseGameContentTests` con los de arquitectura (520), en verde. La batería rápida la cita la ficha; no se ha repetido. Nada probado en el juego: lo hace la principal.
- Ni datos ni simulación cambian: no hacen falta lentas ni hash.

## Hallazgos
1. **[MEDIO] Sin ninguna herramienta abierta, el plano sin confirmar se sigue viendo, y a pleno color.**
   - **Dónde**: `src/Presentation/Tools/DitchToolFeed.cs:121` y `:134-150`. Con `active` nulo, `_pending` es falso y `TakeDrawing` da las franjas como si la herramienta siguiera abierta.
   - **Escenario**: trazar una acequia sin confirmar, abrir la de caminos (la franja se ve tenue) y pulsar Esc sin plano de caminos: se sale de las herramientas y la franja, en vez de desaparecer, vuelve a pleno color. Camino visto en `ToolSelector.Back`; el dibujo, comprobado con un test de usar y tirar: tras `Frame(null)` sale 1 pieza sin `IsPending` y se esperaban 0.
   - **Incumple** la regla 7 de la base y CA-03e, aprobadas. `TrenchSight.cs:119` ya lo hace bien. Que la 016b lo tenga como criterio no lo salva: el defecto entra con esta rama.
   - **Arreglo**: sin herramienta, dar `PlanPieceSet.Empty`, y las franjas de nuevo al abrir cualquiera. Test antes.
2. **[MEDIO] Si el terreno cambia bajo un plano pendiente, la franja se queda a la altura antigua.**
   - **Dónde**: `DitchToolFeed.cs:134-150` solo da otro dibujo si cambia el plano o el turno. `PlanDrawing` lee la altura al montar la malla y no la rehace con las mismas piezas. `ValleyView` avisa del suelo nuevo al terreno y a los muros (`_layOnNewGround`), no a las acequias.
   - **Escenario**: trazar una acequia sin confirmar, pasar a terreno y excavar o rellenar debajo: la franja flota o queda enterrada hasta tocar el plano. Visto leyendo el código, no ejecutado. En el terreno se arregló con la 088d3b2; ninguna ficha 016b-016g lo recoge.
   - **Arreglo sin más archivos**: en `TryTakeNext`, si `publication.Chunks` trae trozos del relieve, marcar el dibujo como viejo y dar un `PlanPieceSet` nuevo. Test antes.
3. **[MENOR] Comentario falso en `src/Presentation/Tools/ToolSelector.cs:65`**: «the game does not mount it yet». Desde esta rama `ValleyTools` lo monta. Dejarlo en «Without it the plan of ditches is empty.». Es el sexto archivo de producción y el máximo es 6: cabe.
4. **[MENOR] La separación mínima entre puntos de la acequia es la del terreno, sin decirlo.**
   - **Dónde**: `src/Game/Valley/ValleyTools.cs:73` usa `MinTerrainPointSpacingMm` (2 m). `data/game/tools/drawing.jsonc:46-48` dice que es de los trazos de terreno, y los tests de acequias usan 1 m.
   - **Consecuencia**: un segundo clic a menos de 2 m no pone punto y nada dice por qué; no hay acequias rectas de menos de 2 m.
   - **Arreglo**: comentario del porqué en `ValleyTools.cs` y `[PREGUNTA: aplicada la recomendada]` en la ficha, para que el usuario decida si quiere un valor propio.

## Deuda solucionable
- **Unas 80 líneas repetidas.** `DitchToolFeed` copia de `TerrainToolFeed` `TryTakeNext`, `SetInterest`, `RefreshRegion`, `Declare` y las cuatro acciones. Un arreglo de la región habría que hacerlo dos veces. Sacar a una clase común el interés de arriba más la región del plano, en un commit `refactor` aparte. Añade 2 archivos y pasa de 6: **consultar a la principal**, que decide si va como historia de arreglo en esta rama o si la rama espera (`sesiones.md`, «Antes de integrar, todo lo solucionable», punto 3).

## ¿Hay que partir `ValleyTools.cs`?
**No en esta rama.** Pasa de 274 a 315 líneas; las 300 son orientativas (`tech-debt`, umbral sin confirmar), los métodos son cortos y la clase solo compone. Pero la 016b, la 016d y la 016f la harán crecer. Conviene que la principal añada a la 016b sacar el montaje de acequias (`_ditchPlan`, `DitchToolFeedOf`, `DitchToolSetupOf` y la creación del nodo) a un `ValleyDitchTool.cs`: con sus 4 archivos serían 5.

## Mirado y descartado
- **`earth` escrito en `BaseGameContent.cs:39`**: el muro toma su material de `data/` (`default_wall_material`), pero el criterio de la ficha nombra `earth`, hay un solo tipo y, si falta, el arranque falla diciendo qué id no existe. Revisarlo cuando haya un segundo tipo.
- **TD-535** (exacta): su disparador, las capas de mods, no se cumple.
- **Al cambiar de acequias a terreno**, durante un fotograma se declara la región de acequias en vez de la del terreno; se corrige en ese mismo fotograma, antes del siguiente paso de publicaciones.

## Pendiente, no son hallazgos
- Los tres criterios de juego y las tres capturas. Añadir a lo que hay que mirar: salir con Esc desde otra herramienta con un plano de acequias pendiente (hallazgo 1) y excavar bajo él (hallazgo 2).
- La ficha no tiene `## Revisión de código`: `comprobar-historia.ps1` falla y `integrar.ps1` no la dejará pasar. Se escribe tras el repaso.

## Repaso (2027-01-01)
Sesión `r1276-repaso-016a`, solo lectura · commits `35639ded3`..`f9ef426c6`. Sin hallazgos nuevos.

- **1, cerrado** (`6b78b07ea`): sin herramienta, `DitchToolFeed.TakeDrawing` da un dibujo vacío; al abrir cualquiera, vuelve la franja. Test antes (`35639ded3`).
- **2, cerrado** (`6b78b07ea`): si la publicación trae relieve y hay franja dibujada, se da otro `PlanPieceSet` y `PlanDrawing` vuelve a leer la altura. La réplica del relieve se actualiza antes, en el fotograma del valle. Test antes, con acequias o terreno abiertas.
- **3 y 4, cerrados** (`9763c7625`): comentarios corregidos. La `[PREGUNTA]` de los 2 m está en la ficha, a la espera del usuario.
- **Deuda, pagada** (`d1003e1a1`): lo común está en `ToolPlanFeed`. Son 8 archivos de producción, con la aprobación del usuario.
- **La herramienta de terreno no cambia**: comparada método a método con la de `main`, conserva el orden del fotograma (confirmación, región, interés, consulta), los avisos de cambio, el resumen y las acciones con la herramienta cerrada. Única diferencia: si solo cambia la cancelación, el resumen no se rehace; es el mismo. `TerrainToolFeedTests` (17), con el test nuevo, pasa también con el código anterior al refactor (`68a18d670`).
- **Mirado y descartado**: con relieve nuevo en todos los fotogramas seguidos, la malla de la franja no se renueva hasta el primero que llegue sin él. Se pone al día sola. Visto en el código, no ejecutado.

**Pruebas** sobre `f9ef426c6`: build con 0 avisos; rápidas de Presentation, 3994 en verde; `BaseGameContentTests` y arquitectura, 515 en verde; `comprobar-antes-de-revisar.ps1`, 0 avisos; `comprobar-historia.ps1`, sin problemas; TD-535 sigue sin dispararse. No se han repetido el resto de rápidas de Simulation (las cita la ficha) ni las lentas (no cambian ni datos ni simulación). Nada probado en el juego.

**Pendiente, no son hallazgos**: los criterios de juego y las capturas, incluidos los puntos 6 y 7 de la ficha; la decisión de los 2 m; y quitar de la ficha «falta el repaso del revisor» al integrar.
