# Historia 010: Rechazo de archivos corruptos o truncados

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — `[PREGUNTA]` de TR-guardado-006 (formato del MVP)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-010-corrupcion-en-archivo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25 y casos 13 y 14
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-30, CA-40; criterios de ADR-0012 (validación 5)
**Requisitos**: TR-guardado-010 (parte «dañado»)
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D13, D14
**Resumen del ADR**: bloque, índice, cabecera, validación o hash del pie distintos rechazan la carga nombrando la sección, salvo las secciones fuera del hash.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comprobar el hash del pie en toda carga.
- Prohibido: reparar o cargar a medias.
- Límite: —

## Criterios de aceptación
- [ ] CA-30: GIVEN un archivo con la cabecera ilegible WHEN se intenta cargar THEN sale el rechazo sin tocar la partida en curso.
- [ ] CA-40: GIVEN la sección de presentación dañada THEN entra, informa de que falta y el hash de estado coincide.
- [ ] CA-GUA010-1: con un archivo válido, para cada sección: byte cambiado, truncado en cada frontera y ids desordenados dan rechazo con el nombre de la sección.
- [ ] Determinismo: cargar es exacto.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- Cámara por defecto, avisos y diálogos son de Presentación.

## Fuera de alcance
- Historia 012: versiones.

## Archivos
- src/Simulation/Saving/SaveFileReader.cs
- src/Simulation/Saving/WorldLoader.cs
- src/Simulation/Saving/LoadResult.cs
- tests/Simulation.Tests/Guardado/CorruptionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-005-carga-que-construye-un-mundo-nuevo.md; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/guardado-y-carga/historia-008-bloques-verificados-y-compresion.md
- Desbloquea: historia 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
