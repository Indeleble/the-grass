# Historia 023: Unas plantas dan sombra a otras

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-023-sombra-entre-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F3 (f_luz); F7
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-07
**Requisitos**: TR-veg-002
**ADR**: [ADR-0015](../../../docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md) — índices espaciales (estado: aprobado); [ADR-0004](../../../docs/40-decisiones/adr-0004-numeros-exactos.md) — números exactos (estado: aprobado)
**Resumen del ADR**: 0015: las consultas de cercanía usan el índice por trozos de 16 × 16; 0004: sin `float` en `Simulation`; `double` con `DetMath`; lo que se conserva, en enteros.
**Versión del ADR**: 0015 = 2026-12-06, 0004 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-07: un chopo joven bajo la copa de un adulto que cubre toda su celda recibe sombra 0,6; con media celda, 0,3; en invierno, la del adulto sin hojas.
- [ ] Dos plantas de la misma altura no se dan sombra. Las muertas no dan sombra.
- [ ] El resultado no depende del orden en que se dan de alta las plantas ni del número de hilos.
- [ ] Rendimiento: se anota el coste por planta con 10⁵ plantas (spike, P1).

## Notas de implementación
- Las vecinas salen del índice por trozos, con el radio de la mayor copa del catálogo.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/CrownShade.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/CrownShadeTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 006, 009.
- Desbloquea: 024.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
