# Historia 024: Plantas y montones en la huella

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada — la vegetación no tiene historias (producto por planta, F11)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-024-plantas-y-montones
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 13
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-24 a CA-24n (salvo 24i, en 010b-2a, y 24l, en 010b-1)
**Requisitos**: TR-terra-006
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado)
**Resumen del ADR**: la obra pide a los dueños de plantas y montones por comandos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: plantas y montones fuera antes de que cambie su celda.
- Prohibido: que un acopio reciba madera de plantas, leña o residuo vegetal.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-24, CA-24a, CA-24b, CA-24m: lo que deja cada planta y adónde va.
- [ ] CA-24c, CA-24d, CA-24e, CA-24h, CA-24k: tramos de traslado de montones.
- [ ] CA-24f, CA-24g: acopio sobre un montón.
- [ ] CA-24j, CA-24n: tierra en tránsito y aviso de zona modificada.

## Notas de implementación
- Al desbloquearse, probablemente conviene partirla en plantas y montones.

## Fuera de alcance
- La especificación de almacenamiento como destino (se usa la celda libre).

## Archivos
- src/Simulation/World/Terraforming/ClearingSegments.cs
- src/Simulation/World/Terraforming/PileRelocation.cs
- tests/Simulation.Tests/World/Terraforming/ClearingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con dobles de vegetación y obras, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md, production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md y la épica de vegetación (sin crear)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
