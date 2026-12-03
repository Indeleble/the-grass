# Historia 011: Bloque `metadatos` con verificación y versión

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/guardado-y-carga-011-bloque-de-metadatos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), contenido de `metadatos`, regla 23 y caso 14
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-25, CA-31
**Requisitos**: TR-guardado-008
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3, D4; marco de `metadatos`: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, TR-guardado-008)
**Resumen del ADR**: los datos del menú van en `metadatos` sin comprimir tras la cabecera, con el marco `version_metadatos` · longitud · contenido canónico · xxHash64; no bloquean la carga.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo exportado más la cabecera reconstruye el hash (los metadatos no entran).
- Prohibido: fecha o datos del equipo en la cabecera o las secciones de estado.
- Límite: leer la lista no carga la partida.

## Criterios de aceptación
- [ ] CA-31 (parte de formato): GIVEN metadatos dañados y el resto sano THEN la lectura informa «sin datos» y la partida carga.
- [ ] CA-25 (parte de formato): los campos de la tabla de `metadatos` se leen sin cargar la partida.
- [ ] CA-GUA011-1: el bloque lleva `version_metadatos`, longitud, contenido canónico y xxHash64, e ida y vuelta sin cambios.
- [ ] CA-GUA011-2: xxHash64 incorrecto, versión desconocida, longitud imposible o contenido que el lector canónico rechaza THEN «sin datos», sin excepción hacia la carga.
- [ ] Determinismo: no entran en el hash.
- [ ] Rendimiento: sin impacto por paso.

## Notas de implementación
- `Simulation` no genera `partida_id` (TR-guardado-009).
- Las secciones se localizan por la posición absoluta del índice (historia 007).

## Fuera de alcance
- La lista en pantalla.

## Archivos
- src/Simulation/Saving/SaveMetadata.cs
- src/Simulation/Saving/SaveMetadataCodec.cs
- tests/Simulation.Tests/Guardado/SaveMetadataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md; historia-007-secciones-indice-y-pie.md
- Desbloquea: lista de partidas (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
