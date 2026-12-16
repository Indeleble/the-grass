# Historia 039: La base de un afloramiento sobre roca es base de pared

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-039-base-de-afloramiento-como-pared
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Entra en la épica congelada como **hueco de un criterio que ya existe (CA-86a)**, por D126 (`production/informes/decisiones-2026-12-12.md`, 2026-12-16). El segundo bloque entra como **defecto con test**.

- **Bloque A.** `RockFaces.BaseOfBareRock` solo da base a la roca que está sobre otro estrato, y `WallSupport` trabaja con esas caras. La generación entrega los afloramientos sobre roca hasta el fondo, así que en un mapa generado no sale ninguna pared de roca y CA-86a no se da (punto 3 de la revisión de la [013c](historia-013c-cara-de-roca-y-paredes.md); `Standing_RockInThePileOverRockAllTheWayDown_IsNoFace`). La base de cada celda de afloramiento ya existe: `InitialTerrain.Outcrops`, `InitialOutcropCell.Base`.
- **Bloque B.** `WorkOrders.GiveUpBattersOver` cancela los taludes de cierre de un vaciado abandonado con `Segments.TryMove`, sin devolver lo que tuvieran reservado. Visto por lectura y nunca reproducido (revisiones de la [017](historia-017-agua-sobre-un-tramo.md), punto 3, y de la [016c-3](historia-016c-3-reservas-al-vaciar-un-acopio.md), punto 2; disparador: «reproducir con test en la próxima historia que toque cierres»).

Van en una sola ficha porque cada bloque es pequeño (S). Cada uno lleva sus commits: B se puede integrar sin A.

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 7, 9 («Qué le quita el apoyo a una pared de roca»), 4 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-86a, CA-86b, CA-84
**Requisitos**: TR-terra-005, TR-terra-008, TR-terra-009
**ADR**: ADR-0008 (estado: aprobado); ADR-0009 (estado: aprobado); ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado)
**Resumen del ADR**: la base del afloramiento sale de la generación, es fija y no se guarda; el estado solo cambia por comandos.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: qué es roca sale del `tipo` del sustrato; la cara de roca se deriva, no se guarda.
- Prohibido: tocar `src/Simulation/MapGeneration/` o copiar la base del afloramiento a la columna de estratos; un fondo para la roca.
- Límite: ninguno.

## Criterios de aceptación

### A. Paredes de roca en los afloramientos (D126)
- [ ] CA-H039-1: en una celda de afloramiento con base a 100 m, roca hasta el fondo, superficie a 104 m y una vecina más baja, `RockFaces.Standing` da una cara con base 100 m y coronación 104 m.
- [ ] CA-H039-2: la misma celda rebajada a 102 m da una cara de 100 a 102 m; rebajada a 100 m o por debajo, ninguna.
- [ ] CA-H039-3: roca hasta el fondo en una celda que **no** es de afloramiento (meseta, talud de roca maciza) sigue sin dar cara (`Standing_RockAllTheWayDown_IsNoFace` sigue en verde).
- [ ] CA-H039-4: un afloramiento bajo un relleno de tierra no da cara; la roca sobre limo conserva su base de hoy y CA-86b sigue dando `muro_sin_apoyo`.
- [ ] CA-H039-5: cortar roca junto a la cara por debajo de la base del afloramiento es construible: debajo hay roca, no se le quita el apoyo (regla 9: «solo cortar tierra por debajo de su base»).
- [ ] CA-86a en un **mapa generado con semilla fija** (la semilla queda escrita en el test): hay al menos una pared de roca sobre un afloramiento; un encargo terminado la rebaja en parte, la pared que queda se recalcula, y un segundo encargo que solo corta roca en sus celdas es construible. El test falla si la semilla no da ninguna pared.
- [ ] **El hash de generación no cambia**: `GoldenHashes_OnlyChangeWithTheGeneratorVersion` en verde sin editar sus valores ni subir la versión del generador, y el diff no toca `src/Simulation/MapGeneration/`.

### B. Reserva de un talud de cierre abandonado
- [ ] CA-H039-6: **primero, reproducir.** GIVEN un cierre con un tramo de vaciado y un relleno de cierre sobre sus celdas, con tierra ya reservada para ese relleno WHEN el vaciado se abandona (pasa a `Cancelled`) THEN el relleno queda cancelado y lo reservado en el acopio vuelve a 0. Se ejecuta antes de tocar `src/` y se anota el fallo observado.
- [ ] CA-H039-7: si la reserva se hizo con tierra comprometida, vuelve a la tierra comprometida de su grupo y de su corte, o queda libre si el encargo acaba cancelado, como en una cancelación normal; la suma de libre, reservado y comprometido en los acopios no cambia.
- [ ] CA-H039-8: un relleno de cierre del mismo encargo que no pisa las celdas del vaciado conserva su reserva.
- [ ] Si CA-H039-6 **pasa a la primera**, no hay fuga: se deja el test como regresión, no se cambia `src/` para B, se anota por qué y se saltan los arreglos de CA-H039-7 y 8.

## Notas de implementación
- A: la validación necesita la base por celda. Partida: que `WorkOrderValidation` reciba un lector de bases de afloramiento (lo da `LiveOutcrops.BaseOf`) y lo pase a `RockFaces.Standing`. La base vale aunque el afloramiento ya no tenga volumen.
- A: `StandingWall` necesita distinguir la cara que se apoya en roca de la que se apoya en tierra, para CA-H039-5.
- B: un proceso no puede recibir `IStorageSites` (ADR-0003). La 017 resolvió el caso análogo con el comando `terraforming.release_ended_order`; mirar esa vía antes de crear otra.

## Riesgos
- Cada celda de afloramiento con una vecina más baja pasa a ser cara, también por dentro de un afloramiento irregular: puede haber muchas más entidades y rechazos nuevos. El test del mapa generado anota cuántas caras salen.
- Otros tests que hoy dan por hecho «afloramiento sin paredes» pueden ponerse en rojo: se revisan uno a uno contra D126, no se ajustan en bloque.
- El test sobre mapa generado puede pasar de 10 s: en ese caso lleva `[Trait("Category", "Slow")]`.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — a una cara cuya base está sobre roca ningún corte vecino le quita el apoyo, tampoco el de una capa de tierra contigua que baje de su base: lo que la sostiene es la roca de debajo. Alternativa: aplicar la letra de la regla 9 a cualquier tierra cortada junto a ella.]`
- `[PREGUNTA: aplicada la recomendada — en una celda de afloramiento manda la base de la generación solo cuando la roca sigue hasta el fondo; si bajo la roca hay otro estrato, manda el contacto con ese estrato, como hoy.]`

## Fuera de alcance
- Dibujar las paredes de roca.
- Cambiar la generación o la columna de estratos que entrega.
- El punto 4 de la revisión de la 013c (cancelar entre el corte vecino y el de la roca).
- Conectar `LiveOutcrops.Cut` (sugerencia de la revisión de la 013).

## Archivos
- src/Simulation/World/Terraforming/RockFaces.cs (A)
- src/Simulation/World/Terraforming/WallSupport.cs (A)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs (A)
- src/Simulation/World/Terraforming/WorkOrders.cs (B)
- src/Simulation/World/Terraforming/EarthReservations.cs (B, solo si la devolución lo pide)
- tests/Simulation.Tests/World/Terraforming/OutcropFaceTests.cs (nuevo, A)
- tests/Simulation.Tests/World/Terraforming/GivenUpBatterReservationTests.cs (nuevo, B)

5 de 6 como máximo, sin contar los de test. Si hace falta un comando nuevo con su handler y pasa de 6, parar y consultar.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde, por bloque.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 013a, 013c, 016c-3 y 017 de esta épica (hechas)
- No a la vez con otra historia que edite `WorkOrderValidation.cs`, `WallSupport.cs` o `WorkOrders.cs` (014b-1, 018, 025).
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
