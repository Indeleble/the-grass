# Historia 022: Barrido de 1000 semillas y tiempo de generación

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Bloqueada — faltan SimCli, la vista del terreno y el asentamiento
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/generacion-del-mapa-022-barrido-y-tiempo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), «Pendiente de arquitectura»
**Pruebas**: `pruebas.md` de generación, CA-22, CA-23 y CA-24
**Requisitos**: TR-mapa-002
**ADR**: ADR-0009 D13 (aprobado)
**Resumen del ADR**: 5 s de generación, 5 s de vista y 50 s de asentamiento en el equipo de referencia.
**Versión del ADR**: 2026-12-01
**Ensamblado**: tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el informe guarda la semilla que falle.
- Prohibido: medir el tiempo dentro de `Simulation`.
- Límite: ≤ 60 s a 4 km; pico de memoria ≤ 512 MB.

## Criterios de aceptación
- [ ] CA-22 y CA-23: ninguna excepción y garantías en todas.
- [ ] CA-24: mediana de 5 por fases, y pico de memoria anotado.
- [ ] CA-TD418 (de TD-418): en la misma medida se anotan el remate y los dos drenajes, el hueco de cancelación de `MapFinishing.Pieces`, los estratos, la transformada de distancias, las dispersas, un trozo regenerado, el pico de memoria del hash del valle, la memoria de la rejilla (≤ 128 MB) y el coste por trazo de `ChannelResolve`.

## Notas de implementación
- CA-25 (capturas) es de la épica de render.

## Fuera de alcance
- Tamaños de 8 km.

## Archivos
- tools/SimCli/MapSweep.cs
- tests/Simulation.Tests/MapGeneration/ValleySweepTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: informe del barrido y del tiempo en `production/informes/`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 019 y 021; production/stories/bucle-y-hash/historia-012-simcli.md; épica de render del terreno
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
