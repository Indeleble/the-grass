# Historia 021: La partida lee la humedad publicada

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada (aplazada; decisión del usuario, 2026-12-25: el MVP usa la cercanía al agua, 040) — espera a hidrología 034b
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-021-la-partida-lee-la-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 24; F1
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-31 (vegetación lee la H de hoy)
**Requisitos**: TR-agua-017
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
- [ ] `ICellMoisture` da la H de la foto del día y dice si hay foto. Sin humedad (partida con agua en GPU hasta hidrología 039e) lo dice: 0 % no se confunde con «no hay dato».
- [ ] `soil_moisture` sale de los sistemas ausentes cuando hay foto.
- [ ] Con foto de H, la partida no retiene la memoria de la cercanía (040): con fuente real la cercanía no se crea (`SessionVegetation`; previa r1046 de la 021b: no hay nada que soltar tras la hierba inicial). Las dos juntas pasarían del tope de 128 MB (ADR-0008 D9: hasta 8 MB de la cercanía ocupan el sitio de la foto de H). Con un test.
- [ ] En el cierre del día d todos leen la foto de d; un doble que la entrega tarde no cambia el hash.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Hueco encontrado al planificar: hidrología 034b publica la foto, pero deja fuera cambiar `AbsentCellMoisture`. Si la principal prefiere que sea de hidrología, se mueve allí entera.
- Cambia los estados «seca» y «barro» de las celdas: se renueva la línea base.
- Desde aquí la hierba lee sola la H publicada donde la hay (elección de la 029); donde no la hay (tarjeta gráfica hasta hidrología 039e) sigue con la cercanía. La cercanía se retira en la 041.
- La hierba inicial (021b) se coloca al crear la partida: comprobar que a esa hora ya hay H, o que se coloca con la cercanía.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Water/CellWaterStates.cs
- src/Simulation/Water/PublishedMoisture.cs (nuevo)
- src/Simulation/Session/AbsentPorts.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/SessionWater.cs
- Test: tests/Simulation.Tests/Water/PublishedMoistureTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Hidrología 034b.
- Desbloquea: 041, 024.
- Conflictos: `SessionWater.cs` con hidrología 033a, 034a y 046b; `SessionPorts.cs` y `AbsentPorts.cs` con r323.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
