# Historia 013: Las plantas se guardan y se cargan

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-013-guardado-de-las-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-35
**Requisitos**: TR-veg-006
**ADR**: [ADR-0012](../../../docs/40-decisiones/adr-0012-guardado-y-carga.md) — guardado (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado)
**Resumen del ADR**: 0012: cada dueño exporta e importa su estado en su sección; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids.
**Versión del ADR**: 0012 = 2026-12-02, 0006 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-35: guardar a mitad de año, cargar y simular un año da el mismo hash que no parar.
- [ ] Las especies se guardan por su id de texto: con el catálogo en otro orden, la carga da las mismas plantas.
- [ ] Un guardado con una especie que no existe falla con un error que la nombra.
- [ ] Un guardado anterior a esta historia: `[PREGUNTA: aplicada la recomendada: se rechaza con su mensaje, como en los cambios de formato anteriores]`.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Al cargar no se vuelve a la generación: las plantas salen de su sección.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/VegetationSaving.cs (nuevo)
- src/Simulation/Session/SessionLoad.cs
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Session/SessionStates.cs
- Test: tests/Simulation.Tests/Vegetation/VegetationSavingTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 012 (misma rama).
- Desbloquea: fase 3.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
