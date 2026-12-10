# Historia 019: Función de garantías sobre 100 semillas

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/generacion-del-mapa-019-garantias-sobre-semillas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 1 a 8
**Pruebas**: `pruebas.md` de generación, «Garantías», CA-04b, CA-05d, CA-09a, CA-12g y CA-27
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D9 y criterios de validación (aprobado)
**Resumen del ADR**: tolerancias de rejilla T4, F-c y C-c; 100 % de las semillas en todos los criterios.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation (solo tests, salvo correcciones)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lista fija de 100 semillas junto a los tests.
- Prohibido: relajar un criterio para que pase.
- Límite: tiempo de la suite razonable; el barrido largo es de la 022.

## Criterios de aceptación
- [ ] CA-03 a CA-12 agrupados en una función de comprobación que pasa en las 100 semillas.
- [ ] CA-05d y CA-09a con T4; CA-12g (rutas a pie desde el rellano).
- [ ] CA-04b y CA-27 con sus datos extremos.

## Notas de implementación
- Un fallo se corrige en la fase que lo causa; si pide tocar más de 6 archivos o cambiar un criterio, parar y consultar.

## Fuera de alcance
- CA-22, CA-23 y CA-24 (022).

## Archivos
- tests/Simulation.Tests/MapGeneration/ValleyGuarantees.cs
- tests/Simulation.Tests/MapGeneration/ValleySeeds.cs
- tests/Simulation.Tests/MapGeneration/ValleyGuaranteeTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde sobre las 100 semillas.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia 018
- Desbloquea: historia 022

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
