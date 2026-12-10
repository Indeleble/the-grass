# Historia 001: Contrato de publicación, publicadores por dueño y publicación inmutable

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-publicacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (estado: aprobado), regla 13; `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobado), «Vista»
**Pruebas**: `docs/10-sistemas/interfaz/capas-de-informacion/pruebas.md`, CA-57 (el relleno sale de un mismo paso); criterios de ADR-0010 (D1, D3)
**Requisitos**: TR-render-002
**ADR**: ADR-0010 — Publicación de la simulación a la vista (estado: aprobado)
**Resumen del ADR**: publicación inmutable por paso en la fase 7; cada dueño publica solo lo suyo con un `IStatePublisher`, en orden ordinal de su ID; la vista solo lee publicaciones con número de paso.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tipos en `TheGrass.Simulation.Publication`; fase 7, orden ordinal de ID; cada dueño publica solo lo suyo.
- Prohibido: publicar cambia estado, consume azar o emite comandos; la vista recibe referencias al estado de trabajo.
- Límite: publicación por paso, objetivo ≤ 0,3 ms p99 con 1.000 colonos (se mide en la historia 010).

## Criterios de aceptación
- [x] CA-PUB001-1: GIVEN publicadores falsos registrados en otro orden WHEN se ejecuta la fase 7 del paso k THEN se llaman en orden ordinal de `PublisherId` y la publicación lleva `Step` = k y `FirstStep` = k. — `Publishers_are_called_in_ordinal_order_of_their_id_whatever_the_registration_order`, `The_publication_of_a_step_carries_its_number_and_what_each_publisher_wrote_in_order`
- [x] CA-PUB001-2: GIVEN dos publicadores con el mismo ID WHEN se registran THEN falla al arrancar con `InvalidOperationException` nombrando el ID (confirmado por el usuario, 2026-12-05: el tipo de excepción; ADR-0010 no lo fija). — `Registering_a_second_publisher_with_the_same_id_fails_naming_it`
- [x] CA-PUB001-3: GIVEN una publicación escrita WHEN el publicador cambia después su estado de origen THEN la publicación no cambia; solo se lee por `ReadOnlySpan` u objetos inmutables. — `A_written_publication_does_not_change_when_the_source_state_changes`
- [x] CA-PUB001-4: GIVEN una publicación sellada WHEN se intenta escribir en ella en depuración THEN lanza `InvalidOperationException` (confirmado por el usuario, 2026-12-05: el tipo). — `Writing_into_a_sealed_publication_throws`
- [x] Determinismo: publicar no escribe ningún estado. — `Publishing_does_not_change_what_the_steps_see`
- [x] Rendimiento: sin asignaciones por paso en el escritor una vez dimensionado el búfer. — `Publishing_allocates_nothing_once_the_buffer_has_grown`

## Notas de implementación
- Contratos de ADR-0010 «Interfaces»: `StepPublication`, `IStatePublisher`, `PublicationWriter`, `PublishContext`. Un span no puede ser campo de una clase: los getters lo construyen desde un array reutilizado y un contador.
- Esta historia solo crea el sobre (paso, primer paso, sellado); cada sección (colonos, trozos, referencias) la añade su historia.

## Fuera de alcance
- Historia 002: conjunto de búferes y fusión. Historia 003: formas B y C. Historia 007: colonos.

## Archivos
- src/Simulation/Publication/IStatePublisher.cs
- src/Simulation/Publication/PublicationWriter.cs
- src/Simulation/Publication/StepPublication.cs
- src/Simulation/Publication/PublisherRegistry.cs
- src/Simulation/Publication/PublicationColumn.cs
- tests/Simulation.Tests/Publicacion/PublicationContractTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Publicacion/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter FullyQualifiedName~PublicationContractTests`, con solo las firmas: 9 de 9 fallan con `System.NotImplementedException` en `PublisherRegistry.Register` (línea 17) o `PublisherRegistry.get_Latest` (línea 12).
```
Con error ...PublicationContractTests.Publishers_are_called_in_ordinal_order_of_their_id_whatever_the_registration_order
Con error ...PublicationContractTests.The_publication_of_a_step_carries_its_number_and_what_each_publisher_wrote_in_order
Con error ...PublicationContractTests.Registering_a_second_publisher_with_the_same_id_fails_naming_it
Con error ...PublicationContractTests.A_written_publication_does_not_change_when_the_source_state_changes
Con error ...PublicationContractTests.Writing_into_a_sealed_publication_throws
Con error ...PublicationContractTests.A_publication_holds_only_the_rows_of_its_own_step
Con error ...PublicationContractTests.Before_the_first_step_the_publication_is_empty
Con error ...PublicationContractTests.Publishing_does_not_change_what_the_steps_see
Con error ...PublicationContractTests.Publishing_allocates_nothing_once_the_buffer_has_grown
Pruebas totales: 9 · Incorrecto: 9
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation.Tests 4710 de 4710 (incluye los 9 nuevos; las medidas de rendimiento ajenas salen omitidas) y Presentation.Tests 605 de 605. `dotnet build` con 0 avisos; `dotnet format --verify-no-changes` limpio.

## Desviaciones y decisiones propias
- Soak aplazado: no existe SimCli (respuesta del usuario, 2026-12-10).
- Manifiesto: se usa la versión vigente, 2026-12-08b (la historia citaba 2026-12-03c).
- `PublisherId` es `string` y se ordena con `CompareOrdinal`: el `ContentId` del esbozo de ADR-0010 no existe en el código. Decidido (2026-12-10).
- Escritura por tipo de fila, `PublicationWriter.Add<T>` y `StepPublication.Rows<T>()` con `T : unmanaged`: cada historia añade su sección sin tocar el sobre, y los valores son siempre copias. Las propiedades con nombre del ADR pueden apoyarse en ello. Decidido (2026-12-10).
- Escribir en una publicación sellada lanza en todas las compilaciones, no solo en depuración. Decidido (2026-12-10).
- La historia se hizo en la rama de la cadena, `sesion/cadena-publicacion`, en lugar de una rama propia.
- Hay un solo búfer (`PublisherRegistry.Latest`), que el paso siguiente reescribe, hasta el conjunto de la historia 002.
- Un archivo más de los previstos: `PublicationColumn.cs`. `PublishContext` va en `IStatePublisher.cs`.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS · Autorrevisión (misma sesión que implementó, sin subagente) · Commits: 47242b62 (test), ba8bd2fd (feat) · Archivos: `src/Simulation/Publication/`, `PublicationContractTests.cs`
1. `Rows<T>()` junta en una sección todo lo escrito con el mismo tipo — Consecuencia: dos publicadores (p. ej. un mod) que usen un tipo genérico como `int` mezclan sus filas — Propuesta: deuda (disparador: publicadores de mods, ADR-0021).
2. `PublisherId` no se valida (vacío o nulo) — Consecuencia: un mod con ID vacío se registraría y ordenaría el primero — Propuesta: deuda (disparador: publicadores de mods, ADR-0021).
3. `Register` admite publicadores después del primer paso — Consecuencia: ninguna — Propuesta: descartar.
4. El test de determinismo solo compara lo que ven los procesos, no el hash — Consecuencia: ninguna; el hash lo cubre la historia 009 — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-001-registro-por-id.md (`ContentId`); épica bucle-y-hash (la historia de las fases del paso; sus historias se escriben en paralelo)
- Condición previa (permiso del usuario, no concedido todavía): crear `src/Simulation/Publication/` y `tests/Simulation.Tests/Publicacion/`.
- Desbloquea: historias 002 a 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no hay nada visible.)
- [ ] /revisar-codigo aprobado. (No se ejecutó: solo hubo autorrevisión.)

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 6 de 6 (aplazados: ninguno) · **Desviaciones**: soak aplazado porque no existe SimCli (aceptada); sin `/revisar-codigo` independiente ni contexto limpio; manifiesto 2026-12-08b en lugar del citado; rama de la cadena · **Evidencias**: `PublicationContractTests`; build con 0 avisos, `dotnet format` limpio y `dotnet test TheGrass.sln` con 4876 de Simulation y 627 de Presentation tras fusionar `main`
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A
**Deuda**: TD-334 y TD-335 (sugerencias 1 y 2)
## Decisiones fuera del diseño
- `PublisherId` es `string` (`IStatePublisher.cs`) · se queda, 2026-12-10
- Escritura `Add<T>` y lectura `Rows<T>()`, solo valores copiados (`PublicationWriter.cs`, `StepPublication.cs`) · se queda, 2026-12-10
- Escribir en una publicación sellada lanza en todas las compilaciones (`PublicationWriter.cs`) · se queda, 2026-12-10
