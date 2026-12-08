# Historia 016: Advertencias de textos por mod y recorrido con mods

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-textos-016
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 14 y 4; casos límite 3, 5, 6, 7 y 16
**Pruebas**: `pruebas.md`, CA-08, CA-09 (diagnóstico), CA-10, CA-33
**Requisitos**: TR-idioma-003, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D8, D9; ADR-0021 (aprobado), D4 y D9 (rutas del `data/` de un mod y huella)
**Resumen del ADR**: un mod puede dar textos, corregir los del juego, añadir idiomas y traducir otro mod; la unidad de fusión es (idioma, clave), gana el último en el orden de carga; un error de forma marca el mod entero, uno de significado descarta solo esa entrada; el género sin redeclarar se hereda y se anota; un mod que cierra un ciclo de respaldo se ignora sin tocar los idiomas del juego base.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`); los tests recorren `Content` → `Presentation`
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: avisos agrupados por mod con el detalle de cada fallo; texto de respaldo sin diálogos; los `.po` de un mod entran en su huella.
- Prohibido: que un mod haga fallar al juego base; mostrar errores técnicos traducidos.
- Límite: presupuesto de carga de 500 ms por mod (ADR-0007).

## Criterios de aceptación
- [x] CA-08: GIVEN dos mods que definen el mismo idioma WHEN se cargan THEN se funden por clave y gana el último en el orden de carga (recorrido completo `Content` → catálogo); invertir el orden invierte el ganador; una entrada `#, fuzzy` o vacía del último no sustituye a nada.
- [x] CA-09 (diagnóstico): GIVEN un mod que cambia el nombre de un recurso sin repetir su género WHEN se carga THEN el texto de las frases usa el género anterior y el informe del mod contiene una advertencia «género heredado» con la clave y el archivo.
- [ ] **(APLAZADO a la historia de corrección, TD-135)** CA-10: GIVEN un mod con una entrada de significado incorrecto (plural sin `other`, o un parámetro que el juego no entrega) WHEN se carga THEN esa entrada se descarta, se usa el texto anterior y el informe del mod la lista con archivo, línea y clave; un archivo mal formado marca el mod entero con error y el juego base queda intacto.
- [x] CA-33: GIVEN un mod que declara un idioma cuyo respaldo cierra un ciclo con otro WHEN arranca THEN ese mod se marca con error, su aportación al respaldo se ignora y los idiomas del juego base siguen disponibles en el selector; el motivo sale en el informe.
- [x] Informe por mod: GIVEN varios mods WHEN se pide el informe THEN `ModTextReport` agrupa por mod advertencias (`Warning`) y errores (`Error`) en orden de carga, sin duplicados, con mensajes en inglés fijo (no se traducen, CA-25) y un resumen de «fallos de textos: N» para el gestor de mods; un mod sin fallos no aparece.
- [x] Contenido de un mod sin nombre en `en`: GIVEN un contenido de un mod con `name` solo en `es` WHEN se carga THEN no bloquea el mod; se ve `⟦clave⟧` y queda en el informe como advertencia (D8).
- [x] Tipo de valor y parseo: `ModTextReport` es de solo lectura; `default` es un informe vacío; un origen sin mod (juego base) nunca produce informe de mod.

## Notas de implementación
- Los diagnósticos de `Content` (002) y de `Presentation` (004, 005, 006) comparten el origen del mod; el informe los une sin leer archivos.
- La huella (ADR-0021 D9) y el aviso «el contenido del mod ha cambiado» son de la épica de mods; aquí solo se comprueba que un `.po` de mod está dentro de la ruta que la huella recorre.

## Fuera de alcance
- La marca visible en la fila del mod (historia 022).

## Archivos
- src/Presentation/Text/ModTextReport.cs
- src/Presentation/Text/ModTextReportBuilder.cs
- tests/Presentation.Tests/Text/ModTextEndToEndTests.cs
- tests/Presentation.Tests/Text/ModTextReportTests.cs
- tests/Presentation.Tests/Text/Fixtures/mods/ (PO de prueba)

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: tres mods con el mismo idioma, un mod solo de textos, mod con `language.po` sin nombre, ciclo A → B → A con A del juego base y B de un mod.

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: test xUnit que ejecuta el recorrido completo con mods de prueba y lo hace verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ModText"` con solo las firmas → `Con error: 21, Superado: 1, Total: 22`. Motivo: `System.NotImplementedException` en `ModTextReportBuilder.Add` y `ModTextReport.get_Mods`. El que pasa (`ThePoFilesOfAMod_AreInsideItsDataFolder`) solo comprueba la ruta de la huella sobre código ya existente.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 512 pasan, 0 fallan (al final 2 omitidos); Simulation 3425 pasan. `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio. Sin soak (no cambia la simulación) ni captura (sin parte visible).
**Cobertura**: CA-08, CA-09, CA-33 y contenido sin `en` en `ModTextEndToEndTests`; informe por mod y tipo de valor en `ModTextReportTests`. **CA-10 queda sin marcar**: descarte, informe y archivo mal formado están cubiertos; «se usa el texto anterior» no se cumple (`Ca10_ADiscardedEntry_ShowsTheEarlierText`, omitido; sin `Skip` falla: esperado «1 pieza», obtenido «1 piece»).

## Decisiones propias y desviaciones
- Decidido (2026-12-08): TD-135 y el bug de arranque (TD-200), opción **B**. `LocaleMerger` conservará las entradas sustituidas y `EntryValidator` usará como referencia el inglés del juego base, no el ya fundido con los mods. Toca `src/Content/Locale/`, `EntryValidator` y `TextCatalogue`: va en una historia de corrección nueva, en sesión aparte, que crea la sesión principal.
- Decidido (2026-12-08): el resumen «fallos de textos: N» es solo el número `ModTextSection.FailureCount` (errores + advertencias); la frase la compone la 022 con claves de `data/locale/`.
- Decidido (2026-12-08): un mod que no esté en el orden de carga se informa al final en vez de perderse; un diagnóstico sin origen (los de ejecución del catálogo) no entra en el informe.
- Presentation no ve `Content`: el informe recibe los avisos de `Content` como `ModTextIssue`; el mapeo desde `LocaleNotice` está hoy solo en el test.
- Bug encontrado, no arreglado (fuera de reclamos): un mod que reescribe en `en` una frase sin uno de sus huecos hace que la entrada `es` **del juego base** dé `UnknownParameter` y bloquee el arranque (`AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame`, omitido).
- Versión del manifiesto actualizada de 2026-12-06c a 2026-12-07f.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: CHANGES REQUIRED · Archivos: ModTextReport.cs, ModTextReportBuilder.cs y sus tests
Obligatorios (ninguno en los archivos de esta historia; los dos necesitan ampliar el alcance):
- A. Un mod puede bloquear el arranque del juego base al reescribir una frase `en` (`EntryValidator.CheckParameters` usa el `en` ya fundido como referencia) — Consecuencia: el jugador con ese mod no puede arrancar; contradice ADR-0027 D9 y el manifiesto.
- B. CA-10 «se usa el texto anterior» sin cumplir (TD-135) — Consecuencia: el jugador ve inglés, o `⟦clave⟧`, en vez del texto del juego. Relacionado: en una entrada `en` de un mod, un parámetro que el juego no entrega no se detecta (la referencia es ella misma).
Sugerencias:
1. El mapeo `LocaleNotice` → `ModTextIssue` solo existe en el test — Consecuencia: si `Game` lo omite, faltan en el informe los archivos mal formados y el género heredado — Propuesta: deuda (disparador: textos-traducibles 017).
2. `ModTextIssue.Kind` es texto y junta dos enumerados — Consecuencia: la 022 elegiría la línea comparando cadenas y un renombrado no daría error — Propuesta: deuda (disparador: textos-traducibles 022).
3. `FailureCount` cuenta dos fallos del mismo tipo y clave con distinto detalle; `pantallas.md` §2 (borrador) los muestra una vez — Consecuencia: el número puede superar las líneas visibles — Propuesta: deuda (disparador: textos-traducibles 022).

Resolución (2026-12-08, decisión del usuario): los obligatorios A (TD-200) y B (TD-135) pasan a la historia de corrección; el veredicto de la revisión no cambia. Sugerencias 1, 2 y 3 anotadas como TD-201, TD-202 y TD-203.

## Dependencias
- Depende de: `historia-002-fusion-por-capas-y-descubrimiento.md`, `historia-005-validador-de-entradas.md`, `historia-008-concordancia-contenido-colonos-grupos.md`
- Desbloquea: 017, 022

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica: no la toca.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica: sin parte visible.)
- [ ] /revisar-codigo aprobado. (CHANGES REQUIRED; obligatorios aplazados por decisión del usuario.)

## Notas de cierre
**Cerrada**: 2026-12-08 · **Veredicto de /story-done**: BLOCKED, cerrada igualmente por decisión del usuario aceptando las desviaciones · **Criterios**: 6 de 7 (aplazado: CA-10, «se usa el texto anterior», TD-135, a la historia de corrección)
**Desviaciones**: CA-10 aplazado; /revisar-codigo CHANGES REQUIRED con sus dos obligatorios fuera de los archivos de la historia (TD-135 y TD-200).
**Tests omitidos** (se quedan así hasta la historia de corrección, en `tests/Presentation.Tests/Text/ModTextEndToEndTests.cs`):
- `Ca10_ADiscardedEntry_ShowsTheEarlierText` → TD-135
- `AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame` → TD-200
**Evidencias** (tras `git merge main`): build sin warnings; `dotnet test TheGrass.sln` → Simulation 3479 pasan, Presentation 571 pasan y 2 omitidos; `dotnet format --verify-no-changes` limpio; `test(…)` (858dcfed) antes que `feat(…)` (9b5e7ccf).
**Revisión**: /revisar-codigo CHANGES REQUIRED · **Captura revisada por**: N/A · **Soak**: N/A

## Decisiones fuera del diseño
- «Fallos de textos: N» es solo el número (`ModTextSection.FailureCount`) (`src/Presentation/Text/ModTextReport.cs`) · se queda, 2026-12-08
- Un mod fuera del orden de carga se informa al final; los diagnósticos sin origen no entran en el informe (`src/Presentation/Text/ModTextReportBuilder.cs`) · se queda, 2026-12-08
