# Historia 006: Catálogo: respaldo por clave y `[[clave]]`

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-texto-validadores
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 4, casos límite 1 y 2, regla 16
**Pruebas**: `pruebas.md`, CA-05, CA-06, CA-25 (parte de Presentation)
**Requisitos**: TR-idioma-002
**ADR**: ADR-0027 (aprobado), D3, D6 y «Interfaces»; nota posterior 2026-12-06 (Godot pinta la propia clave si no existe: `[[clave]]` la pone `Presentation`)
**Resumen del ADR**: `ITextCatalogue` resuelve cada texto por clave: idioma activo → `language.fallback` (sin ciclos) → `en`; si falta también en `en`, devuelve `[[clave]]` y anota un diagnóstico, nunca texto vacío ni excepción. `StaticTexts(language)` entrega los textos sin parámetros ya resueltos para volcarlos al motor.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITextCatalogue` (`SelectLanguage`, `Text`, `Format`, `StaticTexts`); respaldo por clave; `[[clave]]` y diagnóstico, nunca vacío ni excepción.
- Prohibido: leer archivos; mostrar un ID como texto del juego; traducir un error técnico.
- Límite: resolver una clave es una búsqueda (diccionarios por idioma).

## Criterios de aceptación
- [x] CA-05 (`Ca05_*`; el `#, fuzzy` ya lo filtra el lector PO, historia 001): GIVEN una clave ausente, vacía o `#, fuzzy` en `es` y presente en `en` WHEN se pide THEN sale el texto de `en` sin marca visible y hay un diagnóstico de «traducción que falta» (nunca error al arrancar).
- [x] CA-06 (`Ca06_KeyAbsentEverywhere_ReturnsTheMarkedKeyAndDoesNotThrow`): GIVEN una clave ausente en `es` y en `en` WHEN se pide THEN sale `[[clave]]`, hay un diagnóstico y no se lanza ninguna excepción.
- [x] Cadena de respaldo (`FallbackChain_*`, `LanguageChain_NeverRepeatsALanguage…`): GIVEN `pt-BR` con `language.fallback = pt` y `pt` con respaldo `en` WHEN falta una clave en `pt-BR` THEN prueba `pt`, luego `en`, en ese orden (estados y transiciones de la especificación).
- [x] `StaticTexts(language)` (`StaticTexts_*`): devuelve todos los textos sin parámetros con su respaldo ya resuelto, y sin las entradas con parámetros ni los `.gender`; para una clave sin texto en ningún idioma no sale ninguna entrada (la marca `[[clave]]` solo se pone al pedir una clave concreta, para que el motor la devuelva por su cuenta, historia 018).
- [x] CA-25 (parte de Presentation) (`Ca25_TechnicalDiagnosticsNeverTravelThroughTheCatalogue`, `MissingKeyDiagnostic_IsAFixedEnglishSentence`): GIVEN un error técnico (carga de datos, mod, excepción, diagnóstico) WHEN se informa THEN el mensaje es una cadena inglesa fija y no pasa por `ITextCatalogue` (test de que ningún `TextDiagnostic` ni error usa claves); y un ID de contenido nunca se muestra como texto.
- [x] Tipo de valor y parseo (`TextKey_*`, `DefaultTextKey_*`): `TextKey(string Value)` (record struct); `new TextKey("")` o con segmentos no ASCII lanza `ArgumentException`; `default(TextKey)` es la clave vacía y `Text(default)` devuelve `[[]]` con diagnóstico, no lanza.
- [x] Rendimiento (diccionarios por idioma; sin test de tiempo): resolver una clave en O(1) por idioma de la cadena; sin impacto esperado en el paso de simulación (no se llama desde él).

## Notas de implementación
- Los diagnósticos se acumulan en una lista que `Game` y el gestor de mods leen (historia 016); no se escriben a consola desde `Presentation`.
- `Format` se implementa en las historias 007 y 008; aquí `Format` sin parámetros equivale a `Text`.
- El idioma por defecto del catálogo antes de `SelectLanguage` es `en` (fijo por ADR-0027 D3 y CLAUDE.md; no es un parámetro).

## Fuera de alcance
- Historia 007: composición con parámetros y cultura.
- Historia 014: qué idioma se elige.

## Archivos
- src/Presentation/Text/ITextCatalogue.cs
- src/Presentation/Text/TextCatalogue.cs
- src/Presentation/Text/TextKey.cs
- src/Presentation/Text/LanguageChain.cs
- src/Presentation/Text/TextDiagnostic.cs (tipos `MissingTranslation` y `MissingKey`)
- tests/Presentation.Tests/Text/TextCatalogueFallbackTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: clave con `msgstr` vacío en la capa del mod pero traducida en la del juego (gana la del juego, historia 002); idioma sin respaldo declarado.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TextCatalogueFallbackTests"` — 24 de 25 fallan: `System.NotImplementedException : The method or operation is not implemented.` (14, firmas vacías de `TextCatalogue` y `LanguageChain`), `Assert.Throws() Failure: No exception was thrown` (8, `TextKey` sin validación) y `Assert.Equal() Failure: Strings differ` (`default(TextKey).Value` es nulo en vez de vacío).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation.Tests 182 pasan, Simulation.Tests 2813 pasan, 0 fallan; `dotnet build` 0 advertencias; `dotnet format --verify-no-changes` OK. Historial: `test(…-006)` → `feat(…-006)` → docs.

## Dependencias
- Depende de: `historia-004-validador-de-metadatos-y-respaldo.md`, `historia-005-validador-de-entradas.md`
- Desbloquea: 007, 008, 009, 014, 015, 018

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, ver abajo).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ITextCatalogue.cs, TextCatalogue.cs, TextKey.cs, LanguageChain.cs, TextDiagnostic.cs
1. `StaticTexts` entrega el patrón tal cual: un texto sin parámetros con `''` o `'{'` sale con los apóstrofos sin resolver — Consecuencia: el jugador vería `It''s` en un texto estático volcado al motor — Propuesta: arreglar ahora en la 007 (`StaticTexts` debe componer cada texto con el compositor) — **resuelta en la 007** (`StaticTexts` compone) 
2. Una entrada de mod descartada (historia 005) deja el respaldo por idioma, no «el texto anterior» de la capa base que pide el caso límite 7, porque la fusión de la 002 solo conserva la entrada ganadora — Consecuencia: un mod con una plantilla rota sobre un texto del juego en `es` muestra el texto en `en`, no el de `es` — Propuesta: decisión de la principal (la 002 tendría que conservar la entrada sustituida) / deuda (disparador: historia 016)
3. `ITextCatalogue` aún no tiene `Format` (el manifiesto la lista) — Consecuencia: ninguna hasta la 007, que trae `TextArguments` y la añade — Propuesta: arreglar en la 007 — **resuelta en la 007** (`Format`)
4. `SelectLanguage` lanza `ArgumentException` con un idioma no instalado — Consecuencia: la 014 debe elegir siempre entre los idiomas ofrecidos (regla 15 de la especificación) — Propuesta: descartar (decisión de la 014)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 7 de 7 · **Desviaciones**: `Format` pospuesto a la 007 (depende de `TextArguments`); sin fusión en `main` · **Evidencias**: 182 tests de Presentation en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Los diagnósticos de ejecución se anotan una vez por (tipo, idioma, clave); «traducción que falta» es `Warning` y «clave sin texto» es `Error` sin bloquear (`TextCatalogue.Report`) · se queda, 2026-12-06
- Las entradas `language.*` no son textos del catálogo: pedirlas da `[[clave]]` (los metadatos salen de `LanguageMetadata`) · se queda, 2026-12-06
- El constructor del catálogo recibe las entradas, los metadatos y las entradas descartadas por la 005 · se queda, 2026-12-06
- Una clave válida son segmentos `[a-z0-9_]` separados por puntos (`TextKey`) · se queda, 2026-12-06
