# Historia 024: Los metadatos de idioma erróneos de un mod no impiden el arranque (TD-216, cierra TD-200)

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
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
- [x] CA-T024-1 (TD-216): GIVEN un mod que cambia `language.genders` de `es` de «masculino, femenino» a `none` WHEN arranca el catálogo THEN el juego base arranca con los géneros del juego, los metadatos del mod se descartan y el informe del mod lo lista con archivo, línea y clave; ninguna frase del juego base se culpa.
- [x] CA-T024-2 (TD-216): GIVEN un mod cuyo separador (de listas, de decimales u otro metadato de idioma) no es válido WHEN arranca THEN ese separador se descarta, el idioma base sigue entero y disponible, y el informe lo lista.
- [x] CA-T024-3: GIVEN un mod que declara un idioma NUEVO (no existente en el juego base) con metadatos erróneos WHEN arranca THEN solo ese idioma queda inutilizable y marcado en el informe; los idiomas del juego base y los demás mods no se ven afectados.
- [x] CA-T024-4: GIVEN metadatos de idioma válidos de un mod que añaden una traducción a otro idioma WHEN arranca THEN se aplican como hoy (sin cambios de comportamiento).
- [x] CA-T024-5 (compatibilidad): GIVEN el juego sin mods WHEN se carga el catálogo THEN no cambia ningún texto ni el hash de los textos.

## Notas de implementación
- Archivo probable de la regla: `src/Presentation/Text/LanguageMetadataValidator.cs` (lo toca la validación de `genders`; `EntryValidator.cs` y `AgreementArguments.cs` también la usan). El descarte de los metadatos del mod y la conservación de los del juego base pueden ir en `src/Content/Locale/LocaleMerger.cs`. La sesión decide dónde en la primera lectura y lo anota.
- Reutiliza el diagnóstico existente del informe del mod (`TextDiagnostic`, `ModTextReportBuilder`); si hace falta un tipo de diagnóstico propio y exige tocar `TextDiagnostic.cs`, para y consulta.
- Más de 6 archivos de código: parar y consultar.

## Fuera de alcance
- Marca visible en la fila del mod (022) y arranque en `Game` (017).

## Archivos
- src/Presentation/Text/LanguageMetadataValidator.cs
- tests/Presentation.Tests/Text/ModTextEndToEndTests.cs
- tests/Simulation.Tests/Content/Locale/LocaleMergerTests.cs
- tests/Presentation.Tests/Text/Fixtures/mods/{genders_none,bad_separator,broken_language}/ (nuevos; reclamados por la sesión)

`LocaleMerger.cs` y `EntryValidator.cs` no cambian: el mergedor ya conserva la entrada del juego base debajo de la del mod, y `EntryValidator` recibe los metadatos ya depurados.

## Decisiones propias
1. **Qué es «incompatible»:** un mod puede añadir géneros o categorías de plural a un idioma del juego, no quitarlos; a un idioma sin géneros (`none`) no puede dárselos. Decidido (2026-12-08).
2. Con varios mods, un valor erróneo deja el último válido anterior (de otro mod o del juego), como en las entradas de texto. También en un idioma que solo traen mods. Decidido (2026-12-08).
3. Si los separadores en vigor quedan iguales, los de **todos** los mods de ese par vuelven a los del juego base, aunque uno de ellos fuera correcto por sí solo. Decidido (2026-12-08).
4. Un `language.fallback` erróneo de un mod (vacío, no instalado o en ciclo) devuelve el respaldo que declara el juego base, no «ninguno». Decidido (2026-12-08).
5. Sin tipos de diagnóstico nuevos: se reutilizan los de cada clave (`InvalidGenders`, `InvalidPluralCategories`, separadores, `MissingName`, respaldos) con el detalle. `TextDiagnostic.cs` no se toca.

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
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 598 (Presentation) + 3679 (Simulation) pasan, 0 fallan · build sin warnings · `dotnet format --verify-no-changes` sin cambios.
Criterios: CA-T024-1 `CaT024_1_*` · CA-T024-2 `CaT024_2_*` · CA-T024-3, 4 y 5 `CaT024_3_*`, `CaT024_4_*`, `CaT024_5_*`. El presupuesto de 500 ms por mod no se ha medido (el coste sigue siendo lineal en las entradas).
**Soak**: no aplica (no cambia la simulación).

## Dependencias
- Depende de: production/stories/textos-traducibles/historia-023-correccion-del-texto-anterior-y-del-arranque-con-mods.md
- Desbloquea: historia 017 (arranque de textos en `Game`) y la apertura de la carga de mods
- Deuda que resuelve: TD-216 y, con ella, TD-200

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: LanguageMetadataValidator.cs y sus tests (revisión hecha por la misma sesión que implementó, sin contexto limpio)
1. `LanguageMetadataValidator.cs` tiene 348 líneas (umbral ~300): sacar `LanguageReader` a su propio archivo — Consecuencia: cuesta más leerlo y cambiarlo — Propuesta: deuda (disparador: el próximo cambio en la validación de metadatos)
2. `ModTextEndToEndTests.cs` pasa de 500 líneas y tiene casos que llaman solo al validador; irían en `LanguageMetadataValidatorTests.cs` (fuera de los reclamos) — Consecuencia: los tests de metadatos quedan repartidos en dos archivos — Propuesta: deuda (disparador: el próximo test de metadatos)
3. Con dos mods cuyos separadores chocan, el informe también lista al que era correcto por sí solo (decisión propia 3) — Consecuencia: un autor ve en su mod un error que provoca otro — Propuesta: descartar salvo que el usuario quiera resolverlo por orden de carga

Decidido (2026-12-08): 1 → TD-221; 2 → TD-222; 3 → descartada.

## Notas de cierre
**Cerrada**: 2026-12-08 · **Veredicto**: COMPLETE WITH NOTES · **Criterios**: 5 de 5 · **Desviaciones**: ninguna bloqueante · **Evidencias**: `CaT024_1_*` a `CaT024_5_*` (`ModTextEndToEndTests.cs`) y `Merge_AModRedefinesLanguageMetadata_…` (`LocaleMergerTests.cs`); tras `git merge main` (sin cambios), build sin warnings, `dotnet format --verify-no-changes` limpio y tres pasadas de `dotnet test TheGrass.sln` en verde (598 Presentation, 3679 Simulation); soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (hecha por la sesión que implementó, sin contexto limpio) · **Captura revisada por**: N/A
**Notas**: el presupuesto de 500 ms por mod no se midió en esta historia; la medida queda pendiente para la historia de carga de mods (TD-223).
**Deuda**: resueltas TD-216 y TD-200; nuevas TD-221, TD-222 y TD-223.

## Decisiones fuera del diseño
- Un mod puede añadir géneros o categorías de plural a un idioma del juego, no quitarlos ni dar géneros a un idioma sin ellos (`LanguageMetadataValidator.cs`) · se queda, 2026-12-08
- Con varios mods, un valor erróneo deja el último válido anterior (`LanguageMetadataValidator.cs`) · se queda, 2026-12-08
- Separadores en vigor iguales: los de todos los mods vuelven a los del juego (`LanguageMetadataValidator.cs`) · se queda, 2026-12-08
- Un respaldo erróneo de un mod devuelve el que declara el juego base (`LanguageMetadataValidator.cs`) · se queda, 2026-12-08
- Pendiente de propagar: caso límite en `idioma-y-textos` y nota en ADR-0027 D9
