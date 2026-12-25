# Historia 004b: Cuánto le sirve un sitio a una planta

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: parte de la 004, lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-004b-viabilidad-de-una-planta
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F3; reglas 6 y 7
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-05, CA-07, CA-53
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
- [ ] CA-05 (primera parte): un sustrato no admitido o de roca da v = 0.
- [ ] CA-07 (fórmula, con la sombra como argumento): sombra 0,6 y tolerancia 0,1 → f_luz 0,46 y v = mín(0,75, 1, 0,46) = 0,46; sombra 0,3 → 0,73.
- [ ] CA-53: con la fertilidad por sustrato de la 002 y luz plena salen los valores de la tabla «Comprobación de las plantas de arranque» (± 0,01), y en todos v ≥ 0,25.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Función pura: v es el mínimo de los factores de la 004, nunca el producto.
- Salió de la 004 al recortar el MVP a la hierba: es lo único que necesita el catálogo de especies.

## Fuera de alcance
- Buscar la humedad con la raíz (022) y la sombra en el mapa (023).

## Archivos
- src/Simulation/Vegetation/SiteViability.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/SiteViabilityTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 004.
- Desbloquea: 024.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
