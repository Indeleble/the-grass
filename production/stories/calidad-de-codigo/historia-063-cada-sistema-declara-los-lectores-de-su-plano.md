# Historia 063: Cada sistema declara los lectores de su plano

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `IWorldReaders` junta lo que leen todos los evaluadores, y por eso caminos y terraformación dependen de él.
**Qué hace**: `IRoadPlanReaders` (red, terreno, obras, agua y obstáculos) nace en `Roads`, e `ITerraformingPlanReaders` (terreno y valoración), en `World/Terraforming`. `IWorldReaders` hereda los dos y deja de declarar lo suyo, salvo `Terrain`, que está en ambos y se vuelve a declarar para que no sea ambiguo. Las respuestas por defecto (excepción o `null`) pasan con cada miembro.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H063-1: cada contrato lleva solo lo que lee el evaluador de su sistema, y quien implementa `IWorldReaders` en `src/` no cambia.
- [ ] CA-H063-2: los textos de las excepciones por defecto son los mismos.
- [ ] CA-H063-3: `ReadOnlyReadersTests` sigue recorriendo todos los contratos de lectura, también los heredados.
- [ ] CA-H063-4: sin cambio de comportamiento: batería rápida y lentas de `Roads`, `World` y `Preview` en verde antes y después, sin tocar aserciones, salvo la de `ReadOnlyReadersTests` que busca `Roads` en `IWorldReaders` y que ahora la busca en `IRoadPlanReaders`; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H063-5: ningún cruce nuevo en `folder-cycles-baseline.txt`; commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- Roads/IRoadPlanReaders.cs (nuevo)
- World/Terraforming/ITerraformingPlanReaders.cs (nuevo)
- Preview/IWorldReaders.cs
- Roads/RoadTerraformingRequest.cs (`WorkOf` pide `IRoadPlanReaders`)

## Fuera de alcance
Los evaluadores (064 y 065).

## Dependencias
Depende de: la nota al ADR-0016 y 062.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
