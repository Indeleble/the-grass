# Historia 004: División en tramos y orden mínimo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r69-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 3 y 16
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): la parte de orden de CA-27 (CA-28, el muro antes, se prueba al ejecutar en la 012)
**Requisitos**: TR-terra-004, TR-terra-011
**ADR**: ADR-0008 (estado: aprobado), D1 (orden canónico)
**Resumen del ADR**: las celdas se recorren por índice de celda; los empates se resuelven por identificador.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: orden fijo de tramos y celdas.
- Prohibido: iterar `Dictionary` o `HashSet` si el orden afecta.
- Límite: lineal en las celdas del encargo.

## Criterios de aceptación
- [ ] El área se divide en tramos de `segment_size_m`; un tramo sin cambios no se crea.
- [ ] Un tramo con corte y relleno se parte en dos, el corte antes.
- [ ] Un muro va antes que los tramos cuyas celdas tocan su línea; los cortes antes que los rellenos que esperan su tierra.
- [ ] Mismo encargo, mismos identificadores y mismo orden.

## Fuera de alcance
- Conexión con el agua (018).

## Archivos
- src/Simulation/World/Terraforming/SegmentPlan.cs
- src/Simulation/World/Terraforming/SegmentOrder.cs
- tests/Simulation.Tests/World/Terraforming/SegmentPlanTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SegmentPlanTests"`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.World.Terraforming.SegmentPlan.Of(...)
Con error! - Con error:    14, Superado:     0, Omitido:     0, Total:    14
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/rejilla-del-terreno/historia-001-forma-e-indices.md
- Desbloquea: historias 005 y 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
