# Historia 001: Tabla de entidades e identidad

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-entidades-001
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), identificadores de colono; transversal, los criterios salen de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20 (mismo hash); criterios 1 y 2 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones), TR-colonos-001
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D1, D2, D3, D6
**Resumen del ADR**: tablas propias con columna `Id` en `long` estrictamente creciente y contador por tabla; el id no se reutiliza; la fila no es identidad.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `Id` estrictamente creciente; ids `long` (también en las interfaces), contador por tabla que se exporta; el id no se reutiliza; toda referencia guardada es el id; recorrido siempre por fila ascendente; reglas como funciones puras sobre `ref`/`in` de structs.
- Prohibido: ECS; reutilizar un id, derivarlo de la fila o guardar una fila entre pasos; *swap-remove* o huecos reutilizados; recorrer `Dictionary`/`HashSet` de entidades; azar, relojes y hash por proceso del sistema (A-0005 y nota de A-0004 del 2026-12-04); `float` y trascendentales del sistema.
- Límite: sin presupuesto propio.
- Actualizadas del manifiesto 2026-12-03c al 2026-12-04c (2026-12-04): ningún cambio afecta a los criterios ni al alcance.

## Criterios de aceptación
- [ ] CA-E001-1: GIVEN una tabla nueva WHEN se dan tres altas THEN los ids son 1, 2, 3, `NextId` 4 y el recorrido va en ese orden.
- [ ] CA-E001-2: `TryGetRow` encuentra cada id vivo por búsqueda binaria y devuelve falso para 0, un id no creado o negativo; una referencia a una tabla no sirve en otra (tipos de id distintos).
- [ ] CA-E001-3 (tipo de valor): `default` de cada struct de id es 0 = «ninguna»; construir uno negativo → `ArgumentOutOfRangeException`; leer una fila fuera de [0, `Count`) → `ArgumentOutOfRangeException`; alta con el contador en `long.MaxValue` → `OverflowException`. `[PREGUNTA: aplicada la recomendada: excepciones]`
- [ ] Rendimiento: 0 asignaciones por búsqueda; el coste por alta y búsqueda se anota.

## Notas de implementación
- Namespace `TheGrass.Simulation.Entities`; la tabla genérica sobre un id `unmanaged` con fábrica estática. Capacidad por duplicación, no es estado.

## Fuera de alcance
- 002: bajas. 003: columnas adjuntas. 006: índices. 008: exportación.

## Archivos
- src/Simulation/Entities/EntityTable.cs
- src/Simulation/Entities/IEntityId.cs
- src/Simulation/Entities/Column.cs
- tests/Simulation.Tests/Entities/EntityTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TheGrass.Simulation.Tests.Entities" --logger "console;verbosity=minimal"` (solo firmas), 23 de 23 en rojo. Líneas del fallo:
```
ThreeAdds_OnNewTable_IssueIdsOneTwoThreeInTraversalOrder [FAIL]
  System.NotImplementedException : The method or operation is not implemented.
    at TheGrass.Simulation.Entities.EntityTable`1.Add()
TryGetRow_DoesNotAllocate [FAIL]
Add_WithCounterAtLimit_ThrowsAndLeavesTheTableUnchanged [FAIL]
NewTable_WithCounterBelowOne_Throws(nextId: 0) [FAIL]
Con error! - Con error: 23, Superado: 0, Omitido: 0, Total: 23
```
`NewTable_WithCounterBelowOne_Throws` falla por la aserción (el constructor vacío no lanza); el resto, por `NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/numeros-exactos/historia-001-ratio-exacto.md
- Condición previa (cumplida: permiso del usuario concedido el 2026-12-04): crear las carpetas nuevas `src/Simulation/Entities/` y `tests/Simulation.Tests/Entities/`.
- Desbloquea: historias 002 a 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
