# Historia 010: Pseudoidioma

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-textos-010
> **Versión del manifiesto**: 2026-12-06d
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), regla 12 y «Fórmulas»
**Pruebas**: `pruebas.md`, CA-20 (parte automática: generación del pseudotexto)
**Requisitos**: TR-idioma-002
**ADR**: ADR-0027 (aprobado), «Tests» punto 7 (pseudoidioma generado, revisado con captura)
**Resumen del ADR**: el pseudoidioma es un idioma de prueba generado a partir de `en`, no visible para el jugador, que alarga cada texto el margen de `text_growth_margin_pct`.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: aritmética entera; el margen viene de `data/` (parámetro, no literal).
- Prohibido: hardcodear 40; `double` en la fórmula; ofrecer el pseudoidioma en el selector.
- Límite: se genera al arrancar solo si se pide (no entra en el presupuesto de carga normal).

## Criterios de aceptación
- [x] (`PseudoLength_IsTheIntegerCeilingOfTheGrowth`, `Translate_PlainText_HasThePseudoLengthInTextElements`, `Translate_WithNoMarginOrNoText_ChangesNothing`) Fórmula: GIVEN margen 40 WHEN `longitud_pseudo = (longitud × (100 + margen) + 99) div 100` THEN «Colonos fallecidos» (18) sale con 26 caracteres, y 10 caracteres con margen 40 salen con 14 (no 15); con margen 0 el texto no cambia; con texto vacío sale vacío.
- [x] (`Translate_GrowsOnlyTheLiteralTextAndKeepsNamesKeysAndBraces`, `Translate_KeepsThePatternValidWithTheSameParameters`, `Translate_ComposesWithTheSameArguments`, `Translate_KeepsApostrophesAndQuotedBracesReadableAfterComposing`) Contenido seguro: GIVEN un patrón con parámetros, plurales o `select` WHEN se pseudotraduce THEN solo se alarga el texto literal; los nombres de parámetro, las llaves y las claves de rama no se tocan, y el resultado sigue pasando el validador de las historias 003 y 005 y compone con los mismos argumentos.
- [x] (`Translate_MarksTheTextWithBracketsAndAccentedLatinLetters`, `Translate_SameTextAndMargin_GivesTheSamePseudoText`) Marca reconocible: GIVEN un texto pseudotraducido THEN va entre corchetes `[…]` y usa letras acentuadas legibles (latino con glifo, regla 13) para que se distinga a simple vista en una captura; el relleno es determinista (mismo texto y margen → mismo pseudotexto).
- [x] (`Constructor_MarginOutOfRange_Throws`, `Constructor_MarginOnTheBounds_IsAccepted`) Rango del parámetro: GIVEN `text_growth_margin_pct` fuera de 0–200 WHEN se crea el generador THEN `ArgumentOutOfRangeException`; `default` no existe (se pasa siempre).
- [x] (`Generator_ExposesNoLanguageCodeNorMetadata`, guarda; y por inspección: nada en `src/` crea el generador) No visible: GIVEN el generador THEN no registra su código entre los idiomas instalados que descubre la historia 002 (no es una carpeta de `data/locale/`); solo se activa con una petición explícita de pruebas (la historia 020 lo enlaza y la 014 no lo lista).

## Notas de implementación
- La longitud se cuenta en elementos de texto Unicode (no en unidades UTF-16) para no partir un carácter acentuado.
- La captura revisada por el usuario (CA-20, parte visual) es de la historia 020.

## Fuera de alcance
- Aplicarlo a una escena (historia 020).

## Archivos
- src/Presentation/Text/PseudoLanguage.cs
- src/Presentation/Text/PseudoLength.cs
- tests/Presentation.Tests/Text/PseudoLanguageTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Fronteras: longitud 0, 1, 10; margen 0, 1, 200; texto con `{count, plural, one {…} other {…}}` anidado; texto con `''`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~PseudoLanguageTests`, 37 casos, con solo firmas. Fallan 34:
- `PseudoLength_*` y `Translate_*`: `System.NotImplementedException : The method or operation is not implemented.`
- `Constructor_MarginOutOfRange_Throws` (-1, 201): el constructor vacío no lanza.
- Pasan 3, que son guardas y no prueban comportamiento: `Constructor_MarginOnTheBounds_IsAccepted` (0, 200) y `Generator_ExposesNoLanguageCodeNorMetadata`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Presentation 314/314 (37 de esta historia), Simulation 2893/2893. `dotnet build` con 0 warnings y `dotnet format --verify-no-changes` sin cambios. Tras el rojo se corrigió el fixture de un test (faltaba declarar `who` como colono para admitir `who_sex`), en su propio commit y sin cambiar aserciones. Refactor: no hizo falta.

## Dependencias
- Depende de: `historia-003-messageformat-y-validador-de-patrones.md`, `historia-006-catalogo-con-respaldo-por-clave.md`
- Desbloquea: 020

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no toca `src/Simulation` ni `data/`.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible; la captura es de la historia 020.)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PseudoLanguage.cs`, `PseudoLength.cs`, `PseudoLanguageTests.cs`
Comprobaciones automáticas OK · ADR-0027 COMPLIANT · Arquitectura CLEAN · TDD OK · Godot N/A · Testabilidad TESTABLE. Hecha por la misma sesión que implementó, sin subagentes.
1. Las reglas ICU del apóstrofo están dos veces (`PseudoLanguage.Writer.WriteApostrophe` y `PatternValidator.StepApostrophe`) — Consecuencia: un cambio de reglas en una puede dejar la otra desfasada y estropear un pseudotexto — Propuesta: deuda (disparador: la próxima historia que toque `PatternValidator`).
2. `Translate` solo admite patrones: las entradas `*.gender` y `language.*` no son textos — Consecuencia: si la 020 pseudotraduce todo el catálogo, rompe la concordancia y los metadatos — Propuesta: deuda (disparador: historia 020).
3. `text_growth_margin_pct` aún no está en `data/` (la especificación no dice en qué archivo) — Consecuencia: la 020 no tiene de dónde leer el valor — Propuesta: deuda (disparador: historia 020).
4. Un patrón con llaves sin cerrar lanza `IndexOutOfRangeException` — Consecuencia: ninguna con patrones ya validados, que es el contrato — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 5 de 5 · **Desviaciones**: cierre sin soak (no existe SimCli; además no cambia la simulación); el criterio «No visible» se comprueba con una guarda estructural que ya pasaba en rojo; la sesión sin ventana implementó, revisó y cerró · **Evidencias**: `tests/Presentation.Tests/Text/PseudoLanguageTests.cs`
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Los corchetes cuentan dentro de `longitud_pseudo`; si el margen no deja sitio (1 carácter al 40 %, 10 al 1 %), sale con `longitud + 2` (`PseudoLanguage`) [PREGUNTA: aplicada la recomendada: se queda]
- Con margen 0 el patrón sale idéntico, sin corchetes ni acentos (`PseudoLanguage.Translate`) [PREGUNTA: aplicada la recomendada: se queda]
- En plurales y `select`, el texto exterior y cada rama crecen por separado según su propio texto literal; los valores de los parámetros no se alargan (`Writer.WriteMessage`) [PREGUNTA: aplicada la recomendada: se queda]
- Letras acentuadas solo para `a c e i n o s u y z` y sus mayúsculas; relleno ` áéíóú` repetido, con espacio para que pueda partir línea (`Writer`) [PREGUNTA: aplicada la recomendada: se queda]
