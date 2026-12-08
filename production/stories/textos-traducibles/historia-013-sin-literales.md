# Historia 013: Sin literales en escenas ni en código

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación (pruebas de arquitectura)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-textos-013
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 16 y «Requisitos visuales»; TR-idioma-005
**Pruebas**: `pruebas.md`, CA-23
**Requisitos**: TR-idioma-005
**ADR**: ADR-0027 (aprobado), «Tests» 3 y 4; D2
**Resumen del ADR**: toda propiedad `text`, `tooltip_text`, `placeholder_text` o `title` no vacía de los `.tscn` es una clave de `en`; `src/Game` y `src/Presentation` no asignan literales a propiedades de texto ni piden claves que no sean constantes conocidas. Excepción anotada: depuración.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: tests (`tests/Presentation.Tests/Architecture/`)
**APIs de Godot**: Ninguna (el test lee texto de archivos; no carga Godot)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda cadena que ve el jugador es una clave; lo comprueba un test.
- Prohibido: literal visible en una escena o en código de `Game` o `Presentation`; clave construida por concatenación.
- Límite: el test corre en la suite normal, en segundos.

## Criterios de aceptación
- [ ] CA-23 (escenas): GIVEN todos los `.tscn` de `src/Game` WHEN se analizan THEN toda propiedad `text`, `tooltip_text`, `placeholder_text` o `title` no vacía es una clave existente en `en`; un literal como `text = "Aceptar"` o una clave inexistente hace fallar el test con archivo y línea.
- [ ] CA-23 (código): GIVEN `src/Game` y `src/Presentation` WHEN se analiza el código THEN ninguna asignación a una propiedad de texto (`Text`, `TooltipText`, `PlaceholderText`, `Title`) usa un literal, y ningún `TextKey` se crea con una expresión que no sea una constante conocida o un literal que sea clave de `en`.
- [ ] Excepción anotada: GIVEN una línea marcada `// text-literal-ok: debug` WHEN se analiza THEN se admite solo en código bajo una carpeta de depuración y el test lista las excepciones para revisarlas.
- [ ] Sin falsos negativos conocidos: GIVEN un test con un `.tscn` y un `.cs` de muestra con literal, concatenación y clave válida THEN el escáner da exactamente los dos fallos y el acierto esperados.
- [ ] Proyecto sin escenas todavía: GIVEN que `src/Game` no tiene `.tscn` aún THEN el test pasa sin error (vacío) y se endurece al llegar las escenas.

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] El análisis del código es textual (expresiones sobre el archivo) y no añade Roslyn ni otra dependencia al proyecto de tests; si resulta frágil, una historia posterior propondrá un analizador de Roslyn.
- Las claves de `en` salen del lector real de PO (historia 001).
- Los `.tscn` se leen como texto: propiedades `clave = "valor"` en secciones `[node …]`.

## Fuera de alcance
- Análisis de `Simulation` y `ModApi` (ya los cubre el test de arquitectura de ADR-0011; esta historia no los toca).

## Archivos
- tests/Presentation.Tests/Architecture/SceneTextScanner.cs
- tests/Presentation.Tests/Architecture/SourceLiteralScanner.cs
- tests/Presentation.Tests/Architecture/NoLiteralsInScenesTests.cs
- tests/Presentation.Tests/Architecture/NoLiteralsInCodeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `text = ""` (permitido), `text = "ui.menu.start"` (clave válida), `Text = $"x {y}"` (interpolación: fallo), comentario con una cadena, `nameof`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Architecture/`, escrito antes que la implementación (el escáner) y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~Tests.Architecture"` con los dos escáneres vacíos (no devuelven nada) → `Con error: 35, Superado: 22, Total: 57`. Los fixtures en línea contienen las violaciones y el escáner no las ve:
- `ASampleWithALiteralAMissingKeyAndAValidKey_…` y `ASampleWithALiteralAConcatenationAndAValidKey_…`: se esperaban dos fallos y salen cero.
- `EveryTextProperty_IsChecked`, `ALiteralGivenToATextProperty_Fails`, `AKeyThatIsNotAKnownEnglishKey_Fails`: `Assert.Single() Failure: The collection was empty`.
- `EveryAcceptedCreation_StillExists`: `Remove from 'Accepted': (src/Presentation/Text/TextKey.cs, value), … "ui.calendar.year")`.
- Los 22 que pasan son los casos que deben aceptarse y los dos recorridos del árbol real, que sin escáner no comprueban nada.
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-001-lector-de-po.md`, `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-011-language-po-y-margen-de-crecimiento.md`
- Desbloquea: 018, 020

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
