# Historia 010: El valle solo coloca plantas donde el suelo las admite

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-010-colocar-con-fertilidad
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
- [ ] Las cantidades mínimas de la generación (V16, V21, V23, V24) se siguen cumpliendo en las semillas de sus tests.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- La fertilidad de cada sustrato sale de los parámetros de la 002 y llega a la generación en `VegetationCatalogue`.
- Con las fertilidades aprobadas (mínima 0 en todo el catálogo) puede que el mapa no cambie: se comprueba. Si cambia, los vectores dorados de la generación se renuevan con OK del usuario, mejor a la vez que los de la 010b.

## Fuera de alcance
- La distancia mínima entre plantas (010b).

## Archivos
- src/Simulation/MapGeneration/PlantViability.cs
- src/Simulation/MapGeneration/GeneratedPlant.cs
- src/Simulation/Session/SessionValley.cs
- Test: tests/Simulation.Tests/MapGeneration/PlantViabilityTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 003.
- Desbloquea: 010b, 011.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
