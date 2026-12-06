# Historia 001: Lector de PO del subconjunto

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: En curso
> **Capa**: Presentación (pieza en `Content`)
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-po-reader
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (estado: aprobado), reglas 4 y 16
**Pruebas**: `docs/10-sistemas/interfaz/idioma-y-textos/pruebas.md`, CA-25 (parte de Content); forma del PO según ADR-0027 D3 y D9 («Tests», 6)
**Requisitos**: TR-idioma-002, TR-idioma-004, TR-idioma-001
**ADR**: ADR-0027 — Textos traducibles (estado: aprobado), D3, D7, D9; ADR-0026 R8
**Resumen del ADR**: un lector propio en `Content` lee el subconjunto de PO (clave = `msgid`, texto = `msgstr`), valida solo la forma y entrega entradas en tipos de la BCL, con errores en inglés con archivo, línea y clave. No interpreta ICU ni compone.
**Versión del ADR**: 2026-12-05 (notas posteriores del 2026-12-06)
**Ensamblado**: Content (`src/Content/Locale/`, carpeta autorizada por N11)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lector propio del subconjunto de A-0027 D3 (cabecera con `Language` igual a la carpeta y `charset=UTF-8`; `msgid` = clave; `#, fuzzy` o `msgstr` vacío = sin traducir); valida solo la forma; errores en inglés con `archivo:línea [clave] motivo`; entradas `PoEntry` (clave, texto, origen, archivo, línea).
- Prohibido: interpretar ICU, componer, referenciar la librería ICU, `Presentation` o Godot; admitir `msgid_plural`, `msgstr[n]`, `msgctxt` o `.mo`; traducir un error técnico.
- Límite: la carga entra en el presupuesto de ADR-0007 (2 s juego base, 500 ms por mod).

## Criterios de aceptación
*De ADR-0027 D3 y D9 y de `pruebas.md`, acotados a esta historia:*
- [ ] Forma admitida: GIVEN un PO con cabecera `Language: es` en la carpeta `es` y `charset=UTF-8`, y entradas con `msgid`/`msgstr` (con continuación de líneas y comentarios `#` y `#.`) WHEN se lee THEN devuelve una `PoEntry` por entrada con clave, texto, origen, archivo y línea de su `msgid`.
- [ ] Sin traducir (CA-05, parte de forma): GIVEN una entrada con `msgstr` vacío o marcada `#, fuzzy` WHEN se lee THEN no sale como traducida (queda marcada como sin traducir y no sustituye a nada al fundir, historia 002).
- [ ] Rechazos de forma, cada uno con archivo, línea y clave y sin interrumpir la lectura del resto: `msgid_plural`, `msgstr[n]`, `msgctxt`, archivo `.mo`; cabecera ausente, `Language` distinto de la carpeta o charset distinto de UTF-8; clave que no cumple `[a-z0-9_]` en segmentos separados por punto; clave repetida en un mismo origen aunque esté en dos archivos; comentario normal que contiene la palabra `fuzzy`; sintaxis rota (comillas sin cerrar, `msgstr` sin `msgid`).
- [ ] CA-25 (parte de Content): GIVEN un error de lectura WHEN se informa THEN su texto está en inglés fijo y no pasa por ningún sistema de traducción (no hay referencia a `Presentation`).
- [ ] Tipo de valor y parseo: los errores son `ContentError` (existente) con `Line` y `Key`; formatos admitidos y rechazados los de arriba; el `default` de una entrada de `PoEntry` no existe (el tipo es `record`, sin valor por defecto útil: una `PoEntry` con clave vacía no se produce nunca).
- [ ] Rendimiento: sin impacto esperado — lectura de texto lineal; se mide dentro del presupuesto de carga en la historia 017.

## Notas de implementación
- `PoEntry(string Key, string Text, string Origin, string File, int Line)` tal como en «Interfaces» de ADR-0027; tipos de la BCL, sin dependencia de `Presentation`.
- La forma se valida aquí; el significado (huecos, plurales, géneros) es de `Presentation` (historias 003 a 005).
- Todo mensaje de error es una constante en inglés, con comillas simples `'…'` (convención de `ErrorMessages`).
- Un `msgid` con segmentos solo ASCII en minúsculas, dígitos y `_` (D2).

## Fuera de alcance
- Historia 002: fusión por capas y descubrimiento de carpetas de idioma.
- Historias 003 a 005: validación de patrones y significado.

## Archivos
- src/Content/Locale/PoEntry.cs
- src/Content/Locale/PoReader.cs
- src/Content/Locale/PoReadResult.cs
- src/Content/Locale/PoFileParser.cs
- src/Content/Locale/PoKeyShape.cs
- src/Content/Locale/PoMessages.cs
- tests/Simulation.Tests/Content/Locale/PoReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación (la revisión del qa-tester no se hizo: sin subagentes en esta sesión). Valores de frontera a cubrir: archivo vacío, solo cabecera, `msgstr` de varias líneas, clave de un solo segmento, clave con mayúscula (rechazada).

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Simulation.Tests/Content/Locale/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~PoReaderTests"` — los 36 tests de `PoReaderTests` fallan con `System.NotImplementedException : The method or operation is not implemented.` (firmas de `PoReader` sin comportamiento).
**Verde final** (lo rellena /dev-story): —

## Dependencias
- Depende de: Ninguna
- Desbloquea: 002, 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
