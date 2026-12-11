# Historia 011: Editar y desmantelar la red

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-011-editar-y-desmantelar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 11
**Pruebas**: `pruebas.md` (en borrador), CA-23b, CA-45, CA-46
**Requisitos**: TR-cam-008
**ADR**: ADR-0003 (aprobado)
**Resumen del ADR**: las ediciones son comandos atómicos.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: rechazo atómico.
- Prohibido: tocar tramos no afectados.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [ ] CA-45: mover un nodo cambia solo sus tramos; el resto conserva su hash.
- [ ] CA-46: dividir un tramo o borrar un segmento no cambia los demás.
- [ ] Un tramo reemplazado sigue transitable hasta que la obra nueva lo sustituye (CA-23b).
- [ ] Desmantelar quita la superficie (el sendero, en la 014).

## Notas de implementación
- La confirmación de editar un tramo en obra (CA-48) necesita obras: fuera.

## Fuera de alcance
- CA-48 a CA-51.

## Archivos
- src/Simulation/Roads/EditRoadCommands.cs
- src/Simulation/Roads/EditRoadHandlers.cs
- src/Simulation/Roads/EditRoadCodecs.cs
- src/Simulation/Roads/RoadNetwork.cs
- tests/Simulation.Tests/Roads/EditRoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-010-confirmar-y-construir.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
