# Historia 011: Las plantas de la semilla llegan a la partida

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-011-plantas-iniciales-en-la-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 27; reglas 11 y 12; F6 invertida
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-13 y CA-14 (edad máxima)
**Requisitos**: TR-veg-001
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado); [ADR-0005](../../../docs/40-decisiones/adr-0005-azar-determinista.md) — azar determinista por clave (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos; 0005: cada tirada sale de semilla, propósito y clave; no hay generador con estado; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids.
**Versión del ADR**: 0029 = 2026-12-12, 0005 = 2026-11-30, 0006 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] `InitialTerrain` lleva exactamente las plantas del mapa generado, en su celda, con su especie y su edad, y en el orden de la generación.
- [ ] `InitialPlants` llena con ellas una tabla de plantas vacía, con ids crecientes en ese mismo orden.
- [ ] S sale de la edad con v = 1 y σ = 1 y no se recorta al potencial del sitio (regla 27); `S_raiz` = S y σ = 1.
- [ ] CA-14 (sorteo): la edad máxima de 1.000 plantas de una especie queda en `edad_max_anios` × (1 ± 0,2); depende solo de semilla, propósito y planta: añadir una especie no cambia la de las demás.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `InitialTerrain` ya lleva así `Outcrops` y `StaticWater`: datos de la generación que lee otro sistema y que nunca se guardan (TD-517).
- H_ef inicial: mientras no haya humedad publicada se guarda sin valor; la pone la 024 la primera vez que hay H.
- Los propósitos de azar se prueban aquí con un registro propio; en el de la partida los da de alta la 012.

## Fuera de alcance
- Que una partida nueva las tenga en su tabla y CA-H040M-1 de montaje 040: 012.
- Punto de inicio, formas del valle y correcciones de TD-517.

## Archivos
- src/Simulation/World/Terrain/InitialTerrain.cs
- src/Simulation/MapGeneration/TerrainHandOff.cs
- src/Simulation/Vegetation/InitialPlants.cs (nuevo)
- src/Simulation/Vegetation/VegetationRollPurposes.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/InitialPlantsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 005, 009, 010, 010b.
- Desbloquea: 012, 036.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
