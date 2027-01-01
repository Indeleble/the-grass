# Historia 006: Cuánta celda cubre una copa y cuánta agua pide

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-006-copa-cobertura-y-consumo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F7, F9; reglas 19 y 20
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-15, CA-16, CA-32, CA-49
**Requisitos**: TR-veg-002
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
- [ ] CA-15 (celda de 4 m como argumento): chopo adulto con h = 0,3 → cobertura 0,72 en verano y 0,384 en invierno; chopo con S = 0,15 → fracción 0,471, copa 0,283 y cobertura 0,498; plántula con S = 0,02 → fracción 0,063 y copa 0,038 (± 0,001 en todas).
- [ ] Propiedad: con cualquier mezcla de copas y h, la cobertura queda en [0, 1]; la suma de las áreas que un disco cubre en todas las celdas es el área del disco (tolerancia relativa 1e-3).
- [ ] CA-16 (fórmula): la cobertura es 0 en muro y en roca; en una celda con agua se da tal cual.
- [ ] CA-49 (fórmula): en invierno la copa da 0,12 (chopo), 0,12 (sauce), 0,20 (taray) y 0,40 (retama, que no pierde la hoja).
- [ ] CA-32: bajo chopos (copa 0,6) con h = 0,2 y ET0 = 7, T_plantas = 4,12 ± 0,01 mm; sin plantas, 0. El coeficiente sin ET0 se obtiene aparte, porque es lo que pide el agua (ADR-0013 D9).
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- El algoritmo del área de copa es de vegetación (TR-veg-002, `parcial`). `DetMath` no tiene arcos: `[PREGUNTA: aplicada la recomendada: sumar cuerdas por franjas con DetMath.Sqrt, con el número de franjas como constante técnica comentada]`.
- Las celdas reales son de 2 m; las pruebas pasan el lado de celda como argumento para usar los números de CA-15.

## Fuera de alcance
- Recorrer el mapa (033) y la parte de los cultivos (CA-52, 66).

## Archivos
- src/Simulation/Vegetation/CrownCover.cs (nuevo)
- src/Simulation/Vegetation/PlantWaterDemand.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/CrownCoverTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002.
- Desbloquea: 023, 033.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
