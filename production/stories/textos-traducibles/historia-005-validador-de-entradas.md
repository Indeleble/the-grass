# Historia 005: Validador de entradas: huecos, plurales, género y sexo

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-texto-validadores
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 7 y 8; casos límite 7, 9 y 16
**Pruebas**: `pruebas.md`, CA-10, CA-13 (parte estructural)
**Requisitos**: TR-idioma-004, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D5 y D9 (3 a 6)
**Resumen del ADR**: los parámetros de cada traducción son un subconjunto de los de `en` para esa clave más los `X_gender` de sus nombres y los `X_sex` de sus colonos; los plurales declaran categorías CLDR y `other`; cada `.gender` es un valor declarado del idioma; las ramas de `X_sex` son `female`, `male` u `other`; `_gender` y `_sex` son sufijos reservados; `en` tiene `name` en toda entrada de contenido. En un mod, un error de significado descarta solo esa entrada.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar huecos (parámetros de una traducción ⊆ los de `en` más `X_gender` y `X_sex`), plurales (categorías declaradas, `other`), géneros y sexo, y `en` con `name` en toda entrada de contenido; en el juego base un error bloquea el arranque; en un mod descarta solo esa entrada.
- Prohibido: parámetro cuyo nombre termine en `_gender` o `_sex` si no es el generado; `msgid_plural`, `#`.
- Límite: dentro del presupuesto de carga.

## Criterios de aceptación
- [x] CA-10 (`Ca10_ModPluralWithoutOther_IsDroppedAndTheBaseEntryStays`, `Holes_ParameterMissingInEnglish_IsAnErrorThatDropsAModEntry`): GIVEN una entrada de un mod con un plural sin `other`, o con un parámetro que el juego no entrega (no está en `en` ni es `X_gender`/`X_sex`) WHEN se valida THEN la entrada se descarta, se usa el texto anterior (respaldo), y queda un diagnóstico ligado al mod; un error de forma sigue marcando el mod entero (historia 002).
- [x] Huecos (`Holes_SubsetOfEnglishParameters_IsValid`, `Holes_ParameterInADeepBranch_IsFound`): GIVEN una traducción `es` con `{count}` y `en` con `{count}` y `{resource}` WHEN se valida THEN es válida (subconjunto); con `{otro}` ausente en `en` es un error.
- [x] Plurales (`Plurals_*`): GIVEN claves de rama que no son categorías declaradas en `language.plural_categories` ni `=N` entero WHEN se valida THEN error; `many` en `es` es opcional y si falta cae en `other`.
- [x] Géneros (`Genders_*`): GIVEN `<tabla>.<id>.name.gender` con un valor que no está en `language.genders` del idioma, o una rama de `select` sobre `X_gender` que no es un valor declarado ni `other` WHEN se valida THEN error; todo `<tabla>.<id>.name` de un idioma con géneros exige su `.gender`; `en` no lleva ninguno.
- [x] Sexo (`Sex_*`): GIVEN un `select` sobre `X_sex` con ramas distintas de `female`, `male` y `other`, o sin `other` WHEN se valida THEN error.
- [x] Sufijos reservados (`ReservedSuffix_*`): GIVEN un parámetro propio llamado `foo_sex` o `foo_gender` que no corresponde a un parámetro `foo` WHEN se valida THEN error.
- [x] CA-13 (parte estructural) (`Ca13_SexOfASettlerGroup_IsAHole`): GIVEN una plantilla cuyo parámetro de grupo (`{settlers}`, un grupo de colonos) se usa con `settlers_sex` WHEN se valida THEN error de hueco, porque un grupo no entrega `X_sex` (ver nota); la comprobación humana de adjetivos concertados con «colonos» queda como revisión de texto, no automática.
- [x] `en` completo en nombres (`EnglishName_*`): toda entrada de contenido (`<tabla>.<id>.name`) debe existir en `en`; si falta, error en el juego base y aviso (no bloqueo) en un mod: «Contenido de un mod sin nombre en `en`: no bloquea el mod» (D8).
- [x] Tipo de valor y parseo (`UnbalancedPattern_IsReportedWithFileLineAndKey`, `EnglishName_MissingForAModEntry_IsAWarningThatKeepsTheEntry`): devuelve `TextDiagnostic` (historia 004) con severidad (`Error` bloquea el arranque del juego base; `Warning` no), clave, archivo y línea; no hay `default`.
- [x] Rendimiento: sin impacto esperado — valida una vez al arrancar.

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] Qué es una «plantilla de grupo» (CA-13): se resuelve por **tipo de argumento**, no por una convención de clave. El compositor (historia 008) tiene dos tipos de argumento, `SettlerArgument` (entrega `X` y `X_sex`) y `SettlerGroupArgument` (entrega solo `count`); un patrón que usa `X_sex` sobre un grupo falla por hueco. Así «sin género» es verificable sin adivinar adjetivos.
- Los parámetros de `en` se extraen con el analizador de la historia 003, no con expresiones regulares.

## Fuera de alcance
- Historia 006: resolver respaldo en ejecución.
- Historia 008: producir `X_gender` y `X_sex`.

## Archivos
- src/Presentation/Text/EntryValidator.cs
- src/Presentation/Text/ParameterCollector.cs
- src/Presentation/Text/ReservedSuffixes.cs
- src/Presentation/Text/ParameterKind.cs
- src/Presentation/Text/TextDiagnostic.cs (tipos de diagnóstico nuevos y `Severity`)
- tests/Presentation.Tests/Text/EntryValidatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `=0`, `=1.5` (rechazada en 003), rama anidada profunda con un parámetro nuevo, un `.gender` en `en`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~EntryValidatorTests"` — los 22 tests fallan con `System.NotImplementedException : The method or operation is not implemented.` (firma vacía de `EntryValidator.Validate`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation.Tests 157 pasan, Simulation.Tests 2813 pasan, 0 fallan; `dotnet build` 0 advertencias; `dotnet format --verify-no-changes` OK. Historial: `test(…-005)` → `feat(…-005)` → docs.

## Dependencias
- Depende de: `historia-003-messageformat-y-validador-de-patrones.md`, `historia-004-validador-de-metadatos-y-respaldo.md`
- Desbloquea: 006, 008, 012, 016

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS, ver abajo).

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: EntryValidator.cs, ParameterCollector.cs, ReservedSuffixes.cs, ParameterKind.cs, TextDiagnostic.cs
1. El validador recibe los tipos de parámetro (`ParameterKind`) de quien llame; hoy no hay productor — Consecuencia: con datos reales y sin firmas, todo `X_gender`/`X_sex` se rechaza como hueco — Propuesta: arreglar en la historia 008 (que define los argumentos del compositor) o en la 017 (arranque)
2. La lista de tablas que no son contenido (`ui`, `alerts`, `reasons`, `language`, `mods`) está en el código — Consecuencia: una tabla nueva con claves `.name` que no sea contenido exigiría un `.gender` por error — Propuesta: deuda (disparador: aparece una tabla de claves nueva)
3. Una clave que `en` no tiene no se comprueba contra huecos (no hay referencia) — Consecuencia: un texto de mod con claves propias no se valida contra nada salvo el patrón y los plurales — Propuesta: descartar (es lo previsto: el mod trae su contenido)
4. TD-129 (a): `PatternIssue.Position` sigue siendo relativa a la rama y `InvalidPattern` solo la copia en `Detail` — Consecuencia: el traductor no localiza el carácter exacto en una rama anidada — Propuesta: deuda (sigue abierta; la parte de claves duplicadas en un plural se arregla aquí con `DuplicateBranch`)

## Notas de cierre
**Cerrada**: 2026-12-06 · **Criterios**: 11 de 11 · **Desviaciones**: sin fusión en `main` (la hace la principal) · **Evidencias**: 157 tests de Presentation en verde, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- [PREGUNTA: aplicada la recomendada] Los tipos de parámetro entran como diccionario clave → parámetro → `ParameterKind` (`EntryValidator`); quién lo produce queda para la 008 · se queda, 2026-12-06
- `X_sex` sobre un grupo, o `X_gender` sobre un parámetro sin tipo contenido, es `UnknownParameter` si la raíz existe y `ReservedSuffix` si no (`CheckParameters`) · se queda, 2026-12-06
- Género de un idioma: «tiene géneros» si declara algo distinto de `none` (`HasGenders`) · se queda, 2026-12-06
- Nombre de contenido sin texto en `en`: error en el juego base, aviso (`Warning`) sin descartar en un mod (`CheckContentName`) · se queda, 2026-12-06
