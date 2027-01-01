# Historia 009: Terreno y acequias confirman con el mismo código

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H1)
> **Estado**: Bloqueada (008)
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `DitchConfirmation` y `TerrainConfirmation` son la misma máquina: pendiente, revalidar, comparar, enviar y devolver. Un defecto de cola hay que arreglarlo en cada copia.
**Qué hace**: `ConfirmationFlow<TPlan>` lleva los pasos comunes; cada herramienta le da sus funciones (montar la orden, comparar la vista previa, devolver el plan).
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0003, ADR-0011 y ADR-0016 (aprobados) · **Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H009-1: `ConfirmationFlow` tiene tests propios, escritos antes: confirmar sin plan, respuesta igual que envía, respuesta distinta que devuelve, orden aceptada, orden rechazada que devuelve el plan con su motivo, y dos órdenes en cola que se cierran en orden.
- [ ] CA-H009-2: `TerrainConfirmation` conserva solo lo suyo (`_waiting`, `RecallWall`, `Cancellation`) y `DitchConfirmation` lo suyo (`QueuedBeds`, comparar `DitchPlanPreview`).
- [ ] CA-H009-3: el segundo tipo de plan no añade condiciones por herramienta a `ConfirmationFlow`.
- [ ] CA-H009-4: sin cambio de comportamiento: `Presentation.Tests` en verde antes y después, sin tocar aserciones.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción:
- src/Presentation/Tools/ConfirmationFlow.cs (nuevo)
- src/Presentation/Tools/TerrainConfirmation.cs
- src/Presentation/Tools/DitchConfirmation.cs

## Fuera de alcance
Caminos (010).

## Dependencias
Depende de: 008. Antes, si se escribe, el arreglo de PJ-8 («En cola» no respeta los anchos), que toca la cola de las acequias.

## Evidencias
**Exigido**: test de `ConfirmationFlow` y los existentes en verde antes y después.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A; la principal prueba en el juego confirmar y devolver un plan de cada herramienta.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
