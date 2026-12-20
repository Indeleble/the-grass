# Historia 052b: La red publicada ofrece las piezas por trozo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Base (publicación de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (partida de la 052 por r494)

## Contexto
Segunda parte de la [052](historia-052-la-red-publicada-lleva-las-piezas.md) (origen, especificación y ADR: ahí; ADR-0016 D8, ADR-0010). Publica lo que guarda la [052a](historia-052a-la-red-guarda-sus-piezas.md).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H052-4 (texto íntegro en la 052): `PublishedRoadNetwork` expone las piezas de un trozo en forma canónica (una pieza que cruza el borde sale entera en los dos trozos, con el mismo identificador) y sus aristas del borde, con los mismos resultados que pedirlas a la red del estado en ese paso; sin cambios en la red se reutiliza la misma referencia (como CA-H013a-4). Tests: pieza a caballo de dos trozos, comparación con la red del estado, misma referencia sin cambios, nueva tras una edición.
- [ ] CA-H052b-1: el hash del estado y el punto del día 1 12:00 (`f0111ffd7b28c296`) no cambian al publicar (la publicación no entra en el hash). Test existente más aserción de hash en el test de publicación.

## Archivos
Producción: 3, recontados contra `main` (r494).
- src/Simulation/Publication/PublishedRoadPieces.cs (nuevo: tipo publicado e índice por trozo)
- src/Simulation/Publication/PublishedRoadNetwork.cs (las expone por trozo)
- src/Simulation/Roads/RoadNetworkPublisher.cs (las copia en la publicación)

## Fuera de alcance
Todo lo de la 052a; el campo de distancias (023c).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final**.

## Dependencias
- Depende de: **052a integrada** (no se construye sobre una rama sin integrar).
- Desbloquea: render 023c y la 046 con caminos construidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
