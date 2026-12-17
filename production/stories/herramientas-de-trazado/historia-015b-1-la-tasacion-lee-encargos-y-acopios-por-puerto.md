# Historia 015b-1: La tasación lee encargos y acopios por un puerto

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-015b-1
> **Sesión**: Opus (lectores compartidos con la simulación)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: parte 1 de 3 de la [015b](historia-015b-montar-la-captura-y-poner-precio.md); puerto primero.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 5
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D8 (el evaluador es el mismo sobre el estado y sobre la captura).
**Versión del ADR**: ADR-0016 2026-12-02
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-17)**: `WorkOrderValidation` recibe `WorkOrders orders` y `ClearingOfStores? clearing` concretos (`WorkOrderValidation.cs:41` y `:43`); la previsión ya entra por interfaz (`ISurplusForecast`).

## Criterios de aceptación
- [ ] CA-H015b1-1: con un doble de la interfaz de encargos que dice que una celda está solapada, `Evaluate` rechaza con `OverlapsWorkOrder`, sin ningún `WorkOrders` en la prueba.
- [ ] CA-H015b1-2: con un doble que da un muro en pie junto a la excavación, rechaza con `WallWithoutSupport`; con el mismo doble sin muro, no.
- [ ] CA-H015b1-3: con un doble de acopios que pone uno bajo la huella, la evaluación lleva su tramo de vaciado antes que los demás.
- [ ] CA-H015b1-4: sobre el estado nada cambia: los tests actuales de terraformación y de encargos de camino quedan en verde sin editarlos, y el hash de un día con semilla fija es el mismo.

## Archivos
Producción: 5, tope.
- src/Simulation/World/Terraforming/IWorkOrderSites.cs (nuevo: interfaces de encargos en pie y de acopios)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs (implementa la interfaz)
- src/Simulation/World/Terraforming/WallSupport.cs (o donde esté `StandingWalls.Finished`: acepta la interfaz)
- src/Simulation/World/Terraforming/ClearingOfStores.cs (implementa la interfaz)

Si `WallDemolition` u otro consumidor de `WorkOrderValidation.Orders` obliga a tocar un sexto archivo, se para y se recuenta.

## Fuera de alcance
Implementar las interfaces sobre la captura (015b-2); publicar nada (022 a 024).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación, con firmas que compilen. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: nada pendiente. Puede ir en paralelo con 013a, 022 y 023 (con 023 comparte `WorkOrders.Roads.cs`: en serie con ella).
- Desbloquea: 015b-2.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
