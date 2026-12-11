# Historia 010: Acopios

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-010-acopios
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-29a, CA-29b, CA-29c, CA-29d, CA-24i, CA-24l
**Requisitos**: TR-terra-002
**ADR**: ADR-0005 y ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación
**Resumen del ADR**: el acopio es una entidad con huella y un sitio de recursos; ocupa celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cercanía en línea recta y empate por identificador.
- Prohibido: dejar o sacar de un acopio con agua.
- Límite: `stockpile_capacity_m3`.

## Criterios de aceptación
- [ ] CA-29a: sin acopio se crea uno automático en el punto libre más cercano fuera de huellas, edificios, caminos y agua.
- [ ] CA-29b, CA-29c: reparto por cercanía; empate por identificador; lo que no cabe, al siguiente.
- [ ] CA-29d: el automático vacío y sin reservas desaparece; el del jugador se queda.
- [ ] CA-24i, CA-24l: celda libre y no colocar sobre un almacenamiento.
- [ ] Un acopio con contenido no se puede recorrer.

## Notas de implementación
- El agua se pregunta por una interfaz inyectada; la real llega con la historia 017.

## Fuera de alcance
- Reservas (011); transporte; vaciado por obra de plantas y montones (024).

## Archivos
- src/Simulation/World/Terraforming/Stockpiles.cs
- src/Simulation/World/Terraforming/StockpilePlacement.cs
- src/Simulation/World/Terraforming/StockpileCommands.cs
- tests/Simulation.Tests/World/Terraforming/StockpileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-006-encargos-como-estado.md, production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md y production/stories/recursos-y-materiales/historia-013-celda-libre-mas-cercana.md
- Desbloquea: historias 011, 013 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
