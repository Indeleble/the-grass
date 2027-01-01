---
tipo: diagnostico
fecha: 2027-01-01
rama: sesion/r1355-escalon-visible
commit-medido: 551f5129b
estado: borrador
---

# Diagnóstico: el escalón de la pasarela en ladera que los tests no veían (PJ-11)

## Respuesta corta
Los tests probaban otra pasarela. En ellos el extremo queda **a ras del suelo**; en el juego la herramienta lo pone **a 0,5 m** (`default_footbridge_end_height_m`, `data/game/tools/drawing.jsonc:57`). Con el extremo levantado, la regla de la 043 no se activaba. La causa está en la simulación y queda arreglada.

## Causa
`src/Simulation/Roads/AccessRamp.cs`, `HeightAtAHigherEnd`: el suelo de detrás del extremo alto seguía la línea del tablero solo si ya estaba **más alto que el extremo**. A 0,5 m nunca lo está, así que se trataba como llano: las celdas de detrás quedaban a la cota del extremo, las de delante más bajas, y la media en el extremo quedaba por debajo del tablero.

## Medida
`FootbridgeAsDrawnTests`: planes de la herramienta, comandos de `GameSession`, altura de `data/` y cota de la malla que se dibuja (`SessionHost` necesita Godot: se usa la `GameSession` que él monta). Escalón máximo en el extremo alto, 4 posiciones del nodo y 4 direcciones:

| Ladera | A ras (un nodo) | A 0,5 m, antes | A 0,5 m, después |
|---|---|---|---|
| 10 % | 0,000 m | 0,050 m | 0,05 m o menos (test) |
| 20 % | 0,000 m | 0,100 m | 0,05 m o menos (test) |
| 26 % | 0,000 m | 0,157 m | 0,076 m |

Los 0,157 m del 26 % son los «unos 15 cm» de las capturas. En 400 trozos del relieve real del valle (sonda temporal, ya retirada), de los 304 extremos altos construidos con ladera detrás pasaban de 0,05 m 81; ahora ninguno (máximo 0,041 m). No se rechazó ningún camino más.

## Lo que se descartó
- **Dibujo distinto de la simulación**: la malla usa la cota del nodo, y el terreno dibujado, las mismas cotas e interpolación que `GroundSurface`. Leído en el código y, para el tablero, medido en la malla.
- **Orden de construcción**: el escalón sale igual en los dos órdenes, con la primera obra hecha o sin empezar.
- **Obra sin ejecutar**: la obra se ejecuta; pedía cotas bajas.

## Arreglo
Detrás del extremo levantado, la tierra sube lo mismo que la ladera, hasta la línea del tablero como mucho. En llano no cambia nada.

## Lo que queda
- **26 %**: 0,076 m. El talud de la tierra cae menos que el tablero en su primera celda, y se baja para que no lo atraviese.
- **Llano detrás del extremo alto**: sigue el escalón que el usuario aceptó el 2026-12-31 (en el valle, hasta 0,078 m). Seguir ahí la línea se probó: la obra se rechaza por pendiente.
- **Segundo camino en el mismo extremo** (320 parejas por ladera): con la primera obra sin hacer no se construía ninguna y sigue igual. Con ella hecha se construyen **menos**: 145 al 10 % (antes 183) y 69 al 20 % (antes 147), por `terrain_adjustment` y `ramp_too_steep` de la plataforma (`RoadPlanJunctions.cs`). Es lo que resuelve caminos 042d.
- Falta la captura nueva en el juego.
