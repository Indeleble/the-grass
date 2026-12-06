# Historia 003: MessageFormat y validador de patrones

> **Épica**: textos-traducibles (`production/epics/textos-traducibles.md`)
> **Estado**: Hecha — 2026-12-06. Cerrada por la principal al integrar: la anotación de la dependencia (licencia, versión y commit del repositorio) está en «Librerías aprobadas» del manifiesto de control.
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-validador-icu
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobado), reglas 6, 9; caso 7 y 16
**Pruebas**: `pruebas.md`, CA-10 (parte de patrón: plural sin `other`); ADR-0027 «Tests» 2 y 5
**Requisitos**: TR-idioma-004, TR-avisos-007
**ADR**: ADR-0027 (aprobado), D4, D9 y «Librería ICU para .NET»; `spike-icu-messageformat.md` (concluyente)
**Resumen del ADR**: las frases usan ICU MessageFormat con parámetros con nombre; solo `{x}`, `{x, number}`, `plural` (con `=N` entero) y `select`, con `other` obligatorio; todo lo demás y `#` son error. La librería es MessageFormat 8.0.0 (permiso N2), solo en `Presentation`. El validador propio es obligatorio porque la librería compone sin error `date`, `time`, `selectordinal`, `offset`, `percent`, `currency` y `#`.
**Decisión del usuario, 2026-12-06 («Opción 1a»):** `{x, number, integer}` sale del subconjunto; el validador la rechaza. Subconjunto vigente: `{x}`, `{x, number}`, `plural`, `select`. La principal aplica el cambio a ADR-0027 D4 y al manifiesto.
**Versión del ADR**: 2026-12-05 (notas del 2026-12-06)
**Ensamblado**: Presentation (`src/Presentation/Text/`, carpeta autorizada por N11)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un único ensamblado referencia MessageFormat (`Presentation`) con la versión fijada `[8.0.0]`; cultura explícita en cada llamada; recorrer cada `msgstr` entero, también las ramas anidadas.
- Prohibido: `Godot` y `Content` en `Presentation`; `#`, `msgid_plural`, `msgctxt`; la cultura actual con la librería.
- Límite: componer solo cuando cambia un modelo de vista.

## Criterios de aceptación
- [x] Dependencia (anotada en el manifiesto de control, «Librerías aprobadas», el 2026-12-06; el resto, cubierto por `OnlyPresentationReferencesTheMessageFormatPackage`): `Presentation.csproj` añade `PackageReference` a MessageFormat con `Version="[8.0.0]"`; `Simulation`, `ModApi` y `Content` no la referencian (test de arquitectura, ADR-0027 «Tests» 8); el registro de terceros anota que el `.nupkg` no lleva licencia y que la MIT sale del `LICENSE` del repositorio en el commit `dae6f0b`.
- [x] Patrones válidos: GIVEN `{x}`, `{x, number}`, `{x, plural, =0 {…} one {…} other {…}}`, `{x, select, … other {…}}`, anidados (`select` ⊃ `plural`, `plural` ⊃ `select`), apóstrofo `''` y `'{'…'}'` WHEN se validan THEN no hay error.
- [x] Construcciones rechazadas (cada una con archivo, línea y clave, en inglés): `date`, `time`, `selectordinal`, `offset`, `number, percent`, `number, currency`, **`number, integer`** (decisión 1a), tipo desconocido, estilo desconocido, `#` en cualquier nivel de un `plural` (incluido dentro de un `select` anidado), llaves desequilibradas, nombre de parámetro fuera de `[a-z0-9_]`, clave de plural que no sea categoría CLDR o `=` + entero (`=1.5`, `onee`), `plural` o `select` sin `other` (CA-10, plural sin `other`).
- [x] Ramas anidadas: GIVEN un error dentro de una rama que la librería solo analizaría al usarla WHEN se valida THEN el validador lo encuentra igualmente; el error lleva el archivo, la línea y la clave de la entrada (los de la librería llegan con línea y columna 0).
- [x] Tipos de excepción: GIVEN el fijado de la jerarquía de excepciones de la librería WHEN se compone con parámetro ausente, `other` ausente, tipo equivocado en `plural` (`FormatException`) THEN un test fija qué excepción sale en cada caso y la capa de composición (historia 007) las captura todas.
- [x] Tipo de valor y parseo: `PatternIssue` con tipo de problema (enumeración inglesa), posición y texto; formatos admitidos y rechazados los de arriba; `default(PatternIssue)` no es un resultado válido y no se produce.
- [x] Rendimiento: validar una frase de ejemplo < 50 µs de media (la composición mide 2,5–2,9 µs; el validador solo corre al arrancar, dentro del presupuesto de carga).

## Notas de implementación
- Diseño probado en el spike: `new PatternParser().Parse(new StringBuilder(msgstr))` en cada nivel; las ramas con una clase que herede de `BaseFormatter` y llame a `ParseArguments` (`protected internal`); comprobación propia de `#` (llaves a profundidad 0 y apóstrofos como en `ReplaceNumberLiterals`), de nombres, de claves de plural y de `other`.
- Una instancia de `MessageFormatter(useCache: true)`; nunca el estático `MessageFormatter.Format` (bloqueo global); la caché guarda por texto de patrón, así que nunca se construye un patrón con valores dentro.
- [PREGUNTA: aplicada la recomendada] Las categorías CLDR válidas por idioma las declara `language.plural_categories` (historia 004); aquí se acepta cualquier categoría CLDR con forma válida y 005 las contrasta con las del idioma.
- Todo valor numérico nuevo (tolerancias, tamaños) a `data/`; esta historia no necesita ninguno.

## Fuera de alcance
- Historia 005: huecos, plurales y géneros contra `en`.
- Historia 007: composición con cultura.

## Archivos
- src/Presentation/Presentation.csproj
- src/Presentation/Text/PatternValidator.cs
- src/Presentation/Text/PatternIssue.cs
- src/Presentation/Text/PluralBranchParser.cs
- tests/Presentation.Tests/Text/PatternValidatorTests.cs
- tests/Presentation.Tests/Text/MessageFormatExceptionsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación. Los 18 patrones inválidos y 19 válidos del spike (`prototypes/spike-icu-messageformat/`) son el punto de partida; añadir `integer`.

## Evidencias
**Tipo**: Lógica · **Exigido**:
- Lógica: test xUnit en `tests/Presentation.Tests/Text/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests/Presentation.Tests.csproj --logger "console;verbosity=minimal"` — 38 con error, 63 superados, 101 en total. Fallan los de `PatternValidatorTests` (`ValidPattern_HasNoIssues`, `RejectedPattern_ReportsItsKind`, `ErrorInsideNestedBranch_IsFoundWithTheEntrySource`, `Describe_NamesFileLineAndKeyInEnglish`, `Issue_IsNeverTheDefaultValue`, `SeveralProblems_AreAllReported`, `ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage`) con `System.NotImplementedException : The method or operation is not implemented.` (firmas vacías). Los 37 de arriba fallan por `NotImplementedException`; el 38.º, `EveryLibraryException_DerivesFromMessageFormatterException`, falló por una aserción: mi suposición de una jerarquía uniforme era falsa (`FormatterNotFoundException : Exception`, `UnbalancedBracesException : ArgumentException`); se corrigió en el commit feat como `Hierarchy_IsNotUniform_SoCompositionMustCatchEachBase`. El resto de `MessageFormatExceptionsTests` y `OnlyPresentationReferencesTheMessageFormatPackage` pasaron ya: caracterizan la librería y el `.csproj`, no necesitan el validador.
Segundo ciclo (hallado en la revisión): `MalformedBranches_AreReportedAsUnparseable` falló con `Jeffijoe.MessageFormat.Parsing.MalformedLiteralException : Parser error: Expected a key, but found start of a new block.` (el validador lanzaba en `{n, plural, {a} other {c}}`); commit test `2b8c9d5`, arreglo `e9f959d`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Presentation.Tests 104 superados, 0 fallan; Simulation.Tests 2747 superados, 0 fallan · `dotnet build --no-incremental` 0 advertencias, 0 errores · `dotnet format --verify-no-changes` sin cambios.
**Dependencia restaurada** (comprobada en `~/.nuget/packages/messageformat/8.0.0/messageformat.nuspec` y `dotnet list package --include-transitive`): MessageFormat 8.0.0 exacta, sin paquetes transitivos; grupo `net8.0` del `.nuspec` sin dependencias (solo `netstandard2.0` pide `System.Memory`); el `.nuspec` no declara licencia y el `.nupkg` no lleva `LICENSE`; repositorio `jeffijoe/messageformat.net`, commit `dae6f0b05094893f4f5e51ec46a0f0d68ba9ed54`. La licencia MIT del `LICENSE` en ese commit es la que comprobó el spike (`spike-icu-messageformat.md`, comprobación 1); esta sesión no la ha vuelto a leer del repositorio.
**Uso desde varios hilos**: sin verificar (el validador no guarda estado entre llamadas salvo el `PluralBranchParser`, que tampoco; la librería no se ha medido con hilos). D6 compone en el hilo de presentación.

## Dependencias
- Depende de: Ninguna (opera sobre texto; no necesita el lector)
- Desbloquea: 004, 005, 006, 007

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia la simulación)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS, abajo)

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Presentation.csproj`, `Text/PatternValidator.cs`, `Text/PatternIssue.cs`, `Text/PluralBranchParser.cs` y sus dos archivos de test
1. El validador acepta claves duplicadas en una rama (`one {a} one {b}`) — Consecuencia: un traductor puede dejar una rama muerta sin aviso; la librería usa una y la otra no se muestra nunca — Propuesta: arreglar en la historia 005 (contraste con `en`), donde ya se recorren las claves
2. `PatternIssue.Position` es el desplazamiento dentro del nivel de texto donde se halló (la rama), no dentro del `msgstr` entero — Consecuencia: el mensaje de error de un patrón anidado señala una posición que el traductor no localiza en la línea; archivo, línea y clave sí son exactos — Propuesta: deuda (disparador: la historia 004, cuando el lector del catálogo muestre estos errores)
3. `ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` mide tiempo real — Consecuencia: en una máquina muy cargada podría fallar de forma intermitente aunque el validador no cambie — Propuesta: descartar mientras el margen siga siendo grande; en cuarentena si llega a fallar
4. El uso del validador y de `MessageFormatter` desde varios hilos no está comprobado — Consecuencia: ninguna mientras se valide al arrancar y se componga en el hilo de presentación (D6) — Propuesta: deuda (disparador: cualquier historia que componga fuera de ese hilo)
5. El criterio 1 pide anotar en el «registro de terceros» que el `.nupkg` no lleva licencia; esa anotación (fuera de las rutas de esta sesión) no está hecha — Consecuencia: la licencia de la dependencia nueva queda sin registrar hasta que la principal la escriba — Propuesta: la principal la escribe al integrar
