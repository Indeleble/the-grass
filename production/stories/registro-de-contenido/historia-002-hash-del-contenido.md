# Historia 002: Hash SHA-256 del modelo tipado canónico

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-002
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (guardado)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01; criterios de ADR-0007 («Criterios de validación»: mismo hash en dos ejecuciones)
**Requisitos**: TR-datos-002 (hash)
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: el hash es SHA-256 sobre el modelo tipado en forma canónica (orden por ID de texto, decimales normalizados), independiente del formato y de los comentarios.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: hash SHA-256 del modelo tipado canónico, en `Simulation`; los reales son `double`.
- Prohibido: hash sobre el texto de los archivos; orden de un contenedor no estable; usar IDs enteros entre ejecuciones; `float`; reloj, azar y hash por proceso del sistema (`string.GetHashCode`, `System.HashCode`, `StringComparer`/`EqualityComparer<string>.GetHashCode`).
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC002-1: GIVEN el mismo contenido en dos ejecuciones y con las entradas en otro orden THEN el hash es el mismo (y coincide con un vector dorado). — `Hash_SampleContent_MatchesTheGoldenVector`, `Hash_NoTables_MatchesTheGoldenVector`, `Hash_EntriesAndTablesInAnotherOrder_IsTheSame`
- [x] CA-RC002-2: GIVEN el cambio de un valor, de un ID o de la tabla de una entrada THEN el hash cambia. — `Hash_OneValueChanges_Changes`, `Hash_OneIdChanges_Changes`, `Hash_EntryMovedToAnotherTable_Changes`, `Hash_TableRenamed_Changes`
- [x] CA-RC002-3: GIVEN los decimales `1.50` y `1.5` convertidos a `Ratio` o `double` THEN el hash es el mismo; la cultura actual no influye. — `Hash_SameRatioWrittenTwoWays_IsTheSame`, `Hash_SameDoubleWrittenTwoWays_IsTheSame`, `Hash_OtherCurrentCulture_IsTheSame`
- [x] CA-RC002-4: GIVEN dos campos de texto adyacentes («ab» + «c» frente a «a» + «bc») THEN los hashes difieren. — `Hash_AdjacentTextsSplitElsewhere_Differs`
- [x] Determinismo: el hash depende solo del modelo tipado. — vector dorado, `Hash_OnlyTheOriginChanges_IsTheSame`
- [ ] Rendimiento: dentro de los 2 s de carga del juego base (se mide en la historia 011). — aplazado a la 011

## Notas de implementación
- Cada tipo de entrada escribe sus campos en un escritor canónico propio del contenido (`System.Security.Cryptography`, BCL). El escritor canónico del estado (ADR-0002) es de la épica del bucle.
- El orden de carga de los mods entra en el hash compuesto (historia 009).
- `IContentTable<T>` no permite todavía contar ni recorrer las entradas, y esta historia lo necesitará (sugerencia 2 de la revisión de la 001).

## Fuera de alcance
- Guardar el hash en la cabecera e imprimirlo en SimCli.

## Archivos
Reales (4):
- src/Simulation/Content/ContentHashWriter.cs
- src/Simulation/Content/ContentSet.cs
- src/Simulation/Content/ContentTable.cs
- tests/Simulation.Tests/Datos/ContentHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ContentHashTests" --logger "console;verbosity=minimal"` (solo firmas):
```
ContentHashTests.Hash_SampleContent_MatchesTheGoldenVector [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Content.ContentSet.Create(IReadOnlyDictionary`2 tables)
ContentHashTests.Hash_TableThatCannotBeWritten_FailsNamingIt [FAIL]
   Expected: typeof(System.InvalidOperationException)
   Actual:   typeof(System.NotImplementedException)
Con error: 27, Superado: 0, Omitido: 0, Total: 27
```
El vector dorado se calculó aparte (PowerShell: `BinaryWriter` y `SHA256` sobre la forma canónica), antes de escribir la implementación.
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests`: 776 pasan, 0 fallan (27 de `ContentHashTests`) · `dotnet build`: 0 advertencias · `dotnet format TheGrass.sln --verify-no-changes`: sin cambios. Sin refactor aparte. Test `73ed03f` antes que implementación `eb929fd`.

## Revisión
`/revisar-codigo`, 2026-12-04, en la misma sesión: **APPROVED WITH SUGGESTIONS**, sin cambios obligatorios.
1. El `<remarks>` de `ContentHashWriter` promete de más: texto vacío, entero 0 y `double` 0 dan los mismos bytes; la unicidad exige que cada tipo escriba siempre los mismos campos en orden, con las listas precedidas de su número.
2. Un campo olvidado en `WriteCanonical` queda fuera del hash sin aviso: cada historia de esquema debería probar que cada campo cambia el hash.
3. Los errores de número no finito o texto inválido no nombran tabla ni entrada (historia 011).
4. Valorar exigir `IContentRecord` al compilar cuando existan los tipos reales.
5. `WriteRatio(Ratio)` cuando `Simulation` referencie `ModApi`.
6. La cita de CA-01 de `tiempo/pruebas.md` trata de la duración del día, no del hash.

## Desviaciones
- Soak aplazado hasta que exista SimCli (decisión del usuario).
- Reglas del manifiesto actualizadas de 2026-12-03c a 2026-12-04c (opción (a), respuesta del usuario); sin cambios en criterios ni alcance.
- Sin `/story-readiness` previo.
- Implementada en la propia sesión, sin lanzar `godot-csharp-specialist` (`.claude/rules/sesiones.md`: sin subagentes por defecto), con los mismos pasos.
- 4 archivos de código y tests; `IContentTable.cs`, reclamado como quinto por si acaso, no se ha tocado.

## Decisiones propias
- (confirmado por el usuario, 2026-12-05) El origen de la entrada (juego base o mod) no entra en el hash: no es modelo, y los mods van aparte en la cabecera (`ContentTable.cs`).
- (confirmado por el usuario, 2026-12-05) `ContentSet.Create(tables)` calcula el hash; el constructor `ContentSet(Tables, Hash)` de ADR-0007 se mantiene (`ContentSet.cs`).
- (confirmado por el usuario, 2026-12-05) Cada tipo de entrada implementa `IContentRecord`; una tabla o una entrada que no se pueda escribir hace fallar la creación, nombrándola. `ContentTable<T>` no restringe `T`: la recorre por una interfaz interna, sin ampliar `IContentTable<T>`.
- (confirmado por el usuario, 2026-12-05) Forma canónica: número de tablas; por tabla (orden ordinal de nombre) nombre y número de entradas; por entrada (orden ordinal de ID) ID y campos. Enteros de 64 bits little-endian, texto como longitud en bytes más UTF-8, `double` por sus bits. Resultado en hexadecimal en minúsculas. Sin byte de versión del formato.
- (confirmado por el usuario, 2026-12-05) `-0.0` se escribe como `0.0`; `NaN`, infinitos y texto con un sustituto suelto fallan.
- (confirmado por el usuario, 2026-12-05) El escritor solo tiene texto, entero y `double` (no hay quien use otros). Una fracción se escribe como numerador y denominador, ya reducidos por `Ratio`: `Simulation` aún no referencia `ModApi`.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md; production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Desbloquea: historias 009 y 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — sin ejecutar: no existe SimCli (desviación aceptada)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 5 de 6 (aplazado: rendimiento, a la historia 011, CA-RC011-4) · **Desviaciones**: soak sin ejecutar (NOT ASSESSED) hasta que exista SimCli, aceptado por el usuario; las de «Desviaciones» · **Evidencias**: `ContentHashTests` (27); tras `git merge main` (`a47f060`, sin conflictos): `dotnet build` con 0 advertencias, `dotnet test tests/Simulation.Tests` 894 de 894 (incluido el test de arquitectura), `dotnet format TheGrass.sln --verify-no-changes` sin cambios y `src/Content` compila; sin soak ni captura
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (las 6 quedan como notas en «Revisión», sin implementar y sin deuda técnica) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
Las de «Decisiones propias» se quedan con la recomendada aplicada (respuesta del usuario, 2026-12-04); se le enseñarán juntas al cerrar la épica.
- El origen de la entrada no entra en el hash (`ContentTable.cs`) · se queda, 2026-12-04
- `ContentSet.Create(tables)` calcula el hash; se mantiene el constructor de ADR-0007 (`ContentSet.cs`) · se queda, 2026-12-04
- Cada tipo de entrada implementa `IContentRecord`; lo que no se pueda escribir hace fallar la creación (`ContentHashWriter.cs`, `ContentTable.cs`) · se queda, 2026-12-04
- Forma canónica y hash en hexadecimal en minúsculas, sin byte de versión del formato (`ContentHashWriter.cs`, `ContentTable.cs`) · se queda, 2026-12-04
- `-0.0` se escribe como `0.0`; `NaN`, infinitos y sustitutos sueltos fallan (`ContentHashWriter.cs`) · se queda, 2026-12-04
- El escritor solo tiene texto, entero y `double`; una fracción va como numerador y denominador (`ContentHashWriter.cs`) · se queda, 2026-12-04
