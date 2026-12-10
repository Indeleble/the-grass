# Historia 003: Formas «referencia inmutable» y «trozo con versión»

> **Épica**: publicacion-a-la-vista (`production/epics/publicacion-a-la-vista.md`)
> **Estado**: En curso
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
- [ ] CA-PUB003-1: GIVEN un objeto B que no cambia WHEN se publican tres pasos THEN las tres publicaciones referencian la misma instancia.
- [ ] CA-PUB003-2: GIVEN trozos sucios de una capa `int32` falsa WHEN se publica THEN `Chunks` lleva solo esos trozos, con sus 256 valores y su versión = paso de la última edición.
- [ ] CA-PUB003-3: GIVEN dos pasos fusionados que ensucian el mismo trozo y otro distinto THEN la fusión lleva los dos, y del repetido solo el contenido más nuevo.
- [ ] CA-PUB003-4: GIVEN un objeto B grande con array de un conjunto reutilizable WHEN la última publicación que lo referencia se devuelve THEN el array vuelve al conjunto, y no antes.
- [ ] Determinismo: los trozos se publican en orden de índice.
- [ ] Rendimiento: coste proporcional a los trozos sucios.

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-002-conjunto-de-buferes-y-fusion.md
- Desbloquea: historias 004, 005, 012

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
