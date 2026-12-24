# Historia 049: Un muro sin piedra no frena los cortes que la producen

> **Épica**: terraformacion · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A1 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-457
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 3 (con la excepción D36) · **ADR**: ADR-0016 (aprobado), D8
> **Cambia la simulación**: no (hoy `SegmentOrder` no tiene llamador de producción).

## Comprobado en el código
`World/Terraforming/SegmentOrder.cs` (`SegmentOrder.Of`) pone todos los muros antes que todos los cortes. Con un muro sin piedra y un corte de roca que la produce, la obra que siga ese orden se bloquea sola. Solo lo llaman tests (`SegmentPlanTests`, `EmptyingTests`).

## Criterios de aceptación
- [ ] CA-H049-1: con un muro que espera piedra y un corte en el mismo encargo, el corte va antes que ese muro. Hoy falla: va después. Primero el parámetro nuevo (muros que esperan piedra), para que falle por aserción.
- [ ] CA-H049-2: ese muro sigue antes que los rellenos.
- [ ] CA-H049-3: los muros con piedra siguen antes que los cortes; los vaciados siguen primero.

## Archivos (1)
`World/Terraforming/SegmentOrder.cs`.

## Dependencias
Ninguna. Antes de la historia de obras con colonos, que será su primer llamador.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
