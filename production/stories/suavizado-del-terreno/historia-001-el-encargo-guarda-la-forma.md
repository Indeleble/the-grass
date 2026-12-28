# Historia 001: El encargo de excavar guarda la forma dibujada

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010, ADR-0012 (aprobados; notas del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 1. Precedente: la línea del muro (terraformación 050c).

## Criterios de aceptación
- [ ] La orden de confirmar un encargo de excavar puede llevar su forma: eje (línea y arcos), ancho y cota del fondo, en enteros de milímetro. Test antes.
- [ ] El encargo la guarda; guardar, cargar y repetir la partida la conservan y dan el mismo hash.
- [ ] Sube la versión de la orden y de la sección; una orden o un encargo sin forma siguen valiendo.
- [ ] La simulación excava las mismas casillas que hoy.

## Archivos (5)
`ConfirmWorkOrder.cs`, `ConfirmWorkOrderCodec.cs`, `ConfirmWorkOrderHandler.cs`, `WorkOrders.cs`, `WorkOrders.Saving.cs`

## Dependencias
Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
