# Revisión previa de `sesion/r936-142` (herramientas 142 y 142b)

Fecha: 2026-12-27 · Sesión: r938-previa-r936 · Diff: `main...547a0274c` (5 commits)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `e84f7dd7c` cierra m1 y m2 y `ab5ae3e8f` m3; 1147/1147 de `Locale` y `Tools` según la sesión; m1 sin jugar. Aprobada.

Tres menores, todos en archivos de la rama. Ninguno envía un borrado sin permiso ni pierde un plano. Caben en la vía corta, salvo que la principal considere que m1 es lógica (son unas 3 líneas de `Game`).

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: 3 historias, sin problemas. `comprobar-deuda.ps1 -Rama`: nada abierto en lo tocado. `git merge-tree` con `main`: sin conflictos. `git diff --check`: limpio.
- No se ha compilado, ni pasado tests, ni jugado (lo pide el encargo). El fallo inicial, el verde final y lo jugado son lo que anota la ficha.

## Hallazgos

### m1 · menor · un plano de caminos que vuelve cierra el diálogo de descartar de Terreno · ABIERTO
- `src/Game/Tools/RoadToolSession.cs:68` (`DropStaleDiscard`). El panel y su diálogo son compartidos, pero se cierra sin mirar qué herramienta manda.
- Escenario (leído en el código, no jugado): en pausa se confirma un camino que será rechazado; se pasa a Terreno y se dibuja una zanja; se reanuda y se pulsa Descartar. El camino vuelve a su plano también con Caminos cerrada (`PollConfirmation`), cambia `Plan.Version`, `Frame` da verdadero y el diálogo de Terreno desaparece, aunque su plano no ha cambiado.
- Consecuencia: el diálogo se cierra solo y hay que volver a pulsar. No se descarta nada.
- Arreglo: seguir apuntando `_discardable` siempre, pero llamar a `CloseDiscard` solo si `_selector.Active == ToolKind.Roads`. La 142c ya lo pide así para Terreno («con Terreno abierto»).

### m2 · menor · el motivo del rechazo dice «ya no existe» de un tramo que se ve · ABIERTO
- `data/locale/es/tools.po:119` y `data/locale/en/tools.po:119` (texto de la 147).
- Escenario: el de las capturas `06` y `12`. Un cruce en cola parte el tramo y el borrado se rechaza con «algo de lo que querías borrar ya no existe» / «is no longer there», con el camino a la vista.
- La sesión corrigió esto mismo en el aviso de marcas perdidas («ha cambiado») y no en este, que sale por la misma causa.
- Arreglo propuesto: «Rechazado: algo de lo que querías borrar ha cambiado o ya no existe» / «Turned down: something you wanted to delete has changed or is no longer there». Ningún test de `Presentation.Tests` fija la frase. Rehacer `06` y `12`.

### m3 · menor · comentarios sin repartir · ABIERTO
- `src/Game/Tools/RoadToolSession.cs:7-8` (128 y 157 caracteres) y `src/Game/Tools/ToolPanel.cs:308` (128). El resto de los archivos ronda los 120.
- Solo estilo. Arreglo: repartir las líneas, en commit `refactor` aparte.

## Las tres `[PREGUNTA]`: las opciones aplicadas son razonables
1. **Textos del borrado.** Iguales en el panel y en el diálogo; sin uniones no sale esa línea. De acuerdo. El punto de «25.6 m» en español es correcto (`idioma-y-textos`, regla 9).
2. **Descartar marcas.** De acuerdo. Detalle de gusto para el usuario, no defecto: el título dice «Quitar» y el botón «Descartar» (en inglés, «Remove» y «Discard»). El botón repite el nombre del que lo abre.
3. **Cuánto dura el aviso de marcas perdidas.** De acuerdo: igual que el motivo de rechazo (145), y con tests para los dos casos (quedan marcas o no queda ninguna).

## Textos en los dos idiomas
- Las 10 claves nuevas están en `en` y `es`, con plural donde hay cuenta y U+00A0 entre número y unidad. Dicen lo mismo en los dos idiomas. Ninguno de los de descartar marcas habla del plano (con test).

## 142c (bloqueada): bien apuntada
- El hueco es real: `TerrainToolFeed.Discard` vacía todo el plano, incluida la zanja que haya vuelto con el diálogo abierto.
- No se puede arreglar ahora: `TerrainToolNode.cs` está reclamado por `r937-117`, sin integrar. Destino seguro: su propia ficha, que pasa a `Lista` al integrar la 117 y la 142. Un archivo y criterios comprobables jugando.
- Por eso no cuenta como deuda solucionable. Conviene repartirla en cuanto entren las dos ramas.

## Capturas: cuáles enseñar al usuario en el móvil
Las 12 coinciden con lo que dice la ficha. Bastan estas cuatro, en español:
1. **`02` diálogo de borrar.** ¿Se entiende qué se va a borrar (1 tramo, 25.6 m, 1 unión)? ¿Le valen «Borrar» y «Cancelar»? Detrás se ve el ramal rayado y el panel con las mismas líneas, así que sobra la `01`.
2. **`03` después de borrar.** El ramal ya no está y el recto queda entero, en morado, como un solo tramo.
3. **`04` descartar marcas.** ¿Le vale la frase, y «Quitar» en el título con «Descartar» en el botón?
4. **`05` marca perdida.** El aviso al final del panel: «1 tramo ha perdido la marca de borrar porque ha cambiado».
- La `06` se enseña solo cuando esté rehecha con el texto de m2. Las inglesas (`07` a `12`) repiten los mismos casos; para el criterio de los dos idiomas basta añadir la `08`.
- La mancha rojiza que queda en la `03` donde estaba el ramal ya asoma junto a él en la `01`. No la introduce esta rama (no toca el dibujo del terreno), pero el usuario puede preguntar por ella.

## Comprobado y sin hallazgo
- Nada se envía sin aceptar el diálogo; si lo marcado cambió, `AcceptErase` vuelve a preguntar.
- Intro: Trazar y Editar no lo toman a la vez (`IsDrawing` e `IsEditing`), y con el diálogo abierto lo recibe solo el diálogo.
- Todo cambio de `Discardable` con Caminos abierta hace que `Frame` dé verdadero, así que CA-H142-8 no se salta ningún caso.
- 142b: solo mueve código, en commit `refactor` aparte. Test antes que implementación. De `data/` solo cambian textos: ni hash ni soak.

## Para la principal
- El worktree de `r936-142` no está limpio: tiene sin seguimiento `src/Game/.gitignore`, muchos `.uid` y un `.import`, generados por Godot o por su MCP. Hay que quitarlos antes de integrar.
- Tabla de la épica: la 142 sigue como `Bloqueada`; faltan las filas de la 142b y la 142c.
