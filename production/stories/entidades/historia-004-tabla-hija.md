# Historia 004: Tablas hijas para datos de longitud variable

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-004
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-04

## Contexto
**Especificación**: `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (estado: aprobado), existencias por edificio; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 1 y 6 de ADR-0006
**Requisitos**: TR-determinismo-005 (orden de colecciones)
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D4
**Resumen del ADR**: los datos de longitud variable de una entidad van en una tabla hija ordenada por (id del padre, orden), nunca en una lista por fila.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden estable por (padre, orden).
- Prohibido: listas gestionadas por fila; recorrer `Dictionary`/`HashSet`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-E004-1: inserciones en cualquier orden de llegada dejan la tabla ordenada por (id del padre, orden).
- [ ] CA-E004-2: se obtienen como `Span` las filas de un padre; quitar un padre quita las suyas y conserva el orden del resto.
- [ ] CA-E004-3 (tipo de valor): clave (padre, orden) repetida → `InvalidOperationException`; padre `default` (0) u orden negativo → `ArgumentOutOfRangeException`; pedir un padre sin filas da un span vacío. `[PREGUNTA: aplicada la recomendada]`
- [ ] Rendimiento: sin impacto esperado — miles de filas; inserción lineal aceptada.

## Notas de implementación
- La baja del padre la pide el dueño de la tabla hija en el mismo proceso o por comando.

## Fuera de alcance
- Existencias reales (épica de recursos).

## Archivos
- src/Simulation/Entities/ChildTable.cs
- tests/Simulation.Tests/Entities/ChildTableTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Entities/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con solo las firmas en `ChildTable.cs`,
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ChildTableTests" --logger "console;verbosity=minimal"`
falla en los tests nuevos de `ChildTableTests` (`Insert_*`, `RowsOf_*`, `RemoveParent_*`) por la razón esperada:
```
Con error ...ChildTableTests.RemoveParent_WithoutRows_ChangesNothing(parent: 100)
  System.NotImplementedException : The method or operation is not implemented.
     at TheGrass.Simulation.Entities.ChildTable`2.Insert(...) in src\Simulation\Entities\ChildTable.cs:line 18
Con error ...ChildTableTests.Insert_ExtremeKeys_AreAcceptedAndSorted
  System.NotImplementedException : The method or operation is not implemented.
Con error ...ChildTableTests.Insert_RepeatedKey_ThrowsAndChangesNothing(parent: 2, order: 3)
  System.NotImplementedException : The method or operation is not implemented.
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-003-columnas-adjuntas.md
- Desbloquea: historia 008 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
