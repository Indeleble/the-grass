# Historia 029b: Pasarela: el tablero en `Passability` y en las zonas

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 029a)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-029b-tablero-en-zonas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024c, punto 1: ninguna ruta cruza una pasarela ni su zona une las dos orillas.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 8 (conectividad, cruzar) y regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-39e, CA-60, CA-62b
**Requisitos**: TR-cam-005, TR-cam-007, TR-cam-003
**ADR**: [ADR-0014 — Rutas](../../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) (aprobado), D4 y D5
**Resumen del ADR**: los nodos de tablero de un sector forman sus propias regiones; la conectividad los trata sin caso especial. «No hay ruta» = zonas distintas; la etiqueta de una zona es su menor índice de sitio.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: etiqueta canónica por menor índice de sitio; reconstruido = incremental.
- Prohibido: hashear o guardar zonas y regiones.
- Límite: terminar o quitar una pasarela reetiqueta solo los sectores que toca y sus vecinos.

## Criterios de aceptación
- [ ] GIVEN dos orillas separadas por una franja intransitable WHEN no hay pasarela THEN `ZoneOf` da dos zonas distintas; WHEN se termina una pasarela con sus dos extremos transitables desde cada orilla THEN da la misma zona en las dos y en todos los nodos del tablero.
- [ ] Con una pasarela cuyo extremo está a 1,50 m sin acceso (CA-60), las dos orillas siguen en zonas distintas; al terminar el acceso (CA-60b), pasan a la misma.
- [ ] Quitar la pasarela vuelve a partir la zona en dos.
- [ ] La etiqueta de una zona con suelo y tablero es su menor índice de celda (los nodos de tablero son mayores que todas las celdas), y la tierra firme cuenta los nodos de tablero como sitios.
- [ ] `IPassability.CanStep` y `StepCostMs` responden para pasos suelo → extremo, tablero → tablero y extremo → suelo, sin salirse de rango con un identificador mayor que el número de celdas.
- [ ] Una pasarela cuyos nodos caen en dos sectores une las zonas de los dos.
- [ ] Test de propiedad con semilla fija: tras una serie de altas y bajas de pasarelas, las zonas incrementales son iguales a las de una `Passability` construida de nuevo.
- [ ] La renumeración de nodos al quitar una pasarela de id menor no deja ninguna zona con etiquetas de nodos que ya no existen.

## Notas de implementación
- `ConnectivitySectors` y `ConnectivityZones` indexan hoy por celda (`SectorOf(node.Value)`, región de 1 byte por celda): el sector de un nodo de tablero es el de su celda.
- `RouteGridStep` cambia cuando cambia la capa de tableros (ya es estado; no se añade ninguno nuevo).

## Fuera de alcance
- Búsqueda de rutas, caché y avance del colono (rutas y transporte). Cortado (018). Islas y avisos.

## Archivos
- src/Simulation/Roads/Passability.cs
- src/Simulation/Roads/ConnectivitySectors.cs
- src/Simulation/Roads/ConnectivityZones.cs
- src/Simulation/Roads/RouteGrid.cs
- tests/Simulation.Tests/Roads/FootbridgeConnectivityTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [029a](historia-029a-pasarela-nodos-de-tablero-en-la-rejilla.md) (sin hacer). Implementada: [019](historia-019-conectividad-por-sectores.md)
- Desbloquea: la 018 (el corte tiene que partir zonas) y la 010d

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
