# Historia 052a: La red de caminos guarda las piezas de sus uniones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (primer paso de quien la coja: pasar la revisión de criterios de `qa-tester`, ver Dependencias, antes de escribir el primer test)
> **Capa**: Base (estado derivado de la simulación)
> **Tipo**: Lógica
> **Estimación**: M (Opus: núcleo de caminos)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (partida de la 052 por r494)

## Contexto
Primera parte de la [052](historia-052-la-red-publicada-lleva-las-piezas.md) (origen, especificación, prototipo y ADR: ahí; ADR-0016 D3, D4 y D8, ADR-0017 D7, ADR-0010). Aquí solo el **estado**: `RoadNetwork` mantiene sus piezas como dato derivado. Publicarlas es la [052b](historia-052b-publicar-las-piezas-por-trozo.md).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Se conserva la numeración de la 052 y su texto íntegro: CA-H052-1, CA-H052-2, CA-H052-3, CA-H052-5 y CA-H052-6 (en la ficha 052). Resumen de lo comprobable y de su test:
- [ ] CA-H052-1: `RoadNetwork` guarda las piezas derivadas (fuera del hash y del guardado) con `RoadPlanPieces.OfNetwork`, con sus identificadores definitivos; los estados finales no tienen pieza. Test por estado (aserción que falla hoy: la red no tiene piezas).
- [ ] CA-H052-2: reconstruido = incremental tras la secuencia de ediciones del criterio, y tras guardar y cargar. Test de secuencia + test de carga.
- [ ] CA-H052-3: una edición rehace solo las piezas que toca. Test con contador de piezas rehechas (el contador es parte de la implementación, interno o `internal` para el test).
- [ ] CA-H052-5: hash del estado igual con y sin piezas; punto del día 1 12:00 (`f0111ffd7b28c296`) sin cambio.
- [ ] CA-H052-6: las piezas de un camino construido coinciden, por el hash de I7, con las de la 038 para el mismo plano. Test de propiedad sobre planos de ejemplo.

## Archivos
Producción: 4, recontados contra `main` (r494).
- src/Simulation/Roads/RoadNetworkPieces.cs (nuevo: piezas derivadas, reconstrucción y actualización por edición)
- src/Simulation/Roads/RoadNetwork.cs (las mantiene al añadir, transicionar, partir y sustituir tramos; recibe `IRoadRulesReader`)
- src/Simulation/Roads/RoadNetwork.Saving.cs (carga con las reglas; `RebuildDerived` reconstruye las piezas)
- src/Simulation/Session/SessionRoads.cs (pasa las reglas a `RoadNetwork.Create`)

## Fuera de alcance
Publicarlas por trozo (052b); usarlas en el campo de distancias (023c); la cota; el fantasma (046); el remate redondo (D-1).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final**.

## Dependencias
- Depende de: 038; 013a y 013b (Hechas); **060 integrada** (ambas tocan `RoadNetwork.cs`: `Split` mantiene las piezas y el encargo). Antes de `Lista` definitiva: revisión de criterios de `qa-tester` (núcleo de caminos, regla «Revisión independiente y agentes especialistas» 2).
- Desbloquea: 052b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Derivado fuera del hash: punto del día 1 12:00; soak corto de 10 días si la partida del soak construye caminos, por el coste.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
