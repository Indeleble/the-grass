# Historia 035: El agua nota las plantas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: bloqueada — espera a la 033, la 034 e hidrología 033a
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/vegetacion-035-el-agua-nota-las-plantas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 19 y 20; hidrología F2 a F4
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-31, CA-50, CA-51
**Requisitos**: TR-agua-017, TR-veg-002
**ADR**: [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) — humedad y acuífero (estado: aprobado); [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado)
**Resumen del ADR**: 0013: vegetación lee la foto diaria de H y entrega cobertura y coeficiente de consumo (T_plantas sin ET0) por trozos sucios; 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos.
**Versión del ADR**: 0013 = 2026-12-01, 0029 = 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] La infiltración, la evaporación y el consumo del suelo usan la cobertura y el coeficiente del día anterior.
- [ ] CA-50: la cobertura de la orilla es la media de las celdas sin agua a 4 m o menos.
- [ ] CA-51: los tres coeficientes (`mejora_veg` 0,5, `sombra_veg` 0,4 y `sombra_orilla` 0,4) están en los datos de vegetación.
- [ ] Con cobertura 0 el agua es idéntica a la de antes de esta historia.
- [ ] El balance del agua cierra exactamente con plantas bebiendo.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Archivos por recontar cuando estén hechas 032a a 033a: hoy la entrada del paso no lleva estas capas (ADR-0013 D9). Si salen más de 5, se parte en datos y entrada del paso.
- En la GPU, los mismos datos entran por el adaptador de hidrología 039a; se comprueba la paridad.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- data/ecology/vegetation/vegetation.jsonc
- data/ecology/vegetation/vegetation.schema.json
- src/Simulation/Vegetation/VegetationParameters.cs
- src/Simulation/Session/SessionWater.cs
- src/Simulation/Water/WaterSources.cs
- Test: tests/Simulation.Tests/Water/PlantCoverFeedbackTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 008, 033, 034; hidrología 033a.
- Desbloquea: 038.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
