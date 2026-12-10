# Historia 016: Vegetación de arranque

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-016-vegetacion-de-arranque
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8
**Pruebas**: `pruebas.md` de generación, CA-11a, CA-11b, CA-11c, CA-11j y CA-11l
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D6, D10 (aprobado)
**Resumen del ADR**: selección global ordenada por H de la clave y entrega en orden canónico.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar por clave; orden canónico.
- Prohibido: forzar una especie no viable.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-11a y CA-11b: especie viable y dentro de los dos discos.
- [ ] CA-11c y CA-11j: especie de mayor madera hasta cumplir madera y leña, sin pasar los topes.
- [ ] CA-11l: plantas adultas.

## Notas de implementación
- Usa el contrato provisional de especies (historia 004).

## Fuera de alcance
- Dispersas, ribera y nopalera (017).

## Archivos
- src/Simulation/MapGeneration/GeneratedPlant.cs
- src/Simulation/MapGeneration/PlantViability.cs
- src/Simulation/MapGeneration/StarterVegetation.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/StarterVegetationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 004 y 014
- Desbloquea: historia 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
