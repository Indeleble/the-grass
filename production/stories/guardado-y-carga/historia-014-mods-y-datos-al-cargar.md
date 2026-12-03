# Historia 014: Conjunto de mods y hash de `data/` al cargar

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada — `[PREGUNTA]` de TR-guardado-006; ADR-0021 sin escribir (mods de código, huella y gancho de guardado)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/guardado-y-carga-014-mods-y-datos-al-cargar
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 25; `partida/opciones-y-mods` (aprobada), reglas 19 y 20
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-36; criterios de ADR-0012 (validación 10)
**Requisitos**: TR-guardado-001, TR-guardado-012
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D12; ADR-0021 (sin escribir)
**Resumen del ADR**: el orden y el conjunto de mods son los del guardado; mod ausente, de otro mayor o con error bloquea; hash de `data/` distinto con los mismos mods avisa y deja entrar.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el guardado registra mods con versión y orden.
- Prohibido: sustituir un ID ausente.
- Límite: —

## Criterios de aceptación
- [ ] CA-36 (inicio y fin): GIVEN una partida con mods activos WHEN se guarda THEN registra semilla, tamaño, mods y versiones.
- [ ] CA-GUA014-1: mod ausente o de otro mayor bloquea; misma mayor con otra versión avisa y deja entrar; los mods activos no usados se desactivan para la partida.
- [ ] CA-GUA014-2: formato de versión de mod admitido y rechazado y excepciones — se fijan con ADR-0021.
- [ ] Determinismo: mismo orden de carga que el guardado.
- [ ] Rendimiento: sin impacto.

## Notas de implementación
- `data/` la carga el anfitrión con `TheGrass.Content`; `Simulation` decide y recibe el `ContentSet`.

## Fuera de alcance
- Diálogo de mods: Presentación. Estado `mod:<id>`: ADR-0021.

## Archivos
- src/Simulation/Saving/ModSetCheck.cs
- src/Simulation/Saving/ILoadDecisions.cs
- src/Simulation/Saving/SaveHeader.cs
- tests/Simulation.Tests/Guardado/ModSetCheckTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/guardado-y-carga/historia-006-cabecera.md; production/stories/registro-de-contenido/historia-011-cargador-de-contenido.md
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
