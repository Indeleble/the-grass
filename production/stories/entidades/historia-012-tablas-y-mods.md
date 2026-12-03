# Historia 012: Mods y tablas: puestos y columnas adjuntas por `ModApi`

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Bloqueada — ADR-0021 sin aprobar: `/architecture-decision aprobar ADR-0021`
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/entidades-012-tablas-y-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e
**Requisitos**: TR-mods-002
**ADR**: ADR-0021 — ModApi (sin aprobar); ADR-0006 «Determinismo y mods» y P6 (estado: aprobado)
**Resumen del ADR**: pendiente de ADR-0021: qué lee un mod y si adjunta columnas; toda alta o baja desde un mod es un comando.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0021 pendiente
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ModApi` no expone tablas, filas ni columnas internas.
- Prohibido: que un mod escriba estado ajeno.
- Límite: los de ADR-0021.

## Criterios de aceptación
*Provisionales; se fijan al aprobar ADR-0021.*
- [ ] CA-E012-1: un mod lee entidades por la API y crea o destruye solo por comandos.

## Notas de implementación
- Sin cambiar ADR-0006.

## Fuera de alcance
- Carga de mods.

## Archivos
- Se fijan al aprobar ADR-0021.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más /soak-test.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0021; production/stories/entidades/historia-003-columnas-adjuntas.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
