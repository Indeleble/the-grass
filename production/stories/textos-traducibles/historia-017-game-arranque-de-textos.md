# Historia 017: `Game`: lectura de carpetas y arranque de textos

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación (`Game`)
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r2-textos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 2, 3, 4 y 16
**Pruebas**: `pruebas.md`, CA-03 y CA-25 (recorrido de arranque), CA-26 (arranque con un idioma ausente)
**Requisitos**: TR-idioma-002, TR-idioma-004
**ADR**: ADR-0027 (aprobado), D3 («Todos los idiomas se cargan y validan al arrancar»), D7, D9; ADR-0011 (aprobado, `Game` es capa fina); ADR-0007 (aprobado, presupuesto de carga: 2 s base, 500 ms por mod)
**Resumen del ADR**: `Game` lee los PO con `Content`, pasa las entradas a `Presentation` (mapeando `PoEntry` a `TextEntry`), fija el idioma elegido y no compone frases. En el juego base un error de validación bloquea el arranque; en un mod, no. Un error técnico sale en inglés y no pasa por el catálogo.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Game (`src/Game/Text/`)
**APIs de Godot**: `OS.GetLocale()` (idioma del sistema)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Game` solo enlaza `Content` con `Presentation`; carga y valida todos los idiomas al arrancar; errores de arranque en inglés.
- Prohibido: componer frases o contener literales de texto en `Game`; leer archivos PO con el cargador de Godot.
- Límite: textos del juego base dentro de los 2 s de carga y cada mod dentro de 500 ms.

## Criterios de aceptación
- [x] Arranque: GIVEN `data/locale/` del juego base y `user://mods/<id>/data/locale/` de los mods activos WHEN arranca el juego THEN `Content` lee y funde, `Game` mapea `PoEntry` → `TextEntry`, `Presentation` valida y el catálogo queda listo con el idioma elegido por la historia 014 (CA-03 de extremo a extremo, con el idioma del sistema leído de `OS.GetLocale()`). — `Ca03_*`, `Layers_*` y arranque headless; la lista de mods activos está vacía hasta que exista el cargador de mods.
- [x] CA-26 (arranque): GIVEN un ajuste guardado con un idioma que ya no está WHEN arranca THEN usa el idioma por defecto, el ajuste se conserva en el almacén y el juego no muestra diálogos. — `Ca26_ASavedLanguageThatIsGone_*`
- [x] CA-25: GIVEN un error de carga de datos (PO mal formado en el juego base) WHEN se informa THEN el mensaje está en inglés, con archivo, línea y clave, no pasa por `ITextCatalogue` y bloquea el arranque; en un mod marca el mod y el juego arranca. — `Ca25_*` (la salida del proceso en el motor no se ha ejercitado)
- [ ] Medida de carga (criterio 5 de «Criterios de validación» del ADR): GIVEN `en` y `es` completos del juego base y un mod de ejemplo WHEN se mide el arranque de textos en el editor y en el exportado THEN queda registrado el tiempo de lectura + validación + construcción del catálogo, dentro de 2 s para el juego base y 500 ms por mod; si no se cumple, queda anotado como deuda con su historia.
- [x] Sin Godot en la lógica: GIVEN el enlace `Content` → `Presentation` THEN vive en una clase `TextBootstrap` sin tipos de Godot (solo el idioma del sistema entra como `string`), probada con xUnit; la parte con motor (`OS.GetLocale`, rutas `user://`) es un adaptador mínimo.

## Notas de implementación
- [PREGUNTA: aplicada la recomendada] Si el proyecto de tests no puede referenciar `Game` (depende del SDK de Godot), `TextBootstrap` se prueba desde `tests/Presentation.Tests` con un `Content` y un almacén de ajuste simulados, y el adaptador con motor se verifica en ejecución (mismo criterio que la historia 018). No se crea un proyecto de tests nuevo sin preguntar.
- La lectura de carpetas usa las rutas de ADR-0007 y ADR-0021 D4; esta historia no define rutas nuevas.
- `data/game/text/text.jsonc` (margen) lo carga el flujo de datos de `Content`, no `TextBootstrap`.

## Fuera de alcance
- Entregar los textos al motor (historia 018).
- La pantalla de Opciones y el archivo de ajustes real (historia 021).

## Archivos
- src/Game/Text/TextBootstrap.cs
- src/Game/Text/PoEntryMapper.cs
- src/Game/Text/SystemLocaleProvider.cs
- src/Game/Text/GameTexts.cs (autoload `Texts`; no estaba en la lista: sin él nada arranca)
- src/Game/TheGrass.Game.csproj (referencia a `Content`)
- src/Game/project.godot (autoload)
- tests/Presentation.Tests/Text/TextBootstrapTests.cs
- tests/Presentation.Tests/Presentation.Tests.csproj (compila como enlace las clases de `Game` sin motor)

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: carpeta `data/locale/` sin `en`, mod sin `language.po`, dos mods con el mismo idioma, sistema en `pt_BR` con solo `pt`.

## Evidencias
**Tipo**: Integración · **Exigido**:
- Integración: test xUnit del recorrido de `TextBootstrap` y registro de la medida de carga en el editor y en el exportado.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TextBootstrapTests"` → `Con error: 15, Superado: 0, Total: 15`; todos con `System.NotImplementedException` en `TextBootstrap.Load`, `TextBootstrap.Layers` y `PoEntryMapper.ToTextEntries`.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests` → 656 de 656; build sin warnings; `dotnet format --verify-no-changes` sin cambios. En la solución entera, con ocho sesiones a la vez, fallaron por tiempo `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` y `PatternValidatorTests.ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` (ajenos a la historia).
**Medida de carga** (editor, headless, solo juego base `en` + `es`): 989 ms el primer arranque, 126 ms el segundo; dentro de 2 s. Sin medir: mod de ejemplo (no hay cargador de mods) y exportado (no hay `export_presets.cfg`).

## Desviaciones y decisiones
- `Presentation.Tests` no referencia `Game` (el manifiesto prohíbe Godot en él): compila como enlace los `.cs` sin motor.
- [PREGUNTA: aplicada la recomendada] Sin tabla de tipos de parámetro, `EntryValidator` recibe las firmas vacías.
- [PREGUNTA: aplicada la recomendada] El ajuste de idioma dura una sesión (`SessionLanguageSetting`) hasta la historia 021.
- [PREGUNTA: aplicada la recomendada] Un error del juego base se muestra con `OS.Alert` y el juego sale con código 1.
- [PREGUNTA: aplicada la recomendada] Un juego base sin `en` también bloquea el arranque.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Game/Text/*`, `TextBootstrapTests.cs`
1. Defecto previo en `Presentation`: `EntryValidator.Validate` lanza `UnbalancedBracesException` si un patrón **inglés** está mal formado (al construir las referencias) — Consecuencia: un PO inglés mal escrito, también de un mod, deja el arranque sin textos y sin diagnóstico — Propuesta: arreglar ahora (historia de corrección en `src/Presentation`, fuera de los reclamos de esta sesión).
2. Firmas de parámetros vacías en `TextBootstrap` — Consecuencia: el primer texto base con `{x_gender}` o `{x_sex}` bloquea el arranque — Propuesta: deuda (disparador: primer texto con esos sufijos en `data/locale/`).
3. Los diagnósticos del catálogo en ejecución no se escriben en ningún registro — Consecuencia: una clave ausente solo se ve como `⟦clave⟧` — Propuesta: deuda (disparador: primera pantalla con textos).

## Dependencias
- Depende de: `historia-002-fusion-por-capas-y-descubrimiento.md`, `historia-011-language-po-y-margen-de-crecimiento.md`, `historia-014-eleccion-de-idioma.md`, `historia-016-advertencias-de-textos-por-mod.md`
- Desbloquea: 018, 019, 021

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): NOT ASSESSED
- La medida de carga está incompleta: solo editor y juego base (989 ms y 126 ms). Faltan el mod de ejemplo (no hay cargador de mods) y el exportado (no hay `export_presets.cfg`). Lo resuelven esas dos piezas, o que el usuario acepte cerrar y dejar la medida como deuda con su historia.
- Lo demás está en regla: resto de criterios cubiertos, test `2a984366` antes que feat `0856a0d8`, build sin warnings y formato limpio; autorrevisión APPROVED WITH SUGGESTIONS (el patrón inglés mal formado es la historia 025; deuda TD-410 y TD-411).
- Al cerrarla hay que revisar las deudas con disparador en esta historia: TD-149, TD-201, TD-217, TD-218 y TD-219.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
