# Historia 024: Los metadatos de idioma erróneos de un mod no impiden el arranque (TD-216, cierra TD-200)

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/dev-textos-024
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 14 y 4; casos límite 3, 5, 6 y 16
**Pruebas**: `pruebas.md`, CA-08, CA-33 y el caso del arranque con mods
**Requisitos**: TR-idioma-003, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D8 y D9; ADR-0021 (aprobado), D4
**Resumen del ADR**: un mod nunca hace fallar al juego base; un error de forma marca el mod entero, uno de significado descarta solo esa entrada; un mod que cierra un ciclo de respaldo se ignora sin tocar los idiomas del juego base.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`) y Content (`src/Content/Locale/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: avisos agrupados por mod con el detalle de cada fallo.
- Prohibido: que un mod haga fallar al juego base.
- Límite: presupuesto de carga de 500 ms por mod (ADR-0007).

## Decisión de partida (usuario, 2026-12-08)
Si un mod trae metadatos de idioma (`language.po`: `language.genders`, separadores y demás claves de metadatos) erróneos o incompatibles con los del juego base, ESOS metadatos se descartan, quedan los del juego base, y el hecho sale en el informe del mod. El juego base siempre arranca.

## Criterios de aceptación
- [ ] CA-T024-1 (TD-216): GIVEN un mod que cambia `language.genders` de `es` de «masculino, femenino» a `none` WHEN arranca el catálogo THEN el juego base arranca con los géneros del juego, los metadatos del mod se descartan y el informe del mod lo lista con archivo, línea y clave; ninguna frase del juego base se culpa.
- [ ] CA-T024-2 (TD-216): GIVEN un mod cuyo separador (de listas, de decimales u otro metadato de idioma) no es válido WHEN arranca THEN ese separador se descarta, el idioma base sigue entero y disponible, y el informe lo lista.
- [ ] CA-T024-3: GIVEN un mod que declara un idioma NUEVO (no existente en el juego base) con metadatos erróneos WHEN arranca THEN solo ese idioma queda inutilizable y marcado en el informe; los idiomas del juego base y los demás mods no se ven afectados.
- [ ] CA-T024-4: GIVEN metadatos de idioma válidos de un mod que añaden una traducción a otro idioma WHEN arranca THEN se aplican como hoy (sin cambios de comportamiento).
- [ ] CA-T024-5 (compatibilidad): GIVEN el juego sin mods WHEN se carga el catálogo THEN no cambia ningún texto ni el hash de los textos.

## Notas de implementación
- Archivo probable de la regla: `src/Presentation/Text/LanguageMetadataValidator.cs` (lo toca la validación de `genders`; `EntryValidator.cs` y `AgreementArguments.cs` también la usan). El descarte de los metadatos del mod y la conservación de los del juego base pueden ir en `src/Content/Locale/LocaleMerger.cs`. La sesión decide dónde en la primera lectura y lo anota.
- Reutiliza el diagnóstico existente del informe del mod (`TextDiagnostic`, `ModTextReportBuilder`); si hace falta un tipo de diagnóstico propio y exige tocar `TextDiagnostic.cs`, para y consulta.
- Más de 6 archivos de código: parar y consultar.

## Fuera de alcance
- Marca visible en la fila del mod (022) y arranque en `Game` (017).

## Archivos
- src/Presentation/Text/LanguageMetadataValidator.cs
- src/Content/Locale/LocaleMerger.cs
- src/Presentation/Text/EntryValidator.cs
- tests/Presentation.Tests/Text/ModTextEndToEndTests.cs
- tests/Simulation.Tests/Content/Locale/LocaleMergerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Presentation.Tests/Text/` y `tests/Simulation.Tests/Content/Locale/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~CaT024|FullyQualifiedName~TheEntryOfTheGameStaysBelow"` — Presentation: 16 fallan, 3 pasan; Simulation: 1 pasa.
- CA-T024-1: `AModThatRemovesTheGendersOfABaseLanguage…` → `Assert.False() Expected: False, Actual: True` (el arranque queda bloqueado).
- CA-T024-2: `AModWithAnInvalidSeparator…` → `ArgumentException: Language 'es' is not installed` (el idioma base entero desaparece).
- CA-T024-2: `AWrongFallbackOfAMod…` → `Expected: "en", Actual: null` (se pierde el respaldo del juego base).
- Pasan desde el principio, como guardas de lo que no debe cambiar: CA-T024-3, 4, 5 y el test del mergedor (la entrada del juego base queda debajo de la del mod).
**Verde final** (lo rellena /dev-story):
**Soak**: no aplica (no cambia la simulación).

## Dependencias
- Depende de: production/stories/textos-traducibles/historia-023-correccion-del-texto-anterior-y-del-arranque-con-mods.md
- Desbloquea: historia 017 (arranque de textos en `Game`) y la apertura de la carga de mods
- Deuda que resuelve: TD-216 y, con ella, TD-200

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.
