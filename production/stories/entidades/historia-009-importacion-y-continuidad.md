# Historia 009: Importar una tabla y seguir como si nada

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), carga; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-36 (hash tras cargar); criterios 2, 3, 5 y 6 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D8; ADR-0012 — Guardado y carga (estado: aprobado), D1
**Resumen del ADR**: la importación exige ids estrictamente crecientes y menores que el contador, rechaza lo corrupto y reconstruye los índices en `RebuildDerived`.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0012 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test exportar → importar; `ImportState` valida y rechaza; `RebuildDerived` reconstruye.
- Prohibido: cargar a medias; sustituir un ID ausente.
- Límite: carga ≤ 5 / 15 s (4 / 8 km) para todo el estado.

## Criterios de aceptación
- [x] CA-E009-1: exportar e importar en una tabla nueva da las mismas filas columna a columna, el mismo `siguiente_id`, los mismos bloques y los índices reconstruidos iguales. — `ImportedIntoANewTable_*`, `ImportedRows_AreFoundByTheirSavedId`
- [x] CA-E009-2: N pasos seguidos de altas y bajas = N/2 + exportar + importar + N/2, mismo hash, con muchas bajas antes del corte; ningún id se repite. — `TableContinuityTests`
- [x] CA-E009-3 (parseo): ids no crecientes, id ≤ 0 o ≥ `siguiente_id`, recuento negativo, ordinal de contenido fuera de la lista o datos truncados → `InvalidDataException`, sin modificar el destino; un ID de contenido ausente se informa con su texto. (confirmado por el usuario, 2026-12-05: excepciones) — `CorruptIds_*`, `ANegativeCount_*`, `DataCutAnywhere_*`, `AContentOrdinalOutsideTheList_*`, `AMissingContentId_*`
- [x] Rendimiento: tiempo de importar 10⁶ filas sintéticas anotado: **648 ms** (24 MB; id, entero, dueño y referencia de contenido, con índice por id y por dueño; Debug).

## Notas de implementación
- De la 006 (2026-12-05):
  - El índice por dueño se queda la columna de dueños: la importación no puede escribirla como `Column<T>`; el sistema dueño crea el índice y repone cada fila con `SetOwner`, así que no hace falta reconstruirlo aparte (aunque el resumen del ADR hable de reconstruir). Se exporta desde `index.Owners.Rows`.
  - `IdIndex` no está protegido: si la importación añade filas con ids guardados por un camino que enganche la fila antes de escribir el id, indexaría `NextId` en vez del id real. Hace falta un test.
- Usa el lector canónico de comandos 013 y el contrato `ISavableState` de `production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`.

## Fuera de alcance
- Archivo y migración de versiones (guardado-y-carga).

## Archivos
- src/Simulation/Entities/TableImport.cs (nuevo)
- src/Simulation/Entities/ContentRefColumn.cs
- src/Simulation/Entities/EntityTable.cs
- tests/Simulation.Tests/Entities/TableImportTests.cs, TableContinuityTests.cs, ImportFixtures.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (commit 6f749818): `dotnet test --filter TableImportTests|TableContinuityTests` — 31 de 31 por `System.NotImplementedException`.
**Verde final** (commit 4901ac86; batería completa al cerrar la sesión): 6198 + 697 tests en verde, build sin warnings, format sin cambios.
**Soak**: aplazado (sin línea base).

## Desviaciones y decisiones
- Importar es leer y validar todo (`TableImport.Read*`, `ContentRefColumn.Read`) y solo después reponer (`TableImport.Restore`), que sustituye las filas que hubiera.
- Las filas se reponen fijando el contador a cada id antes del alta, así los índices ven el id guardado.
- Se lee también lo que `TableExport` escribe para claves naturales, tablas hijas y sistemas invitados.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: TableImport, EntityTable, ContentRefColumn
1. `ChildTable` no tiene `Restore` ni forma de vaciarse entera — Consecuencia: importar sobre una tabla hija con filas lanza por clave repetida (en un mundo recién construido no pasa) — Propuesta: deuda (disparador: primer sistema con `ChildTable` que implemente `ImportState`).
2. Reponer dueños en un índice con dueño inicial distinto de «ninguno» cuesta cuadrático — Consecuencia: carga lenta si un sistema lo usa con muchas filas — Propuesta: deuda (disparador: primer índice por dueño con dueño inicial).

## Dependencias
- Depende de: production/stories/entidades/historia-006-indices-derivados.md; historia-008-exportacion-canonica.md; production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md
- Desbloquea: historia 010 de esta épica
- **Bloqueo (2026-12-07, /dev-story, fase 2):** de las cuatro dependencias, 006 y 008 están `Hecha`; comandos 013 y guardado-y-carga 002 no, y sus tipos no están en `src/`. Cadena que falta, en orden: comandos 008 y 009 → comandos 013 → guardado-y-carga 001 → guardado-y-carga 002 → esta. guardado-y-carga 002 pide además permiso para crear `src/Simulation/Saving/` (su historia lo da por no concedido). No se escribe un lector propio: está fuera del alcance y el de la 013 es el único.
- **Desbloqueo (2026-12-10):** las cuatro dependencias están `Hecha`; `ICanonicalReader` en `src/Simulation/Hashing/` e `ISavableState` e `ILoadContext.ResolveContentIds` en `src/Simulation/Saving/`.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
