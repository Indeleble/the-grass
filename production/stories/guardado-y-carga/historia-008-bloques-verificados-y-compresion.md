# Historia 008: Bloques de 4 MB verificados y compresión

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — `[PREGUNTA]` de TR-guardado-006: si bloques (D7) y compresión (D8) entran en el MVP o en el vertical slice
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-008-bloques-verificados-y-compresion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0012 (validación 2 y 5)
**Requisitos**: TR-guardado-004, TR-guardado-006
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D7, D8
**Resumen del ADR**: cada sección en bloques de 4 MB crudos con xxHash64, Deflate `Fastest` con 4 hilos, compresión y filtro declarados por sección.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: bloques de 4 MB con xxHash64, Deflate `Fastest`.
- Prohibido: dependencias externas de compresión.
- Límite: archivo ≤ 150 MB a 4 km (provisional, se mide con partida real).

## Criterios de aceptación
- [ ] CA-GUA008-1: GIVEN secciones de 0, 4 MB y 4 MB + 1 byte WHEN se escriben y leen THEN el contenido crudo es idéntico.
- [ ] CA-GUA008-2: cambiar un byte de cualquier bloque hace rechazar nombrando la sección (`InvalidDataException`).
- [ ] CA-GUA008-3: con 1 y 4 hilos, mismos bytes crudos; sección sin comprimir admitida; filtro desconocido rechazado.
- [ ] CA-GUA008-4: filtro F reversible (solo declarado para rejillas de altura).
- [ ] Determinismo: bytes crudos iguales; los comprimidos solo con el mismo runtime.
- [ ] Rendimiento: tamaño de bloque como constante técnica del formato, no en `data/`.

## Notas de implementación
- Deflate de `System.IO.Compression`; xxHash64 propio (épica del azar).

## Fuera de alcance
- Segundo plano (G-2): vertical slice.

## Archivos
- src/Simulation/Saving/BlockWriter.cs
- src/Simulation/Saving/BlockReader.cs
- src/Simulation/Saving/HeightFilter.cs
- tests/Simulation.Tests/Guardado/BlockFormatTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: respuesta a TR-guardado-006; production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md; production/stories/azar-determinista/historia-001-hash-estable.md
- Desbloquea: historia 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
