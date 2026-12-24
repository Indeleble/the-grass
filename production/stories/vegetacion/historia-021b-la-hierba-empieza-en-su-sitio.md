# Historia 021b: Al empezar la partida, la ribera ya está verde

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 021 y la 029
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-021b-la-hierba-empieza-en-su-sitio
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 27
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-35 (con el estado inicial)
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
- [ ] La primera vez que la partida tiene humedad, la H_ef de cada celda es la suya, h es su objetivo (F8) y la biomasa seca es 0 (regla 27).
- [ ] Ocurre una sola vez: cargar un guardado no la repite, y si ya ocurrió lo dice el guardado y el hash.
- [ ] Con una semilla fija, el primer día hay hierba en la ribera y no en el erial.
- [ ] Rendimiento: ≤ el de un paso diario (028).

## Notas de implementación
- Si hidrología 034b no da foto antes del primer cierre del día, la hierba se coloca en ese primer cierre; se anota en la ficha.
- Cambia la línea base: se renueva con OK del usuario, a la vez que la de la 021 si van en la misma tanda.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/HerbaceousLayer.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs
- src/Simulation/Vegetation/HerbaceousHashing.cs
- src/Simulation/Vegetation/HerbaceousSaving.cs
- Test: tests/Simulation.Tests/Vegetation/HerbaceousStartTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 021, 029.
- Desbloquea: 038.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
