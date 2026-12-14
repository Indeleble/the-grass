# Historia 035: La pila bloquea lo de abajo y sujeta hacia un lado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 032-2, 033 y 034)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82 y D88.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9c
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-115, CA-116
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-115: un segmento con otro encima (terminado o en un encargo sin terminar) no se sube, baja ni demuele (`wall_carries_load`); los demás y la ampliación del de abajo por su extremo libre, sí; demolido el de arriba, también los cubiertos.
- [ ] CA-116: la pila sujeta hacia el lado del muro de abajo y hasta la coronación más alta de la celda.

## Archivos
- src/Simulation/World/Terraforming/WallPile.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- src/Simulation/World/Terraforming/WallEditing.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/WallPileTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-032-2-ejecutar-la-bajada.md, historia-033-recortar-y-ampliar.md, historia-034-apilar-muros.md
- Desbloquea: 022 (el guardado cubre lo nuevo de los muros)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
