# Historia 003: Formas «referencia inmutable» y «trozo con versión»

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-publicacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13 y «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-58; criterios de ADR-0010 (D4)
**Requisitos**: TR-capas-001
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: lo diario o que solo crece se publica como objeto inmutable referenciado sin copiar; las rejillas, como trozos sucios 16 × 16 con su contenido y versión.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: forma A, B, C o D según cadencia y tamaño; al fusionar, los trozos se unen.
- Prohibido: escribir en una publicación sellada o encolada.
- Límite: 0 copias por paso de un objeto B que no cambia.

## Criterios de aceptación
- [x] CA-PUB003-1: GIVEN un objeto B que no cambia WHEN se publican tres pasos THEN las tres publicaciones referencian la misma instancia. — `An_unchanged_object_is_the_same_instance_in_three_publications`
- [x] CA-PUB003-2: GIVEN trozos sucios de una capa `int32` falsa WHEN se publica THEN `Chunks` lleva solo esos trozos, con sus 256 valores y su versión = paso de la última edición. — `A_publication_carries_only_the_dirty_chunks_with_all_their_values_and_the_step_of_their_edit`, `A_step_without_edits_carries_no_chunk`, `A_chunk_that_does_not_hold_exactly_its_values_is_rejected`
- [x] CA-PUB003-3: GIVEN dos pasos fusionados que ensucian el mismo trozo y otro distinto THEN la fusión lleva los dos, y del repetido solo el contenido más nuevo. — `Merged_steps_carry_both_chunks_and_only_the_newest_contents_of_the_repeated_one`
- [x] CA-PUB003-4: GIVEN un objeto B grande con array de un conjunto reutilizable WHEN la última publicación que lo referencia se devuelve THEN el array vuelve al conjunto, y no antes. — `A_pooled_array_returns_when_the_last_publication_that_references_it_is_released_and_not_before`, `A_pooled_array_that_its_owner_still_publishes_does_not_return`, `A_snapshot_replaced_by_a_merged_step_gives_its_array_back`
- [x] Determinismo: los trozos se publican en orden de índice. — `Chunks_are_published_by_layer_and_chunk_index_whatever_the_order_they_were_written`
- [x] Rendimiento: coste proporcional a los trozos sucios. — `Publishing_the_new_shapes_allocates_nothing_once_the_buffers_have_grown` (trozo 15 624, sin asignaciones); el coste, por revisión: solo se recorren los trozos sucios. La medición a 50x es de la historia 010.

## Notas de implementación
- Trozo y versión: los de ADR-0008 D7 (16 × 16, versión por trozo y grupo de capas). Aquí con capas de prueba: la rejilla real es de la épica del terreno.
- Los objetos B se pueden retener porque son inmutables.

## Fuera de alcance
- Historia 004: qué capas diarias se publican. Historia 012: la réplica que aplica los trozos.

## Archivos
- src/Simulation/Publication/ChunkDeltaSet.cs
- src/Simulation/Publication/SharedSnapshot.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/StepPublication.cs
- src/Simulation/Publication/PublicationPool.cs
- tests/Simulation.Tests/Publicacion/PublicationShapesTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter FullyQualifiedName~PublicationShapesTests`, con solo las firmas: fallan los 17, con `System.NotImplementedException` (en `PooledSnapshot.Build`, `PublicationWriter.AddChunk` o `PublicationWriter.Share`); los que esperan `ArgumentException` o `InvalidOperationException` reciben esa.
```
Con error ...PublicationShapesTests.A_pooled_array_returns_when_the_last_publication_that_references_it_is_released_and_not_before
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Publication.PooledSnapshot.Build[T,TState](...)
Con error ...PublicationShapesTests.A_step_without_edits_carries_no_chunk
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Publication.PublicationWriter.AddChunk[T](...)
Con error! - Con error: 17, Superado: 0, Omitido: 0, Total: 17
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 4739 de 4739 y Presentation.Tests 605 de 605. `dotnet build --no-incremental` con 0 avisos; `dotnet format --verify-no-changes` limpio.

## Desviaciones y decisiones propias
- Soak aplazado: no existe SimCli (respuesta del usuario, 2026-12-10).
- Manifiesto: se usa la versión vigente, 2026-12-08b (la historia citaba 2026-12-03c).
- La historia 002 estaba `Implementada`, no `Hecha`: cadena autorizada por el usuario (2026-12-10).
- Un archivo más de los previstos: `PublicationPool.cs`. `Release` deja de usar las referencias dentro del cerrojo, que solo cubre mover búferes.
- Forma B: el objeto hereda de `SharedSnapshot` y cuenta referencias: la del dueño (hasta `Retire`) y la de cada publicación. El dueño lo vuelve a compartir en cada paso (`Share`); se lee con `Shared<T>()`, por su tipo declarado y en el orden de escritura. Decidido (2026-12-10).
- Un objeto B con array del conjunto (`PooledSnapshot<T>`) no se puede retener después de devolver sus publicaciones: leerlo lanza. La nota «los objetos B se pueden retener» vale para los demás. Decidido (2026-12-10).
- Forma C: `AddChunk<T>` admite cualquier tipo sin gestionar (las capas de ADR-0008 no son todas `int32`); una capa no cambia de tipo. `LayerId` es un entero definido aquí; la rejilla debe usar este. Decidido (2026-12-10).
- La historia se hizo en la rama de la cadena, `sesion/cadena-publicacion`, en lugar de una rama propia.
- La versión de cada trozo la da su dueño; el publicador solo escribe los trozos editados en el paso.
- `FullSnapshot`, el paso de origen de una foto y la réplica quedan para las historias 004 y 012.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (misma sesión que implementó, sin subagente) · Archivos: `src/Simulation/Publication/`, `tests/Simulation.Tests/Publicacion/`
Build, formato y tests en verde; ADR-0010 y ADR-0008 cumplidos; Simulation sin Godot; el orden de los trozos no depende del recorrido de ningún diccionario; test en un commit anterior a la implementación.
1. `Share` y `Shared<T>()` usan el tipo declarado: quien comparta una variable de tipo base no la encuentra por su tipo concreto — Consecuencia: un consumidor leería una lista vacía sin error — Propuesta: deuda (disparador: historia 004, primeros objetos B reales).
2. Vaciar los trozos cuesta según el máximo de trozos que ha tenido ese búfer, no los del paso (`Dictionary.Clear`) — Consecuencia: tras una edición masiva, un coste pequeño por paso — Propuesta: deuda (disparador: medición de la historia 010).

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-002-conjunto-de-buferes-y-fusion.md
- Desbloquea: historias 004, 005, 012

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no hay nada visible.)
- [ ] /revisar-codigo aprobado. (No se ejecutó: solo hubo autorrevisión.)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (aplazados: ninguno; el coste proporcional a los trozos sucios, por revisión; la medición a 50x es de la historia 010) · **Desviaciones**: soak aplazado porque no existe SimCli (aceptada); sin `/revisar-codigo` independiente ni contexto limpio; manifiesto 2026-12-08b en lugar del citado; rama de la cadena; hecha con la 002 en `Implementada` · **Evidencias**: `PublicationShapesTests`; build con 0 avisos, `dotnet format` limpio y `dotnet test TheGrass.sln` con 4876 de Simulation y 627 de Presentation tras fusionar `main`
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
**Deuda**: TD-338 y TD-339 (sugerencias 1 y 2)
## Decisiones fuera del diseño
- Cada objeto compartido cuenta referencias (`SharedSnapshot.cs`) · se queda, 2026-12-10
- Un objeto con array reutilizable no se puede conservar tras devolver sus publicaciones (`SharedSnapshot.cs`) · se queda, 2026-12-10
- Los trozos admiten cualquier tipo de valor y `LayerId` se define aquí (`ChunkDeltaSet.cs`) · se queda, 2026-12-10
