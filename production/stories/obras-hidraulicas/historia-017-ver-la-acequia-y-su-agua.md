# Historia 017: Ver la acequia construida y el agua que lleva, sin dientes de sierra

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Partida (2026-12-29) en 017a a 017j; no se ejecuta
> **Capa**: Presentación
> **Tipo**: Visual
> **Última actualización**: 2026-12-29 (r1116: partida con el veredicto del prototipo)

## Origen y decisión
El usuario pidió el 2026-12-23 que los canales de 0,5 y 1 m se vean lisos en curva, sobre un terreno de casillas de 2 m que no baja. El 2026-12-29 eligió la **opción E** del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md): el terreno la talla por píxel, como las zanjas de 2 m.

**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros». **Pruebas**: CA-27 (sin el montón de tierra) y CA-41. **ADR**: ADR-0017 D5 y D7; ADR-0020 D2 «Vista»; ADR-0001 D13.

## Piezas
| Id | Historia | Archivos | Depende de |
|---|---|---|---|
| 017a | [Hueco en la GPU, con medida antes](historia-017a-hueco-de-gpu-para-la-acequia.md) | 4 | — |
| 017b | [Datos de aspecto](historia-017b-datos-de-aspecto-de-la-acequia.md) | 4 | nota a ADR-0017 D5 |
| 017c | [Campo de la acequia, cada 0,25 m](historia-017c-campo-de-la-acequia.md) | 5 | 013, 017b |
| 017d | [Teselas en la tarjeta](historia-017d-teselas-de-la-acequia-en-la-tarjeta.md) | 4 | 017b, 017c |
| 017e | [El terreno la talla](historia-017e-el-terreno-talla-la-acequia.md) | 4 | 017a, 017d |
| 017f | [Se ve en el valle](historia-017f-la-acequia-se-ve-en-el-valle.md) | 3 | 013, 016, 017e |
| 017g | [Malla de la cinta de agua](historia-017g-malla-de-la-cinta-de-agua.md) | 2 | 013, 017c |
| 017h | [El agua dentro de la acequia](historia-017h-la-cinta-de-agua-dibujada.md) | 5 | 012b, 017d, 017e, 017g |
| 017i | [El agua en el valle](historia-017i-el-agua-de-la-acequia-en-el-valle.md) | 2 | 012, 012a, 016, 017f, 017h |
| 017j | [De lejos, sin rayas](historia-017j-la-acequia-de-lejos.md) | 3 | 017i |

La 017a no espera a nada. Archivos contados contra el código de `5ab0ee280`.

## Nota que necesita ADR-0017 (propuesta; pide el sí del usuario)
D5 dice hoy que la acequia es una malla aparte, y la nota del 2026-12-28 lo mantiene (punto 5) y deja a la lámina como única que dibuja agua (punto 3). La opción E cambia las dos cosas. Texto propuesto, que solo escribe la principal en modo admin:

> **2026-12-29 (admin, con permiso del usuario; opción E de `prototypes/aspecto-acequia/INFORME.md`).** (1) **D5 cambia:** la acequia de 0,5 y 1 m no es una malla aparte; el sombreador del terreno la talla por píxel con la técnica de la nota del 2026-12-28, cuyo punto 5 queda sin efecto. (2) Tiene un campo propio por teselas, sacado del trazo y las soleras publicados: distancia al pie del talud y cota del fondo, cada 0,25 m. (3) El terreno no baja en sus celdas: se sube tal cual, sin rellenar nada. (4) Su agua la dibuja una cinta a lo largo del trazo, con el nivel de las celdas de la cadena y recortada por la misma forma; la lámina sigue dibujando el resto, también lo que rebosa. (5) Condición: terreno ≤ 2 ms de GPU en el valle real. Si no cabe, la reserva es pintarla sin relieve (opción A).

## Cambios que piden a otras historias
- **013**: publicar también, en orden, las caras de la cadena con la cota de su solera. Hoy solo exige trazo y ancho, y sin la solera no se puede tallar el fondo.
- **012b**: en una celda con zanja, profundidad = η − cota del terreno, no η − fondo (motivo en la 017h).

## Preguntas abiertas
- `[PREGUNTA]` ¿Se aprueba la nota a ADR-0017 D5? Sin ella solo se puede hacer la 017a.
- `[PREGUNTA: aplicada la recomendada: se corrigen]` ¿Molestan las rayas a partir de unos 60 m? (017j)
- `[PREGUNTA: aplicada la recomendada: sí]` ¿Talud casi vertical y 0,3 m de hondo? (017b)
- `[PREGUNTA: aplicada la recomendada: se abre la boca]` ¿Cómo se ve donde la acequia es más honda que 0,3 m? (017c)
