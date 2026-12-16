# Historia 020: `Game`: pseudoidioma en escena y nombre recortable

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación (`Game`)
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/r2-textos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 12, casos límite 11 y 12, «Requisitos visuales y sonoros»
**Pruebas**: `pruebas.md`, CA-20 (comprobación y captura), CA-21
**Requisitos**: TR-idioma-002, TR-idioma-005
**ADR**: ADR-0027 (aprobado), «Tests» 7 (pseudoidioma generado, revisado con captura)
**Resumen del ADR**: el pseudoidioma alarga cada texto el margen de `text_growth_margin_pct` y se revisa con captura; no es un idioma del jugador.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/Text/`)
**APIs de Godot**: `Control`, `Label.TextOverrunBehavior`, `Control.TooltipText`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo control de ancho fijo con texto largo se ajusta o recorta con puntos suspensivos y enseña el texto completo en su descripción emergente; el margen sale de `data/`.
- Prohibido: literales de texto; superponer un control a otro; que el pseudoidioma salga en el selector.
- Límite: sin impacto en el paso de simulación.

## Criterios de aceptación
- [x] CA-20 (activación): GIVEN la opción de pruebas `--pseudo-language` (argumento de línea de comandos, no visible al jugador) WHEN arranca el juego THEN el catálogo usa el pseudoidioma (historia 010) con el margen real de `data/` y los controles se recomponen como en un cambio de idioma.
- [x] CA-20 (comprobación): GIVEN el pseudoidioma con `text_growth_margin_pct` = 40 WHEN se recorre cada pantalla existente THEN un comprobador de maquetación recorre el árbol de controles y no encuentra ningún `Control` visible que se superponga a otro ni salga del rectángulo de la pantalla; el fallo lista los dos controles y la pantalla; con ninguna pantalla todavía, el comprobador pasa en vacío y se prueba con una escena de ejemplo.
- [ ] CA-20 (captura): GIVEN cada pantalla existente en pseudoidioma THEN hay una captura con godot-mcp-runtime revisada por el usuario; cada historia de UI posterior repite esta captura en su evidencia.
- [x] CA-21: GIVEN un nombre propio que no cabe en su control WHEN se muestra THEN se recorta con puntos suspensivos y la descripción emergente enseña el nombre completo; en una lista no se parte en dos líneas (control `TruncatedNameLabel`).
- [x] Pseudoidioma no visible: GIVEN el selector de idioma THEN el pseudoidioma no se ofrece (historia 010/014).
- [x] Lógica probable en xUnit: `LayoutOverlapChecker.Find(IEnumerable<Rect2Like>)` (rectángulos con índice) devuelve los pares que se solapan o salen del área; se prueba con rectángulos de ejemplo, sin motor.

## Notas de implementación
- La comprobación de solapes y salidas se hace sobre rectángulos globales de controles visibles; los controles dentro de un `ScrollContainer` se comprueban contra el contenedor.
- El nombre de una lista (aldeano, edificio) usa `TruncatedNameLabel` con la descripción emergente; el formato visual (§4 de `pantallas.md`) está en borrador del ux-designer: esta historia implementa el comportamiento de la especificación aprobada (casos 11 y 12) y los detalles visuales se ajustan al cerrar `pantallas.md`.
- [PREGUNTA: aplicada la recomendada] Hasta que `pantallas.md` esté aprobado, la captura de CA-21 es del comportamiento y no del acabado visual; la principal decide si la captura se repite al aprobarlo.

## Fuera de alcance
- Cada pantalla concreta (sus épicas de UI).
- La fila «Idioma» (021).

## Archivos
- src/Game/Text/PseudoLanguageSwitch.cs
- src/Game/Text/LayoutOverlapChecker.cs
- src/Game/Text/TruncatedNameLabel.cs
- src/Game/Text/ControlTreeLayout.cs (recorre el árbol de controles)
- src/Game/Text/GameTexts.cs y TextBootstrap.cs (activación y catálogo del pseudoidioma)
- tests/Presentation.Tests/Text/LayoutOverlapCheckerTests.cs, PseudoLanguageSwitchTests.cs, Presentation.Tests.csproj

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: dos controles que se tocan por el borde (no es solape), control parcialmente fuera, nombre de 40 caracteres, nombre con `{`.

## Evidencias
**Tipo**: UI · **Exigido**:
- UI: test xUnit de la función de solapes; captura con godot-mcp-runtime de cada pantalla en pseudoidioma, revisada por el usuario (CA-20 y CA-21).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests` filtrado a `LayoutOverlapCheckerTests` y `PseudoLanguageSwitchTests` → 20 de 20 con `System.NotImplementedException` (reproducido al reanudar la sesión, con los dos archivos de `src/` del commit `897d277b`).
**Verde final** (lo rellena /dev-story): `Presentation.Tests` 697 de 697; batería completa de `Simulation.Tests`, 5686 de 5687, y el que falló (`ArchitectureTests.Game_NamesNoWorkingStateOfTheSimulation`: `PseudoLanguageSwitch` nombraba `TheGrass.Simulation.Content`) corregido, con `ArchitectureTests` 35 de 35 después. Build sin warnings; format sin cambios.
**Ejecución en el motor** (escena de ejemplo temporal, borrada; sin MCP; con `--pseudo-language`, ventana de 1152×648):
```
probe viewport=(1152, 648) water='[Wátér]' chars=7
probe name: width=150 lines=1 tooltipWhole=True text='Maximiliano Echevarría Güemes {the 4th}'
probe layout problems: 0
probe   screen 'Example': 'Out' leaves its area
probe   screen 'Example': '@VBoxContainer@2/Water' overlaps 'Over'
```
Las dos últimas líneas son controles puestos a propósito encima y fuera. En la imagen (vista por la sesión, no guardada) se leían `[Wátér]`, `[Fóód]` y `[Réšt]`, y el nombre salía como «Maximiliano Eche...» en una línea. La descripción emergente se comprobó por su valor, sin pasar el ratón.
**Captura revisada por el usuario**: pendiente. Todavía no hay ninguna pantalla del juego.

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] El pseudoidioma es un catálogo aparte con solo `en` alargado: no aparece en el selector ni toca el catálogo del juego.
- [PREGUNTA: aplicada la recomendada] Mientras `Game` no carga todo el contenido base, el margen se lee cargando solo `data/game/text/`.
- Seis archivos en `src/`, más de los tres previstos.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Game/Text/{PseudoLanguageSwitch,LayoutOverlapChecker,ControlTreeLayout,TruncatedNameLabel,GameTexts,TextBootstrap}.cs`
Hecha por la propia sesión, sin agente. El único cambio obligatorio (nombrar un tipo de `Simulation` desde `Game`) está corregido.
1. `ControlTreeLayout` solo salta los `CanvasItem` ocultos: un `CanvasLayer` o una `Window` ocultos se recorren — Consecuencia: falsos solapes en una pantalla con capas o ventanas emergentes — Propuesta: deuda (disparador: primera pantalla que las use).
2. El recorrido del árbol no tiene test automático ni lo lanza nada — Consecuencia: una pantalla que se rompa en pseudoidioma no hace fallar nada — Propuesta: deuda (disparador: primera historia de pantalla).
3. `PseudoLanguageSwitch.ReadMargin` repite el enlace de `TextBinding` — Consecuencia: un cambio en `text.jsonc` hay que seguirlo en dos sitios — Propuesta: deuda (disparador: `Game` carga el contenido base).
4. `TextStartup.Catalogue` sigue accesible además de `GameTexts.Catalogue` — Consecuencia: una vista que use el primero no se vería en pseudoidioma — Propuesta: deuda (disparador: historia 021 o primera vista con texto compuesto).

## Dependencias
- Depende de: `historia-010-pseudoidioma.md`, `historia-013-sin-literales.md`, `historia-018-game-entrega-al-motor-y-refresco.md`
- Desbloquea: 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): BLOCKED
- CA-20 (captura) sin cumplir: no hay captura guardada ni revisada por el usuario (todavía no hay pantallas; la sesión vio una escena de ejemplo y no la guardó). Lo resuelve una captura de esa escena revisada por el usuario, o que el usuario decida aplazarla a la primera historia de pantalla.
- Lo demás está en regla: resto de criterios cubiertos, test `897d277b` antes que feat `e961584b` (arreglo `a49daea8`), build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (deuda TD-414 a TD-417).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
