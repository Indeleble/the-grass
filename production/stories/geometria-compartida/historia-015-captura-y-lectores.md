# Historia 015: `WorldCapture` y lectores de la captura

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Bloqueada — la rejilla del terreno (`ITerrainReader`, ADR-0008) es de una épica de Núcleo que no existe todavía
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/geometria-compartida-015-captura-y-lectores
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 4
**Pruebas**: criterios de ADR-0016 (validación 1 y 5)
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 — Geometría compartida (aprobado), D7, D8; ADR-0010 (D3, D8, aprobado); ADR-0008 (aprobado)
**Resumen del ADR**: la captura copia los trozos que toca el plano más un margen, reutiliza los de versión igual y referencia los objetos inmutables publicados; sus lectores se prueban contra los del estado.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo lo que lee un evaluador está publicado.
- Prohibido: leer el estado de la simulación desde la consulta.
- Límite: captura ≤ 0,5 ms (provisional).

## Criterios de aceptación
- [ ] CA-GEO015-1: GIVEN un estado publicado THEN los lectores de la captura dan los mismos valores que los del estado en las celdas capturadas; fuera de ellas, `ArgumentOutOfRangeException` (confirmado por el usuario, 2026-12-05).
- [ ] CA-GEO015-2: un trozo con la misma versión se reutiliza de la captura anterior.
- [ ] CA-GEO015-3: la captura lleva el paso de su publicación y no cambia después.
- [ ] Determinismo: capturar no cambia el hash.
- [ ] Rendimiento: ≤ 0,5 ms por captura (se mide).

## Notas de implementación
- Los lectores viven en `TheGrass.Simulation.Preview`, junto a los tipos publicados.

## Fuera de alcance
- Hilo de la consulta: Presentación.

## Archivos
- src/Simulation/Preview/WorldCapture.cs
- src/Simulation/Preview/CaptureTerrainReader.cs
- tests/Simulation.Tests/Geometria/WorldCaptureTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: épica de la rejilla del terreno (sin crear); production/stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md; production/stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md
- Desbloquea: vista previa de las herramientas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
