<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Nada de esto entra en src/. Ficha escrita antes de construir (sesión r685, 2026-12-23); construido en r1108, 2026-12-29. -->
# Prototipo: aspecto de la acequia en curva sobre la rejilla de 2 m

> **Ruta**: Godot C# (plantilla de `prototypes/base/`, con `nuevo-spike.ps1 -Slug aspecto-acequia -Partes godot`) · **Tope**: un día · **Estado**: construido, sin jugar ([INFORME.md](INFORME.md)) · **Veredicto**: PENDIENTE
> **Épica**: `production/epics/obras-hidraulicas.md` · **Historias que dependen de él**: OH 017 (render de la acequia); orienta la 013 (qué publica la simulación del trazo)
> **Pide**: el usuario, 2026-12-23 («sin dientes de sierra», `production/informes/decisiones-2026-12-23-zanja.md`, decisión 6)

## Pregunta de diseño
¿Cómo se ve una acequia de 0,5 m y de 1 m que sigue una curva libre, sobre un terreno de casillas de 2 m que **no baja** (la acequia es más estrecha que la celda: obras hidráulicas, regla 2; ADR-0001 D7), para que el jugador lea un surco liso con su agua dentro, sin escalones ni dientes de sierra, aunque el agua se mueva de celda en celda?

Es una pregunta de **lectura** (¿se entiende y gusta?), no de rendimiento: el coste se anota como dato, pero no decide (si decidiera, sería un `/spike`).

## Hipótesis (falsable)
Si la zanja visible es una pieza dibujada a lo largo del trazo (no las celdas) y el agua de dentro toma su nivel de las celdas de la cadena pero se dibuja siguiendo la curva, el usuario ve, a 10, 40 y 150 m de cámara, un surco continuo y el agua dentro, y no distingue la rejilla de 2 m en ningún borde. Lo sabremos si, en las capturas de los casos de abajo, el usuario no marca ningún escalón en los bordes de la zanja ni en la lámina, y el agua no se sale de la zanja visible en ninguna celda.

## Supuesto más arriesgado (se prueba primero)
**El agua.** La zanja se puede dibujar lisa con cualquier técnica; lo difícil es que el agua, que vive en celdas de 2 m (cada celda de la cadena tiene un nivel `η` propio: fondo de zanja + volumen / superficie de zanja, ADR-0020 D1), no se vea como cuadrados ni como peldaños a lo largo de la curva, y que no asome sobre el terreno fuera de la zanja. Se prueba con niveles inventados por celda (una cadena con un escalón de 1 a 3 cm entre celdas, como el que da la pendiente 0,003 con caras de 1,4–2 m) antes de mirar la zanja.

## Lo que el terreno no hace (hechos de partida)
- Las cotas de las celdas no cambian: la acequia está por debajo de la superficie de su celda, en una franja de 0,5 o 1 m de las 2 m de la celda.
- La lámina de siempre (`src/Game/Water/water_surface.gdshader`) pinta por celda con interpolación entre centros; una celda con agua solo en la zanja tiene el nivel por debajo del terreno, así que hoy quedaría tapada por él (bien) o, si se abre un hueco, se vería un plano de 2 × 2 m (mal).
- Los caminos ya se dibujan con un **campo de distancia** al trazo en el sombreador del terreno (`src/Game/Terrain/RoadTileTextures.cs`, render 023b): distancia en metros y tipo por muestra, por trozo de vista. Es la pieza que se puede reutilizar para saber «estoy dentro de la acequia».

## Opciones a comparar
| Opción | Zanja | Agua | Lo que puede fallar |
|---|---|---|---|
| **A. Pintada** | El sombreador del terreno oscurece la franja con el campo de distancia (tipo «acequia») y le da normales de talud; sin geometría nueva | Brillo y color de agua en el fondo de la franja cuando la celda tiene lámina | Se lee plana con la cámara baja; el agua no tiene nivel propio |
| **B1. Hueco + lámina de siempre** | Malla de la zanja (taludes y fondo) a lo largo del trazo, muestreada cada ~0,25 m sobre la altura del terreno; el terreno descarta sus píxeles dentro de la franja con el mismo campo de distancia | La lámina de siempre se ve por el hueco | Que la interpolación de la lámina entre celdas deje peldaños o planos de 2 m visibles por el hueco |
| **B2. Hueco + cinta de agua** | Como B1 | Una cinta propia dentro de la zanja, con el nivel de cada celda de la cadena interpolado a lo largo del trazo (por la posición de cada cara en el trazo) | Más piezas; que la cinta y la lámina de siempre se pisen en el arranque (río) y en el final |
| **C. Bordos sin hueco** | Cinta un poco hundida, con dos caballones de tierra a los lados, dibujada sobre el terreno sin recortarlo | Cinta de agua como B2 | Que flote o que los caballones choquen con el montón de tierra de la regla 4 |
| D. Terreno más fino en la franja | Bajar vértices del terreno en los trozos con acequia | Lámina de siempre | Terrain3D tiene la separación de vértices fija: casi seguro descartada; se prueba solo si las demás fallan |

Recomendada para empezar: **B2**, con B1 como primera variante (si la lámina de siempre ya sale lisa, sobra la cinta). `[PREGUNTA: aplicada la recomendada: B2/B1 primero; A como reserva barata si el usuario prefiere no abrir el terreno]`

## Casos de la escena (valores a mano)
Terreno de prueba de la base con celdas de 2 m: una ladera suave (pendiente 2 %) y una zona llana, un «río» (franja con lámina) en un borde.
1. Recta alineada con la rejilla, 40 m, ancho 0,5 y 1 m.
2. Recta a 45° y a 20°, 40 m (el peor caso de la escalera de caras).
3. Arcos de radio 2 m (el mínimo, `min_ditch_curve_radius_m`), 5 m y 20 m.
4. Trazo mixto que arranca en el río, gira y baja la ladera. El empalme (rama que nace de otra) queda fuera: no es de lo jugable mínimo (OH11, historia 014).
5. Agua: seca, a media zanja y llena hasta el borde; con un escalón de nivel de 1 a 3 cm entre celdas de la cadena.

## Criterios de captura (fijados antes de construir)
| # | Criterio | Umbral | Quién |
|---|---|---|---|
| V1 | Bordes de la zanja lisos en curva y a 45°, a 10 m, 40 m y 150 m de cámara, con la cámara alta y baja (≈ 60° y ≈ 20°) | Ningún escalón ni diente visible | Usuario |
| V2 | La lámina dentro de la zanja sigue la curva: ni cuadrados de 2 m ni peldaños por celda con escalones de 1–3 cm | Ninguno visible a 10 m, 40 m y 150 m de cámara (como V1) | Usuario |
| V3 | El agua no se ve fuera de la zanja visible (ni sobre el terreno de la celda ni en las esquinas de la escalera de caras) | 0 celdas | Automático (dos capturas desde arriba del mismo encuadre: una con solo la lámina de agua pintada en un color plano y otra con solo la malla de la zanja; se cuentan los píxeles de agua que caen fuera de la máscara de la zanja) y usuario |
| V4 | 0,5 y 1 m se distinguen a 40 m | Sí | Usuario |
| V5 | El arranque en el río se lee como continuo (la lámina del río y la de la acequia no se pisan con un corte) | Sin corte | Usuario |
| V6 | Coste por fotograma con 40 km de acequia en vista (dato, no decide) | Anotado | Automático |

**Veredicto**: PROCEED con la opción que cumpla V1–V5 (la más simple si cumplen varias); PIVOT si ninguna cumple V2 (habría que llevar a la vista otro dato del agua: p. ej., el nivel por cara); KILL no se espera (la acequia está aprobada), pero se anotaría si el usuario prefiere otro aspecto. Sin jugarlo el usuario: **NOT ASSESSED**.

## Lo que se corta
Herramienta de trazado, simulación del agua (niveles inventados), compuertas, conductos, pozos, shadufs, montón de tierra, sonido, guardado, LOD.

## Qué tiene que salir para las historias
- La opción elegida y sus piezas (malla, recorte, cinta), para partir la OH 017 en ≤ 5 archivos.
- **Qué necesita la vista de la simulación**: el trazo (siempre) y, para B2/C, el nivel por celda de la cadena en el orden del trazo, o el nivel por cara (eso cambia la OH 013 y la lámina de la OH 012).
- Valores orientativos para `data/` (pasos de muestreo, colores, ancho del talud), que irán por la especificación, nunca copiados.

## Destino
Se rellena al dar el veredicto (`.claude/rules/spikes.md`); con PENDIENTE no se exige.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| AA1 | Opción de dibujo de la zanja | `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md#requisitos-visuales-y-sonoros` | obras-hidraulicas | 017 | pendiente |
| AA2 | Dato del agua que necesita la vista (por celda de la cadena o por cara) | `docs/40-decisiones/adr-0020-canales-y-obras-hidraulicas.md` D2 «Vista» | obras-hidraulicas | 012, 013 | pendiente |
| AA3 | Valores orientativos para `data/` | especificación, «Parámetros» | obras-hidraulicas | 017 | pendiente |

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada: B2/B1 primero; A como reserva]` (Opciones).
