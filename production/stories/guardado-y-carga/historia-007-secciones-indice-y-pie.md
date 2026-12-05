# Historia 007: Secciones, pie, índice y cola

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-007-secciones-indice-y-pie
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-40; criterios de ADR-0012 (validación 2)
**Requisitos**: TR-guardado-002, TR-guardado-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D4; formato del MVP: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, corte B y TR-guardado-008)
**Resumen del ADR**: cabecera · metadatos · secciones de estado en orden de `SystemId` · secciones fuera del hash (`registro-ordenes`, `presentacion`) · pie con hashes · índice · cola de tamaño fijo.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: secciones en orden de `SystemId`, índice al final; `Simulation` recibe un `Stream`.
- Prohibido: guardar índices derivados o publicaciones.
- Límite: escritura en un solo pase.

## Criterios de aceptación
- [ ] CA-GUA007-1: GIVEN secciones de varios sistemas WHEN se escriben y leen en un `Stream` en memoria THEN el orden y el contenido son los de D4 y el pie lleva el hash total y por sistema.
- [ ] CA-GUA007-2: archivo sin cola válida: truncado, rechazo.
- [ ] CA-GUA007-3: `presentacion` ausente o dañada: la carga sigue y se informa; `registro-ordenes` dañado: registro vacío y se informa.
- [ ] CA-GUA007-4: dos secciones con el mismo ID fallan al escribir (`InvalidOperationException` (confirmado por el usuario, 2026-12-05)).
- [ ] CA-GUA007-5: el índice guarda la posición absoluta de cada sección, de modo que un `metadatos` dañado (longitud incluida) no impide encontrar las demás.
- [ ] Determinismo: dos guardados del mismo estado dan los mismos bytes.
- [ ] Rendimiento: sin impacto por paso.

## Notas de implementación
- `Simulation` no interpreta los bytes de `presentacion`. La sección `terreno-instantanea` es de la épica del terreno (vertical slice) y el contenido de `mod:<id>`, de la historia 016.

## Fuera de alcance
- Historia 008: bloques verificados. Compresión: vertical slice.

## Archivos
- src/Simulation/Saving/SaveFileWriter.cs
- src/Simulation/Saving/SaveFileReader.cs
- src/Simulation/Saving/SectionIndex.cs
- tests/Simulation.Tests/Guardado/SaveFileLayoutTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/guardado-y-carga/historia-004-continuidad-en-memoria.md
- Desbloquea: historias 008, 010, 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
