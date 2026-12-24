# Historia 007: La hierba crece y se agosta en una celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-007-formula-de-la-hierba
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F8; regla 15
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-17, CA-18, CA-47, CA-59
**Requisitos**: —
**ADR**: [ADR-0004](../../../docs/40-decisiones/adr-0004-numeros-exactos.md) — números exactos (estado: aprobado)
**Resumen del ADR**: 0004: sin `float` en `Simulation`; `double` con `DetMath`; lo que se conserva, en enteros.
**Versión del ADR**: 0004 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-17: limo libre, F = 25, h = 0 y H_ef = 30 → h = 0,26 ± 0,01 tras un paso y 0,78 ± 0,01 tras cinco; después, con H_ef = 12, h = 0,716 ± 0,005.
- [ ] CA-18 (en una celda): con H_ef ≤ 10 constante durante un verano, h llega a menos de 0,01.
- [ ] CA-47: con fertilidad 0 la hierba tiende a 0,05; con 25, a 1; en grava (2,5), a 0,125.
- [ ] CA-59: bajo una copa de 0,6 el objetivo baja a 0,7 (el mínimo, no el producto).
- [ ] En una celda que no es libre el objetivo es 0.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- La paja (biomasa seca) no se calcula: épica, pregunta 5. La parte de CA-17 que la mide queda para después del MVP.

## Fuera de alcance
- Guardar h de todo el mapa (027).

## Archivos
- src/Simulation/Vegetation/HerbaceousGrowth.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/HerbaceousGrowthTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 002, 004.
- Desbloquea: 028.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
