# Historia 052b: La red publicada ofrece las piezas por trozo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (criterios revisados por r507, 2026-12-20; espera a la 052a integrada)
> **Capa**: Base (publicación de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (partida de la 052 por r494; criterios concretados por r507)

## Contexto
Segunda parte de la [052](historia-052-la-red-publicada-lleva-las-piezas.md) (origen, especificación y ADR: ahí; ADR-0016 D8, ADR-0010). Publica lo que guarda la [052a](historia-052a-la-red-guarda-sus-piezas.md), que ya da las piezas por trozo (CA-H052a-7). Aquí solo se copian y se exponen.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Trozo de 64 m; camino de 1,5 m.
- [ ] CA-H052-4 (texto íntegro en la 052): `PublishedRoadNetwork` expone las piezas de un trozo en forma canónica y sus aristas del borde, con los mismos resultados que la red del estado (CA-H052a-7) en ese paso. Tests:
  - (a) Un tramo (60;10)→(70;10), que cruza el borde x = 64: sale entero en los trozos 0 y 1, con el mismo `(Kind, Id, Index)` y el mismo contorno en `Mm2`. Aserción que falla hoy: `PublishedRoadNetwork` no tiene piezas (`PublishedRoadNetwork.cs:61-128`).
  - (b) Con la T de CA-H052a-7, para cada trozo del mapa de prueba, piezas y borde publicados = los que da la red del estado. «Igual» se entiende como en CA-H052-2: claves, contornos y borde en `Mm2`.
  - (c) Tras una edición, la referencia publicada es nueva y sus piezas son las de después.
- [ ] CA-H052-4, parte «misma referencia sin cambios» (no regresión: el publicador ya reutiliza la referencia mientras no cambie `Revision`, `RoadNetworkPublisher.cs:42-49`; lo prueba la 013a, CA-H013a-4): sin cambios en la red, `Assert.Same` sobre dos publicaciones seguidas, ahora también con piezas.
- [ ] CA-H052b-1 (no regresión: la publicación no entra en el hash): el hash del estado y el punto del día 1 12:00 no cambian al publicar (`b8dd4e089ab7259d` el 2026-12-20; el `f0111ffd7b28c296` que citaba esta ficha es el de la línea base de 30 días, superado). Se añade una aserción de hash al test de publicación.

## Archivos
Producción: 3, recontados contra `main` (r494 y r507).
- src/Simulation/Publication/PublishedRoadPieces.cs (nuevo: tipo publicado e índice por trozo, inmutable)
- src/Simulation/Publication/PublishedRoadNetwork.cs (las expone por trozo; su constructor `internal`, `:74-86`, recibe las piezas)
- src/Simulation/Roads/RoadNetworkPublisher.cs (las copia en `Build`, `:52-61`)
- Ojo: los tests de `Presentation` (`CaptureBuilderTests.cs:46`, `RoadPlanControllerTests.cs:52`, `RoadToolFeedTests.cs:48`) publican una red creada sin reglas, que no tiene piezas (052a, «Constructor sin reglas»). `[PREGUNTA: aplicada la recomendada: si la red no tiene piezas, el publicador publica piezas vacías en vez de lanzar; un test lo fija]`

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
