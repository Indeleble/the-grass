# Historia 004: Cuánto le sirve un sitio a una planta

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-004-humedad-efectiva-y-viabilidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1, F2, F3; reglas 6 y 7
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-02, CA-04, CA-05, CA-06, CA-07, CA-53
**Requisitos**: TR-veg-001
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
- [ ] CA-02: chopo con τ = 60, H_ef = 30 y H_raiz = 10; tras Δ = 6,0875, H_ef = 28,07 ± 0,01.
- [ ] CA-04: chopo (40–100, margen 20) con H_ef 50, 35, 30, 20 y 0 → f_H 1, 0,75, 0,5, 0 y 0; retama (15–40, margen 20) con 45, 50 y 0 → 0,75, 0,5 y 0,25.
- [ ] CA-05 (primera parte): un sustrato no admitido o de roca da v = 0.
- [ ] CA-06: fertilidad 20–40 con F 10, 20, 30, 40 y 90 → 0, 0, 0,5, 1 y 1.
- [ ] CA-07 (fórmula, con la sombra como argumento): sombra 0,6 y tolerancia 0,1 → f_luz 0,46 y v = mín(0,75, 1, 0,46) = 0,46; sombra 0,3 → 0,73.
- [ ] CA-53: con la fertilidad por sustrato de la 002 y luz plena salen los valores de la tabla «Comprobación de las plantas de arranque» (± 0,01), y en todos v ≥ 0,25.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Funciones puras, sin estado ni mapa. v es el mínimo de los factores, nunca el producto.
- La exponencial es `DetMath.Exp`; para la hierba, igual en todas las celdas, se calcula una vez al día y no por celda.

## Fuera de alcance
- Buscar la humedad con la raíz (022) y la sombra en el mapa (023).

## Archivos
- src/Simulation/Vegetation/EffectiveMoisture.cs (nuevo)
- src/Simulation/Vegetation/SiteViability.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/SiteViabilityTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002.
- Desbloquea: 007, 024.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
