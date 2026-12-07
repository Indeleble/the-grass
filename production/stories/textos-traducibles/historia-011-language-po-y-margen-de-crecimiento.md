# Historia 011: `language.po` de `en` y `es` y margen de crecimiento

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-textos-011 y sesion/dev-textos-011b
> **Versión del manifiesto**: 2026-12-06d
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 1, 5, 9, 12; «Parámetros»
**Pruebas**: `pruebas.md`, CA-17 (separadores), CA-20 (parámetro del margen)
**Requisitos**: TR-idioma-002, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D3 (metadatos), D4; ADR-0007 (aprobado), datos con esquema validado
**Resumen del ADR**: cada idioma trae `language.po` con `language.name`, `language.fallback` (opcional), `language.genders`, `language.plural_categories`, `language.decimal_separator` y `language.group_separator`; sin él el idioma no se ofrece. El balance y los parámetros viven en `data/`, nunca en código.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: ninguno (datos); los lee `Content` y los valida `Presentation`
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cabecera PO con `Language` igual a la carpeta y `charset=UTF-8`; claves y valores de metadatos en inglés; `language.name` en el propio idioma.
- Prohibido: `msgid_plural`, `msgctxt`, `#` en patrones; un comentario con la palabra `fuzzy`.
- Límite: sin textos de otros sistemas (los escribe la historia de contenido de cada uno).

## Criterios de aceptación
- [x] `data/locale/en/language.po` y `data/locale/es/language.po` existen con `language.name` «English» y «Español», `language.genders` (`none` en `en`; `masculine feminine` en `es`), `language.plural_categories` (`one other` en ambos), `decimal_separator` `.` y `group_separator` `,` en ambos (regla 9), sin `language.fallback`; el lector de PO (001) los lee sin error y los validadores de 004 los dan por buenos.
- [x] CA-17 (datos): los separadores de `en` y `es` son iguales y producen `1,234.5` al componer con la historia 007.
- [x] Parámetro `text_growth_margin_pct` = 40 en `data/game/text/text.jsonc`, con `text.schema.json` (entero 0–200; valor inicial 40, rango seguro 20–100) y clave de ID estable en inglés; el esquema rechaza un valor fuera de 0–200 o un decimal (regla de datos de ADR-0007).
- [x] Margen de crecimiento: el código no contiene el 40 (test que busca el literal en `src/Presentation/Text/`).
- [x] Un test de datos carga ambos `language.po` reales y el JSONC con el flujo de `Content` (no un duplicado de fixture).

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] El parámetro vive en `data/game/text/text.jsonc`, junto al patrón `data/game/time/`; es una carpeta nueva bajo `data/game/`. Si la principal prefiere otra ubicación, se mueve el archivo sin tocar el esquema.
- El formato de los valores de `language.genders` y `language.plural_categories` (lista separada por espacios) es el que valida la historia 004.
- No se añaden aquí `ui.po` ni `resources.po`: cada historia de contenido de sistema añade sus claves.

## Fuera de alcance
- Textos de interfaz, recursos y avisos.

## Archivos
- data/locale/en/language.po
- data/locale/es/language.po
- data/game/text/text.jsonc
- data/game/text/text.schema.json
- src/Content/TextBinding.cs
- tests/Simulation.Tests/Content/Locale/BaseLanguageDataTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: margen 0 y 200 válidos, 201 y `-1` inválidos, `40.5` inválido.

## Evidencias
**Tipo**: Datos · **Exigido**:
- Datos: el esquema valida los archivos de `data/` y un test los carga con el flujo real; sin esquema ni test no se cierra.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~BaseLanguageDataTests"` → 12 con error, 1 superado (13).
- 7 de esquema (`TextSchema_*`): `DirectoryNotFoundException` en `data\game\text\text.schema.json` (no existe).
- 5 de idiomas (`BaseLocale_*`, `BaseLanguage_Metadata_*`, `BaseLanguage_ComposedNumber_*`): no existe `data/locale/`.
- El superado es `PresentationText_Code_DoesNotContainTheInitialMargin`: guarda de regresión, pasa desde el principio por definición.
**Fallo inicial del binding** (sesión dev-textos-011b): `dotnet test TheGrass.sln --filter "FullyQualifiedName~BaseLanguageDataTests|FullyQualifiedName~DataFolderTests|FullyQualifiedName~Binding_Names_AreTheEnglishOnes"` → 14 con error, 9 superados (23).
- Todos por `System.NotImplementedException` en `TextBinding.get_Parameters()` (`BaseData_TextGrowthMargin_IsTheInitialOne`, `TextBinding_*`, `TextSchema_*`, `DataFolder_LoadedWithItsBindings_HasNoErrors`, `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes`).
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → 277 de Presentation y 2912 de Simulation, 0 con error · `dotnet build` 0 advertencias · `dotnet format --verify-no-changes` sin cambios.

## Bloqueo (2026-12-07, sesión dev-textos-011) — resuelto
Faltaba `data/game/text/text.jsonc`: `ContentLoader` rechaza todo `.jsonc` de `data/` sin binding, y el arreglo salía de las rutas de aquella sesión. La sesión dev-textos-011b aplicó la propuesta recomendada, por decisión del usuario: `TextBinding`, su registro en las dos listas de tests, y el margen dentro del hash del contenido (ADR-0007, punto 11).

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS (la hizo la misma sesión que implementó, sin contexto limpio) · Archivos: `language.po` (en, es), `text.schema.json`, `text.jsonc`, `TextBinding.cs`, `BaseLanguageDataTests.cs`, `DataFolderTests.cs`, `WorldTimeDataTests.cs`
Automáticas OK · ADR-0007 y ADR-0027 cumplidos · TDD: `test` antes que `feat` · Godot: N/A.
1. El rango seguro 20–100 solo está en la `description` del esquema; nada avisa si un valor sale de él — Consecuencia: ninguna (la especificación pide validar 0–200) — Propuesta: descartar.
2. La guarda del literal 40 solo salta las líneas que empiezan por `//`: un 40 en un comentario al final de línea o de bloque la haría fallar — Consecuencia: un fallo falso a quien escriba en `src/Presentation/Text/` — Propuesta: deuda (disparador: primer fallo falso).
3. `TextParameters` vive en `Content`, que `Presentation` no referencia: quien componga el juego tiene que leer el margen y pasárselo — Consecuencia: la historia que lo consuma en `Presentation` no puede usar el tipo directamente — Propuesta: deuda (disparador: historia 017).

## Dependencias
- Depende de: `historia-001-lector-de-po.md`, `historia-004-validador-de-metadatos-y-respaldo.md`
- Desbloquea: 010 (valor real), 012, 013, 017

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Desviación: SimCli no existe todavía.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 5 de 5 · **Desviaciones**: sin soak (no existe SimCli; cambia `data/` y el hash del contenido); `WorldTimeDataTests.cs` está en `tests/Simulation.Tests/Time/`, no en la ruta reclamada al repartir (`Content/`), y la sesión reclamó la real · **Evidencias**: `BaseLanguageDataTests`, `DataFolderTests`, `WorldTimeDataTests.Binding_Names_AreTheEnglishOnes`; commits `43c67a6` → `df841dc` y `f1a0619` → `8d35fee`
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- El margen de crecimiento entra en el hash del contenido (`src/Content/TextBinding.cs`) · se queda, decisión del usuario, 2026-12-07
- El parámetro vive en `data/game/text/` · se queda, permiso del usuario, 2026-12-07
- El tipo `TextParameters` vive en `Content`, junto a su binding · [PREGUNTA: aplicada la recomendada, se queda; ver la sugerencia 3 de la revisión]
