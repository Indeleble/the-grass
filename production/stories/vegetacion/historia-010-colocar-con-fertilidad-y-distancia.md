# Historia 010: El valle no coloca plantas pegadas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-010-colocar-con-fertilidad-y-distancia
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F4; regla 8
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-29
**Requisitos**: —
**ADR**: [ADR-0005](../../../docs/40-decisiones/adr-0005-azar-determinista.md) — azar determinista por clave (estado: aprobado)
**Resumen del ADR**: 0005: cada tirada sale de semilla, propósito y clave; no hay generador con estado.
**Versión del ADR**: 0005 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-29: para el chopo, limo a 12 m, sí; grava a 10 m, sí (0,25 ≥ 0,2); limo a 40 m de la charca, no; roca a 5 m, no. Con fertilidad 5–30, la grava no es colocable.
- [ ] Con la semilla `veg-01`, toda planta generada cumple la condición de su especie.
- [ ] Con la misma semilla, ninguna planta de arranque ni nopal queda a menos de la distancia mínima de su especie de otra planta (TD-421).
- [ ] Las cantidades mínimas de la generación (V16, V21, V23, V24) se siguen cumpliendo en las semillas de sus tests.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Cambia el mapa de una semilla: se renuevan los vectores dorados de la generación con OK del usuario.
- TD-423 (densidad de ribera sin probar): se paga aquí si basta con un test.

## Fuera de alcance
- Matas de ribera y dispersas, si ya respetan la distancia (comprobarlo primero).

## Archivos
- src/Simulation/MapGeneration/PlantViability.cs
- src/Simulation/MapGeneration/StarterVegetation.cs
- src/Simulation/MapGeneration/PricklyPearStand.cs
- src/Simulation/MapGeneration/GeneratedPlant.cs
- src/Simulation/Session/SessionValley.cs
- Test: tests/Simulation.Tests/MapGeneration/ (caso nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003.
- Desbloquea: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
