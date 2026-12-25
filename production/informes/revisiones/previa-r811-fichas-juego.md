# Revisión previa: r811-fichas-juego (`main...sesion/r811-fichas-juego`, `896a0c98`)

> **Fecha**: 2026-12-25 · **Sesión**: r812 (solo lectura, sin `dotnet`, Godot ni subagentes) · **Pasada**: 2.ª (arreglos y fichas 118 a 120)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

Los 7 hallazgos de la 1.ª pasada están cerrados. Los tres de ahora son criterios que faltan o son ambiguos; se arreglan solo en las fichas.

## Filtro sin modelo
- Sin cambios en `src/`: `comprobar-premisas` no aplica. `comprobar-historia -Rama`: 7 historias, sin problemas. `git merge-tree` con `main`: sin conflictos.
- `comprobar-deuda`: EXACTAS TD-495, 497, 502, 508 y 533, citadas en las fichas con destino.

## 1.ª pasada
- **M1** cerrado: la 114 solo admite A sin empezar (CA-H114-5) y usa encargos reales; el resto es la 118, tras la 014b-4. `CancelWorkOrderHandler` no pasa por Cerrando sin empezar, como pide CA-H114-2.
- **M2** cerrado: 119 y CA-H115-8. La publicación conserva los tramos `Split` (`RoadNetworkPublisher.Build`), así que la consulta puede leerlos.
- **m1** (120 y citas en la 114), **m2** (10 pasos), **m3** (citas), **m4** (023c) y **m5** (una sola captura): cerrados.

## Hallazgos

**M1 (medio, 114): ningún criterio comprueba la cota del cruce.**
- Las notas dan a las partes de A los niveles del encargo viejo (`TryGetFootprint.TargetLevels`), que no conocen la plataforma del nudo nuevo. B sí la pide (`RoadPlanChecks.PiecesOf`), y su cota sale de interpolar entre los extremos de A (`SectionContext.HeightAt`).
- Escenario: A sigue el terreno en una ladera y en el cruce su cota no coincide con esa interpolación. Las partes de A y los tramos de B quedan con dos niveles para las mismas celdas del nodo; según cuál mande, queda un escalón o B no allana. CA-H114-1 a 8 pasan igual (CA-H114-3 solo mira `Built`).
- **Arreglo**: un criterio que, con A y B terminados, compare la cota de las celdas de la plataforma con la del nudo (la misma que daría el plano de A y B sobre A ya aplicado), y la regla de las notas que la cumpla (las partes de A toman la plataforma). Si eso pide un sexto archivo, partir.

**m1 (menor, 119): «la parte viva que contiene el punto (la más cercana)» no dice qué pasa si esa parte ya no está.**
- Escenario: S se parte y después se cancela la parte donde B ancló. Buscando «la viva más cercana», B se engancharía a otra parte, lejos de su punto. CA-H119-4 solo cubre S cancelado entero.
- **Arreglo**: fijar que si ninguna parte viva contiene el punto es `ResultChanged`, y añadirlo a CA-H119-4.

**m2 (menor, 120): CA-H120-4 admite dos resultados** («pide el suyo o se rechaza la cancelación») cuando la `[PREGUNTA]` ya aplica «pide el suyo». **Arreglo**: dejar solo ese en el criterio.

## Comprobado sin hallazgos
- **J2 contra el código**: huella (`BuildRoadHandler.Validate`), D78 (`CutsOfUnfinishedRoads`) y ancla (`AnchorsStand`) son como dicen las fichas. 114 + 115 cubren F3; 119, el caso con imán.
- **F3 y ancho**: la herramienta traza al ancho mínimo (1,5 m) y el radio del nodo es 2 m: las franjas se cruzan dentro del nodo. Los taludes largos se rechazan según CA-H114-6, como pide caminos (regla 6). CA-H115-7 lo comprueba en el juego.
- **Archivos**: 114, 5; 115, 5 (previsión); 116, 2; 117, 2; 118, 2 (previsión); 119, 2; 120, por contar (Bloqueada).
- **Dependencias**: 118 → 114 y 014b-4, que entrega la sustitución en `IRoadWorkOrders` (CA-88a); 120 → 114; 115 → 114, 119 y 023c. Sin ciclos.

## Para la principal
- El reclamo de `r691-079b` sobre `RoadPlanEvaluator.cs` se puede ceder a la 114.
- Al integrar: filas 114 a 120 en la épica, J2 y J5 en `hallazgos-abiertos.md`, TD-508 a «Lista (historia 120)» en `deuda-tecnica.md` y `epics/caminos.md`, que dice que levantar la D78 no tiene historia.
