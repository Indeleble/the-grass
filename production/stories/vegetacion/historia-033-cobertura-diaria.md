# Historia 033: La cobertura de cada celda, una vez al día

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera el spike de ecología (`docs/30-investigacion/spike-ecologia-viva.md`), sin medir (coste de P3) y la 029
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-033-cobertura-diaria
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 19, 20 y 24; F7, F9
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-15, CA-16, CA-31
**Requisitos**: TR-veg-002
**ADR**: [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno (estado: aprobado); [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado)
**Resumen del ADR**: 0008: las capas por celda las posee su sistema, con el trozo de 16 × 16; cada capa densa nueva actualiza la tabla de D9 (tope 128 MB a 4 km); 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios.
**Versión del ADR**: 0008 = 2026-12-01, 0013 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Al cerrar el día se publica por celda la cobertura (copas y hierba) y el coeficiente de consumo, por el puerto de la 008.
- [ ] CA-16: 0 en muro y roca aunque haya una copa encima.
- [ ] CA-31: el agua del día d lee la de d − 1.
- [ ] Solo se marcan los trozos que cambian; cargar da los mismos valores que no parar.
- [ ] Rendimiento: P3 del spike.

## Notas de implementación
- La capa `byte` de copas ya está contada en ADR-0008 D9; la del coeficiente no está y ya no cabe bajo el tope (la hierba de la 027 lo llena): antes hay que resolver ADR-0008, pregunta 11.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
> Al retomarla se recuentan: `SessionVegetation.cs` y `VegetationDayProcess.cs` ya existirán, creados por la 029 para la hierba.

- src/Simulation/Vegetation/CoverLayers.cs (nuevo)
- src/Simulation/Vegetation/CoverRasteriser.cs (nuevo)
- src/Simulation/Session/SessionVegetation.cs
- Test: tests/Simulation.Tests/Vegetation/CoverLayersTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 006, 008, 029, 024.
- Desbloquea: 035.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
