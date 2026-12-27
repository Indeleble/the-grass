# Revisión previa de `sesion/r945-096` (herramientas 096: la zanja pendiente se ve tenue)

Fecha: 2026-12-27 · Sesión: r950-previa-r945 (solo lectura) · Alcance: `git diff main...sesion/r945-096`, `eb6bc00a4`..`94d07a2b4`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (2026-12-27): leído `3df33db5a`; cierra m1 (test `c4fd486c5` y `ef932bedb` antes) y m2; 1039 tests de `Tools` según la sesión. Aprobada.

El comportamiento pedido está bien y cumple los cuatro criterios. Quedan dos menores en la misma rama; los dos caben en la vía corta.

## Filtro sin modelo
- `comprobar-historia.ps1 -Ruta` (ficha de la rama) y `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `comprobar-deuda.ps1 -Rama`: nada abierto.
- `git merge-tree` con `main` (`9ded25ca8`): sin conflictos.
- No se ha compilado, probado ni jugado (lo pide el encargo): el fallo inicial y el verde final son los que anota la ficha. Los hallazgos salen de leer el código.

## Hallazgos

### m1 · menor · Al volver a Excavar, el panel da el plano por comprobado y confirmar lo rechaza · ABIERTO
- **Dónde.** `src/Presentation/Tools/TerrainPlanController.cs`, `OfThePlanNow` y `View`, frente a `TerrainConfirmation.Confirm` (`shown = seen.Current ... current.Version == Plan.Version`).
- **Escenario.** Trazo a medias ya evaluado en Excavar → Nivelar (termina el trazo y sube la versión) → Excavar. Hasta que llega la región declarada, `Frame` no pregunta. En ese rato `View` da la respuesta conservada, así que `IsCalculating` es falso y se ven la clase y el resumen. Si el jugador confirma entonces, `Confirm` no acepta esa respuesta (es de otra versión): sale «No enviado: espera a que se compruebe el plano», o «no se ha podido comprobar» si faltan trozos.
- **Alcance.** Dura hasta la siguiente publicación con la región y no envía nada indebido. Antes de la rama se veía «calculando», que concuerda con el rechazo. También pasa al ensanchar con un plano hecho, si la banda alcanza trozos nuevos.
- **Arreglo.** Conservar la respuesta solo fuera de Excavar, que es lo que dice su comentario: con `Excavates` y otra versión, `OfThePlanNow` devuelve null. No basta con que `Confirm` use `View`: la revalidación aún puede no tener los trozos. Test antes, en `TerrainToolFeedTests`: trazo a medias evaluado, Rellenar, Excavar y `Frame` sin publicar → `IsCalculating` verdadero.

### m2 · menor · Una condición que nunca es falsa y dos comentarios por ajustar · ABIERTO
- `TerrainPlanController.cs`, `OfThePlanNow`: `answer.Version == _askedVersion` se cumple siempre. `PreviewQuery.Current` ya solo da la respuesta de la versión pedida, y `Ask` es el único que pide a `_seen` y fija ahí `_askedVersion`. Hace pensar en un caso que no existe: quitarla.
- `TerrainToolFeed.cs`, resumen de `Result`: dice «null while it calculates». Ahora también es null si el plano cambió fuera de Excavar, cuando nada calcula.
- `src/Game/Tools/TerrainToolNode.cs:16`: la línea añadida al resumen mide 146 caracteres; partirla como las demás.

## Comprobado y sin hallazgo
- **`OfThePlanNow`, misma obra.** `TerraformingPlan.Equals` compara trazos, puntos, ancho y profundidad por elementos. Cada trazo de dos o más puntos lleva su tamaño, así que cambiar la opción no altera lo ya trazado. Las partes van en el orden de los trazos: la clase no se cruza.
- **`OfThePlanNow`, sin trabajo por fotograma.** `_carried` guarda también el «no vale» y devuelve la misma instancia; `TakeWhatIsShown` compara por referencia y no redibuja.
- **Plano vaciado.** Al enviarse olvida lo preguntado, y un plano rechazado que vuelve se calcula de nuevo; lo cubre `ARejectedPlanComingBack_CalculatesUntilItsRegionArrives`, anterior a la rama.
- **`PollConfirmation`.** Recoger antes de preguntar no cambia qué respuesta vale: lo deciden las versiones. Si había otra consulta esperando, arranca con su captura, también con la herramienta cerrada. Con la herramienta abierta se recoge hasta tres veces por fotograma; sin respuesta no hace nada. No toca la consulta de revalidación, que es otra.
- **No se consulta ni se confirma fuera de Excavar.** `HasEvaluatedPlan`, `PlanStamp` y `Confirm` siguen atados a `Excavates`; el resumen del panel se vacía como antes.
- **CA-1, 3 y 4.** `TakeDrawing` se rehace por versión y por pendiente; una sola marca de texto, sin avisos ni fantasma desde Caminos; sin herramienta no se ve nada. El tenue va en los materiales, sin rehacer la malla.
- **`AsPending`** es la regla que ya usaba caminos, movida sin cambiarla (`60018cb4b`, commit aparte).
- **TDD.** `eb6bc00a4` antes que `b2dad9132`, y `19a7dc188` antes que `4b4b8c101`; los fallos anotados son de aserción.
- **`TerrainUploadPumpTests`.** Usa la ayuda que ya existía. Cada ventana crea su propia bomba, así que una reserva fija sigue saliendo en todas.
- **Arquitectura.** 5 archivos de producción, la decisión en `Presentation`. Sin cambios en `data/` ni en la simulación: lentas, hash y soak no aplican.

## Capturas
Las tres muestran lo que dice la ficha. **Enseñar al usuario en el móvil la 02 y la 03**: misma zanja y mismo encuadre, así que se compara de un vistazo.
- `02-nivelar-con-su-clase.png`: con Terreno en Nivelar, zanja azul viva, sin fantasma.
- `03-desde-caminos-pendiente.png`: con Caminos, la misma zanja apagada y con «pendiente». Qué debe mirar: si se distingue lo bastante de la 02 (la diferencia de color es moderada; el texto ayuda) y si se lee «pendiente», que va encima de la línea.
- La 01 (Excavar, con fantasma) no hace falta: es lo que ya había.

## Para la principal
- La captura sigue pendiente del usuario; no es un hallazgo. La `[PREGUNTA]` de CA-H096-1 (sin avisos en el plano pendiente) lleva aplicada la recomendada.
- Fila 096 de `production/epics/herramientas-de-trazado.md:154`: sigue `Lista`; pasarla a `Implementada` al integrar.
- El worktree de r945 tiene sin seguimiento los `.uid`, un `.svg.import` y `src/Game/.gitignore`. No están en los commits; hay que limpiarlos antes de integrar.
