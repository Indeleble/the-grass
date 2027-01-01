# Historia 052b: La red publicada ofrece las piezas por trozo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (criterios revisados por r507, 2026-12-20; espera a la 052a integrada)
> **Capa**: Base (publicación de la simulación)
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (criterio de coste y hash al día, por la previa de la 052a; antes, 2026-12-20: partida de la 052 por r494; criterios concretados por r507)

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
- [ ] CA-H052b-1 (no regresión: la publicación no entra en el hash): el hash del estado y el punto del día 1 12:00 no cambian al publicar (`1622e6deff71784a` a 2026-12-27; si `main` lo ha renovado, el de `.claude/rules/sesiones.md`). Se añade una aserción de hash al test de publicación.
- [ ] CA-H052b-2 (coste; previa r1007 de la 052a, hallazgo 3): se mide en Release lo que tarda `RoadNetworkPublisher` en publicar, con una malla de calles de 12 m de unos 200 y unos 800 tramos, y se anota en Evidencias (mediana y máximo) en tres pasos: (a) sin cambios en la red; (b) el de una edición (añadir un tramo) y el de un cambio de estado que se dibuja igual; (c) el primero tras cargar. El presupuesto es el del manifiesto, publicación por paso ≤ 0,3 ms p99.
  - (a) tiene que caber: la referencia se reutiliza y no se leen las piezas (test: `PieceCalculations` no sube).
  - De partida (052a): una edición cuesta 7-8 ms de mediana y la primera lectura con unos 800 tramos, unos 170-290 ms. (b) y (c) no caben si se hacen enteros en el paso.
  - Además, `PiecesInChunk` monta la partición en cada llamada: la publicación no lo hace para todos los trozos en cada edición, sino solo para los que han cambiado.
  - `[PREGUNTA: aplicada la recomendada: si (b) o (c) no caben, la 052b no se da por Implementada con el exceso sin destino: se anotan las cifras y la principal lleva al usuario la elección entre aceptar un pico solo en el paso de una edición y al cargar, o una historia que reparta o adelante el cálculo (al cargar, antes del primer paso)]`

- [ ] CA-H052b-3 (obras 059): la vista previa de acequias usa las piezas publicadas y deja de calcularlas. Test antes. Suma archivos de `Preview`: recontar antes de empezar.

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
