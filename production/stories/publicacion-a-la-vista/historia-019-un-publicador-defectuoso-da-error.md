# Historia 019: Un publicador defectuoso da error en vez de publicar mal

> **Épica**: publicacion-a-la-vista · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A19 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-334, TD-335, TD-338, TD-363, TD-364.
> **Especificación**: `docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md` (aprobada) · **ADR**: ADR-0010 D1 a D5 (aprobado)
> **Hash**: no cambia. Nada visible.

## Defectos comprobados en el código
- `StepPublication.cs:201-212`: las filas se agrupan solo por tipo; dos publicadores se mezclan.
- `PublisherRegistry.cs:39-60`: no valida `PublisherId`.
- `StepPublication.cs:120-131`: `Share` usa el tipo declarado; `Shared<Concreto>()` lee vacío.
- `PublisherRegistry.cs:131-144`: nada comprueba que la publicación completa traiga los trozos.
- `StepPublication.cs:140-145`: dos colonos con el mismo ID no se rechazan.

## Criterios de aceptación
- [ ] CA-H019-1: dos publicadores que escriben filas de estado del mismo tipo en una publicación dan `InvalidOperationException` con los dos IDs. Hoy falla: se juntan. Los eventos sí pueden juntarse.
- [ ] CA-H019-2: registrar un ID nulo, vacío o en blanco lanza. Hoy falla: se registra.
- [ ] CA-H019-3: compartir por `SharedSnapshot` un objeto de un tipo derivado lanza. Hoy falla: no lanza. Las capas diarias se siguen compartiendo como `LayerSnapshot` (`LayerSnapshots.cs:72`).
- [ ] CA-H019-4: si un trozo (capa e índice) que un paso publicó no aparece en la publicación completa, se lanza diciendo capa y trozo. Hoy falla: sale incompleta. Los trozos de región de herramienta no cuentan.
- [ ] CA-H019-5: dos marcos con el mismo `SettlerId` lanzan al sellar. Hoy falla: se publican.
- [ ] CA-H019-6: la partida base publica como hoy (incluidos los tests de mismo hash con y sin publicación).

## [PREGUNTA: aplicada la recomendada]
- TD-334 se cierra prohibiendo la mezcla, no con secciones por publicador (cambiaría la lectura en `Presentation`).
- TD-363 se comprueba contra lo publicado antes; un publicador que nunca publicó su capa no se detecta. No cambia `IStatePublisher`.

## Archivos (≤ 3, recontados)
`src/Simulation/Publication/PublicationWriter.cs`, `StepPublication.cs`, `PublisherRegistry.cs`. `FullSnapshot.cs` e `IStatePublisher.cs` no hacen falta. La 334 y la 363 no deben asignar memoria por paso en régimen estable (tests de coste de la historia 010).

## Dependencias
Ninguna. La tanda B7 va después.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
