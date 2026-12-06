# Historia 001: Lector de PO del subconjunto

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación (pieza en `Content`)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-po-reader
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (estado: aprobado), reglas 4 y 16
**Pruebas**: `docs/10-sistemas/interfaz/idioma-y-textos/pruebas.md`, CA-25 (parte de Content); forma del PO según ADR-0027 D3 y D9 («Tests», 6)
**Requisitos**: TR-idioma-002, TR-idioma-004, TR-idioma-001
**ADR**: ADR-0027 — Textos traducibles (estado: aprobado), D3, D7, D9; ADR-0026 R8
**Resumen del ADR**: un lector propio en `Content` lee el subconjunto de PO (clave = `msgid`, texto = `msgstr`), valida solo la forma y entrega entradas en tipos de la BCL, con errores en inglés con archivo, línea y clave. No interpreta ICU ni compone.
**Versión del ADR**: 2026-12-05 (notas posteriores del 2026-12-06)
**Ensamblado**: Content (`src/Content/Locale/`, carpeta autorizada por N11)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lector propio del subconjunto de A-0027 D3 (cabecera con `Language` igual a la carpeta y `charset=UTF-8`; `msgid` = clave; `#, fuzzy` o `msgstr` vacío = sin traducir); valida solo la forma; errores en inglés con `archivo:línea [clave] motivo`; entradas `PoEntry` (clave, texto, origen, archivo, línea).
- Prohibido: interpretar ICU, componer, referenciar la librería ICU, `Presentation` o Godot; admitir `msgid_plural`, `msgstr[n]`, `msgctxt` o `.mo`; traducir un error técnico.
- Límite: la carga entra en el presupuesto de ADR-0007 (2 s juego base, 500 ms por mod).

## Criterios de aceptación
*De ADR-0027 D3 y D9 y de `pruebas.md`, acotados a esta historia:*
- [x] Forma admitida: GIVEN un PO con cabecera `Language: es` en la carpeta `es` y `charset=UTF-8`, y entradas con `msgid`/`msgstr` (con continuación de líneas y comentarios `#` y `#.`) WHEN se lee THEN devuelve una `PoEntry` por entrada con clave, texto, origen, archivo y línea de su `msgid`.
- [x] Sin traducir (CA-05, parte de forma): GIVEN una entrada con `msgstr` vacío o marcada `#, fuzzy` WHEN se lee THEN no sale como traducida (queda marcada como sin traducir y no sustituye a nada al fundir, historia 002).
- [x] Rechazos de forma, cada uno con archivo, línea y clave y sin interrumpir la lectura del resto: `msgid_plural`, `msgstr[n]`, `msgctxt`, archivo `.mo`; cabecera ausente, `Language` distinto de la carpeta o charset distinto de UTF-8; clave que no cumple `[a-z0-9_]` en segmentos separados por punto; clave repetida en un mismo origen aunque esté en dos archivos; comentario normal que contiene la palabra `fuzzy`; sintaxis rota (comillas sin cerrar, `msgstr` sin `msgid`).
- [x] CA-25 (parte de Content): GIVEN un error de lectura WHEN se informa THEN su texto está en inglés fijo y no pasa por ningún sistema de traducción (no hay referencia a `Presentation`).
- [x] Tipo de valor y parseo: los errores son `ContentError` (existente) con `Line` y `Key`; formatos admitidos y rechazados los de arriba; el `default` de una entrada de `PoEntry` no existe (el tipo es `record`, sin valor por defecto útil: una `PoEntry` con clave vacía no se produce nunca).
- [x] Rendimiento: sin impacto esperado — lectura de texto lineal; se mide dentro del presupuesto de carga en la historia 017.

## Notas de implementación
- `PoEntry(string Key, string Text, string Origin, string File, int Line)` tal como en «Interfaces» de ADR-0027; tipos de la BCL, sin dependencia de `Presentation`.
- La forma se valida aquí; el significado (huecos, plurales, géneros) es de `Presentation` (historias 003 a 005).
- Todo mensaje de error es una constante en inglés, con comillas simples `'…'` (convención de `ErrorMessages`).
- Un `msgid` con segmentos solo ASCII en minúsculas, dígitos y `_` (D2).

## Fuera de alcance
- Historia 002: fusión por capas y descubrimiento de carpetas de idioma.
- Historias 003 a 005: validación de patrones y significado.

## Archivos
- src/Content/Locale/PoEntry.cs
- src/Content/Locale/PoReader.cs
- src/Content/Locale/PoReadResult.cs
- src/Content/Locale/PoFileParser.cs
- src/Content/Locale/PoKeyShape.cs
- src/Content/Locale/PoMessages.cs
- tests/Simulation.Tests/Content/Locale/PoReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación (la revisión del qa-tester no se hizo: sin subagentes en esta sesión). Valores de frontera a cubrir: archivo vacío, solo cabecera, `msgstr` de varias líneas, clave de un solo segmento, clave con mayúscula (rechazada).

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Simulation.Tests/Content/Locale/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~PoReaderTests"` — los 36 tests de `PoReaderTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas de `PoReader` sin comportamiento).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 2655 pasan, 0 fallan (36 nuevos de `PoReaderTests`); Presentation.Tests 55 pasan · `dotnet build` 0 warnings, 0 errores · `dotnet format --verify-no-changes` sin cambios. Cobertura: forma admitida (`Read_ValidFile_…`, `Read_MultiLineMsgstr_…`, `Read_SingleSegmentKey…`, `Read_OnlyHeader_…`), sin traducir (`Read_EmptyMsgstr_…`, `Read_FuzzyFlag_…`), rechazos (`Read_MsgidPlural_…`, `Read_MsgstrIndex_…`, `Read_Msgctxt_…`, `Read_MoFile_…`, `Read_NoHeader_…`, `Read_LanguageDifferentFromTheFolder_…`, `Read_CharsetNotUtf8_…`, `Read_KeyOutsideTheShape_…`, `Read_RepeatedKey…`, `Read_NormalCommentWithFuzzy_…`, `Read_BrokenSyntax_…`, `Read_AnErrorDoesNotStopTheRest`), CA-25 (`Read_ErrorsAreFixedEnglish…`) y tipo (`PoEntry_HasNoDefault…`). Soak: N/A (no cambia `Simulation`).

## Dependencias
- Depende de: Ninguna
- Desbloquea: 002, 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Content/Locale/*`, `tests/Simulation.Tests/Content/Locale/PoReaderTests.cs` (revisión lean hecha por la misma sesión; build 0 warnings, format OK, 2655+55 tests en verde; test `b26f20b` antes que feat `91120e0`; sin referencias a Godot, `Presentation` ni ICU)
1. **[Resuelta 2026-12-06: ver «Cambio posterior»]** Las líneas `#~` (entradas obsoletas) y `#|` (msgid anterior) que escriben `msgmerge` y Poedit se rechazan como «tipo de comentario no admitido» — Consecuencia: un traductor que use esas herramientas recibe errores de forma en el juego base (bloquea el arranque, ADR-0027 D9 N8) o marca su mod con error, sin haber hecho nada incorrecto — Propuesta: decidir con el usuario (ignorarlas o documentarlas en la guía de traducción, historia 018 o similar); no se ha cambiado porque ADR-0027 D3 no las menciona
2. Las líneas de continuación tras `msgid_plural` se añaden a la clave del `msgid` — Consecuencia: el texto del error de esa entrada muestra una clave errónea (la entrada ya se rechaza, así que no hay pérdida de datos) — Propuesta: deuda (disparador: primera queja de un traductor sobre una clave mal citada)
3. Las entradas rechazadas por sintaxis no registran su clave en el control de repetidas — Consecuencia: una clave repetida donde una de las copias está rota da un solo error (el de sintaxis); al arreglarlo aparece el de repetida en la siguiente carga — Propuesta: descartar
4. **[Resuelta 2026-12-06: ver «Cambio posterior»]** Faltan tests de `#:` (se ignora), de `#~`/`#|` (rechazo) y de un bloque de solo comentarios — Consecuencia: un cambio futuro en `ReadComment` podría romper esos casos sin aviso — Propuesta: arreglar ahora si se decide el punto 1; si no, deuda (disparador: tocar `PoFileParser`)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 6 de 6 · **Desviaciones**: 5 archivos de código de 6 (se añadieron `PoReadResult.cs` y `PoFileParser.cs` a los 4 previstos); versión del manifiesto 2026-12-06c verificada · **Evidencias**: tests de `PoReaderTests`, sin soak (no cambia `Simulation`), sin captura (no es visible)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sección anterior) · **Captura revisada por**: N/A
## Cambio posterior (2026-12-06)
Decisión del usuario: el lector ignora como comentarios las líneas `#~` (entradas obsoletas, también `#~|`) y `#|` (texto anterior) que escriben `msgmerge` y Poedit, en vez de rechazarlas; no cuentan como entrada ni como clave repetida y no abren un bloque. Resuelve las sugerencias 1 y 4 de la revisión. Lo demás de ADR-0027 D3 no cambia (`msgid_plural`, `msgstr[n]`, `msgctxt` y `.mo` siguen prohibidos; un comentario normal con `fuzzy` sigue siendo error).
Test antes que código: `48f4275` (6 tests nuevos, 8 casos en rojo con «comment kind not allowed»); `ReadComment` de `PoFileParser.cs` sale antes de tratar `#~`/`#|`. Verde: `dotnet test TheGrass.sln` — Simulation.Tests 2665 pasan, Presentation.Tests 55 · `dotnet build` 0 warnings · `dotnet format --verify-no-changes` limpio.

## Decisiones fuera del diseño
- API para la historia 002: un `PoReader(origin, language)` por origen, con `Read(file, text)` que devuelve `PoReadResult` (`Translated`, `Untranslated`, `Errors`, `HasErrors`); la lectura de disco y el descubrimiento de carpetas son de 002 (`src/Content/Locale/PoReader.cs`) · se queda, 2026-12-06 [PREGUNTA: aplicada la recomendada]
- Los errores de cabecera usan la línea del `msgid ""` y la clave `Language` o `Content-Type` (cabecera ausente: línea 1, clave vacía); un `.mo` se reconoce por la extensión del nombre, sin leer su contenido (`PoReader.cs`) · se queda [PREGUNTA: aplicada la recomendada]
- `#:` (referencias) se ignora; la palabra `fuzzy` se busca como subcadena sin distinguir mayúsculas en `#` y `#.` (`PoFileParser.cs`) · se queda [PREGUNTA: aplicada la recomendada]
