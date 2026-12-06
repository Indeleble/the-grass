# Historia 007: Cultura explícita y composición con parámetros

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-texto-validadores
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 3 (normalización del código), 9; caso límite 10
**Pruebas**: `pruebas.md`, CA-04 (parte de normalización de la cultura), CA-15, CA-17, CA-27
**Requisitos**: TR-idioma-002, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D4 y «Librería ICU para .NET»; notas posteriores del 2026-12-06 (normalización a BCP 47; cultura explícita; excepciones que se capturan)
**Resumen del ADR**: `Presentation` crea para cada idioma un `CultureInfo` explícito con el formato de número de la cultura invariante y los separadores de `language.po`; nunca usa la cultura actual. Se usa una única instancia de `MessageFormatter(useCache: true)` y `FormatMessage(pattern, args, culture)`. Si la composición falla (parámetro que falta, valor de tipo equivocado) se pinta `⟦clave⟧` y se anota un diagnóstico.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cultura explícita en cada llamada; `new CultureInfo(<bcp47>, useUserOverride: false)` con `NumberFormat` clonado de la invariante; `pt_BR` → `pt-BR` antes de crear la cultura; capturar `VariableNotFoundException`, `MessageFormatterException`, `FormatterNotFoundException`, `UnsupportedFormatStyleException` y `FormatException`.
- Prohibido: `MessageFormatter.Format` estático; cultura `null` o actual; construir un patrón con valores dentro; concatenar trozos traducidos.
- Límite: resultados idénticos con la cultura de la máquina cambiada.

## Criterios de aceptación
- [x] CA-04 (normalización) (`TextCultureTests.Ca04_*`): GIVEN el código de carpeta `pt_BR` WHEN se crea la cultura THEN se normaliza a `pt-BR` y `CultureInfo.Name` es `pt-BR` (no otra cultura); `en` y `es` se crean tal cual; un código vacío o con caracteres que no sean `[A-Za-z0-9_-]` lanza `ArgumentException`.
- [x] CA-17 (`Ca17_TheNumberDoesNotDependOnTheMachineCulture`, `Ca17_TheSeparatorsComeFromTheLanguageFile`): GIVEN el idioma activo `es` o `en` y la cultura de la máquina cambiada a otras siete (p. ej. `de-DE`, `fr-FR`, `tr-TR`, `ar-SA`) WHEN se compone `{x, number}` con 1234.5 THEN sale `1,234.5` siempre; los separadores salen de `language.po`, no de la cultura.
- [x] CA-27 (`Ca27_*`): GIVEN `{count, plural, one {{count, number} colono} other {{count, number} colonos}}` WHEN `count` es 1 y 3 THEN salen «1 colono» y «3 colonos»; con el equivalente inglés salen «1 settler» y «3 settlers».
- [x] Categorías CLDR (`Categories_*`): GIVEN `en`, `es`, `pt-BR` WHEN se piden las categorías de plural que devuelve la librería THEN coinciden con las declaradas en `language.plural_categories` (incluida `many` opcional en `es`) y un idioma que la librería no conoce se detecta (no cae en silencio en solo `other`).
- [x] CA-15 (`Ca15_AValueIsInsertedAsIsAndNeverInterpretedAsAPattern`): GIVEN un parámetro de texto con valor `O'Neil {x}` WHEN se compone una frase con él THEN el valor sale tal cual (no se interpreta como patrón, ni el apóstrofo ni las llaves); el patrón no se construye nunca con valores dentro.
- [x] Fallo de composición (`AMissingParameter_*`, `TextWhereANumberIsExpected_*`, `TryCompose_CatchesEveryExceptionTheLibraryRaises`; la jerarquía la fija `MessageFormatExceptionsTests`): GIVEN un parámetro que falta, o un texto donde se espera un número WHEN se compone THEN devuelve `⟦clave⟧`, anota un `TextDiagnostic` y no lanza (se captura toda la jerarquía de excepciones de la librería; un test la fija).
- [x] Tipo de valor y parseo (`Arguments_*`): `TextArguments` (diccionario de nombre a valor, nombres `[a-z0-9_]+`; `ArgumentException` con un nombre inválido o repetido; el sufijo `_gender`/`_sex` lo reserva el compositor, historia 008, y se rechaza en un argumento propio). Valores admitidos: texto, `int`, `long`, `decimal`, cantidad ya formateada (historia 009). `double` y `float` se rechazan con `ArgumentException`: «pasar `decimal` ya redondeado a los decimales que se enseñan» (ADR-0027 D4). `default(TextArguments)` es vacío.
- [x] Rendimiento (el diccionario de argumentos se escapa una vez en `TextArguments.Of`; no se mide tiempo en esta historia): composición con la caché de la librería, del orden de microsegundos por frase (medido 2,5–2,9 µs en el spike); sin asignaciones por frase más allá de la cadena de salida. No se llama desde el paso de simulación.

## Notas de implementación
- `Format(key, args)` completa la interfaz de la historia 006; `Format` sin parámetros sigue igual que `Text`.
- Los diagnósticos usan el mismo almacén que 006; los mensajes son cadenas inglesas fijas (CA-25).
- El uso desde varios hilos no está medido (nota del ADR): se documenta que `Format` se llama desde el hilo de presentación y no se promete más.

## Fuera de alcance
- Historia 008: `X_gender`, `X_sex`, contenido y colonos.
- Historia 009: cantidades con unidad y fecha.

## Archivos
- src/Presentation/Text/TextCulture.cs
- src/Presentation/Text/TextArguments.cs
- src/Presentation/Text/MessageComposer.cs
- src/Presentation/Text/TextCatalogue.cs (cambia)
- src/Presentation/Text/ITextCatalogue.cs (cambia: `Format`)
- src/Presentation/Text/TextDiagnostic.cs (cambia: `CompositionFailed`)
- tests/Presentation.Tests/Text/TextCultureTests.cs
- tests/Presentation.Tests/Text/MessageComposerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `count` = 0, 1, 2, 11, 21 (plural de `es`), 1.5 con `decimal`, `pt_BR` con y sin guion bajo, valor con `''`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~MessageComposerTests|FullyQualifiedName~TextCultureTests"` — los 54 tests fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas vacías de `TextCulture`, `TextArguments`, `MessageComposer` y `TextCatalogue.Format`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation.Tests 236 pasan, Simulation.Tests 2813 pasan, 0 fallan; `dotnet build` 0 advertencias; `dotnet format --verify-no-changes` OK. Historial: `test(…-007)` → `feat(…-007)` → `refactor(…-007)` → docs. El test de CA-15 falló en verde por una conducta de la librería (colapsa `''` también en los valores) y se corrigió en la implementación.

## Dependencias
- Depende de: `historia-003-messageformat-y-validador-de-patrones.md`, `historia-006-catalogo-con-respaldo-por-clave.md`
- Desbloquea: 008, 009, 014, 015, 018

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, ver abajo).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TextCulture.cs, TextArguments.cs, MessageComposer.cs, TextCatalogue.cs, ITextCatalogue.cs, TextDiagnostic.cs
1. La cultura de cada idioma se crea en el primer `Format`, y `UnproducibleCategories` no se llama desde ningún arranque — Consecuencia: un idioma de mod con código raro o que la librería no conoce solo falla al componer en ejecución, no al arrancar — Propuesta: arreglar en la 017 (crear las culturas y llamar a `UnproducibleCategories` al cargar, con diagnóstico)
2. Los valores de texto duplican sus apóstrofos antes de entregarse a la librería porque esta colapsa `''` en toda la salida — Consecuencia: si se cambia de librería o de versión, hay que revisar `TextArguments.EscapeApostrophes` (lo cubre `Ca15_*`) — Propuesta: descartar
3. `Text(key)` es `Format(key, default)`: un texto con parámetros pedido con `Text` da `⟦clave⟧` y un diagnóstico — Consecuencia: ninguna si el llamador usa `Format` para los textos con parámetros — Propuesta: descartar
4. Los valores `double`/`float` se rechazan al crear los argumentos — Consecuencia: la presentación debe redondear a `decimal` antes de llamar (ADR-0027 D4) — Propuesta: descartar
5. `TextCatalogue` tiene unas 190 líneas y mezcla resolución, composición y diagnósticos — Consecuencia: ninguna hoy; si crece con la 008 conviene separar el almacén de diagnósticos — Propuesta: deuda (disparador: historia 008)
6. TD-129 (a), posición de un error relativa a la rama de un patrón, sigue sin arreglar — Consecuencia: el traductor no localiza el carácter exacto en una rama anidada — Propuesta: deuda (sigue abierta)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 8 de 8 · **Desviaciones**: `TextArguments` expone `Values` público para poder probarlo; sin fusión en `main` · **Evidencias**: 236 tests de Presentation en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Un texto se compone con la cultura del idioma en el que se encontró (no la del activo): el respaldo en `en` usa las reglas de plural de `en` (`TextCatalogue.Format`) · se queda, 2026-12-06
- `Text(key)` compone sin argumentos, así que resuelve `''` y `'{'`; `StaticTexts` también compone cada texto sin parámetros (arregla la sugerencia 1 de la 006) · se queda, 2026-12-06
- Un texto que falla al componer devuelve `⟦clave⟧` con `CompositionFailed` (error, sin bloquear), una vez por idioma y clave · se queda, 2026-12-06
- Muestras de números para detectar categorías de plural (`MessageComposer.ProbeNumbers`, valor técnico interno) · se queda, 2026-12-06
- Un valor de texto con `'` se entrega duplicado a la librería para que salga tal cual (`TextArguments`) · se queda, 2026-12-06
