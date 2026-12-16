# Historia 010b-2: La red como lectora y estado

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-010b-2-la-red-como-lectora
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D72 y D77.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `pruebas.md` (en borrador); ningún CA propio: prepara la 010b-3
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0016 (aprobado), D8; ADR-0006 (aprobado)
**Resumen del ADR**: los evaluadores leen el mundo por interfaces de solo lectura, desde el estado o desde una captura.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: listas en orden ascendente de ID; el estado nuevo entra en `WriteState`.
- Prohibido: que un lector escriba.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] `RoadNetwork` cumple `IRoadNetworkReader`: `Axis` da el eje muestreado del nodo inicial al final; `SectionsNear` da, en orden ascendente, al menos todos los tramos en estado no final cuyo eje puede cruzar la caja, y ninguno en estado final.
- [x] La red recuerda el encargo de terraformación de cada tramo (ninguno por defecto); entra en el estado escrito y se borra con el tramo.
- [x] `IRoadWorkOrders` cumple `IRoadEarthworksReader`, sin cambiar lo que devuelve.
- [x] Hay lectores del estado (`IWorldReaders`) con red, terreno y movimientos de tierra, y el evaluador de caminos da sobre ellos el mismo resultado que sobre lectores de prueba con los mismos datos.

## Notas de implementación
- `RoadNetwork.cs` ronda las 280 líneas: la lectura va en una parte de la clase aparte.
- La prueba de `ReadOnlyReadersTests` sigue en verde.
- Son 4 archivos, con margen de 2.

## Fuera de alcance
- Crear encargos (010b-3). Lectores desde una captura (`geometria-compartida/historia-015`).

## Archivos
- src/Simulation/Roads/RoadNetwork.cs
- src/Simulation/Roads/RoadNetwork.Reader.cs (nuevo)
- src/Simulation/Roads/RoadStateReaders.cs (nuevo)
- src/Simulation/World/Terraforming/RoadWorkOrders.cs
- tests/Simulation.Tests/Roads/RoadNetworkReaderTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit b3469d05): no compilaba; `RoadNetwork` sin `Axis`, `SectionsNear`, `WorkOrderOf` ni `RememberWorkOrder`, y sin `RoadStateReaders`.
**Verde final**: rápidas 7559 (Simulation) y 1303 (Presentation); lentas de caminos (con los encargos de camino y arquitectura, 822 en total) y de `Terraforming` (12); `dotnet format` sin cambios. Sin soak (desviación: aún sin línea base).

## Dependencias
- Depende de: ninguna sin hacer. Implementadas (sin cerrar): production/stories/caminos/historia-010a-plano-con-cotas-y-costes.md y production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md a historia-014a-3-nodos-compartidos.md, y historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md
- Desbloquea: production/stories/caminos/historia-010b-3-construir-el-plano.md
- Puede ir a la vez que la 010b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadNetwork.cs`, `RoadNetwork.Reader.cs`, `RoadStateReaders.cs`, `RoadWorkOrders.cs`, `RoadNetworkReaderTests.cs` (revisión de la propia sesión)
1. `RoadNetwork.Split` no pasa el encargo a las partes (nacen sin ninguno) — Consecuencia: si se parte un tramo con un encargo vivo (p. ej. uno en sustitución), la red lo pierde y no se puede cancelar con el tramo — Propuesta: deuda (disparador: caminos 011, al levantar D78 o editar un tramo).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
