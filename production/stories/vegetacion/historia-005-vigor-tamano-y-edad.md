# Historia 005: Vigor, tamaño y edad

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-005-vigor-tamano-y-edad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F5, F6; reglas 9 a 13 y 25
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-08, CA-10, CA-11, CA-12, CA-13, CA-54, CA-55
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
- [ ] CA-08: con v = 0 constante el chopo pierde 0,0609 de σ por día de juego y llega a 0 en el paso 17; con v = 0,25 recupera 0,1218 sin pasar de 1; con v = 0,10 pierde 0,0203.
- [ ] CA-10: con agua encima todo el día, el sauce no pierde vigor por anegamiento y el chopo pierde 0,0304.
- [ ] CA-11: chopo con v = 0,8, σ = 1 y S = 0,5 → S = 0,5013 ± 1e-4; con v = 0 o σ = 0 no cambia; S nunca baja.
- [ ] CA-12 y CA-55: integrar en pasos distintos (15 y 90 días por estación; un paso o seis) da el mismo S dentro de `tolerancia_balance_frac`.
- [ ] CA-13: con v = σ = 1, una plántula de chopo pasa a adulta el día natural 4.380 ± 7.
- [ ] CA-54: a los 12 años S = 0,900, 0,772 y 0,147 (± 0,003) con v = 1, 0,75 y 0,25; si v empeora, S no encoge; con v = 0,72 no llega a adulta.
- [ ] El tamaño por edad (F6 invertida, regla 27) da S = 0,944 ± 0,001 para un chopo de 15 años.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Las tasas van por día natural y se multiplican por Δ; el factor de rebrote y la recuperación de tala no se escriben: no hay tala en el MVP.

## Fuera de alcance
- Heladas y calor (CA-09) y todo lo de tala (CA-19, 20, 56, 57, 61).

## Archivos
- src/Simulation/Vegetation/PlantVigour.cs (nuevo)
- src/Simulation/Vegetation/PlantGrowth.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/PlantGrowthTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002.
- Desbloquea: 011, 024.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
