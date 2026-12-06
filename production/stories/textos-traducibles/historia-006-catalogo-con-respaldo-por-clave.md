# Historia 006: Catálogo: respaldo por clave y `⟦clave⟧`

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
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
**ADR**: ADR-0027 (aprobado), D3, D6 y «Interfaces»; nota posterior 2026-12-06 (Godot pinta la propia clave si no existe: `⟦clave⟧` la pone `Presentation`)
**Resumen del ADR**: `ITextCatalogue` resuelve cada texto por clave: idioma activo → `language.fallback` (sin ciclos) → `en`; si falta también en `en`, devuelve `⟦clave⟧` y anota un diagnóstico, nunca texto vacío ni excepción. `StaticTexts(language)` entrega los textos sin parámetros ya resueltos para volcarlos al motor.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITextCatalogue` (`SelectLanguage`, `Text`, `Format`, `StaticTexts`); respaldo por clave; `⟦clave⟧` y diagnóstico, nunca vacío ni excepción.
- Prohibido: leer archivos; mostrar un ID como texto del juego; traducir un error técnico.
- Límite: resolver una clave es una búsqueda (diccionarios por idioma).

## Criterios de aceptación
- [ ] CA-05: GIVEN una clave ausente, vacía o `#, fuzzy` en `es` y presente en `en` WHEN se pide THEN sale el texto de `en` sin marca visible y hay un diagnóstico de «traducción que falta» (nunca error al arrancar).
- [ ] CA-06: GIVEN una clave ausente en `es` y en `en` WHEN se pide THEN sale `⟦clave⟧`, hay un diagnóstico y no se lanza ninguna excepción.
- [ ] Cadena de respaldo: GIVEN `pt-BR` con `language.fallback = pt` y `pt` con respaldo `en` WHEN falta una clave en `pt-BR` THEN prueba `pt`, luego `en`, en ese orden (estados y transiciones de la especificación).
- [ ] `StaticTexts(language)`: devuelve todos los textos sin parámetros con su respaldo ya resuelto, y sin las entradas con parámetros ni los `.gender`; para una clave sin texto en ningún idioma no sale ninguna entrada (la marca `⟦clave⟧` solo se pone al pedir una clave concreta, para que el motor la devuelva por su cuenta, historia 018).
- [ ] CA-25 (parte de Presentation): GIVEN un error técnico (carga de datos, mod, excepción, diagnóstico) WHEN se informa THEN el mensaje es una cadena inglesa fija y no pasa por `ITextCatalogue` (test de que ningún `TextDiagnostic` ni error usa claves); y un ID de contenido nunca se muestra como texto.
- [ ] Tipo de valor y parseo: `TextKey(string Value)` (record struct); `new TextKey("")` o con segmentos no ASCII lanza `ArgumentException`; `default(TextKey)` es la clave vacía y `Text(default)` devuelve `⟦⟧` con diagnóstico, no lanza.
- [ ] Rendimiento: resolver una clave en O(1) por idioma de la cadena; sin impacto esperado en el paso de simulación (no se llama desde él).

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
- tests/Presentation.Tests/Text/TextCatalogueFallbackTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: clave con `msgstr` vacío en la capa del mod pero traducida en la del juego (gana la del juego, historia 002); idioma sin respaldo declarado.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TextCatalogueFallbackTests"` — 24 de 25 fallan: `System.NotImplementedException : The method or operation is not implemented.` (14, firmas vacías de `TextCatalogue` y `LanguageChain`), `Assert.Throws() Failure: No exception was thrown` (8, `TextKey` sin validación) y `Assert.Equal() Failure: Strings differ` (`default(TextKey).Value` es nulo en vez de vacío).
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: `historia-004-validador-de-metadatos-y-respaldo.md`, `historia-005-validador-de-entradas.md`
- Desbloquea: 007, 008, 009, 014, 015, 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
