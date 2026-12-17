# Historia 021: Asentamiento del agua

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada — por revisar contra el código antes de lanzarla: hidrología y el solver ya existen (el motivo original caducó) y la lista de archivos es del 2026-12-10. Entra en el primer hito visible (D129)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-021-asentamiento-del-agua
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 9
**Pruebas**: `pruebas.md` de generación, CA-19a, CA-19b, CA-19c y CA-28
**Requisitos**: TR-mapa-010, TR-mapa-002
**ADR**: ADR-0009 D13; ADR-0001 D12 (aprobados)
**Resumen del ADR**: método no explícito y después unos días del solver, con el número en datos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el asentamiento es de hidrología.
- Prohibido: el agua asentada en el hash del valle.
- Límite: el resto de los 60 s.

## Criterios de aceptación
- [ ] CA-19a, CA-19b y CA-19c con el doble o la hidrología real.
- [ ] CA-28: el agua no cambia el terreno ni el mapa estático.

## Notas de implementación
- Se revisa cuando exista la épica de hidrología.
- **Pendiente D60** (decisión del usuario, `production/informes/decisiones-2026-12-12.md`; anotado por montaje 018 el 2026-12-13): al empezar la partida, con el agua ya asentada, se evalúan los estados de las celdas (`CellWaterStates.Evaluate` con la foto del agua asentada), para que el cauce no se lea seco el primer día. Montaje 018 monta el agua vacía; quien entregue el agua asentada a la raíz hace también esa evaluación, con su test (deuda 3 de hidrología 025).

## Fuera de alcance
- El solver.

## Archivos
- src/Simulation/MapGeneration/IWaterSettling.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/WaterSettlingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 018; épica de hidrología (sin crear)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
