# Historia 088d4: El muro levantado se ve

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Bloqueada (tras la 088d3; falta partirla y contar archivos)
> **Capa**: Funcionalidad y Presentación · **Tipo**: Visual · **Estimación**: M
> **Última actualización**: 2026-12-25 (r776: hueco encontrado al recontar la 088d)

## Problema
Un muro terminado es una elevación de obstáculo (`ApplySegmentHandler.cs:208-211`) y la vista solo recibe la superficie (`TerrainPublisher.cs:82`). Ninguna publicación lleva los muros: tras confirmar, la presa **desaparece de la pantalla** aunque el agua se quede detrás. Sin esto no se cumple la meta del MVP («levanto un muro y se embalsa»).

## Decisión
Resuelta (usuario, 2026-12-25: «Si a lo del muro»): el muro construido se dibuja igual que el alzado previo, pero sólido. Es decir: la simulación publica las secciones de los muros (celda, base, coronación) y la vista las dibuja con la misma malla del alzado de la [088d3](historia-088d3-muro-libre-en-el-valle.md), siguiendo la línea. Alternativa: publicar la altura efectiva en la capa del relieve; es un cambio pequeño, pero el muro saldría como un lomo de celdas y las vistas previas lo leerían como suelo.

## Criterios (borrador)
- [ ] Tras terminar el muro se ve donde está, de su coronación al suelo, y sigue viéndose al cambiar de herramienta.
- [ ] Al demolerlo desaparece.
- [ ] Captura revisada por el usuario.

## Archivos
Sin contar hasta decidir. Con la opción recomendada salen **más de 5** (publicador, su registro en la raíz, réplica, `ValleyTerrainFeed`, malla y composición): se parte en publicación y dibujo. El registro en la raíz toca `GameSession.cs`, reclamado hoy por `r323-montaje-019c-1a`.

## Dependencias
Depende de la 088d3 (la malla).
