# Historia 013: Sin literales en escenas ni en código

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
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
- [x] (`NoLiteralsInScenesTests`) CA-23 (escenas): GIVEN todos los `.tscn` de `src/Game` WHEN se analizan THEN toda propiedad `text`, `tooltip_text`, `placeholder_text` o `title` no vacía es una clave existente en `en`; un literal como `text = "Aceptar"` o una clave inexistente hace fallar el test con archivo y línea.
- [ ] (**parcial**: 6 creaciones aceptadas en lista cerrada, 4 de ellas claves sin texto en `en`; ver Notas) CA-23 (código): GIVEN `src/Game` y `src/Presentation` WHEN se analiza el código THEN ninguna asignación a una propiedad de texto (`Text`, `TooltipText`, `PlaceholderText`, `Title`) usa un literal, y ningún `TextKey` se crea con una expresión que no sea una constante conocida o un literal que sea clave de `en`.
- [x] (`AMarkedLine…`, `TheDebugExceptions_AreListedForReview`) Excepción anotada: GIVEN una línea marcada `// text-literal-ok: debug` WHEN se analiza THEN se admite solo en código bajo una carpeta de depuración y el test lista las excepciones para revisarlas.
- [x] (`ASampleWith…`, en los dos archivos de test; los huecos del análisis textual están en «Revisión de código») Sin falsos negativos conocidos: GIVEN un test con un `.tscn` y un `.cs` de muestra con literal, concatenación y clave válida THEN el escáner da exactamente los dos fallos y el acierto esperados.
- [x] (`Ca23_NoSceneOfTheGame_HasAHandWrittenText`) Proyecto sin escenas todavía: GIVEN que `src/Game` no tiene `.tscn` aún THEN el test pasa sin error (vacío) y se endurece al llegar las escenas.

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] El análisis del código es textual (expresiones sobre el archivo) y no añade Roslyn ni otra dependencia al proyecto de tests; si resulta frágil, una historia posterior propondrá un analizador de Roslyn.
- Las claves de `en` salen del lector real de PO (historia 001).
- Los `.tscn` se leen como texto: propiedades `clave = "valor"` en secciones `[node …]`.
- Decidido (2026-12-08): el árbol real ya incumple el criterio de claves en 6 sitios. Se aceptan uno a uno en `NoLiteralsInCodeTests.Accepted` (archivo y expresión), y `EveryAcceptedCreation_StillExists` falla si una entrada sobra: `value` en `TextKey.cs` y `key` en `TextCatalogue.cs` (usos internos legítimos: claves que vienen de los PO), y `ui.calendar.date`, `date_time`, `time` y `year` en `WorldDateFormatter.cs` (sin texto en `en`). No se ha tocado `data/` ni `src/`.
- Decidido (2026-12-08): valen las claves del código (`ui.calendar.date`, `date_time`, `time`, `year`).
- Decidido (2026-12-08): «carpeta de depuración» es cualquier carpeta llamada `Debug`; la marca es el comentario exacto `// text-literal-ok: debug` en la línea donde empieza la asignación o la creación.
- Decidido (2026-12-08): «constante conocida» es una `const string` del mismo archivo cuyo valor es clave de `en`.
- Decidido (2026-12-08): a una propiedad de texto no se le asigna ningún literal, ni siquiera una clave válida; se admite `""`. `nameof` cuenta como literal.
- Decidido (2026-12-08): en las escenas también se revisan los textos de los menús (`popup/item_0/text`).

## Criterio aplazado
- **CA-23 (código), parte de `ui.calendar.*`.** Historia dueña: una historia futura, **aún sin crear**, que escriba los textos `ui.calendar.date`, `date_time`, `time` y `year` en `data/locale/en` y `es` y quite sus 4 entradas de `NoLiteralsInCodeTests.Accepted` (el test falla si quedan y ya no hacen falta). Las otras 2 aceptaciones (`TextKey.cs`, `TextCatalogue.cs`) se quedan.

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 550 (Presentation) y 3425 (Simulation) en verde, 0 fallos; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio. Soak no aplica (no toca la simulación).
**Fallo inicial del arreglo de la revisión**: `AnUnpairedQuoteInADirective_DoesNotHideTheNextLines` (2 casos) → `Assert.Single() Failure: The collection was empty` (commit `5e2748a7`, antes que `f25951f5`).

## Dependencias
- Depende de: `historia-001-lector-de-po.md`, `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-011-language-po-y-margen-de-crecimiento.md`
- Desbloquea: 018, 020

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica: no toca la simulación.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: solo tests.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los 4 de `tests/Presentation.Tests/Architecture/` (revisión hecha por la misma sesión, sin subagente)
1. El análisis textual no ve un `new("…")` sin tipo evidente (colecciones de `TextKey`, ternario, `return`, argumento de un método que no sea `Text`, `Format` o `FormatCounted`) — Consecuencia: una clave inexistente pasa el test y el jugador ve `⟦clave⟧` — Propuesta: deuda (disparador: primera historia que cree claves así, o el analizador de Roslyn de las notas)
2. No se revisan los textos pasados por método (`AddItem("…")`, `SetItemText`, `SetText`) — Consecuencia: un literal visible pasa el test — Propuesta: deuda (disparador: primera historia de interfaz en `src/Game`)
3. Las dos aceptaciones permanentes valen para cualquier `value` de `TextKey.cs` y cualquier `key` de `TextCatalogue.cs` — Consecuencia: otra clave construida en esos archivos con ese nombre de variable no se detecta — Propuesta: descartar
4. Las excepciones de depuración solo se ven con `--logger "console;verbosity=detailed"` — Consecuencia: nadie las revisa en una ejecución normal; hoy no hay ninguna — Propuesta: deuda (disparador: primera marca `text-literal-ok`)
5. `SourceLiteralScanner.cs` pasa de 300 líneas contando la clase anidada `MaskedSource` — Consecuencia: ninguna — Propuesta: descartar (separarla añade un archivo fuera de la historia)

Decidido (2026-12-08): 1, 2 y 4 a deuda (TD-197, TD-198, TD-199); 3 y 5 descartadas.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 4 de 5 (aplazado: CA-23 código, parcial; ver «Criterio aplazado») · **Desviaciones**: las 6 aceptaciones de la lista cerrada; ningún archivo fuera de `## Archivos` · **Evidencias**: tras traer `main`, `dotnet test TheGrass.sln` → 550 (Presentation) y 3479 (Simulation) en verde; build sin warnings; format limpio; soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Las seis decisiones marcadas «Decidido (2026-12-08)» en «Notas de implementación» · se quedan, 2026-12-08
