# Historia 015: Cancelar un encargo

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-015-cancelar
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-21a, CA-23, CA-47, CA-62, CA-63, CA-73
**Requisitos**: TR-terra-004
**ADR**: ADR-0003 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: la cancelación es un comando atómico.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: lo no salido vuelve a su origen.
- Prohibido: deshacer lo terminado (salvo el muro sin lados).
- Límite: ninguno.

## Criterios de aceptación
- [x] CA-23: cancelar sin empezar no cambia nada.
- [x] CA-21a, CA-63 (sin la parte en camino): los terminados se quedan; el trabajo en ejecución se pierde; lo reservado vuelve y lo que va en camino llega al acopio más cercano.
- [x] CA-62, CA-47 y CA-73: el muro sin lados se retira (por tramo de muro: el que tiene un tramo terminado a un lado se queda) y su material va al acopio.

## Notas de implementación
- `CancelWorkOrder.cs` declara `terraforming.cancel` y su `Register`; el códec va en `CancelWorkOrderCodec.cs`. El registro real es de ADR-0029.
- Cancelar un encargo Bloqueado (CA-65c) es de la 025.
- Lo reservado y lo comprometido (011a, 011b) se devuelve por `IStorageSites`: hará falta ampliarla con la cancelación de una reserva (`src/Simulation/Resources/StorageSites.cs` y `CommittedEarth.cs`, dentro de los 6 archivos).

## Fuera de alcance
- Taludes de cierre (016).

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrder.cs
- src/Simulation/World/Terraforming/CancelWorkOrderCodec.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/Resources/StorageSites.cs
- src/Simulation/World/Terraforming/SegmentState.cs
- tests/Simulation.Tests/World/Terraforming/CancelWorkOrderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): con el comando, el códec y el manejador vacíos, `CancelWorkOrderTests` (12) y la tabla de transiciones del tramo de muro en rojo: 13 fallos.
**Verde final** (lo rellena /dev-story): rápidas en verde (Presentation 1303, Simulation 7500); Terraforming, Resources y Architecture completas, 1192; `dotnet format --verify-no-changes` limpio.

## Decisiones de implementación
- `[PREGUNTA: aplicada la recomendada]` Lo que ya va en camino (CA-21a, 3 m³; CA-63, 5 m³) no lo representa terraformación: está en el sitio de tránsito del transportista y entregarlo en el acopio más cercano es de las obras, que aún no existen. Sin test aquí.
- Un tramo de muro terminado se queda si un corte o un relleno terminado **de su encargo** ocupa la celda de su lado alto o la del lado bajo; los tramos de muro vecinos no cuentan (CA-73).
- El material de un muro retirado vuelve a quedar libre soltando su reserva: nada lo consume todavía.
- Se cancelan los encargos sin empezar y empezados; uno Bloqueado se rechaza hasta la 025. Sin cierres (016), Cerrando se atraviesa en el mismo comando.
- Lo terminado sigue siendo definitivo salvo el tramo de muro, que admite ahora Terminado → Cancelado (`SegmentState.cs`, sexto archivo).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `World/Terraforming` (5), `Resources/StorageSites.cs`, `CancelWorkOrderTests.cs`, `WorkOrderTests.cs`
1. Los lados de un muro solo miran los tramos de su encargo — Consecuencia: al cancelar un muro trazado contra el relleno de un encargo anterior, se retira aunque lo sostenga — Propuesta: deuda (disparador: 016, cierres).
2. El material de un muro retirado se devuelve soltando la reserva — Consecuencia: cuando las obras consuman el material, el retirado se perdería — Propuesta: deuda (disparador: consumo de material en obras).
3. `CommittedEarth.cs` pasa de 300 líneas — Consecuencia: cuesta más de leer — Propuesta: deuda (disparador: siguiente cambio; separar el comando `release_stalled_earth`).
4. Deuda 2 de la 011b (vaciar un acopio solo traslada lo libre) sigue abierta: pide `StockpileCommands.cs` y los registros de los tramos, un séptimo archivo — Consecuencia: el acopio no se vacía mientras un encargo lo tenga — Propuesta: deuda (disparador: 026, vaciar lo pisado).

## Dependencias
- Depende de: production/stories/terraformacion/historia-011a-reservas-desde-acopios.md, production/stories/terraformacion/historia-011b-tierra-comprometida.md, production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md y production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md
- Desbloquea: historias 016 y 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
