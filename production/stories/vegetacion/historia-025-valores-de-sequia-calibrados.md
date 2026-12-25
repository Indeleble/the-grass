# Historia 025: Valores de sequía por especie

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera el spike de ecología (`docs/30-investigacion/spike-ecologia-viva.md`), sin medir; cambia valores de una especificación aprobada
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/vegetacion-025-valores-de-sequia-calibrados
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1, F5; catálogo
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-39; medidas F6 a F8 del spike
**Requisitos**: —
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0007 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Los valores de cada especie son los que el usuario apruebe tras el spike; la ficha cita la fila de resultados de la que sale cada uno.
- [ ] Si el resultado lo pide, el daño por estrés pasa de global a por especie, con su esquema.
- [ ] Las plantas que necesitan agua todo el año mueren sin presa y viven con ella con los umbrales F6 y F7 del spike; el taray y las matas resistentes sobreviven sin intervención.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- data/ecology/vegetation/species.jsonc
- data/ecology/vegetation/species.schema.json
- src/Content/SpeciesBinding.cs
- src/Simulation/MapGeneration/PlantSpecies.cs
- src/Simulation/Vegetation/PlantVigour.cs
- Test: tests/Simulation.Tests/Vegetation/DroughtCalibrationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Spike medido, propuesta de `docs/30-investigacion/sequia-por-especie.md` revisada y `/propagate-design-change` con el usuario; 024.
- Desbloquea: 038.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
