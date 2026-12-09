# Historia 012: Cobertura de `es`, ortografía y claves sin orientación

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación (pruebas de datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-textos-012
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 1, 4, 5 y 7
**Pruebas**: `pruebas.md`, CA-16 (parte de claves), CA-24, CA-28
**Requisitos**: TR-idioma-002, TR-idioma-004
**ADR**: ADR-0027 (aprobado), «Tests» 1 y 2 (cobertura y coherencia); D9 (una traducción que falta nunca es error al arrancar: la exigen los tests)
**Resumen del ADR**: `en` y `es` del juego base tienen todas las claves y géneros exigibles; el test falla listando las que faltan y comprueba huecos, plurales y géneros entre idiomas.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: tests (`tests/Presentation.Tests/Text/`, que puede referenciar `Content`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `en` completo; `es` con todas las claves de `en`; inglés británico.
- Prohibido: ninguna clave que mencione la orientación; una ortografía americana en `en`.
- Límite: el test recorre `data/locale/` real, no una copia.

## Criterios de aceptación
- [x] CA-24: GIVEN todas las claves del idioma `en` del juego base WHEN se compara con `es` THEN `es` las tiene todas (traducidas: no vacías ni `#, fuzzy`) y todos sus `.gender`; el fallo lista las claves que faltan, con archivo. — `Ca24_*`
- [x] Coherencia: GIVEN `en` y `es` WHEN se recorren con los validadores 003 y 005 THEN no hay error de hueco, plural o género entre ambos idiomas, y las categorías que declara cada idioma son las que devuelve la librería (historia 007). — `Coherence_*`
- [x] CA-28: GIVEN los textos de `en` WHEN se pasa la lista de ortografías americanas conocidas (`color`, `center`, `meter`, `gray`, `favorite`, `neighbor`, `organize`, `program`…) THEN no hay ninguna coincidencia; la lista vive en un archivo de prueba y se amplía sin tocar el test. Un literal inglés entre comillas dentro de una nota al traductor (`#.`) no cuenta. — `Ca28_*`
- [x] CA-16 (parte de claves): GIVEN todas las claves de `data/locale/` WHEN se buscan términos de orientación (lista de prueba en inglés y español) THEN no hay ninguna clave ni texto que mencione la orientación; el panel del colono solo tiene la clave «Sexo». — `Ca16_*` (la línea «Sexo» del panel está fuera de alcance)
- [x] Estilo comprobable: GIVEN las etiquetas y botones de `en`/`es` (claves `ui.*.label`, `ui.*.button`) WHEN se comprueban THEN llevan mayúscula solo inicial y no terminan en punto (regla 6); las frases completas de avisos y motivos sí terminan en punto; solo se comprueba lo que se puede decidir por forma y el resto queda como revisión de texto. — `Style_*`
- [x] Ejecución desde el primer día: GIVEN solo existen `language.po` (historia 011) THEN el test pasa en vacío y se endurece solo al llegar las claves de cada sistema (no requiere reescribirse). — `OnlyLanguageFiles_PassEveryCheck`, `TheBaseLocale_*`

## Notas de implementación
- La lista de términos de orientación y la de ortografías americanas son datos de prueba, en inglés (identificadores técnicos), no texto del juego.
- «Fuzzy» y vacío cuentan como ausentes (ADR-0027 D3): el test de cobertura usa el mismo criterio que el catálogo.

## Fuera de alcance
- Redactar los textos de cada sistema.
- La línea «Sexo» del panel (épica del panel del colono).

## Archivos
- tests/Presentation.Tests/Text/LocaleCoverageTests.cs
- tests/Presentation.Tests/Text/LocaleStyleTests.cs
- tests/Presentation.Tests/Text/Fixtures/american-spellings.txt
- tests/Presentation.Tests/Text/Fixtures/orientation-terms.txt
- tests/Presentation.Tests/Text/Fixtures/capitalised-words.txt
- tests/Presentation.Tests/Presentation.Tests.csproj (referencia a `Content`, ADR-0027 D7)

## Decisiones aplicadas
1. Decidido (2026-12-07): `Presentation.Tests.csproj` referencia `Content`; ADR-0027 D7 y el manifiesto la permiten y sin ella no se leen los PO con el lector del juego.
2. Decidido (2026-12-07): no hay tabla de tipos de parámetro; `{x_gender}`/`{x_sex}` se acepta si `en` tiene `{x}` en esa clave.
3. Decidido (2026-12-07): toda categoría de plural declarada debe poder salir de la librería y toda la que salga con 0–999 debe estar declarada; `many` en `es` es opcional.
4. Decidido (2026-12-07): en etiquetas y botones se rechaza toda palabra capitalizada tras la primera salvo las de `Fixtures/capitalised-words.txt`; terminan en punto `alerts.*.body` y `reasons.*`. Excepción (2026-12-08, usuario; ciclo-de-vida 029): `reasons.lifecycle.*` no se trata como frase, porque son nombres cortos de causas de muerte que el aviso usa como parámetro dentro de una frase.
5. Decidido (2026-12-07): `meter`, `program` y `orientation` se prohíben sin matices.

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: clave con `msgstr` vacío en `es`, `.gender` ausente en un nombre de `es`, `colour` (válido) frente a `color`, la palabra `centred` (válida) frente a `center`.

## Evidencias
**Tipo**: Datos · **Exigido**:
- Datos: test de `tests/` que carga los archivos reales de `data/locale/` y falla si falta algo.
**Fallo inicial** (lo rellena /dev-story): historia de solo tests: los comprobadores viven en los propios archivos de test, así que el rojo son los tests contra sus firmas vacías.
- `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --filter "FullyQualifiedName~LocaleCoverageTests|FullyQualifiedName~LocaleStyleTests"`
- `Con error! - Con error: 49, Superado: 0, Total: 49`
- p. ej. `Ca24_SpanishHasEveryEnglishKeyAndEveryGender`: `System.NotImplementedException` en `LocaleData.Base()`; `Ca28_OnlyWholeAmericanWordsMatch`: `System.NotImplementedException` en `LocaleStyle.AmericanSpellings`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Presentation 491/491, Simulation 3045/3045 · `dotnet build` sin warnings · `dotnet format --verify-no-changes` limpio. Soak: no aplica (no cambia la simulación).

## Dependencias
- Depende de: `historia-005-validador-de-entradas.md`, `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-009-cantidades-con-unidad-y-fecha.md`, `historia-011-language-po-y-margen-de-crecimiento.md`
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No aplica.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LocaleCoverageTests.cs`, `LocaleStyleTests.cs`, `Fixtures/*.txt`, `Presentation.Tests.csproj`
Revisión en la misma sesión que implementó, sin contexto limpio. Corregido durante la revisión: orientación y forma solo recorrían `en` y `es`.
1. Los tipos de `X_gender`/`X_sex` se deducen del texto inglés — Consecuencia: una traducción que pida `{x_sex}` sobre un número no se detecta — Propuesta: deuda (disparador: primera tabla de tipos de parámetro en `src/`).
2. La forma solo se comprueba en claves `ui.*.label` y `ui.*.button` — Consecuencia: una etiqueta sin ese sufijo, un título o una descripción emergente no se revisan — Propuesta: deuda (disparador: primera historia que añada claves `ui.*`: fijar los sufijos).
3. La expansión de ramas ICU no entiende llaves entre apóstrofos — Consecuencia: un texto con `'{'` podría dar un falso positivo de forma — Propuesta: descartar mientras no exista ese texto.
4. `LocaleCoverageTests.cs` pasa de unas 300 líneas con tres tipos — Consecuencia: ninguna — Propuesta: descartar; separar `LocaleData` si crece.

Decidido (2026-12-07): 1 → TD-153; 2 → TD-154; 3 y 4 descartadas.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 6 de 6 (la línea «Sexo» del panel queda fuera de alcance) · **Desviaciones**: ninguna · **Evidencias**: `LocaleCoverageTests.cs` y `LocaleStyleTests.cs`; tras traer `main`, Presentation 491/491 y Simulation 3084/3084, build sin warnings y format limpio. Soak: no aplica (no cambia la simulación).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Historia 016**: no declara la 012 como dependencia; las suyas (002, 005 y 008) están hechas y sigue `Lista`.

## Decisiones fuera del diseño
- Las cinco de «Decisiones aplicadas» · se quedan, 2026-12-07
