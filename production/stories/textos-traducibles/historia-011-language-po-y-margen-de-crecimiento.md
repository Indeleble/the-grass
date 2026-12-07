# Historia 011: `language.po` de `en` y `es` y margen de crecimiento

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-textos-011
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
- [ ] `data/locale/en/language.po` y `data/locale/es/language.po` existen con `language.name` «English» y «Español», `language.genders` (`none` en `en`; `masculine feminine` en `es`), `language.plural_categories` (`one other` en ambos), `decimal_separator` `.` y `group_separator` `,` en ambos (regla 9), sin `language.fallback`; el lector de PO (001) los lee sin error y los validadores de 004 los dan por buenos.
- [ ] CA-17 (datos): los separadores de `en` y `es` son iguales y producen `1,234.5` al componer con la historia 007.
- [ ] Parámetro `text_growth_margin_pct` = 40 en `data/game/text/text.jsonc`, con `text.schema.json` (entero 0–200; valor inicial 40, rango seguro 20–100) y clave de ID estable en inglés; el esquema rechaza un valor fuera de 0–200 o un decimal (regla de datos de ADR-0007).
- [ ] Margen de crecimiento: el código no contiene el 40 (test que busca el literal en `src/Presentation/Text/`).
- [ ] Un test de datos carga ambos `language.po` reales y el JSONC con el flujo de `Content` (no un duplicado de fixture).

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
- tests/Simulation.Tests/Content/Locale/BaseLanguageDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: margen 0 y 200 válidos, 201 y `-1` inválidos, `40.5` inválido.

## Evidencias
**Tipo**: Datos · **Exigido**:
- Datos: el esquema valida los archivos de `data/` y un test los carga con el flujo real; sin esquema ni test no se cierra.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~BaseLanguageDataTests"` → 12 con error, 1 superado (13).
- 7 de esquema (`TextSchema_*`): `DirectoryNotFoundException` en `data\game\text\text.schema.json` (no existe).
- 5 de idiomas (`BaseLocale_*`, `BaseLanguage_Metadata_*`, `BaseLanguage_ComposedNumber_*`): no existe `data/locale/`.
- El superado es `PresentationText_Code_DoesNotContainTheInitialMargin`: guarda de regresión, pasa desde el principio por definición.
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-001-lector-de-po.md`, `historia-004-validador-de-metadatos-y-respaldo.md`
- Desbloquea: 010 (valor real), 012, 013, 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
