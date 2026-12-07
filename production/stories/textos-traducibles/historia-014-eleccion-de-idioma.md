# Historia 014: Elección de idioma: defecto, guardado ausente y Restablecer

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha — 2026-12-07 (sesión sin ventana; decisiones propias pendientes de que el usuario las confirme)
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
- [x] CA-03: GIVEN un primer arranque sin ajuste y el idioma del sistema `es` WHEN se elige el idioma THEN es `es` sin preguntar; con un idioma del sistema que el juego no tiene (p. ej. `ja`) es `en`. — `LanguageChooserTests.Ca03_*`
- [x] CA-04 (elección): GIVEN el idioma del sistema `es-MX` THEN se usa `es`; con `pt_BR` y un idioma `pt-BR` instalado se usa `pt-BR`, y con solo `pt` se usa `pt`; `pt_BR` y `pt-BR` se tratan como el mismo código (normalización de la historia 007); sin coincidencia, `en`. — `LanguageChooserTests.Ca04_*`, `LanguageCodeTests.Ca04_*`
- [x] CA-26: GIVEN un ajuste guardado con un idioma de un mod que ya no está WHEN arranca THEN se usa el idioma por defecto y el ajuste **no se borra**; al volver el mod con ese idioma, vuelve ese idioma. — `LanguageChooserTests.Ca26_*`
- [x] CA-32 (lógica): GIVEN un idioma elegido distinto del por defecto WHEN se invoca `ResetToDefault` THEN devuelve el idioma de la regla 3 (el del sistema o `en`) y el ajuste guardado se borra; sin ajuste, no hace nada. — `LanguageChooserTests.Ca32_*`
- [x] CA-01 (lógica de la lista): GIVEN `en` y `es` instalados y un mod con un tercero WHEN se pide la lista del selector THEN salen los tres, cada uno con el nombre de su `language.po`, los del juego base primero y los de mods en orden de carga; dos idiomas con el mismo nombre añaden su código entre paréntesis («Español (es-MX)»); un idioma sin nombre o cabecera válidos no sale. — `LanguageChooserTests.Ca01_*`
- [x] Elegir: GIVEN un idioma elegido en la lista WHEN se llama `Choose(code)` THEN el catálogo cambia (`SelectLanguage`, historia 006), se guarda el ajuste y se notifica `LanguageChanged`; elegir un código que no está en la lista lanza `ArgumentException`. — `LanguageChooserTests.Choose_*`
- [x] Tipo de valor y parseo: `LanguageCode` normaliza `_` a `-`, compara sin distinguir mayúsculas la parte del idioma y conserva la región en mayúsculas (`pt_br` → `pt-BR`); vacío o con caracteres que no sean `[A-Za-z0-9_-]` lanza `ArgumentException`; `default(LanguageCode)` es inválido y lanza al usarlo. — `LanguageCodeTests`

## Notas de implementación
- `ILanguageSettingStore` (`string? Read()`, `Write(string)`, `Clear()`) es un puerto: el archivo de ajustes lo posee `partida/opciones-y-mods` y lo implementa `Game` cuando exista esa épica (historia 021). Hasta entonces, un almacén en memoria para los tests.
- El idioma del sistema lo pasa `Game` como cadena (`OS.GetLocale()`); no se lee aquí.
- `LanguageOption(Code, Name)` es el elemento de la lista; el selector solo pinta.
- Para la historia 017: `Game` construye `LanguageChooser` con una `LanguageInstallation(Metadata, LoadOrder)` por idioma validado (`LoadOrder` 0 el juego base, después los mods en orden de carga; vale la primera capa que trae el idioma), sin el pseudoidioma, y solo si la validación no bloquea el arranque. Al arrancar llama a `ApplyStartupLanguage()`, que no notifica `LanguageChanged`.

## Fuera de alcance
- La pantalla del selector y el botón Restablecer (historia 021).
- Dónde se guarda el archivo de ajustes.

## Archivos
- src/Presentation/Text/LanguageCode.cs
- src/Presentation/Text/LanguageChooser.cs
- src/Presentation/Text/LanguageOption.cs
- src/Presentation/Text/LanguageInstallation.cs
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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation 331/331 y Simulation 2893/2893 en verde; `dotnet build` con 0 advertencias; `dotnet format --verify-no-changes` sin cambios.

## Dependencias
- Depende de: `historia-004-validador-de-metadatos-y-respaldo.md`, `historia-006-catalogo-con-respaldo-por-clave.md`, `historia-007-cultura-explicita-y-composicion.md`
- Desbloquea: 015, 017, 021

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: no cambia `Simulation` ni `data/`.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no hay nada visible.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LanguageCode.cs`, `LanguageChooser.cs`, `LanguageOption.cs`, `LanguageInstallation.cs`, `ILanguageSettingStore.cs` y sus dos tests. Hecha por la misma sesión que implementó, sin contexto limpio ni subagentes. Cambios obligatorios: ninguno.
1. `TextCulture` (historia 007) valida y normaliza el código de carpeta por su cuenta, igual que `LanguageCode`; no se ha tocado por estar fuera de las rutas reclamadas — Consecuencia: un cambio de la regla de normalización hay que hacerlo en dos sitios — Propuesta: deuda (disparador: la próxima historia que toque `TextCulture.cs`).
2. `LanguageChooser` supone que `en` está instalado; sin él, el defecto lanza `KeyNotFoundException` — Consecuencia: ninguna si `Game` no lo construye cuando la validación bloquea el arranque (nota para la 017) — Propuesta: descartar.
3. El formato «Nombre (código)» de los homónimos es una cadena en el código (`LanguageChooser.OptionsOf`), la que fija el criterio CA-01 — Consecuencia: ningún idioma puede cambiar esos paréntesis; la historia 013 (sin literales) puede señalarlo — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 7 de 7 (aplazados: ninguno; la captura del selector de CA-01 es de la historia 021) · **Desviaciones**: cerrada sin `/soak-test` (no existe SimCli y no cambia la simulación); un archivo de producción más que los previstos (`LanguageInstallation.cs`, 5 de 6); cierre y revisión hechos por la sesión sin ventana, sin el usuario delante · **Evidencias**: `LanguageCodeTests`, `LanguageChooserTests`; commits `cc451b9` (test) → `e98d46a` (feat) → `fd273cd` (refactor)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- [PREGUNTA: aplicada la recomendada] Coincidencia con escritura y región: se quita un subcódigo cada vez (`zh-Hans-CN` → `zh-Hans` → `zh` → `en`) (`LanguageChooser.DefaultLanguage`).
- [PREGUNTA: aplicada la recomendada] El orden de la lista entra como `LanguageInstallation.LoadOrder`; dentro de una misma capa, por código de carpeta (`LanguageChooser.Offered`).
- [PREGUNTA: aplicada la recomendada] Dos carpetas con el mismo código (`pt_BR` y `pt-BR`) salen una vez; gana la primera capa.
- [PREGUNTA: aplicada la recomendada] Con homónimos, todos llevan su código normalizado entre paréntesis.
- [PREGUNTA: aplicada la recomendada] `LanguageCode` rechaza también subcódigos vacíos (`es-`, `-`, `pt__BR`).
- [PREGUNTA: aplicada la recomendada] Un idioma del sistema ausente o mal formado (`C.UTF-8`) da `en`, sin excepción.
- [PREGUNTA: aplicada la recomendada] `ApplyStartupLanguage()` ni escribe el ajuste ni notifica; `ResetToDefault()` con ajuste guardado notifica aunque el idioma no cambie.
