# Historia 041: La hierba deja la humedad por cercanía

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada (aplazada) — espera a la 021 y a hidrología 039e
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-041-la-hierba-deja-la-cercania
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1: la regla provisional «se sustituye por la H de la hidrología cuando entre la infiltración»
**Requisitos**: TR-agua-017
**ADR**: [ADR-0013](../../../docs/40-decisiones/adr-0013-humedad-y-acuifero.md) (aprobado); [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) (aprobado)
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La hierba lee solo la H publicada por la hidrología, con la gemela y con la tarjeta gráfica. Desaparece la elección de la 029 y se borra `WaterProximityMoisture`.
- [ ] Sin H publicada en una partida montada por la raíz, la composición falla nombrando la pieza: nunca hay hierba leyendo 0 % en silencio.
- [ ] Los escenarios de la 038 pasan con la H real, o el dato va al usuario para calibrar.
- [ ] Soak corto dos veces con el mismo hash; línea base renovada con OK del usuario.

## Notas de implementación
- No se puede hacer antes de hidrología 039e: el juego con ventana calcula el agua en la tarjeta y hasta entonces no tiene humedad del suelo. Retirar antes la regla dejaría el juego sin hierba.
- Recontar archivos al pasarla a `Lista`.

## Fuera de alcance
- Quitar los valores de `data/` (041b).

## Archivos
- src/Simulation/Session/SessionVegetation.cs
- src/Simulation/Vegetation/WaterProximityMoisture.cs (se borra)
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 021, 029; hidrología 033a y 039e.
- Desbloquea: 041b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
