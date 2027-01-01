# Historia 010b: El valle no coloca plantas pegadas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-010b-plantas-con-distancia-minima
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), regla 8; F12 (`distancia_min_m`)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-29 (sus cantidades no se pierden)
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
- [ ] Ninguna planta generada, de ninguno de los cuatro conjuntos (arranque, nopales, ribera y dispersas), queda a menos de la distancia mínima de otra. Entre dos especies manda la mayor de las dos distancias. Se mide entre centros de celda, con la semilla `veg-01` y las de los tests de la generación (TD-421).
- [ ] La misma semilla da las mismas plantas en dos ejecuciones.
- [ ] Las cantidades mínimas de la generación (V16, V21, V23, V24) se siguen cumpliendo en las semillas de sus tests. Si alguna no se cumple, la sesión para y lo dice: no se bajan ni las cantidades ni la distancia.
- [ ] TD-423: un test con densidad de ribera alta (100 plantas o más) comprueba CA-11g de la generación.
- [ ] Rendimiento: se anota cuánto tarda más la fase de vegetación en un mapa de 4 km.

## Notas de implementación
- Hoy ningún conjunto la respeta: `RiparianVegetation` y `ScatteredVegetation` solo evitan la misma celda (`ground.Taken`), igual que los nopales; las de arranque solo eligen celdas distintas.
- La comprobación va en un solo sitio, `PlantSpacing`, que sustituye a `PlantingGround.Taken` y al que preguntan los cuatro conjuntos.
- Cambia el mapa de una semilla: se renuevan los vectores dorados de la generación con OK del usuario.

## Fuera de alcance
- La distancia de las plantas que nacen solas (037).

## Archivos
- src/Simulation/MapGeneration/PlantSpacing.cs (nuevo)
- src/Simulation/MapGeneration/StarterVegetation.cs (también `PlantingGround` y `VegetationStep`)
- src/Simulation/MapGeneration/PricklyPearStand.cs
- src/Simulation/MapGeneration/RiparianVegetation.cs
- src/Simulation/MapGeneration/ScatteredVegetation.cs
- Test: tests/Simulation.Tests/MapGeneration/PlantSpacingTests.cs (nuevo) y ScatteredVegetationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 010.
- Desbloquea: 011.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
