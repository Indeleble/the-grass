# Historia 013: Roca: piedra, afloramientos y paredes

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-013-roca-y-paredes
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 7
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-10a, CA-10d, CA-46, CA-46b (sin agua)
**Requisitos**: TR-terra-009, TR-terra-005
**ADR**: ADR-0008 (estado: aprobado); ADR-0009 (estado: aprobado)
**Resumen del ADR**: la referencia de profundidad es fija: base del afloramiento o superficie inicial guardada.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: qué es roca sale del `tipo` del sustrato, nunca del nombre.
- Prohibido: un fondo para la roca.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-10a, CA-10d: la roca da piedra, también la de un sustrato de mod.
- [ ] La superficie inicial se guarda al empezar la partida y no cambia con las obras.
- [ ] El afloramiento pierde el volumen quitado sobre su base y desaparece cuando no le queda.
- [ ] La cara de roca a la vista es una entidad; cortarla la rebaja.
- [ ] CA-46: la piedra del corte llega al muro de su lote.

## Fuera de alcance
- Herramienta de cantero (MVP no la exige).

## Archivos
- src/Simulation/World/Terraforming/RockReference.cs
- src/Simulation/World/Terraforming/Outcrops.cs
- src/Simulation/World/Terraforming/RockFaces.cs
- tests/Simulation.Tests/World/Terraforming/RockTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md, production/stories/terraformacion/historia-010-acopios.md y production/stories/generacion-del-mapa/historia-022-barrido-y-tiempo.md (datos expuestos por la generación)
- Desbloquea: historia 016 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
