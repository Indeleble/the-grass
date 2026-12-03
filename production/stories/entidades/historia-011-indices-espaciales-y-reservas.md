# Historia 011: Índices espaciales y de reservas sobre las tablas

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: Bloqueada — ADR-0015 sin aprobar: `/architecture-decision aprobar ADR-0015`
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/entidades-011-indices-espaciales-y-reservas
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), consultas por posición
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20
**Requisitos**: TR-veg-001 (parte)
**ADR**: ADR-0015 (sin aprobar); ADR-0006 D3 (estado: aprobado)
**Resumen del ADR**: pendiente de ADR-0015.
**Versión del ADR**: ADR-0006 2026-12-01; ADR-0015 pendiente
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: índices derivados con «reconstruido = incremental».
- Prohibido: recorrer `Dictionary`/`HashSet` de entidades.
- Límite: los de ADR-0015.

## Criterios de aceptación
*Provisionales; se fijan al aprobar ADR-0015.*
- [ ] CA-E011-1: los índices espaciales y de reservas reconstruidos son iguales a los incrementales.

## Notas de implementación
- Parte de ADR-0006 D3.

## Fuera de alcance
- Reglas de asignación.

## Archivos
- Se fijan al aprobar ADR-0015.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ADR-0015; production/stories/entidades/historia-006-indices-derivados.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
