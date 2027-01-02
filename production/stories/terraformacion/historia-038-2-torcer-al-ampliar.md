# Historia 038-2: Torcer al ampliar un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 038-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisión D107. Partida de la [038](historia-038-ampliar-torciendo.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9b (ampliar)
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-129
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código (comprobada el 2027-01-02)
El coste de cada segmento se calcula con su longitud (`WallPlan.cs`). La orientación del muro la leen la demolición (`WallDemolition.cs`) y los muros en pie (`WallSupport.cs`).

## Criterios de aceptación
- [ ] CA-129: desde un extremo se amplía en ángulo recto y en diagonal; es el mismo muro y los segmentos anteriores no cambian.
- [ ] CA-129: cada segmento nuevo cuesta con la longitud de la orientación de su tramo, también al demolerlo después.
- [ ] CA-129: torcer desde el borde de un hueco interior, o volver sobre el propio muro, se rechaza.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` `Wall.Line`, la recta que dibuja la vista, es una sola por muro y un muro que tuerce no cabe en ella. Recomendada: las secciones anteriores conservan su trozo de la recta y las del tramo torcido se publican sin línea (se dibujan celda a celda). Alternativa: guardar una recta por tramo, que cambia el guardado y obliga a recontar los archivos.

## Notas de implementación
- El tramo nuevo es recto, en una de las ocho direcciones; su orientación se deduce de la dirección (perpendicular, siempre el mismo de los dos sentidos, para que el hash no dependa de cómo se dibuje), así que el comando de la 033 no cambia.
- Desde el extremo del principio, las celdas nuevas van delante en `Cells`.
- Quienes leen `Wall.Facing` pasan a leer la de la sección y `Wall.Facing` desaparece.

## Fuera de alcance
- Varios quiebros en una sola ampliación (se amplía otra vez). La interfaz.

## Archivos
- src/Simulation/World/Terraforming/Wall.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WallEditing.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-038-1-la-orientacion-por-seccion.md. No va a la vez que la 032-1, 032-2, 034-1, 035 ni 037 (`Wall.cs`, `Walls.cs`, `WallDemolition.cs`, `WallEditing.cs`).
- Desbloquea: ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
