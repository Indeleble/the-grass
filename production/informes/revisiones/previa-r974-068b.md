# Revisión previa: `sesion/r974-068b` (historias 068b, 068b-2 y 068d)

Revisores: r979 (diff entero, punta `b41879dc0`), r982 y r985 (repasos), r991 (este, hasta `1ca8d3d92`). Todos solo lectura y sin compilar: build, baterías y hash son los que declaran las fichas.

Veredicto: APROBADA
Repaso corto de la principal (vía corta, 2026-12-27): leídos `43d378f9c` (solo tests) y `014d21009` (fichas); E1 queda cerrado porque las U con más de un ancho entre lados se construyen.
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos de la 068d (r991, 2026-12-27)
`a593ebf21..1ca8d3d92`, 5 archivos de producción (6 con toda la 068d). Los números salen de rehacer en Python los criterios de giro y de solape; no es el evaluador.

- **D1, cerrado.** `GoOn` admite dos arcos, y `HeadingsAt` toma el rumbo del más largo. Test con el plano del informe, al derecho y al revés, y con la esquina de verdad de 10° y 45° entre arcos.
- **D2, cerrado.** `HidesACorner` compara lo de antes con lo de después de la recta. Test en uno, dos y tres tramos, y con la recta ya construida. Una esquina de 90° repartida en dos rectas seguidas de 2 mm (calculado) también se detecta.
- **D3, cerrado.** Dos rectas alineadas son nodo de curva. Clics de 0° a 2,96° a menos de 15 cm del final de un arco (calculado, 45.000): no veo ningún rechazo que no estuviera ya antes.
- **Deuda del `overlap` a menos de 2 m, cerrada** en lo que cubre el barrido: 0,5 a 2,5 m con cualquier rumbo, y vuelven los casos (4, 140) y (5, 120). Falta la clase de E1.
- **Segunda causa (`StrokeNodes`), correcta.** Un quiebro sin arco junto a un arco bajo el mínimo no es nodo. La regla da lo mismo al derecho y al revés, va en enteros, y una esquina junto a un arco de radio completo sigue siendo nodo (con test).
- **TDD y determinismo, correctos.** `c0348dcf9` y `aceaa9429` (tests) van antes que `687b89563`; el refactor `5e08169f6` va aparte. `comprobar-deuda.ps1`: EXACTAS solo TD-171 y TD-497, ya con destino.

### Hallazgo abierto
- **E1. Medio hasta que lo aclare un test. El barrido se salta trazos en U que el jugador sí puede dibujar, y la ficha dice que se pisan** (`JointsWithinTheRoundingTests.cs`, `FoldsBack`; ficha 068d, «Fuera del barrido»; ficha 068b, última línea de «Límites conocidos»).
  - **Qué pasa**: `FoldsBack` descarta dos giros hacia el mismo lado que suman más de 150° (ambos de 15° o más), porque «el camino se cruza o queda a menos de su ancho». Eso es cierto casi siempre por encima de 180°, no entre 150° y 180°.
  - **Medido**: con 2 a 2,5 m entre clics y camino de 1,5 m, el 88 % de los que suman de 150° a 180° deja los lados a más de un ancho. En 5.269 de ellos, el criterio de `AxisSelfOverlap` no ve ningún solape.
  - **Escenario** (mm): `(80000,100000) → (100000,100000) → (100000,102000) → (80000,102000)`. Es una U cuadrada con clics a 2 m y medio metro libre entre caminos. En los tests que he leído, 90° y 90° solo se prueba con 4 m (`SameWay`) o con 1 y 100 mm, y ahí solo el radio.
  - **No sé si hoy se rechaza.** Si se construye, sobra filtro y el texto es falso: menor. Si da `overlap` o `min_ring`, es un rechazo falso que la herramienta alcanza: medio.
  - **Arreglo**: test con esa U, al derecho y al revés, y `FoldsBack` descartando solo lo que de verdad queda a menos de un ancho (medido entre los lados). Corregir las dos fichas. Si solo cambian tests y textos, vale la vía corta.

### Apuntado, no bloquea
- **Un arco de unos 4 cm deja pasar una esquina de hasta 16°** (menor). `HidesACorner` solo mira rectas. Llega en una orden escrita a mano o, muy raro, si se borra un tramo justo en el nodo entre los dos arcos de un quiebro suave y uno cerrado y se sigue desde ahí. Queda un quiebro visible. Quitar sin más la condición de «recta» volvería a rechazar D1. **Destino**: 068c (`Borrador`), que ya lleva los arcos sin tangencia y va antes de la 051; hay que añadirle este caso.
- **Dos arcos sin tangencia dentro de un mismo tramo** siguen sin mirarse. Solo a mano, y ya estaba. **Destino**: 068c, CA-H068c-1.
- **Tamaño**: `StraightStroke.cs` tiene 410 líneas y `StrokeNodes.cs` 315. Partirlos aquí pasaría de 6 archivos. **Destino propuesto**: historia de refactor aparte; no he encontrado ninguna.

## Repaso de la 068d (r985, 2026-12-27), resumen
`ec7a4230b..23b035333`; texto completo en `06ef299a4`. Encontró D1 (medio, `overlap` falso entre dos arcos), D2 (menor, esquina escondida en una recta de hasta 3 mm), D3 (menor, clic alineado a milímetros de un arco) y pidió cerrar la deuda de los clics a menos de 2 m. Comprobó que un solape real se sigue rechazando.

## Repaso de los arreglos de la 068b (r982, 2026-12-27), resumen
`b41879dc0..dc3492353`; texto completo en `02b13f4e0`. Hallazgos 1, 2 y 4 de r979 cerrados, con test antes del arreglo; el 3 quedó como deuda.

## Revisión original (r979), resumen
Texto completo en `2d553f03c`.
1. **Serio, cerrado.** Un anillo con los dos primeros quiebros juntos salía No construible (`PlanRows.cs`, `TightKinks.cs`).
2. **Medio, cerrado.** Un arco suelto bajo el mínimo se aceptaba junto a una esquina entre dos tramos (`TightKinks.cs`).
3. **Menor.** El límite de los clics muy juntos no tenía destino: lo cierra la 068d, salvo E1.
4. **Menor, cerrado.** Textos de la ficha y comentarios.

Dio por correctos el determinismo, los 10 mm de alcance mínimo de un arco, el clic alineado, la 068b-2 y que mover un nodo de una curva cerrada se siga rechazando.

## Pregunta para el usuario
Si en el tramo corto entre dos giros pones además un clic en línea recta, el juego ya no cierra las curvas y dice que el camino no se puede construir; sin ese clic, sí se construye. ¿Lo dejamos así (recomendado: ese clic es un punto que has fijado tú) o prefieres que el juego lo ignore y haga las curvas igual?

## Para la principal
- Tabla de la épica: falta la fila de la 068b-2 y pasar la 068b a `Implementada` al integrar.
- Integrar la 068b y la 068b-2 juntas: con la 068b sola, la etiqueta miente.
- Añadir a la 068c el caso del arco corto.
