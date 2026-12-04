# Historia 001: Registro de contenido tipado e inmutable por ID

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-contenido-001
> **Versión del manifiesto**: 2026-12-04b
> **Última actualización**: 2026-12-04 (Cerrada con /story-done)

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (formato e IDs)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-01 (mismo resultado en cada ejecución); criterios de ADR-0007 (Decisión 3 y 9)
**Requisitos**: TR-datos-001, TR-datos-006 (IDs)
**ADR**: ADR-0007 — Formato de datos, registro de contenido, validación y convenciones (estado: aprobado)
**Resumen del ADR**: los tipos tipados, el `ContentSet` y el registro viven en `Simulation`; los IDs son texto ASCII en minúsculas y `_`, convertidos a entero al cargar; el entero nunca se guarda.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tipos, `ContentSet`, registro y hash en `Simulation`; IDs de texto a entero al cargar.
- Prohibido: modificar el registro en partida; usar IDs enteros entre ejecuciones; JsonSchema.Net en `Simulation`.
- Límite: los bucles no buscan por texto.

## Criterios de aceptación
- [x] CA-RC001-1: GIVEN entradas con IDs `lena`, `agua`, `adobe` WHEN se construye una tabla THEN `IdOf`, `Get`, `TextIdOf` y `OriginOf` devuelven lo que corresponde. — `Lookups_KnownEntry_ReturnItsData`
- [x] CA-RC001-2: GIVEN un ID repetido, vacío, con mayúsculas o con caracteres fuera de `a-z`, `0-9` y `_` THEN la construcción falla nombrando el ID. — `Construction_MalformedTextId_FailsNamingIt`, `Construction_RepeatedTextId_FailsNamingIt`, `Construction_TextIdAtTheEdgeOfTheAlphabet_IsAccepted`
- [x] CA-RC001-3: GIVEN las mismas entradas en otro orden de inserción THEN los enteros asignados son los mismos (orden ordinal del ID). — `IdOf_AnyInsertionOrder_AssignsTheSameIntegers`, `IdOf_DigitsAndUnderscore_FollowOrdinalOrder`
- [x] CA-RC001-4: GIVEN una tabla construida WHEN se modifica la colección de origen THEN la tabla no cambia, y no expone ninguna operación de escritura. — `Table_SourceCollectionModifiedAfterwards_DoesNotChange`, `Table_PublicSurface_HasOnlyTheReadOperations`
- [x] Determinismo: la asignación de enteros depende solo del conjunto de IDs. — `IdOf_SameTextIdsWithOtherValuesAndOrigins_AssignsTheSameIntegers`
- [x] Rendimiento: sin impacto esperado — `Get` por índice, sin búsquedas por texto. — verificado por inspección: `ContentTable.Get` indexa el array.

## Notas de implementación
- Contratos de ADR-0007 «Interfaces»: `IContentTable<T>`, `ContentSet`. `IContentSource` llega en la historia 011.
- Namespace `TheGrass.Simulation.Content`.
- Ningún ID de juego ni valor: solo mecanismo.

## Fuera de alcance
- Historia 002: hash. Capas y mods: historias 008 y 009. Esquemas de cada sistema: sus épicas.

## Archivos
- src/Simulation/Content/IContentTable.cs
- src/Simulation/Content/ContentTable.cs
- src/Simulation/Content/ContentSet.cs
- tests/Simulation.Tests/Datos/ContentTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Datos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Datos" --logger "console;verbosity=minimal"`
- `Con error: 38, Superado: 0, Total: 38`
- `Lookups_KnownEntry_ReturnItsData`, `IdOf_*`, `Table_*`, `Construction_TextIdAtTheEdgeOfTheAlphabet_IsAccepted`: `System.NotImplementedException` en `ContentTable`1..ctor`.
- `Construction_MalformedTextId_FailsNamingIt`, `Construction_RepeatedTextId_FailsNamingIt`: `Expected: typeof(System.ArgumentException) Actual: typeof(System.NotImplementedException)`
- `ContentSet_SourceDictionaryModifiedAfterwards_DoesNotChange`: `Assert.Single() Failure: The collection contained 2 items`
- `ContentSet_Tables_CannotBeWrittenThroughACast`: `Assert.Throws() Failure: No exception was thrown`
- `ContentSet_Tables_EnumerateInOrdinalNameOrder`: `Assert.Equal() Failure: Collections differ at index 0, Expected: "a1" Actual: "ab"`
**Verde final** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --logger "console;verbosity=quiet"` — 523 pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

## Revisión
`/revisar-codigo` (2026-12-04, misma sesión, sin subagente): **APPROVED WITH SUGGESTIONS**, sin cambios obligatorios.
- El test de superficie pública exige la lista exacta de miembros: una lectura nueva obliga a cambiarlo.
- `IContentTable<T>` no permite contar ni recorrer entradas; la historia 002 lo necesitará.
- La igualdad de `ContentSet` compara `Tables` por referencia: comparar contenidos por `Hash`.
- Mover los tests de `ContentSet` a `ContentSetTests.cs` cuando crezcan.
- Un `TextId` nulo forzado contra las anotaciones daría `NullReferenceException`.
- Info: ADR-0007 D1 no menciona los dígitos en los IDs; CA-RC001-2 sí los admite.

## Desviaciones
- Soak: aplazado hasta que exista SimCli (decisión del usuario, 2026-12-04). No hay estado de partida ni proceso por paso afectados.
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-04b (opción (a)); las reglas de contenido no cambian.
- Implementada en la propia sesión, sin subagente (regla de ahorro de `sesiones.md`).
- `/story-readiness` sin ejecutar antes de empezar.

## Decisiones propias
- `ContentEntry<T>(TextId, Value, Origin)`, en `ContentTable.cs`: forma en que entran las entradas.
- ID repetido o mal formado: `ArgumentException` con el ID (y el origen si está mal formado). ID desconocido en `IdOf`: `KeyNotFoundException`. Entero fuera de rango: la excepción del propio array.
- `IdOf` busca por búsqueda binaria ordinal sobre los IDs ordenados, sin diccionario.
- `ContentSet` copia `Tables` en un `ImmutableSortedDictionary` ordinal (BCL): no se puede modificar y se recorre en orden estable.
- La tabla copia las entradas, no clona los valores: la inmutabilidad de cada `T` es de su tipo.
- CA1716 suprimido en `IContentTable<T>.Get` (nombre fijado por ADR-0007).

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md (piloto del flujo)
- Condición previa cumplida: permiso del usuario concedido el 2026-12-04 para crear las carpetas nuevas `src/Simulation/Content/` y `tests/Simulation.Tests/Datos/`.
- Desbloquea: historias 002, 003 y 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — No ejecutado: desviación aceptada (ver «Notas de cierre»).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia nada visible.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-04 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: cerrada sin soak, aceptada por el usuario hasta que exista SimCli (bucle-y-hash 012) · **Evidencias**: tras traer `main` (8c25a5b), `dotnet build` sin warnings, 636 tests en verde de 636 y `dotnet format --verify-no-changes` sin cambios; test (3676009) antes que implementación (281f838); sin soak; sin capturas (nada visible). El criterio de rendimiento se verificó por inspección.
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, sin cambios obligatorios · **Captura revisada por**: N/A

Sugerencias de la revisión:
1. El test de superficie pública exige la lista exacta de miembros y habrá que cambiarlo al añadir lecturas. — TD-017
2. `IContentTable<T>` no permite contar ni recorrer entradas; la historia 002 lo necesitará. — Nota para la historia 002.
3. La igualdad de `ContentSet` compara `Tables` por referencia; el contenido se compara por `Hash`. — TD-018
4. Mover los tests de `ContentSet` a su propio archivo cuando crezcan. — TD-019
5. Un `TextId` nulo forzado daría `NullReferenceException` en vez de un error con el ID. — TD-020

## Decisiones fuera del diseño
- `ContentEntry<T>(TextId, Value, Origin)` como forma en que entran las entradas (`ContentTable.cs`) · se queda, 2026-12-04
- ID repetido o mal formado: `ArgumentException` con el ID (y el origen si está mal formado); ID desconocido en `IdOf`: `KeyNotFoundException`; entero fuera de rango: la excepción del array (`ContentTable.cs`) · se queda, 2026-12-04
- `IdOf` por búsqueda binaria ordinal, sin diccionario (`ContentTable.cs`) · se queda, 2026-12-04
- `ContentSet` copia `Tables` en un `ImmutableSortedDictionary` ordinal (`ContentSet.cs`) · se queda, 2026-12-04
- La tabla copia las entradas, no clona los valores: la inmutabilidad de cada `T` es de su tipo (`ContentTable.cs`) · se queda, 2026-12-04
- CA1716 suprimido en `IContentTable<T>.Get` (`IContentTable.cs`) · se queda, 2026-12-04
