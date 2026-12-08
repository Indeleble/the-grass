# Historia 023: Corrección del «texto anterior» (TD-135) y del arranque con mods (TD-200)

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-textos-023
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 14 y 4; casos límite 7 y 16
**Pruebas**: `pruebas.md`, CA-10 (aplazado desde la historia 016) y el caso del arranque con mods
**Requisitos**: TR-idioma-003, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D8, D9; ADR-0021 (aprobado), D4
**Resumen del ADR**: un mod puede corregir los textos del juego; la unidad de fusión es (idioma, clave) y gana el último en el orden de carga; un error de significado descarta solo esa entrada y se usa el texto anterior; un mod nunca hace fallar al juego base.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Content (`src/Content/Locale/`) y Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: avisos agrupados por mod con el detalle de cada fallo; texto de respaldo sin diálogos.
- Prohibido: que un mod haga fallar al juego base.
- Límite: presupuesto de carga de 500 ms por mod (ADR-0007).

## Decisión de partida (usuario, 2026-12-08, opción B)
`LocaleMerger` conserva las entradas sustituidas y `EntryValidator` usa como referencia el inglés del JUEGO BASE, no el inglés ya fundido con los mods. Con eso se corrigen a la vez TD-200 (un mod puede impedir el arranque) y TD-135 (CA-10, «se usa el texto anterior»).

## Criterios de aceptación
- [x] CA-T023-1 (TD-200): GIVEN un mod que reescribe una frase en inglés sin uno de sus huecos (`{resource}`) WHEN arranca el catálogo THEN el juego base arranca, la entrada del mod se descarta y el informe del mod la lista con archivo, línea y clave; el validador no culpa a ninguna frase del juego base. — reactiva `AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame`.
- [x] CA-T023-2 (TD-135, CA-10): GIVEN un mod con una entrada de significado incorrecto (plural sin `other`, o un parámetro que el juego no entrega) WHEN se carga THEN esa entrada se descarta, se usa el texto anterior (el del juego base u otro mod anterior) y el informe del mod la lista con archivo, línea y clave; un archivo mal formado marca el mod entero con error y el juego base queda intacto. — reactiva `Ca10_ADiscardedEntry_ShowsTheEarlierText` («1 pieza», no «1 piece» ni `⟦clave⟧`).
- [x] CA-T023-3 (`ADiscardedEntryOfTheLastMod_ShowsTheEarlierModAndThenTheBaseGame`): GIVEN dos mods que sustituyen la misma entrada y el último se descarta por significado WHEN se carga THEN se usa el texto del mod anterior, y si no lo hay, el del juego base.
- [x] CA-T023-4 (`Merge_ReplacedEntries_AreKeptBelowTheWinnerInLoadOrder`, `Merge_TheSameLayersTwice_GivesTheSameEntriesInTheSameOrder`; medida en Evidencias): GIVEN el orden de carga o el número de mods cambia WHEN se funden los textos THEN el resultado sigue siendo determinista y el presupuesto de 500 ms por mod no se supera (medida con los mods de prueba).
- [x] CA-T023-5 (compatibilidad; `Merge_OnlyTheBaseGame_HasOneEntryPerKey` y huella en Evidencias): GIVEN el juego sin mods WHEN se carga el catálogo THEN no cambia ningún texto ni el hash de los textos respecto a antes de la historia.

## Notas de implementación
- Archivos probables: `src/Content/Locale/LocaleMerger.cs` (conservar la pila de entradas sustituidas por (idioma, clave)), `src/Presentation/Text/EntryValidator.cs` (referencia = inglés del juego base) y `src/Presentation/Text/TextCatalogue.cs` (consulta del texto anterior). Más los tests `tests/Presentation.Tests/Text/ModTextEndToEndTests.cs` (quitar los dos `Skip`) y los de `LocaleMerger` en `tests/Simulation.Tests/Content/Locale/`.
- Mantener `ModTextReport` y sus mensajes en inglés fijo (CA-25 de la especificación).
- Más de 6 archivos de código si el cambio crece: parar y consultar.

## Fuera de alcance
- La marca visible en la fila del mod (022) y el arranque en `Game` (017): esta historia va ANTES de la 017.
- El resumen «fallos de textos: N» con su frase (022).

## Archivos
- src/Content/Locale/LocaleMerger.cs
- src/Presentation/Text/EntryValidator.cs
- src/Presentation/Text/TextCatalogue.cs
- tests/Presentation.Tests/Text/ModTextEndToEndTests.cs
- tests/Simulation.Tests/Content/Locale/LocaleMergerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Presentation.Tests/Text/` y `tests/Simulation.Tests/Content/Locale/`, escrito antes que la implementación (los dos tests omitidos se reactivan primero y deben fallar por la razón esperada) y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ModTextEndToEndTests"`, con los dos `Skip` quitados y sin tocar el código (11 pasan, 2 fallan):
- `AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame`: `Assert.False() Failure — Expected: False, Actual: True` (el juego base no arranca).
- `Ca10_ADiscardedEntry_ShowsTheEarlierText`: `Expected: "1 pieza", Actual: "1 piece"`.

Con los tests nuevos y solo la firma `EntryValidationResult.Accepted`: 4 de `LocaleMergerTests` fallan (`Expected: "game|from a|from b", Actual: "from b"`) y 17 de `ModTextEndToEndTests` con `NotImplementedException`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: Presentation 578/578 y Simulation 3678/3678, 0 omitidos; build sin warnings y `dotnet format --verify-no-changes` sin cambios.
- Carga completa (fundir, validar y montar el catálogo) con cada mod de prueba: 0,9–2,3 ms; con los 10 a la vez, 4,9 ms (presupuesto: 500 ms por mod). Medida puntual con una sonda temporal que no se sube.
- Compatibilidad sin mods: SHA-256 de las entradas fundidas y de los textos estáticos de `data/locale` idéntico antes y después (`D3661F39…9FE3A`, 10 entradas, 2 idiomas), con la misma sonda temporal.

**Soak**: no aplica (no cambia la simulación).

## Decisiones aplicadas
- Decidido (2026-12-08): La reescritura `en` de un mod que pierde un hueco del inglés del juego se descarta (CA-T023-1, caso límite 7). Las traducciones pueden seguir omitiendo huecos (ADR-0027 D9, punto 3).
- Decidido (2026-12-08): Ese descarte usa el tipo `UnknownParameter` con un detalle que dice qué hueco falta; un tipo propio pide tocar `TextDiagnostic.cs`, fuera de los reclamos (TD-220).
- Decidido (2026-12-08): `LocaleSet.Languages` trae todas las entradas de cada clave, en orden de carga (manda la última), y `EntryValidationResult.Accepted` es con lo que se monta el catálogo. La historia 017 debe usar `Accepted`, no `Discarded`.
- Una entrada errónea de un mod se notifica aunque otro mod posterior la sustituya.
- Una clave que solo tienen los mods se compara con su `en` ganador, y sus textos `en` no se comparan entre sí. El juego base solo se compara con el inglés del juego base.

## Abierto: otra vía por la que un mod impide arrancar
Un mod que cambia `language.genders` de `es` a `none` bloquea el arranque: se culpa a `alerts.stock.empty` (`InvalidGenderBranch`) y a `resources.firewood.name.gender` (`GenderNotAllowed`) del juego base. Comprobado por ejecución; ya ocurría antes y no depende de la referencia inglesa. Por lectura de `LanguageMetadataValidator`: un metadato no válido de un mod (p. ej. un separador) retira el idioma base entero.
Decidido (2026-12-08): los metadatos de idioma erróneos o incompatibles de un mod se descartan y quedan los del juego base. Se resuelve en la historia 024 (la escribe la sesión principal), antes de la 017 y de abrir la carga de mods. Deuda: TD-216.

## Dependencias
- Depende de: production/stories/textos-traducibles/historia-016-advertencias-de-textos-por-mod.md
- Desbloquea: historia 017 (arranque de textos en `Game`) y la apertura de la carga de mods
- Deuda que resuelve: TD-135; TD-200 solo en lo del inglés del juego base (el resto, TD-216, historia 024)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: LocaleMerger.cs, EntryValidator.cs, TextCatalogue.cs
1. Un mod puede impedir el arranque cambiando los metadatos de un idioma base (ver «Abierto») — Consecuencia: el juego no arranca con ese mod — Propuesta: deuda de prioridad alta (disparador: antes de la historia 017 y de abrir la carga de mods).
2. Si se descarta el `.name` de un mod pero no su `.gender`, queda el nombre anterior con el género del mod (visto por lectura) — Consecuencia: concordancia errónea en ese nombre — Propuesta: deuda (disparador: antes de abrir la carga de mods).
3. El parámetro `discarded` de `TextCatalogue` quita todas las entradas de una clave y solo lo usa `TextCatalogueFallbackTests` — Consecuencia: si la 017 pasa `Discarded`, se pierde el texto anterior — Propuesta: quitarlo en la 017, junto con `Discarded` (tocan también `EntryValidatorTests`).
4. La documentación de `LocaleSet.Languages` no dice que una clave puede repetirse — Consecuencia: un consumidor nuevo podría usar `Single` o `ToDictionary` y fallar con mods — Propuesta: arreglar en la 017.
5. Un hueco perdido se notifica como `UnknownParameter` — Consecuencia: el tipo confunde al autor del mod; el detalle es correcto — Propuesta: deuda (disparador: historia 022).
6. En una clave solo de mods, un `en` ganador con el patrón roto sigue sirviendo de referencia (ya era así) — Consecuencia: se descarta una traducción válida de ese mod — Propuesta: descartar.

Resolución (usuario, 2026-12-08): 1 → TD-216; 2 → TD-217; 3 → TD-218; 4 → TD-219; 5 → TD-220; 6 descartada.

## Notas de cierre
**Cerrada**: 2026-12-08, COMPLETE WITH NOTES (decisión del usuario: «Cerrar y crear la 024») · **Criterios**: 5 de 5 (ninguno aplazado) · **Desviaciones**: queda otra vía por la que un mod impide arrancar (metadatos de idioma, TD-216, historia 024) · **Evidencias**: build sin warnings, `dotnet format --verify-no-changes` sin cambios y `dotnet test TheGrass.sln` 3678 de Simulation y 578 de Presentation, 0 omitidos (repetido al cerrar); soak no aplica
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- La reescritura `en` de un mod que pierde un hueco se descarta; las traducciones pueden omitirlo (`EntryValidator.cs`) · se queda, 2026-12-08
- Ese descarte se notifica como `UnknownParameter` con el hueco que falta (`EntryValidator.cs`) · se queda, 2026-12-08
- El catálogo se monta con `EntryValidationResult.Accepted`, no con `Discarded` (`EntryValidator.cs`, `TextCatalogue.cs`) · se queda, 2026-12-08
- Una entrada errónea de un mod se notifica aunque un mod posterior la sustituya; una clave que solo tienen los mods se compara con su `en` ganador (`EntryValidator.cs`) · aplicadas en el desarrollo, sin pregunta expresa al cerrar
