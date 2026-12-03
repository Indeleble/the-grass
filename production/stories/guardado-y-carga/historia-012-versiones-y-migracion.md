# Historia 012: Versión más nueva, anterior no admitida o archivo dañado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — TR-guardado-010: falta cómo se reconoce una versión anterior no admitida; `[PREGUNTA]` de TR-guardado-006
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/guardado-y-carga-012-versiones-y-migracion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 23 y 25
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-35; criterios de ADR-0012 (validación 11)
**Requisitos**: TR-guardado-010
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3, D10
**Resumen del ADR**: `version_formato` más nueva se rechaza; las anteriores publicadas tienen lector; antes del vertical slice no se promete compatibilidad.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el formato puede cambiar sin compatibilidad hasta el vertical slice.
- Prohibido: reescribir el archivo al cargar.
- Límite: —

## Criterios de aceptación
- [ ] CA-35 (parte de formato): GIVEN un archivo de versión anterior no admitida o más nueva THEN el rechazo es distinto del de «dañado» y la partida en curso no cambia.
- [ ] CA-GUA012-1: una `StateVersion` de sección mayor que la del sistema se rechaza con la sección.
- [ ] Determinismo: sin impacto.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- El guardado de muestra por versión publicada empieza en el vertical slice.

## Fuera de alcance
- Archivo borrado desde fuera: Presentación.

## Archivos
- src/Simulation/Saving/FormatVersionCheck.cs
- src/Simulation/Saving/LoadResult.cs
- tests/Simulation.Tests/Guardado/FormatVersionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: decisión sobre TR-guardado-010; production/stories/guardado-y-carga/historia-006-cabecera.md
- Desbloquea: mensajes de carga (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
