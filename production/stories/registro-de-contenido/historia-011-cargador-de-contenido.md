# Historia 011: `ContentLoader`: de la carpeta de datos al `ContentSet`

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-contenido-011
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05 (en curso)

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007 («Criterios de validación»)
**Requisitos**: TR-datos-001, TR-datos-002, TR-datos-003
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: `ContentLoader` implementa `IContentSource`: lee, migra, valida, compone y construye el `ContentSet` tipado con su hash, antes de crear la partida.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content (y el contrato en Simulation)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entregar un `ContentSet` tipado e inmutable; validar al arrancar.
- Prohibido: hash sobre el texto; que `Simulation` referencie `Content`.
- Límite: ver historia 022.

## Criterios de aceptación
- [x] CA-RC011-1: GIVEN una carpeta temporal de prueba con dos tablas, sus esquemas y una referencia entre ellas WHEN se carga THEN salen las tablas tipadas y el hash. — `Load_TwoTablesWithAReference_GivesTheTypedTables`, `Load_ValidContent_GivesTheCompoundHashOfTheTypedModel`
- [x] CA-RC011-2: GIVEN los mismos archivos con comentarios añadidos o quitados y en dos ejecuciones THEN el hash es el mismo. — `Load_CommentsAddedAndRemoved_GivesTheSameHash`, `Load_Twice_GivesTheSameHash`
- [x] CA-RC011-3: GIVEN errores en dos archivos THEN no hay `ContentSet` y la excepción reúne los errores de los dos. — `Load_ErrorsInTwoFiles_ReportsBoth` y los demás casos `Load_*` de error
- [x] Determinismo: el orden de enumeración del disco no afecta al resultado. — `Load_FilesAndBindingsInAnotherOrder_GivesTheSameHash`, `Load_BindingsInAnotherOrder_GivesTheSameErrorsInTheSameOrder`

## Notas de implementación
- La ruta de la carpeta la recibe el cargador; la pone `Game` o SimCli.
- El cargador llama a `SchemaMigrations.TryMigrate` antes de validar cada archivo (revisión de la 007).
- El cargador pasa a `SchemaValidator` el nombre del archivo del esquema; sin él, el error de un esquema no válido nombra el `$schema` del archivo de datos (cierre de la 019).
- La carga ejecuta esquema, referencias y validaciones cruzadas (`ValidationPipeline`, historia 010) sobre el juego base.
- `ContentSet.Create(tables)` da un hash sin orden de carga: el contenido final se construye con el hash compuesto (revisión de la 009).
- El BOM al principio del archivo (revisión de la 003).
- Dónde está cada esquema: [decisión del usuario, 2026-12-03: confirmada la recomendada: `<nombre>.schema.json` junto a `<nombre>.jsonc`; ADR-0007 no fija la disposición]
- No se crea ningún archivo en `data/`: el primero lo crea la historia de su sistema, que añade el test que valida la carpeta real entera (`.claude/rules/data.md`).

## Fuera de alcance
- Historia 021: capas de mods en el cargador. Historia 022: rendimiento y errores de archivos migrados (TD-073).
- Historia 013: Godot. Imprimir el hash en SimCli.

## Archivos
- src/Simulation/Content/IContentSource.cs
- src/Content/ContentLoader.cs
- src/Content/TableBinding.cs
- src/Content/ErrorMessages.cs
- src/Content/ValidationPipeline.cs
- tests/Simulation.Tests/Datos/ContentLoaderTests.cs

## Desviaciones
- `ValidationPipeline.cs` no estaba en la lista: `TableSource.Data` admite nulo, para que un archivo ilegible no genere falsos «la tabla no existe» en las demás. Son 6 archivos en total.
- Soak aplazado hasta que exista SimCli (decisión del usuario); aceptado. En `Simulation` solo se añade la interfaz `IContentSource`.
- Sin subagentes: implementada por la propia sesión (ahorro de tokens).
- `/story-readiness` no consta ejecutado.

## Decisiones propias
- El cargador no enumera la carpeta: cada `TableBinding` da la ruta relativa de su archivo de datos y el esquema va al lado (`.schema.json`). Un archivo sin enlace no se lee (`TableBinding.cs`, `ContentLoader.cs`).
- Solo tablas de entradas (una lista con el nombre de la tabla, cada una con `id`); los archivos de parámetros sueltos no se cargan todavía (`TableBinding.cs`).
- El origen del juego base es `base` y entra en el hash compuesto (`ContentLoader.BaseOrigin`).
- Errores en `ContentLoadException`: primero los de lectura y migración por nombre de tabla, después los de validación y por último los de tipado, que solo se ejecuta en las tablas sin errores (`ContentLoader.cs`).
- El constructor de cada tipo recibe `SourceEntry` y una colección de errores; sus excepciones no se capturan (`TableBinding.cs`).
- Son errores de contenido: archivo ausente, archivo que no es UTF-8, lista de la tabla ausente, entrada sin `id` de texto, ID repetido (con línea) e ID mal formado (sin línea) (`ContentLoader.cs`, `TableBinding.cs`, `ErrorMessages.cs`).

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ContentLoaderTests` (26 casos de `ContentLoaderTests`, con solo las firmas):

```
Assert.Throws() Failure: Exception type was not an exact match
Expected: typeof(TheGrass.Content.ContentLoadException)
Actual:   typeof(System.NotImplementedException)
---- System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Content.TableBinding.Of[T](...) TableBinding.cs:line 27
Con error! - Con error: 26, Superado: 0, Omitido: 0, Total: 26
```

Tras la revisión (commit `c247d2a`), 3 casos nuevos en rojo antes del arreglo:

```
Load_BuilderThatThrows_LetsItsExceptionThrough [FAIL]
Load_FileThatIsNotUtf8_IsAnError(withByteOrderMark: False) [FAIL]
Load_FileThatIsNotUtf8_IsAnError(withByteOrderMark: True) [FAIL]
Con error! - Con error: 3, Superado: 26, Total: 29
```

**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests`: 1708 pasan, 0 fallan. `dotnet build` sin warnings. `dotnet format --verify-no-changes` correcto.

**Revisión de código** (2026-12-05, en la misma sesión): APPROVED WITH SUGGESTIONS.

## Dependencias
- Depende de: historias 002, 005, 006, 007, 009, 010 y 018 de esta épica (production/stories/registro-de-contenido/)
- Desbloquea: historias 012, 013, 021 y 022 de esta épica; los esquemas de cada sistema

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
