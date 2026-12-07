# Historia 007: Bloques fijos de filas en paralelo

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-007
> **Versión del manifiesto**: 2026-12-06d
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), dispersión diaria; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 3 y 4 de ADR-0006
**Requisitos**: TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D5, D7; ADR-0002 D6
**Resumen del ADR**: bloques consecutivos de B filas fijos por tabla; altas, bajas y efectos cruzados a búferes por partición combinados en orden de partición; después bajas, compactación y altas.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: paralelismo por bloques fijos de filas; altas y bajas por búfer de partición.
- Prohibido: altas, bajas o compactación dentro de una partición.
- Límite: cierre del día ≤ 50 ms con 10⁵ plantas (se mide en la historia 010).

## Criterios de aceptación
- [x] CA-E007-1: `PartitionCount` = ⌈`Count` / B⌉ y los rangos dependen solo de los datos; tabla vacía, 0 particiones. — `PartitionCount_IsTheRowsOverTheBlockRoundedUp`, `PartitionRows_AreConsecutiveBlocksAndTheLastOneIsShorter`, `PartitionRows_WithTheLargestBlock_DoNotOverflow`, `PartitionRows_DependOnlyOnTheRowsNotOnHowTheTableGotThem`
- [x] CA-E007-2: una sección con altas y bajas con 1, 4 y 24 hilos da las mismas filas, ids y columnas. — `Section_WithAnyNumberOfThreads_GivesTheSameRowsIdsAndColumns`, `Section_WithPartitionsRunBackwards_GivesTheSameResult`, `Apply_RemovesCompactsAndThenAddsInPartitionOrder`
- [x] CA-E007-3: dar un alta, una baja o compactar dentro de una partición → `InvalidOperationException`. — `Add_DuringASection_…`, `MarkRemoved_DuringASection_…`, `Compact_DuringASection_…`
- [x] Tipo de valor: B ≤ 0 → `ArgumentOutOfRangeException`; pedir una partición fuera de rango también. — `BlockRows_NotPositive_Throws`, `Partition_OutOfRange_Throws`

## Notas de implementación
- B es una constante técnica por tabla, fijada en la primera historia de cada tabla (comentario que lo justifica). La compactación en paralelo no se hace salvo que una medida la pida.

## Fuera de alcance
- Historia 010: medidas.

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/RowTable.cs (añadido: `MarkRemoved` y `Compact` viven aquí y necesitan la guarda)
- src/Simulation/Entities/StructuralChangeBuffer.cs
- tests/Simulation.Tests/Entities/PartitionedTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas, `dotnet test TheGrass.sln --filter "FullyQualifiedName~PartitionedTableTests"` falla en los tests nuevos de `PartitionedTableTests` por la razón esperada:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Entities.EntityTable`1.set_BlockRows(Int32 value)
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 2862 (Simulation) + 236 (Presentation) pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` limpio. Commits: test `2054ad5` → feat `7a8f474` → refactor aparte.

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md; production/stories/bucle-y-hash/historia-010-particiones-fijas.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — no ejecutado: aún no existe SimCli (desviación, decisión del usuario del 2026-12-04)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A, no cambia nada visible
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-07 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: EntityTable.cs, RowTable.cs, StructuralChangeBuffer.cs, PartitionedTableTests.cs
Revisión hecha por la misma sesión que implementó, sin agente de contexto limpio. Automáticas OK; ADR-0006 D5/D7 y ADR-0002 D6 COMPLIANT; arquitectura CLEAN; TDD OK; Godot N/A.
1. `OwnerIndex.SetOwner` no está protegido durante una sección y escribe un `Dictionary` compartido — Consecuencia: un proceso que cambie dueños desde varias particiones corrompe el índice sin error y según los hilos — Propuesta: deuda (disparador: primer proceso en paralelo sobre una tabla con índice por dueño; las tablas hijas tienen el mismo riesgo y tampoco conocen la sección).
2. Cada sección crea un búfer y dos listas por partición — Consecuencia: basura diaria en el cierre con muchas particiones — Propuesta: deuda (disparador: medida de la historia 010 de entidades; reutilizar el búfer solo si la medida lo pide).
3. `PartitionChanges` es un búfer propio y bucle-y-hash 010 prevé `PartitionBuffers` — Consecuencia: dos mecanismos de «búfer por partición» — Propuesta: deuda (disparador: bucle-y-hash 010, que debe decidir si este se apoya en el suyo).
4. `PartitionRows` repite el cálculo de rango de `PartitionedSum.Partial` — Consecuencia: ninguna (los dos tienen tests) — Propuesta: descartar.

## Notas de cierre
**Cerrada**: 2026-12-07 · **Criterios**: 4 de 4 · **Evidencias**: `tests/Simulation.Tests/Entities/PartitionedTableTests.cs`
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
**Desviaciones**:
- Sin soak: aún no existe SimCli.
- La dependencia bucle-y-hash 010 (`IPartitionRunner`) no está Hecha. `[PREGUNTA: aplicada la recomendada — seguir asumiendo el riesgo]`: el código de las tablas no crea hilos ni necesita el ejecutor; los tests reparten las particiones con hilos propios. Al hacer bucle-y-hash 010 hay que comprobar que encaja con `BeginPartitionedChanges`.
- `RowTable.cs` no estaba en «Archivos» (3 archivos de producción en total).
- Versión del manifiesto actualizada de 2026-12-03c a 2026-12-06d; las reglas de entidades no cambian.
- Cerrada por una sesión sin ventana: la tabla de la épica la actualiza la principal.

## Decisiones fuera del diseño
Todas `[PREGUNTA: aplicada la recomendada]`, pendientes de que el usuario las confirme:
- B se da al crear la tabla (`BlockRows`, sin valor por defecto); una tabla sin él no tiene particiones y pedirlas lanza `InvalidOperationException` (`EntityTable.cs`).
- La prohibición de altas, bajas y compactación vale para toda la sección, desde `BeginPartitionedChanges` hasta `Apply` o `Dispose`, no solo para el hilo de una partición (`RowTable.cs`).
- `Dispose` sin `Apply` descarta los cambios (`StructuralChangeBuffer.cs`).
- Una partición puede pedir la baja de cualquier fila de la tabla, no solo de las suyas; pedirla dos veces es una sola baja.
- Un alta lleva un dato del sistema (`TAddition`) con el que el dueño rellena la fila al aplicar; dentro de una partición, el orden es el de las llamadas.
- Solo `EntityTable` se parte en bloques; las tablas de clave natural no, hasta que una historia lo pida.
