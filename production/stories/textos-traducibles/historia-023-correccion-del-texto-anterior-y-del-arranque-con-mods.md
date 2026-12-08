# Historia 023: Corrección del «texto anterior» (TD-135) y del arranque con mods (TD-200)

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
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
- [ ] CA-T023-1 (TD-200): GIVEN un mod que reescribe una frase en inglés sin uno de sus huecos (`{resource}`) WHEN arranca el catálogo THEN el juego base arranca, la entrada del mod se descarta y el informe del mod la lista con archivo, línea y clave; el validador no culpa a ninguna frase del juego base. — reactiva `AModRewritingAnEnglishPhraseWithoutASlot_DoesNotBlockTheBaseGame`.
- [ ] CA-T023-2 (TD-135, CA-10): GIVEN un mod con una entrada de significado incorrecto (plural sin `other`, o un parámetro que el juego no entrega) WHEN se carga THEN esa entrada se descarta, se usa el texto anterior (el del juego base u otro mod anterior) y el informe del mod la lista con archivo, línea y clave; un archivo mal formado marca el mod entero con error y el juego base queda intacto. — reactiva `Ca10_ADiscardedEntry_ShowsTheEarlierText` («1 pieza», no «1 piece» ni `⟦clave⟧`).
- [ ] CA-T023-3: GIVEN dos mods que sustituyen la misma entrada y el último se descarta por significado WHEN se carga THEN se usa el texto del mod anterior, y si no lo hay, el del juego base.
- [ ] CA-T023-4: GIVEN el orden de carga o el número de mods cambia WHEN se funden los textos THEN el resultado sigue siendo determinista y el presupuesto de 500 ms por mod no se supera (medida con los mods de prueba).
- [ ] CA-T023-5 (compatibilidad): GIVEN el juego sin mods WHEN se carga el catálogo THEN no cambia ningún texto ni el hash de los textos respecto a antes de la historia.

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
**Soak**: no aplica (no cambia la simulación).

## Dependencias
- Depende de: production/stories/textos-traducibles/historia-016-advertencias-de-textos-por-mod.md
- Desbloquea: historia 017 (arranque de textos en `Game`) y la apertura de la carga de mods
- Deuda que resuelve: TD-135 y TD-200

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No aplica.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible.)
- [ ] /revisar-codigo aprobado.
