# Historia 006: Encargos y tramos como estado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r74-terraformacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 2, 11 («Sin marcas en el terreno») y «Estados y transiciones»
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): la parte de estado de CA-03 y CA-36
**Requisitos**: TR-terra-002, TR-terra-004
**ADR**: ADR-0005 y ADR-0006 (estado: aprobado), tablas de entidades
**Resumen del ADR**: encargos y tramos son entidades con identificador estable, hasheables y exportables.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo el dueño escribe; transiciones solo las de las tablas.
- Prohibido: marca por celda de la herramienta o de la obra.
- Límite: sin asignaciones por paso en reposo.

## Criterios de aceptación
- [ ] Cada transición de las tablas de encargo y de tramo tiene un test; una transición que no está en la tabla se rechaza.
- [ ] Los identificadores se asignan en el orden de creación y el estado entra en el hash.
- [ ] CA-36: un encargo sin cambios pasa a Terminado con trabajo 0.

## Fuera de alcance
- Comandos (007), aplicar al terreno (008).

## Archivos
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/Segments.cs
- src/Simulation/World/Terraforming/SegmentState.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WorkOrderTests"`, con solo las firmas:
```
System.NotImplementedException : The method or operation is not implemented.
Con error! - Con error:    29, Superado:     0, Omitido:     0, Total:    29
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-004-tramos-y-orden.md y production/stories/entidades/historia-001-tabla-e-identidad.md
- Desbloquea: historias 007 y 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
