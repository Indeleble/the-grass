# Historia 019: `Game`: tipografía y glifos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Lista
> **Capa**: Presentación (`Game`)
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/textos-traducibles-019-game-tipografia-y-glifos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 13 y «Requisitos visuales»
**Pruebas**: `pruebas.md`, CA-22
**Requisitos**: TR-idioma-002
**ADR**: ADR-0027 (aprobado); nota del 2026-12-06 (la tipografía por defecto del motor, Open Sans SemiBold, tiene todos los glifos de `es`, comprobación 7 del spike)
**Resumen del ADR**: la tipografía cubre el alfabeto latino con acentos (inglés, español y otros idiomas latinos, y los nombres de las tres listas de colonos); otros alfabetos son cosa de un mod que traiga su tipografía; derecha a izquierda queda fuera del MVP.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/Text/`)
**APIs de Godot**: `Font.HasChar`, `ThemeDB`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda cadena de `en`, `es` y los nombres tiene glifo en la tipografía del juego.
- Prohibido: texto dentro de imágenes; asumir que la tipografía del motor cubre un alfabeto que no sea latino.
- Límite: la comprobación corre en un script de ejecución o prueba headless, no en cada fotograma.

## Criterios de aceptación
- [ ] CA-22: GIVEN la tipografía del juego WHEN se comprueban todos los caracteres de todos los textos de `en` y `es` THEN todos tienen glifo; si falta alguno, el fallo lista el carácter (con su punto de código), la clave y el idioma.
- [ ] CA-22 (nombres): GIVEN las tres listas de nombres de colonos (`colonos/ciclo-de-vida`) WHEN se comprueban sus caracteres THEN todos tienen glifo. **Esta parte se activa cuando existan los archivos de las listas en `data/`**; hasta entonces se prueba con una lista de ejemplo que incluye `ñ`, `á`, `ü` y `ç`, y queda anotado en la historia de la lista de nombres (`[PREGUNTA]` para la principal: la historia de datos de nombres debe citar esta).
- [ ] Texto sin glifo de un mod: GIVEN el texto de un mod con un carácter sin glifo (por ejemplo cirílico) WHEN se carga THEN no es un error de carga ni se oculta el texto; el diagnóstico de la fila del mod (historia 016) lo lista como advertencia: «character without glyph in the game's typeface» (inglés fijo) y el mod puede traer su tipografía.
- [ ] Tipografía fijada: GIVEN el tema del juego THEN la fuente es la configurada (`ThemeDB`/tema del proyecto) y no depende de la del sistema operativo.
- [ ] Función pura: `GlyphCoverageChecker.Missing(IEnumerable<TextEntry>, Func<int,bool> hasGlyph)` devuelve los puntos de código sin glifo (test xUnit con un predicado falso); el adaptador de motor llama a `Font.HasChar`.

## Notas de implementación
- Un carácter de control (`\n`, `\t`) y el espacio sin separación (U+00A0, usado entre número y unidad) cuentan: deben tener glifo o resolverse como espacio.
- El caso límite de derecha a izquierda no se comprueba (fuera del MVP, regla 13).

## Fuera de alcance
- Cambiar la tipografía por una propia (decisión de arte).

## Archivos
- src/Game/Text/GlyphCoverageChecker.cs
- src/Game/Text/FontGlyphProbe.cs
- tests/Presentation.Tests/Text/GlyphCoverageCheckerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `ñ`, `Ñ`, `¿`, `¡`, «», “”, `·`, U+00A0, `⟦`/`⟧` (las marcas de clave ausente).

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: test xUnit de la función pura y ejecución con el MCP de Godot de la comprobación real sobre la tipografía del juego; registro adjunto.
**Fallo inicial** (lo rellena /dev-story): —
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-011-language-po-y-margen-de-crecimiento.md`, `historia-017-game-arranque-de-textos.md`, `historia-018-game-entrega-al-motor-y-refresco.md`
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
