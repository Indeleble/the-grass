# Historia 015: Medición pendiente de las tablas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-entidades-015
> **Versión del manifiesto**: 2026-12-04c
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado); criterios de ADR-0006
**Pruebas**: criterio 8 de ADR-0006
**Requisitos**: TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado)
**Resumen del ADR**: tablas por columnas con presupuesto de compactación y recorrido.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation, tests
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: medir en `Release` y anotar máquina y cifras.
- Prohibido: meter la medida en la batería normal; cambiar resultados.
- Límite: 1,3-1,5 ns por fila medidos en la historia 002.

## Criterios de aceptación
- [ ] TD-081: `Compact` e `IdAt` se vuelven a medir frente a los 1,3-1,5 ns por fila de la historia 002, con y sin índices enganchados.
- [ ] TD-101: se mide `ColumnStorage.Append` a través de `InsertAt`; si el trabajo extra pasa de un 10 %, se optimiza sin cambiar el comportamiento.
- [ ] Las cifras quedan anotadas en la historia.

## Notas de implementación
- Origen: revisiones de entidades 003 y 004; adelantada el 2026-12-05 sin esperar a SimCli (decisión del usuario: centrarse en la deuda).

## Fuera de alcance
- Soak y SimCli (historia 010).

## Archivos
- src/Simulation/Entities/ColumnStorage.cs
- src/Simulation/Entities/EntityTable.cs
- tests/Simulation.Tests/Entities/TablePerformanceTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: medida anotada; test xUnit si se optimiza.
**Fallo inicial** (lo rellena /dev-story):

Ejecutable de tests en `Release`, `DOTNET_TieredCompilation=0`: `TheGrass.Simulation.Tests.exe -explicit only -class TheGrass.Simulation.Tests.Entities.TablePerformanceTests -method "*Append*" -showLiveOutput`. El umbral del 10 % se supera:

```
Append_OfIds_CostsAtMostATenthMoreThanWritingTheRowDirectly [FAIL]
  Append of Id: median 9,06 ns/row · Direct append of Id: median 3,90 ns/row
  Append costs 132,3 % more than a direct write.
Append_OfMarks_CostsAtMostATenthMoreThanWritingTheRowDirectly [FAIL]
  Append of Boolean: median 7,75 ns/row · Direct append of Boolean: median 5,11 ns/row
  Append costs 51,5 % more than a direct write.
```

Esa referencia directa no tenía el ancho por fila del almacenamiento real, así que sumaba un coste ajeno a `InsertAt`. Se corrigió la referencia (segundo commit de test) y se repitió con el mismo código: sigue en rojo.

```
Append of Id: median 10,12 ns/row · Direct append of Id: median 5,41 ns/row
Append costs 87,1 % more than a direct write.
Append of Boolean: median 13,58 ns/row · Direct append of Boolean: median 8,57 ns/row
Append costs 58,5 % more than a direct write.
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 006 y 014 de esta épica
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
