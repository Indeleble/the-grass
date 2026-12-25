# Historia 004: Cuánto le sirven la humedad y el suelo de una celda

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-25)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-004-humedad-efectiva-y-viabilidad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (dado por el usuario el 2026-12-24).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1, F2, F3 (factor de suelo); regla 7
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-02, CA-04, CA-06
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
- [ ] CA-02: con τ = 60, H_ef = 30 y H = 10; tras Δ = 6,0875, H_ef = 28,07 ± 0,01. Con el τ de la hierba (10), 20,88 ± 0,01.
- [ ] CA-04, con el rango y el margen como argumentos: 40–100 y margen 20, con H_ef 50, 35, 30, 20 y 0 → f_H 1, 0,75, 0,5, 0 y 0; 15–40 y margen 20, con 45, 50 y 0 → 0,75, 0,5 y 0,25.
- [ ] Con el rango de la hierba (15–100, margen 5): H_ef 30, 12 y 10 → f_H 1, 0,4 y 0.
- [ ] CA-06: fertilidad 20–40 con F 10, 20, 30, 40 y 90 → 0, 0, 0,5, 1 y 1.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Funciones puras, sin estado ni mapa. Reciben rangos, no especies: sirven igual a la hierba y, después del MVP, a las plantas (004b).
- La exponencial es `DetMath.Exp`; para la hierba, igual en todas las celdas, se calcula una vez al día y no por celda.

## Fuera de alcance
- La viabilidad de una planta y todo lo que lee el catálogo de especies (004b, después del MVP).

## Archivos
- src/Simulation/Vegetation/EffectiveMoisture.cs (nuevo)
- src/Simulation/Vegetation/SiteFactors.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/SiteFactorsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit `eabc8711`, firmas que devuelven 0): `Assert.Equal() Failure: Values are not within tolerance … Expected: 28,07 Actual: 0` (CA-02), y lo mismo en los factores de CA-04 y CA-06.
**Verde final**: `SiteFactorsTests` 18/18; rápidas de la solución en verde (Simulation 9402 y 1 omitida, Presentation 2408). CA-02 (`Next_DryGround…`), CA-04 y rango de la hierba (`Moisture_AroundTheRange…`), CA-06 (`Soil_FromTheLeast…`).

## Revisión de código
Autorrevisión (2026-12-24), tras `comprobar-premisas` (sin hallazgos) y `dotnet format --verify-no-changes`. Veredicto: APROBADA.
- Funciones puras, sin estado ni mapa; `DetMath.Exp`, sin `float`.
- `CatchUp` va aparte de `Next` para calcular la exponencial una vez al día.
- `h_min < h_max`, `margen > 0`, `fert_min < fert_opt` y `tau ≥ 1` (dividen) los garantiza la carga (002).

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 007; después del MVP, 004b y 022.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario pide cerrarlas (2026-12-25); sin parte visible
