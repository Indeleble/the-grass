# Historia 009: Importar una tabla y seguir como si nada

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Lista — desbloqueada el 2026-12-10: comandos 013 y guardado-y-carga 002 están hechas
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/entidades-009-importacion-y-continuidad
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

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
- [ ] CA-E009-1: exportar e importar en una tabla nueva da las mismas filas columna a columna, el mismo `siguiente_id`, los mismos bloques y los índices reconstruidos iguales.
- [ ] CA-E009-2: N pasos seguidos de altas y bajas = N/2 + exportar + importar + N/2, mismo hash, con muchas bajas antes del corte; ningún id se repite.
- [ ] CA-E009-3 (parseo): ids no crecientes, id ≤ 0 o ≥ `siguiente_id`, recuento negativo, ordinal de contenido fuera de la lista o datos truncados → `InvalidDataException`, sin modificar el destino; un ID de contenido ausente se informa con su texto. (confirmado por el usuario, 2026-12-05: excepciones)
- [ ] Rendimiento: tiempo de importar 10⁶ filas sintéticas anotado.

## Notas de implementación
- De la 006 (2026-12-05):
  - El índice por dueño se queda la columna de dueños: la importación no puede escribirla como `Column<T>`; el sistema dueño crea el índice y repone cada fila con `SetOwner`, así que no hace falta reconstruirlo aparte (aunque el resumen del ADR hable de reconstruir). Se exporta desde `index.Owners.Rows`.
  - `IdIndex` no está protegido: si la importación añade filas con ids guardados por un camino que enganche la fila antes de escribir el id, indexaría `NextId` en vez del id real. Hace falta un test.
- Usa el lector canónico de comandos 013 y el contrato `ISavableState` de `production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md`.

## Fuera de alcance
- Archivo y migración de versiones (guardado-y-carga).

## Archivos
- src/Simulation/Entities/TableImport.cs
- src/Simulation/Entities/ContentRefColumn.cs
- tests/Simulation.Tests/Entities/TableImportTests.cs
- tests/Simulation.Tests/Entities/TableContinuityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-006-indices-derivados.md; historia-008-exportacion-canonica.md; production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/guardado-y-carga/historia-002-contrato-isavablestate.md
- Desbloquea: historia 010 de esta épica
- **Bloqueo (2026-12-07, /dev-story, fase 2):** de las cuatro dependencias, 006 y 008 están `Hecha`; comandos 013 y guardado-y-carga 002 no, y sus tipos no están en `src/`. Cadena que falta, en orden: comandos 008 y 009 → comandos 013 → guardado-y-carga 001 → guardado-y-carga 002 → esta. guardado-y-carga 002 pide además permiso para crear `src/Simulation/Saving/` (su historia lo da por no concedido). No se escribe un lector propio: está fuera del alcance y el de la 013 es el único.
- **Desbloqueo (2026-12-10):** las cuatro dependencias están `Hecha`; `ICanonicalReader` en `src/Simulation/Hashing/` e `ISavableState` e `ILoadContext.ResolveContentIds` en `src/Simulation/Saving/`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
