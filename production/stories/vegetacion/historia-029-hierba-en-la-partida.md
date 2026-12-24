# Historia 029: La hierba en la partida: montaje y guardado

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 028
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-029-hierba-en-la-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 24; «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-35
**Requisitos**: TR-veg-005, TR-veg-006
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado); [ADR-0012](../../../docs/40-decisiones/adr-0012-guardado-y-carga.md) — guardado (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos; 0012: cada dueño exporta e importa su estado en su sección.
**Versión del ADR**: 0029 = 2026-12-12, 0012 = 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] El cierre del día de la partida actualiza la hierba después de las plantas.
- [ ] CA-35 con hierba: guardar, cargar y seguir da el mismo hash.
- [ ] Soak corto, dos veces, con el mismo hash; línea base renovada con OK del usuario.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs
- src/Simulation/Vegetation/VegetationSaving.cs
- src/Simulation/Session/SessionStates.cs
- Test: tests/Simulation.Tests/Vegetation/VegetationSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 028, 013.
- Desbloquea: 030, 033.
- Conflictos: `SessionStates.cs` con r748.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
