# Historia 017: Plantas dispersas, ribera y nopalera

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-017-dispersas-ribera-y-nopalera
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), regla 8
**Pruebas**: `pruebas.md` de generación, CA-11d, CA-11e, CA-11f, CA-11g y CA-11o
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D6, D10 (aprobado)
**Resumen del ADR**: nopalera N5 fuera del rellano y su fundido, por distancia y con tope por hectárea.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: distancias al cuadrado en enteros.
- Prohibido: dependencia del orden de trozos.
- Límite: parte de los 5 s.

## Criterios de aceptación
- [ ] CA-11d, CA-11e y CA-11f: densidad de dispersas, el caso 0 y sustratos sin especie.
- [ ] CA-11g: ribera junto al cauce y la charca.
- [ ] CA-11o: nopalera entre mínimo y máximo, adultos, viables y deterministas.

## Notas de implementación
- El tope «en cualquier disco de 1 ha» usa una comprobación práctica; seguir el criterio del prototipo como referencia, sin copiarlo.

## Fuera de alcance
- Reservas iniciales (fuera del MVP).

## Archivos
- src/Simulation/MapGeneration/ScatteredVegetation.cs
- src/Simulation/MapGeneration/RiparianVegetation.cs
- src/Simulation/MapGeneration/PricklyPearStand.cs
- src/Simulation/MapGeneration/MapGenerator.cs
- tests/Simulation.Tests/MapGeneration/ScatteredVegetationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 016
- Desbloquea: historia 018

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
