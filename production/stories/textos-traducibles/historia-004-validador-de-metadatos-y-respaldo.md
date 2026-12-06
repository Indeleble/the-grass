# Historia 004: Validador de metadatos y respaldo sin ciclos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-texto-validadores
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), casos límite 3 y 4, regla 1
**Pruebas**: `pruebas.md`, CA-07, CA-33
**Requisitos**: TR-idioma-004, TR-idioma-003
**ADR**: ADR-0027 (aprobado), D3 y D9 (1)
**Resumen del ADR**: los metadatos de cada idioma (`language.name`, `language.fallback`, `language.genders`, `language.plural_categories`, `language.decimal_separator`, `language.group_separator`) se validan al arrancar; el respaldo debe existir y no formar ciclos. Un idioma sin nombre o cabecera válidos no se ofrece.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar metadatos (`language.name`, respaldo, separadores, `language.genders`, `language.plural_categories`); en el juego base un error bloquea el arranque; en un mod, solo ese idioma o aportación.
- Prohibido: Godot, `Content`; texto de error traducido (los diagnósticos van en inglés).
- Límite: dentro del presupuesto de carga.

## Criterios de aceptación
- [x] CA-07 (`Ca07_CycleOfTwoBaseLanguages_BlocksStartupAndNamesTheCycle`, `Cycle_OfLengthOneOrThree_IsDetected`): GIVEN dos idiomas **del juego base** cuyos `language.fallback` forman un ciclo WHEN arranca THEN es un error de datos del juego (bloquea el arranque, caso 3) y el diagnóstico nombra el ciclo.
- [x] CA-33 (`Ca33_ModCycle_IgnoresTheModFallbackAndKeepsBaseLanguages`, `ModClosingACycleWithABaseLanguage_LosesOnlyItsOwnFallback`): GIVEN un idioma de un mod cuyo respaldo cierra un ciclo con otro idioma WHEN arranca THEN ese mod se marca con error, su aportación al respaldo se ignora y los idiomas del juego base siguen disponibles y en el selector.
- [x] Respaldo inexistente (`FallbackNotInstalled_InBaseGame_BlocksStartup`, `FallbackNotInstalled_InAMod_IsIgnoredWithoutBlocking`, `EmptyFallback_IsAnErrorDistinctFromAbsent`): GIVEN un `language.fallback` que apunta a un idioma no instalado WHEN se valida THEN es un error de significado (se ignora el respaldo; en el juego base bloquea).
- [x] Metadatos (`InvalidModMetadata_DropsTheLanguageWithAFileLineAndKey`, `MissingName_IsReportedEvenWithoutTheEntry`, `InvalidBaseLanguage_BlocksStartup`): GIVEN un idioma sin `language.name`, con separador decimal o de miles vacío o igual entre sí, o con `language.genders` o `language.plural_categories` vacíos o con valores que no son identificadores ASCII en minúsculas WHEN se valida THEN no se ofrece en el selector y queda un diagnóstico con archivo, línea y clave (caso 4).
- [x] Categorías de plural (`InvalidModMetadata_…`, `EnglishAndSpanish_MustDeclareOneAndOther`, `SpanishDeclaringManyAlongsideOneAndOther_IsValid`): cada categoría declarada es CLDR (`zero one two few many other`) y `other` está presente; `en` y `es` declaran al menos `one other` (D9 4).
- [x] Tipo de valor y parseo (`ValidLanguage_IsOfferedWithItsMetadata`, `DefaultMetadata_IsNotAValidLanguage`): `LanguageMetadata` inmutable con `Code` normalizado en la historia 007, `Name`, `Fallback` (puede ser nulo y se distingue de «vacío», que es error), separadores de un solo carácter, `Genders` y `PluralCategories`; `default(LanguageMetadata)` no es un idioma válido.
- [x] Rendimiento: sin impacto esperado — validación una vez al arrancar.

## Notas de implementación
- El respaldo resuelve idioma activo → `language.fallback` → `en` (D3); aquí se valida la cadena, la resolución por clave es de la historia 006.
- Para distinguir «mod» de «juego base» el validador recibe el origen de cada metadato (campo `Origin` de `TextEntry`); decide el criterio de CA-33 por el origen del idioma que cierra el ciclo.
- [PREGUNTA: aplicada la recomendada] Si el ciclo mezcla un mod y un idioma del juego base, se rechaza la aportación del mod (caso 3 de la especificación); la regla de mezcla no está escrita y se aplica así.

## Fuera de alcance
- Historia 005: validación de entradas.
- Historia 014: elegir idioma.

## Archivos
- src/Presentation/Text/LanguageMetadata.cs
- src/Presentation/Text/LanguageMetadataValidator.cs
- src/Presentation/Text/TextDiagnostic.cs
- src/Presentation/Text/TextEntry.cs
- tests/Presentation.Tests/Text/LanguageMetadataValidatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: ciclo de longitud 1 (un idioma que es su propio respaldo), 2 y 3; respaldo a `en`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LanguageMetadataValidatorTests"` — los tests de validación fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas vacías de `LanguageMetadataValidator.Validate` y `LanguageMetadataResult.BlocksStartup`), p. ej. `Ca07_CycleOfTwoBaseLanguages_BlocksStartupAndNamesTheCycle`, `FallbackNotInstalled_InBaseGame_BlocksStartup`, `Cycle_OfLengthOneOrThree_IsDetected`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation.Tests 135 pasan, Simulation.Tests 2813 pasan, 0 fallan; `dotnet build` 0 advertencias; `dotnet format --verify-no-changes` OK. Historial: `test(…-004)` 6e41cbb → `feat(…-004)` a37e37a. En el commit feat se corrigió un caso de test mal escrito (`en` con `few one other` es válido) y se decidió que un ciclo mixto solo diagnostica al miembro de mod.

## Dependencias
- Depende de: `historia-002-fusion-por-capas-y-descubrimiento.md` (el formato de entrada; los tipos de `Presentation` no referencian `Content`, así que los tests construyen `TextEntry` a mano), `historia-003-messageformat-y-validador-de-patrones.md` (`TextDiagnostic` se comparte)
- Desbloquea: 005, 006, 011, 014, 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, ver abajo).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: LanguageMetadata.cs, LanguageMetadataValidator.cs, TextDiagnostic.cs, TextEntry.cs
1. Las categorías obligatorias de `en` y `es` (`one`) son una constante en el código, no un dato — Consecuencia: añadir un idioma del juego base con otras categorías obligatorias exige tocar código — Propuesta: deuda (disparador: un tercer idioma del juego base con categorías obligatorias propias)
2. Un idioma sin ninguna entrada produce diagnósticos con origen vacío y sin bloqueo — Consecuencia: ninguna hoy (`Content` no ofrece un idioma sin `language.po`) — Propuesta: descartar
3. `LanguageMetadata.Code` no está normalizado (`pt_BR` queda tal cual) — Consecuencia: la cultura se crea en la 007, que debe normalizar antes — Propuesta: arreglar en la 007

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 7 de 7 · **Desviaciones**: ninguna; sin fusión en `main` (la hace la principal) · **Evidencias**: 135 tests de Presentation en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Un ciclo mixto solo diagnostica y desactiva el respaldo del miembro de mod; un ciclo solo de base da un único diagnóstico bloqueante (`LanguageMetadataValidator.HandleCycle`) · se queda, 2026-12-06
- `en` y `es` exigen `one` además de `other` (`LanguagesRequiringOne`) · se queda, 2026-12-06
- Un separador es exactamente un `char` (los pares sustitutos se rechazan) · se queda, 2026-12-06
- Un `language.fallback` que apunta a un idioma con metadatos inválidos cuenta como no instalado · se queda, 2026-12-06
