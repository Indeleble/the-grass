# Historia 023: Pintar en el valle los caminos construidos y en obra

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida en 023a a 023c (2026-12-16); no se ejecuta, este archivo queda como índice
> **Capa**: Presentación
> **Tipo**: Visual
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Origen**: D116. Es el final del camino ★ de herramientas-de-trazado: «ve construirse».
**Especificación**: [caminos](../../../docs/10-sistemas/logistica/caminos/especificacion.md) (aprobada), requisitos visuales
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) (aprobado), D2, D3 y D7
**Versión del ADR**: ADR-0017 2026-12-07, con la nota posterior a D2 del 2026-12-16

## Partes

| Parte | Criterios de la ficha original | Archivos de producción | Estado | Depende de |
|---|---|---|---|---|
| [023a](historia-023a-puerto-y-tope-de-teselas-de-camino.md) Puerto, tope por fotograma y datos | CA-H023-4, CA-H023-5 (los datos) | 5 | Bloqueada | 022 |
| [023b](historia-023b-sombreador-de-caminos.md) Adaptador y sombreador | CA-H023-1, 2, 3 y 5 (su uso), con teselas de prueba | 5 | Bloqueada | 023a, 027, 028b-2 |
| [023c](historia-023c-caminos-de-la-partida-en-el-valle.md) Caminos de la partida en el valle | CA-H023-6 | 3 | Bloqueada | 023b, 019b-3, 029 |

Orden: 023a → 023b → 023c.

## Por qué así
- Contra el código de `main` son unos 8 archivos de producción: la ficha anterior no contaba la bomba con tope ni el binding de los datos.
- Puerto primero: la 023a se prueba sin Godot y con dobles, y no espera a la escena.
- La 027 sustituye el sombreador del material del terreno y la 023 también lo cambia: la 023b parte del de la 027 (y de lo que deje la 028b) y no crea un sombreador paralelo.

## Fuera de la partición
Pasarelas (aplazadas), muros y acequias (mallas); barro, desgaste y uso; el plano sin confirmar.
