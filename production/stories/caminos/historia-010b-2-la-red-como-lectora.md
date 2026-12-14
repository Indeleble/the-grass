# Historia 010b-2: La red como lectora y estado

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-010b-2-la-red-como-lectora
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Sin empezar (2026-12-14, sesión r142-caminos)**: el criterio 3 cambia `src/Simulation/World/Terraforming/RoadWorkOrders.cs` (que `IRoadWorkOrders` herede `IRoadEarthworksReader`), fuera de las rutas dadas a la sesión. Hace falta una sesión con esa ruta reclamada.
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
- [ ] `RoadNetwork` cumple `IRoadNetworkReader`: `Axis` da el eje muestreado del nodo inicial al final; `SectionsNear` da, en orden ascendente, al menos todos los tramos en estado no final cuyo eje puede cruzar la caja, y ninguno en estado final.
- [ ] La red recuerda el encargo de terraformación de cada tramo (ninguno por defecto); entra en el estado escrito y se borra con el tramo.
- [ ] `IRoadWorkOrders` cumple `IRoadEarthworksReader`, sin cambiar lo que devuelve.
- [ ] Hay lectores del estado (`IWorldReaders`) con red, terreno y movimientos de tierra, y el evaluador de caminos da sobre ellos el mismo resultado que sobre lectores de prueba con los mismos datos.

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas (sin cerrar): production/stories/caminos/historia-010a-plano-con-cotas-y-costes.md y production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md a historia-014a-3-nodos-compartidos.md, y historia-014c-cancelar-y-leer-el-encargo-de-un-camino.md
- Desbloquea: production/stories/caminos/historia-010b-3-construir-el-plano.md
- Puede ir a la vez que la 010b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
