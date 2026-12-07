# Historia 007: Bloques fijos de filas en paralelo

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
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
- [ ] CA-E007-1: `PartitionCount` = ⌈`Count` / B⌉ y los rangos dependen solo de los datos; tabla vacía, 0 particiones.
- [ ] CA-E007-2: una sección con altas y bajas con 1, 4 y 24 hilos da las mismas filas, ids y columnas.
- [ ] CA-E007-3: dar un alta, una baja o compactar dentro de una partición → `InvalidOperationException`.
- [ ] Tipo de valor: B ≤ 0 → `ArgumentOutOfRangeException`; pedir una partición fuera de rango también.

## Notas de implementación
- B es una constante técnica por tabla, fijada en la primera historia de cada tabla (comentario que lo justifica). La compactación en paralelo no se hace salvo que una medida la pida.

## Fuera de alcance
- Historia 010: medidas.

## Archivos
- src/Simulation/Entities/EntityTable.cs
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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md; production/stories/bucle-y-hash/historia-010-particiones-fijas.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
