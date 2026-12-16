# Historia 019-2: Balance y cancelación conjunta del lote

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-019-2-balance-y-cancelacion-del-lote
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 10 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-16, CA-22, CA-33 (balance)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado)
**Resumen del ADR**: los encargos de un lote se confirman juntos.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: balance compartido.
- Prohibido: guardar que algo fue una terraza.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-33: sin solape, muros antes y balance del lote.
- [ ] CA-22: cancelar uno cancela el lote.
- [ ] CA-16: terminado, no queda entidad ni identificador de lote.

## Notas de implementación
- Parte de la 019 (D73 del usuario). De CA-33, aquí se verifica el balance del lote; lo demás, en la 019-1.
- El lote comparte tierra y piedra como un grupo de camino: `SharingEarthWith` (`WorkOrders.Roads.cs`) y `GroupOf` (`CommittedEarth.cs`), con identificadores de compromiso que no choquen con los de encargo ni camino.
- `WorkOrders.cs` olvida el lote cuando terminan o se cancelan todos sus encargos.
- `CancelWorkOrderHandler.cs` cancela los encargos no terminados del lote; los terminados se quedan.

## Fuera de alcance
- Los taludes de cierre al cancelar (016).

## Archivos
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderBatch.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderBatchTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit cd708f7e: 5 de 7 tests nuevos fallan por comportamiento (el grupo del lote es el de la orden, cancelar una no cancela el lote, el lote no se olvida al terminar ni al cancelar, la tierra del corte no se guarda para el relleno de otra parte).
**Verde final** (lo rellena /dev-story): `dotnet test --filter "Category!=Slow&(Terraforming|Architecture|Commands)"`: 1085 en verde; lentas de `Terraforming`: 12 en verde.
**Decisiones**: grupo de compromiso del lote = `(1L << 61) | id del lote` (el de los caminos es el bit 62). `SharingEarthWith` y `GroupOf` lo usan si la orden no es de un camino. El lote se olvida en `TryMove` si no queda tierra guardada, o al final de `ReleaseIfUnwanted` (el grupo del lote se necesita para soltarla). Cancelar un miembro cancela los no terminados; los terminados se quedan.
**Revisión** (/revisar-codigo, propia): sin hallazgos bloqueantes.

## Revisión de código
**Resultado**: APPROVED WITH SUGGESTIONS · 2026-12-16 · revisión retroactiva de la épica en una pasada (filtro previo: premisas y batería completa).

Arquitectura, determinismo, datos y TDD sin hallazgos. Sugerencias:
- `src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs:53`: `CanCancel` deja fuera a los miembros en `Blocked`. Consecuencia: cancelar un lote con un encargo bloqueado deja ese encargo vivo (CA-22). La historia que cancele bloqueados (025) debe cubrir el caso de lote con un test.
- `src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs:53-56`: cada miembro calcula sus taludes de cierre mientras los miembros de id mayor siguen sin cancelar y con su huella. Consecuencia posible (no comprobada): un escalón abierto donde el talud habría cabido. Merece un test con dos partes contiguas empezadas.
- Ver la fuga de tierra comprometida anotada en la 017: en un lote impide además olvidar el lote.

## Dependencias
- Depende de: production/stories/terraformacion/historia-019-1-confirmar-el-lote.md (**sin hacer**)
- No a la vez con la 016 (**sin hacer**; las dos cambian la cancelación). CA-22 no la necesita: Cerrando ya existe, aunque todavía sin taludes de cierre.
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS
