# Historia 020: `Game`: pseudoidioma en escena y nombre recortable

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Lista
> **Capa**: Presentación (`Game`)
> **Tipo**: UI
> **Estimación**: M
> **Rama**: historia/textos-traducibles-020-game-pseudoidioma-y-nombre-recortable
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
- [ ] CA-20 (activación): GIVEN la opción de pruebas `--pseudo-language` (argumento de línea de comandos, no visible al jugador) WHEN arranca el juego THEN el catálogo usa el pseudoidioma (historia 010) con el margen real de `data/` y los controles se recomponen como en un cambio de idioma.
- [ ] CA-20 (comprobación): GIVEN el pseudoidioma con `text_growth_margin_pct` = 40 WHEN se recorre cada pantalla existente THEN un comprobador de maquetación recorre el árbol de controles y no encuentra ningún `Control` visible que se superponga a otro ni salga del rectángulo de la pantalla; el fallo lista los dos controles y la pantalla; con ninguna pantalla todavía, el comprobador pasa en vacío y se prueba con una escena de ejemplo.
- [ ] CA-20 (captura): GIVEN cada pantalla existente en pseudoidioma THEN hay una captura con godot-mcp-runtime revisada por el usuario; cada historia de UI posterior repite esta captura en su evidencia.
- [ ] CA-21: GIVEN un nombre propio que no cabe en su control WHEN se muestra THEN se recorta con puntos suspensivos y la descripción emergente enseña el nombre completo; en una lista no se parte en dos líneas (control `TruncatedNameLabel`).
- [ ] Pseudoidioma no visible: GIVEN el selector de idioma THEN el pseudoidioma no se ofrece (historia 010/014).
- [ ] Lógica probable en xUnit: `LayoutOverlapChecker.Find(IEnumerable<Rect2Like>)` (rectángulos con índice) devuelve los pares que se solapan o salen del área; se prueba con rectángulos de ejemplo, sin motor.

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
- tests/Presentation.Tests/Text/LayoutOverlapCheckerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: dos controles que se tocan por el borde (no es solape), control parcialmente fuera, nombre de 40 caracteres, nombre con `{`.

## Evidencias
**Tipo**: UI · **Exigido**:
- UI: test xUnit de la función de solapes; captura con godot-mcp-runtime de cada pantalla en pseudoidioma, revisada por el usuario (CA-20 y CA-21).
**Fallo inicial** (lo rellena /dev-story): —
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-010-pseudoidioma.md`, `historia-013-sin-literales.md`, `historia-018-game-entrega-al-motor-y-refresco.md`
- Desbloquea: 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
