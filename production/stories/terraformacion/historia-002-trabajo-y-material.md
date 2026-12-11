# Historia 002: Trabajo de un tramo y material de muro (F3, F5)

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/terraformacion-002-trabajo-y-material
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), F3 y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10b, CA-15, CA-25
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado)
**Resumen del ADR**: aritmética exacta en enteros; horas en milésimas.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: volúmenes con el tipo `Volume`; sin coma flotante en estado.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-25: el tramo de ejemplo cuesta 116 h; todo a 0, 0 h.
- [ ] CA-10b: 10 m³ de roca de afloramiento con factor 6, 2 y 20: 120, 40 y 400 h.
- [ ] CA-15: 30 m de muro de piedra de 1,5 m: 22,5 m³ y 180 h.
- [ ] Los ejemplos de profundidad de F3 (49,2 h, 88,8 h y 25,2 h) salen exactos, y el resultado no cambia al trocear una parte.

## Notas de implementación
- La roca se parte en la cota de referencia y p se mide en el centro de cada parte (F3).

## Fuera de alcance
- Taludes (003); transporte.

## Archivos
- src/Simulation/World/Terraforming/SegmentWork.cs
- src/Simulation/World/Terraforming/WallMaterial.cs
- tests/Simulation.Tests/World/Terraforming/SegmentWorkTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-001-parametros-en-datos.md y production/stories/numeros-exactos/historia-002-cantidades-por-magnitud.md
- Desbloquea: historia 009 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
