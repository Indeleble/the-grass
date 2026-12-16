# Historia 019: `Game`: tipografía y glifos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación (`Game`)
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r2-textos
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
- [x] CA-22: GIVEN la tipografía del juego WHEN se comprueban todos los caracteres de todos los textos de `en` y `es` THEN todos tienen glifo; si falta alguno, el fallo lista el carácter (con su punto de código), la clave y el idioma.
- [x] CA-22 (nombres): GIVEN las tres listas de nombres de colonos (`colonos/ciclo-de-vida`) WHEN se comprueban sus caracteres THEN todos tienen glifo. **Esta parte se activa cuando existan los archivos de las listas en `data/`**; hasta entonces se prueba con una lista de ejemplo que incluye `ñ`, `á`, `ü` y `ç`, y queda anotado en la historia de la lista de nombres (`[PREGUNTA]` para la principal: la historia de datos de nombres debe citar esta).
- [x] Texto sin glifo de un mod: GIVEN el texto de un mod con un carácter sin glifo (por ejemplo cirílico) WHEN se carga THEN no es un error de carga ni se oculta el texto; el diagnóstico de la fila del mod (historia 016) lo lista como advertencia: «character without glyph in the game's typeface» (inglés fijo) y el mod puede traer su tipografía.
- [x] Tipografía fijada: GIVEN el tema del juego THEN la fuente es la configurada (`ThemeDB`/tema del proyecto) y no depende de la del sistema operativo.
- [x] Función pura: `GlyphCoverageChecker.Missing(IEnumerable<TextEntry>, Func<int,bool> hasGlyph)` devuelve los puntos de código sin glifo (test xUnit con un predicado falso); el adaptador de motor llama a `Font.HasChar`.

## Notas de implementación
- Un carácter de control (`\n`, `\t`) y el espacio sin separación (U+00A0, usado entre número y unidad) cuentan: deben tener glifo o resolverse como espacio.
- El caso límite de derecha a izquierda no se comprueba (fuera del MVP, regla 13).

## Fuera de alcance
- Cambiar la tipografía por una propia (decisión de arte).

## Archivos
- src/Game/Text/GlyphCoverageChecker.cs
- src/Game/Text/FontGlyphProbe.cs
- src/Game/Text/TextBootstrap.cs (advertencia en la fila del mod)
- src/Game/Text/GameTexts.cs (fija la tipografía y pasa el predicado)
- tests/Presentation.Tests/Text/GlyphCoverageCheckerTests.cs, TextBootstrapTests.cs, Presentation.Tests.csproj

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `ñ`, `Ñ`, `¿`, `¡`, «», “”, `·`, U+00A0, `⟦`/`⟧` (las marcas de clave ausente).

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: test xUnit de la función pura y ejecución con el MCP de Godot de la comprobación real sobre la tipografía del juego; registro adjunto.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests` → 8 casos de `GlyphCoverageCheckerTests` y `ATextOfAModWithoutGlyph_IsAWarningOnTheModAndIsStillShown` con `System.NotImplementedException` o sin advertencia.
**Verde final** (lo rellena /dev-story): 677 de 677; build sin warnings; format sin cambios.
**Comprobación sobre la tipografía real** (editor, headless, sonda temporal borrada; en lugar de `run_script` del MCP):
```
probe font: FontFile 'Open Sans SemiBold' 'SemiBold' systemFallback=False label uses it=Open Sans SemiBold
probe CA-22 en: 22 texts, 464 characters, 0 missing
probe CA-22 es: 26 texts, 502 characters, 0 missing
probe sample 'Íñigo Begoña Agüero Lourenço Álvaro': missing 
probe sample 'ñÑ¿¡«»“”· ': missing 
probe sample '⟦⟧': missing U+27E6 U+27E7
probe sample 'Привет': missing 
probe sample '中': missing U+4E2D
```

## Desviaciones y decisiones
- [PREGUNTA: aplicada la recomendada] La tipografía del juego es la integrada en el motor y se le desactiva el respaldo del sistema operativo (venía activado).
- [PREGUNTA] A la tipografía le faltan `⟦` y `⟧`: una clave ausente se ve con dos recuadros hexadecimales en lugar de las marcas. Opciones: tipografía propia o de apoyo (arte), o cambiar las marcas (especificación).
- El ejemplo de la historia, cirílico, sí tiene glifo en Open Sans; un carácter sin glifo es, por ejemplo, `中`.
- [PREGUNTA] La historia de datos de las listas de nombres de colonos debe citar CA-22.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Game/Text/{GlyphCoverageChecker,FontGlyphProbe,TextBootstrap,GameTexts}.cs`
1. CA-22 sobre la tipografía real no es un test automático, solo la ejecución anotada — Consecuencia: un texto nuevo con un carácter sin glifo no hace fallar nada — Propuesta: deuda (disparador: cuando haya prueba headless del motor en `/smoke-check`).
2. `TextBootstrap.cs` acumula el arranque, los errores y las advertencias (unas 170 líneas) — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: `historia-011-language-po-y-margen-de-crecimiento.md`, `historia-017-game-arranque-de-textos.md`, `historia-018-game-entrega-al-motor-y-refresco.md`
- Desbloquea: —

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): BLOCKED
- CA-22 (nombres) no está comprobado. La historia lo activa cuando existan las listas en `data/`, y existen: `data/settlers/lifecycle/names.jsonc`. Solo se probó una lista de ejemplo. Los nombres usan letras latinas, pero eso no es una prueba. Lo resuelve un `/dev-story` corto que compruebe las tres listas contra la tipografía.
- Lo demás está en regla: resto de criterios cubiertos, test `7c6f135b` antes que feat `7fd81ea9`, build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (deuda TD-413; la sugerencia 2 se descarta). Las comprobaciones en el motor se hicieron con una sonda temporal, no con el MCP.

## CA-22 (nombres) contra las listas reales (2026-12-11, sesión r3-tiempo)
- Test automático: `Ca22_TheRealNameLists_StayInTheLatinBlocksOfTheTypeface` (lee `data/settlers/lifecycle/names.jsonc`; 11 de 11 en `GlyphCoverageCheckerTests`). Es una comprobación de datos sin implementación nueva: pasa a la primera, no hay fallo inicial. No mide la tipografía, solo que los nombres no salen de los bloques latinos que cubre.
- Sobre la tipografía real (Godot headless, sonda GDScript temporal borrada; `ThemeDB.fallback_font` sin respaldo del sistema):
```
probe font: FontFile 'Open Sans SemiBold'
probe CA-22 female_names: 30 names, 170 characters, 0 missing
probe CA-22 male_names: 30 names, 171 characters, 0 missing
probe CA-22 neutral_names: 30 names, 127 characters, 0 missing
```
- Con esto queda resuelto el motivo del bloqueo. La tipografía y las marcas `⟦ ⟧` no cambian.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
