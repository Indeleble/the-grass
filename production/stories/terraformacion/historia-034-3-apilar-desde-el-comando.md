# Historia 034-3: Apilar desde el comando, construir y cancelar

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 034-2 y 031)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisiones D82 a D84 y D89. Partida de la [034](historia-034-apilar-muros.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9c y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-112, CA-122 (apilado)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] El comando `terraforming.confirm` lleva la petición de apilado, y los comandos grabados con la versión anterior del códec se siguen leyendo.
- [ ] CA-112 (construir): madera sobre piedra son dos muros y el de arriba gasta 1 m³ de madera y 20 h (10 celdas de 1 m).
- [ ] La subida de la celda es la del muro de arriba.
- [ ] CA-122 (apilado): cancelado a medias, los segmentos apilados terminados se quedan y lo reservado vuelve como en la 031.

## Archivos
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- tests/Simulation.Tests/World/Terraforming/WallPileTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-034-2-piedra-sobre-madera.md, production/stories/terraformacion/historia-031-cancelar-la-edicion-de-un-muro.md (para CA-122).
- No va a la vez que otra que cambie el códec de `terraforming.confirm`: cada una sube su versión respecto a la última integrada (I8).
- Desbloquea: 035

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
