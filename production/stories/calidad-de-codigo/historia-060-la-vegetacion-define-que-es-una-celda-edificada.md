# Historia 060: La vegetación define qué es una celda edificada

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Bloqueada (nota ADR-0016)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `FreeCells` usa `IRoadObstacleReader` y `DeckObstacle`, un contrato de caminos que hoy está en `Preview`, solo para saber si hay un edificio en la celda.
**Qué hace**: `Vegetation` define su contrato, `IBuiltCells`, con una sola pregunta de sí o no. `SessionVegetation` lo implementa.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H060-1: el cruce `Vegetation → Preview` no existe y se borra de `folder-cycles-baseline.txt`; la cifra de `Session → Preview` baja.
- [ ] CA-H060-2: un edificio o un almacén siguen ocupando la celda, y sin puerto de edificios no se pregunta celda a celda. El contrato conserva el aviso de que se consulta desde varios hilos.
- [ ] CA-H060-3: sin cambio de comportamiento: batería rápida y lentas de `Vegetation` en verde antes y después, sin tocar aserciones (solo `using` y los dobles del contrato); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H060-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/`):
- Vegetation/IBuiltCells.cs (nuevo)
- Vegetation/FreeCells.cs
- Session/SessionVegetation.cs

## Fuera de alcance
Mover los contratos de caminos (061).

## Dependencias
Depende de: la nota al ADR-0016, 020 y 058 (tocan `FreeCells.cs`).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
