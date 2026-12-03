# Historia 005: La carga construye un mundo nuevo o no cambia nada

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-005-carga-que-construye-un-mundo-nuevo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 20 y 25
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-28 (estado: En pausa a 1x), CA-30 (sin tocar la partida en curso)
**Requisitos**: TR-guardado-002
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D13 (pasos 5 a 8), D14
**Resumen del ADR**: se importan las secciones en orden, se reconstruye lo derivado, se compara el hash y solo entonces se sustituye el mundo; nunca hay carga parcial.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la carga construye un mundo nuevo y solo sustituye si termina bien; comprueba el hash y entra En pausa a 1x.
- Prohibido: cargar a medias.
- Límite: —

## Criterios de aceptación
- [ ] CA-GUA005-1: GIVEN secciones válidas WHEN se cargan THEN se importan en orden ordinal de `SystemId`, después corre `RebuildDerived` de todos, el hash es el guardado y el mundo nuevo está en pausa en el paso k.
- [ ] CA-GUA005-2: GIVEN una sección con validación fallida, una sección que falta o un hash distinto THEN `LoadResult` rechaza nombrando la sección y la partida en curso conserva su hash.
- [ ] CA-GUA005-3: GIVEN un ID ausente THEN el rechazo lleva la lista (historia 003) y nada cambia.
- [ ] CA-GUA005-4: ids de entidad no crecientes o ≥ `siguiente_id` se rechazan como corruptos.
- [ ] Determinismo: cargar es exacto: mismo hash que al guardar.
- [ ] Rendimiento: sin presupuesto aquí.

## Notas de implementación
- `RejectedLoad` y `LoadResult` como datos, no como excepciones que salen del coordinador.
- La velocidad 1x es del planificador (Presentación): aquí el resultado indica «En pausa».

## Fuera de alcance
- Leer archivo, mods y `data/`, regenerar el valle (pasos 1 a 4 de D13): historias 010, 014, 015 y la épica del terreno.

## Archivos
- src/Simulation/Saving/WorldLoader.cs
- src/Simulation/Saving/LoadResult.cs
- src/Simulation/Saving/SaveCoordinator.cs
- tests/Simulation.Tests/Guardado/AtomicLoadTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-004-continuidad-en-memoria.md; épica entidades
- Desbloquea: historias 010 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
