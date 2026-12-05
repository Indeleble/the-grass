# Historia 006: Índices derivados: id → fila y por dueño

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-006
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/construccion/edificios/especificacion.md` (estado: aprobado), puestos por edificio; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterio 6 de ADR-0006
**Requisitos**: TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D3
**Resumen del ADR**: las tablas frecuentes añaden un índice id → fila; todo índice es derivado, fuera del hash y del guardado, con test «reconstruido = incremental»; un `Dictionary` solo se consulta.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices siempre derivados con test «reconstruido = incremental».
- Prohibido: recorrer `Dictionary`/`HashSet` de entidades.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E006-1: tras altas, bajas y compactaciones aleatorias, el índice id → fila incremental es igual al reconstruido y coincide con la búsqueda binaria.
- [ ] CA-E006-2: un índice por dueño (id del padre → ids hijos) devuelve los ids en orden ascendente y reconstruido = incremental.
- [ ] CA-E006-3: consultar un id inexistente o `default` devuelve falso o una vista vacía, sin excepción.
- [ ] Rendimiento: el coste de consulta y de mantenimiento se anota.

## Notas de implementación
- El índice se apunta a la tabla y recibe sus altas, bajas y compactaciones, como las columnas.
- Índices espaciales y de reservas: ADR-0015 (historia 011).

## Fuera de alcance
- Exportación (historia 008).

## Archivos
- src/Simulation/Entities/IdIndex.cs
- src/Simulation/Entities/OwnerIndex.cs
- src/Simulation/Entities/EntityTable.cs
- tests/Simulation.Tests/Entities/DerivedIndexTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter DerivedIndexTests --logger "console;verbosity=minimal"`, con solo las firmas.
```
IdIndex_AfterACompaction_PointsToTheNewRows(marked: [0]) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.EntityTable`1.AddIdIndex(String ownerSystemId)
SetOwner_OnAnOwnedRow_MovesItToTheNewOwnerOnly(newOwner: 0, ...) [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Entities.EntityTable`1.AddOwnerIndex[TOwnerId](Column`1 owners)
AddingAnIndex_AfterTheRegistryIsClosed_Throws [FAIL]
  Expected: typeof(System.InvalidOperationException)  Actual: typeof(System.NotImplementedException)
Con error: 33, Superado: 0, Total: 33
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-002-bajas-y-compactacion.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
