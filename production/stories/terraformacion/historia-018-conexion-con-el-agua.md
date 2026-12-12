# Historia 018: Tramos de conexión y apertura

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-018-conexion-con-el-agua
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 3, punto 4
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-26, CA-39, CA-40a, CA-53, CA-53b, CA-53c, CA-54, CA-71, CA-93c, CA-93d, CA-93h
**Requisitos**: ninguno propio (TR-terra-011 es el plano incremental; la conexión la gobierna el mapa estático de ADR-0009)
**ADR**: ADR-0009 (estado: aprobado), mapa estático del agua
**Resumen del ADR**: la generación entrega las celdas de agua al empezar.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la conexión es el último corte; la apertura saca de Bajo agua a los cortes del encargo, lote o grupo.
- Prohibido: predecir lo que hará el agua.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-26, CA-39, CA-40a: orden con la conexión al final.
- [ ] CA-53, CA-53b: apertura, y los encargos ajenos no se benefician.
- [ ] CA-53c, CA-54: un tramo que pasa a conexión no deja de serlo.
- [ ] El aviso de conexión es una nota del plano, una por encargo, que no invalida.
- [ ] CA-71: la conexión va aunque los cortes interiores estén Bajo agua por agua que solo ella vacía.
- [ ] CA-93c, CA-93d y CA-93h: con agua visible hoy junto a la conexión, o junto a un muro que espera piedra de su corte, es construible con la nota; con la celda vecina seca (rambla del mapa estático), sin nota.

## Fuera de alcance
- Texto e icono del aviso (interfaz).

## Archivos
- src/Simulation/World/Terraforming/WaterConnection.cs
- src/Simulation/World/Terraforming/SegmentOrder.cs
- src/Simulation/World/Terraforming/UnderwaterProcess.cs
- tests/Simulation.Tests/World/Terraforming/WaterConnectionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-017-agua-sobre-un-tramo.md y production/stories/terraformacion/historia-013a-datos-de-generacion-a-la-vista.md (mapa estático del agua; `generacion-del-mapa/historia-015`, implementada)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
