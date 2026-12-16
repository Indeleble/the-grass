# Historia 029a: Pasarela: nodos de tablero en la rejilla de rutas

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-029a-nodos-de-tablero
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024c, puntos 1 y 2. Hoy `CanStepBetweenGroundAndDeck` solo se llama desde tests y `IRouteSurface.WalkedHeightTenthMm` documenta «el tablero si lo hay», pero `StepPassability` lo usa como suelo bajo el tablero.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 8 y 9 (pasarela suelta, bajo el tablero)
**Pruebas**: `pruebas.md` (en borrador), CA-39e, CA-60, CA-60b, CA-62, CA-62b
**Requisitos**: TR-cam-005
**ADR**: [ADR-0014 — Rutas](../../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) (aprobado), D2, D3, D4 y criterio de validación 9; ADR-0004 (aprobado)
**Resumen del ADR**: cada celda del tablero es un nodo en una capa dispersa, con identificador `número de celdas + índice de nodo de tablero` (tableros por id de tramo, celdas en orden de avance). Solo conecta con los nodos contiguos de su tramo y, en sus dos extremos, con el suelo.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; desempate por identificador de nodo; listas de cambios en orden estable.
- Prohibido: hashear o guardar la capa (es derivada).
- Límite: memoria y coste proporcionales a las celdas de tablero, no al mapa.

## Criterios de aceptación
- [ ] Contrato: la cota que `IRouteSurface` da de una celda es la del **suelo** (el camino o el terreno bajo el tablero), nunca la del tablero; el nombre y el comentario lo dicen. Test de regresión: con un tablero a 6 m sobre una celda, la celda se recorre y la pendiente con sus vecinas es la del suelo.
- [ ] Identificadores: con dos pasarelas terminadas, sus nodos son `celdas + 0…n−1`, en orden de id de tramo y, dentro de cada una, de avance; el resultado no depende del orden en que la fuente entrega los tableros.
- [ ] CA-60 y CA-60b sobre la rejilla: `RouteGrid.CanStep` entre el suelo vecino y el nodo de un extremo es verdadero a 1,00 m y falso a 1,50 m (celda de 2 m, 30°), verdadero con un acceso terminado, y simétrico.
- [ ] CA-39e y CA-62b sobre la rejilla: no hay paso entre un nodo intermedio y ninguna celda de suelo, ni entre ningún nodo de tablero y el suelo de su propia celda. Test de propiedad con pasarelas generadas con semilla fija (ADR-0014, criterio 9).
- [ ] Dos pasarelas que se cruzan a distinta cota: no hay paso de los nodos de una a los de la otra.
- [ ] CA-62 se mantiene: la celda de suelo bajo el tablero con 2,00 m libres sigue siendo nodo de suelo; con 1,75 m es pared y el tablero sobre ella se sigue recorriendo.
- [ ] El coste de un paso que llega a un nodo de tablero usa el factor de superficie de pasarela (`SurfaceSlowness`, `isFootbridge`) y la pendiente del tablero, no los del suelo de debajo.
- [ ] Reconstruido = incremental: terminar una pasarela y quitarla por `Update` deja los mismos nodos y pasos que construir la rejilla de nuevo, y los nodos y pasos que cambian salen en las tres listas de ADR-0014 D3.

## Notas de implementación
- El cambio de contrato es un refactor: va en su propio commit, con su test de regresión antes, y antes de la capa.
- Los tableros terminados llegan por un puerto (doble en los tests); su fuente real es la 029e.
- Qué hace de «extremo» en un tablero más ancho que una celda se fija aquí con un test y se anota en las evidencias.
- Quitar una pasarela de id menor renumera los nodos de las posteriores: esos nodos cuentan como cambiados.

## Fuera de alcance
- Zonas y `Passability` (029b). Fuente real de tableros y de la rejilla (029e). El estado Cortado (018). El colono que cruza y el bit `OnDeck` (rutas y transporte: CA-39a, 39c, 39d).

## Archivos
- src/Simulation/Roads/IRouteSurface.cs
- src/Simulation/Roads/StepPassability.cs
- src/Simulation/Roads/RouteGrid.cs
- src/Simulation/Roads/RouteGridChanges.cs
- src/Simulation/Roads/DeckLayer.cs (nuevo)
- tests/Simulation.Tests/Roads/DeckLayerTests.cs (nuevo; y los dobles de `IRouteSurface` de los tests existentes, si cambia el nombre)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: [016](historia-016-rejilla-de-rutas.md), [024c](historia-024c-pasarela-paso-de-colonos.md)
- Desbloquea: 029b, 029e y la 018 (que toca `RouteGrid.cs`: no en paralelo con esta)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
