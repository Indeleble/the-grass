# Historia 014: Elección de idioma: defecto, guardado ausente y Restablecer

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-textos-014
> **Versión del manifiesto**: 2026-12-06d
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 2, 3 y 15; casos límite 14 y 15
**Pruebas**: `pruebas.md`, CA-01 (lógica de la lista), CA-03, CA-04, CA-26, CA-32 (lógica)
**Requisitos**: TR-idioma-002, TR-idioma-003
**ADR**: ADR-0027 (aprobado), D3 («El idioma es un ajuste del jugador; por defecto el del sistema si existe; si no, `en`»); nota 2026-12-06 (normalización a BCP 47)
**Resumen del ADR**: el idioma es un ajuste del jugador (por instalación, fuera de la partida y del hash); sin ajuste rige el del sistema si el juego lo tiene, con coincidencia exacta con región, luego sin región, luego `en`; un idioma guardado que ya no existe se ignora sin borrar el ajuste.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna (el idioma del sistema lo pasa `Game` como cadena)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: coincidencia exacta con región → sin región → `en`; ajuste en el archivo de ajustes del jugador, nunca en la partida; el idioma no entra en el hash ni en el guardado.
- Prohibido: preguntar el idioma al arrancar; borrar el ajuste de un idioma ausente.
- Límite: función pura de (ajuste guardado, idioma del sistema, idiomas instalados).

## Criterios de aceptación
- [ ] CA-03: GIVEN un primer arranque sin ajuste y el idioma del sistema `es` WHEN se elige el idioma THEN es `es` sin preguntar; con un idioma del sistema que el juego no tiene (p. ej. `ja`) es `en`.
- [ ] CA-04 (elección): GIVEN el idioma del sistema `es-MX` THEN se usa `es`; con `pt_BR` y un idioma `pt-BR` instalado se usa `pt-BR`, y con solo `pt` se usa `pt`; `pt_BR` y `pt-BR` se tratan como el mismo código (normalización de la historia 007); sin coincidencia, `en`.
- [ ] CA-26: GIVEN un ajuste guardado con un idioma de un mod que ya no está WHEN arranca THEN se usa el idioma por defecto y el ajuste **no se borra**; al volver el mod con ese idioma, vuelve ese idioma.
- [ ] CA-32 (lógica): GIVEN un idioma elegido distinto del por defecto WHEN se invoca `ResetToDefault` THEN devuelve el idioma de la regla 3 (el del sistema o `en`) y el ajuste guardado se borra; sin ajuste, no hace nada.
- [ ] CA-01 (lógica de la lista): GIVEN `en` y `es` instalados y un mod con un tercero WHEN se pide la lista del selector THEN salen los tres, cada uno con el nombre de su `language.po`, los del juego base primero y los de mods en orden de carga; dos idiomas con el mismo nombre añaden su código entre paréntesis («Español (es-MX)»); un idioma sin nombre o cabecera válidos no sale.
- [ ] Elegir: GIVEN un idioma elegido en la lista WHEN se llama `Choose(code)` THEN el catálogo cambia (`SelectLanguage`, historia 006), se guarda el ajuste y se notifica `LanguageChanged`; elegir un código que no está en la lista lanza `ArgumentException`.
- [ ] Tipo de valor y parseo: `LanguageCode` normaliza `_` a `-`, compara sin distinguir mayúsculas la parte del idioma y conserva la región en mayúsculas (`pt_br` → `pt-BR`); vacío o con caracteres que no sean `[A-Za-z0-9_-]` lanza `ArgumentException`; `default(LanguageCode)` es inválido y lanza al usarlo.

## Notas de implementación
- `ILanguageSettingStore` (`string? Read()`, `Write(string)`, `Clear()`) es un puerto: el archivo de ajustes lo posee `partida/opciones-y-mods` y lo implementa `Game` cuando exista esa épica (historia 021). Hasta entonces, un almacén en memoria para los tests.
- El idioma del sistema lo pasa `Game` como cadena (`OS.GetLocale()`); no se lee aquí.
- `LanguageOption(Code, Name)` es el elemento de la lista; el selector solo pinta.

## Fuera de alcance
- La pantalla del selector y el botón Restablecer (historia 021).
- Dónde se guarda el archivo de ajustes.

## Archivos
- src/Presentation/Text/LanguageCode.cs
- src/Presentation/Text/LanguageChooser.cs
- src/Presentation/Text/LanguageOption.cs
- src/Presentation/Text/ILanguageSettingStore.cs
- tests/Presentation.Tests/Text/LanguageChooserTests.cs
- tests/Presentation.Tests/Text/LanguageCodeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: `es_MX`, `es-419`, `pt_BR` con solo `pt`, `zh-Hans-CN` sin coincidencia, ajuste `""`, ajuste con mayúsculas distintas.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LanguageCodeTests|FullyQualifiedName~LanguageChooserTests"`, solo con firmas:
- `LanguageCodeTests.Code_IsNormalisedToBcp47`: `System.NotImplementedException` en `LanguageCode..ctor`.
- `LanguageCodeTests.InvalidCode_Throws`: `Expected: typeof(System.ArgumentException) · Actual: typeof(System.NotImplementedException)`.
- `LanguageChooserTests.*`: `System.NotImplementedException` en `LanguageChooser..ctor`.
- Resumen: `Con error: 54, Superado: 0, Total: 54`.
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-004-validador-de-metadatos-y-respaldo.md`, `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-007-cultura-explicita-y-composicion.md`
- Desbloquea: 015, 017, 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
