# Historia 035: La pila bloquea lo de abajo y se apoya en su base

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 032-2, 033 y 034-3)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82, D94 y D95 (D88, «la pila sujeta hacia un lado», queda sustituida).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9c
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-115, CA-116 (reescrito)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-115: un segmento con otro encima (terminado o en un encargo sin terminar) no se sube, baja, recorta, demuele ni recibe otro apilado desde su ficha (`wall_carries_load`); los demás y la ampliación del de abajo por su extremo libre, sí; demolido el de arriba, también los cubiertos.
- [ ] CA-116: junto a la pila se puede cortar por cualquier lado hasta la base del muro de abajo; por debajo, `wall_without_support`; la base del de arriba no cuenta. El relleno de cualquiera de los dos lados no lleva talud hasta la coronación más alta de la celda.

## Notas de implementación
- Tras la 028, `StandingWalls.IsUndermined` mira la base de cada sección: la del muro de arriba es la coronación del de abajo y daría `wall_without_support` al cortar junto a la pila. Una sección con otra debajo se apoya en ella: su base para el apoyo es la del muro de abajo.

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
- Depende de: production/stories/terraformacion/historia-032-2-ejecutar-la-bajada.md, production/stories/terraformacion/historia-033-recortar-y-ampliar.md, production/stories/terraformacion/historia-034-3-apilar-desde-el-comando.md
- Desbloquea: 022 (el guardado cubre lo nuevo de los muros)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
