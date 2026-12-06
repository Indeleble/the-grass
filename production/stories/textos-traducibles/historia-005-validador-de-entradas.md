# Historia 005: Validador de entradas: huecos, plurales, género y sexo

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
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
- [ ] CA-10 (parte de significado): GIVEN una entrada de un mod con un plural sin `other`, o con un parámetro que el juego no entrega (no está en `en` ni es `X_gender`/`X_sex`) WHEN se valida THEN la entrada se descarta, se usa el texto anterior (respaldo), y queda un diagnóstico ligado al mod; un error de forma sigue marcando el mod entero (historia 002).
- [ ] Huecos: GIVEN una traducción `es` con `{count}` y `en` con `{count}` y `{resource}` WHEN se valida THEN es válida (subconjunto); con `{otro}` ausente en `en` es un error.
- [ ] Plurales: GIVEN claves de rama que no son categorías declaradas en `language.plural_categories` ni `=N` entero WHEN se valida THEN error; `many` en `es` es opcional y si falta cae en `other`.
- [ ] Géneros: GIVEN `<tabla>.<id>.name.gender` con un valor que no está en `language.genders` del idioma, o una rama de `select` sobre `X_gender` que no es un valor declarado ni `other` WHEN se valida THEN error; todo `<tabla>.<id>.name` de un idioma con géneros exige su `.gender`; `en` no lleva ninguno.
- [ ] Sexo: GIVEN un `select` sobre `X_sex` con ramas distintas de `female`, `male` y `other`, o sin `other` WHEN se valida THEN error.
- [ ] Sufijos reservados: GIVEN un parámetro propio llamado `foo_sex` o `foo_gender` que no corresponde a un parámetro `foo` WHEN se valida THEN error.
- [ ] CA-13 (parte estructural): GIVEN una plantilla cuyo parámetro de grupo (`{settlers}`, un grupo de colonos) se usa con `settlers_sex` WHEN se valida THEN error de hueco, porque un grupo no entrega `X_sex` (ver nota); la comprobación humana de adjetivos concertados con «colonos» queda como revisión de texto, no automática.
- [ ] `en` completo en nombres: toda entrada de contenido (`<tabla>.<id>.name`) debe existir en `en`; si falta, error en el juego base y aviso (no bloqueo) en un mod: «Contenido de un mod sin nombre en `en`: no bloquea el mod» (D8).
- [ ] Tipo de valor y parseo: devuelve `TextDiagnostic` (historia 004) con severidad (`Error` bloquea el arranque del juego base; `Warning` no), clave, archivo y línea; no hay `default`.
- [ ] Rendimiento: sin impacto esperado — valida una vez al arrancar.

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
- tests/Presentation.Tests/Text/EntryValidatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `=0`, `=1.5` (rechazada en 003), rama anidada profunda con un parámetro nuevo, un `.gender` en `en`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~EntryValidatorTests"` — los 22 tests fallan con `System.NotImplementedException : The method or operation is not implemented.` (firma vacía de `EntryValidator.Validate`).
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-003-messageformat-y-validador-de-patrones.md`, `historia-004-validador-de-metadatos-y-respaldo.md`
- Desbloquea: 006, 008, 012, 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
