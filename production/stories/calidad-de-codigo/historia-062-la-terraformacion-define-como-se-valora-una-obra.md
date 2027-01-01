# Historia 062: La terraformación define cómo se valora una obra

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `IRoadEarthworksReader` e `ITerraformingReader` están en `Preview`, pero sus parámetros y su respuesta son de terraformación, que además implementa el primero.
**Qué hace**: los dos contratos pasan, tal cual, a `World/Terraforming`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H062-1: los dos contratos están en `World/Terraforming`, con el mismo nombre, miembros y comentarios; la cifra de `World/Terraforming → Preview` en `folder-cycles-baseline.txt` baja y no aparece ningún cruce nuevo.
- [ ] CA-H062-2: sin cambio de comportamiento: batería rápida y lentas de `World`, `Roads` y `Preview` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H062-3: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- World/Terraforming/EarthworksReaders.cs (nuevo; sale de `Preview/IWorldReaders.cs`)
- World/Terraforming/RoadWorkOrders.cs (sobra el `using`)
- Preview/IWorldReaders.cs
- Roads/RoadStateReaders.cs (`using`)

## Fuera de alcance
Cambiar lo que valoran.

## Dependencias
Depende de: la nota al ADR-0016 y 061. Nunca a la vez que la 021 (`RoadWorkOrders`).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
