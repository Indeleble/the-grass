# Historia 002: Bajas marcadas y compactación en orden

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-002
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), bajas de colonos; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 1, 2 y 3 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D5, D6
**Resumen del ADR**: la baja marca la fila; el dueño compacta en orden antes de terminar el proceso; al final de cada paso no queda ninguna fila marcada; sin *swap-remove*.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: bajas marcadas y compactadas en orden; recorrido que salta las marcadas.
- Prohibido: *swap-remove*, huecos reutilizados, cambios estructurales durante un recorrido.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E002-1: tras secuencias aleatorias (semilla fija) de altas y bajas, `Id` es estrictamente creciente, el recorrido coincide con la lista ordenada de vivos y ningún id se repite.
- [ ] CA-E002-2: entre marca y compactación el recorrido salta las marcadas y `TryGetRow` no las encuentra; tras compactar no queda ninguna.
- [ ] CA-E002-3: marcar dos veces la misma fila no cuenta dos bajas; compactar sin marcas no cambia nada; dar altas o compactar durante un recorrido protegido → `InvalidOperationException`. `[PREGUNTA: aplicada la recomendada: contador de cambios comprobado en las vistas]`
- [ ] Rendimiento: 0 asignaciones al compactar en régimen estable; coste anotado.

## Notas de implementación
- La invariante de frontera de paso se comprueba con un método que la historia 006 del bucle podrá llamar.

## Fuera de alcance
- Compactación por bloques en paralelo (historia 007).

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/Column.cs
- tests/Simulation.Tests/Entities/CompactionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):

`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~Entities.CompactionTests --logger "console;verbosity=minimal"` (solo firmas con `NotImplementedException`). Fallan los 30 casos de `CompactionTests`: 23 con la excepción directa y 7 con una aserción `Throws` que recibe `NotImplementedException`.

```
Compact_WithoutMarks_ChangesNothing(rows: 0) [FAIL]
   System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.EntityTable`1.Compact()
MarkRemoved_RowOutsideTheTable_Throws(row: 3) [FAIL]
   Expected: typeof(System.ArgumentOutOfRangeException)
   Actual:   typeof(System.NotImplementedException)
Con error! - Con error:    30, Superado:     0, Omitido:     0, Total:    30
```

**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-001-tabla-e-identidad.md
- Desbloquea: historias 003, 005 y 007 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
