<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Nada de esto entra en src/. Base de spikes v1.1 (ver BASE-VERSION.txt). -->
# Prototipo: guías de alineación del trazado

**Pregunta de diseño.** ¿Las guías de alineación (paralela a un camino a una distancia, perpendicular a un tramo en un punto, ángulo fijo por pasos o escrito, bloqueo de ángulo o distancia con una tecla) hacen que trazar con precisión sea rápido y se entienda, conviviendo con el trazo libre y el imán, sin ruido visual?

**Hipótesis (falsable).** Con las guías, un jugador traza en menos de 20 s un camino paralelo a otro a 6 m, uno perpendicular a un tramo y uno a 45° sin errores, y entiende qué guía está activa sin leer texto.

## Criterios de éxito (propuestos, a validar por el usuario)
Fijados antes de construir.

| # | Criterio | Umbral | Quién lo mide |
|---|---|---|---|
| C1 | Tiempo de cada reto (R1 paralelo a 6 m, R2 perpendicular a un tramo, R3 a 45°), del primer gesto a Intro | < 20 s cada uno | Usuario (cronómetro del HUD). Con la entrada simulada solo se mide el mínimo posible con los gestos, no el de una persona |
| C2 | Error de la distancia en R1 | ≤ 0,05 m | Automático |
| C3 | Error de ángulo en R1 (paralelismo), R2 (90°) y R3 (45°) | ≤ 0,5° | Automático |
| C4 | R2: el inicio cae sobre el tramo | ≤ 0,05 m | Automático |
| C5 | Sin errores: ningún clic rechazado por inválido durante el reto | 0 | Automático y usuario |
| C6 | Línea base: los mismos retos con las guías desactivadas (F8) y la misma imprecisión de ratón (±3 px) incumplen C2 o C3 | Falla en ≥ 2 de 3 retos | Automático (demuestra que las guías hacen falta) |
| C7 | Convivencia con el trazo libre: con paralela activa, todos los puntos del trazo libre quedan a 6 m ± 0,05 m | ≤ 0,05 m | Automático |
| C8 | Convivencia con el imán: perpendicular que termina en otro camino cae exactamente en el cruce; un nodo cercano gana a la guía | Exacto | Automático / capturas |
| C9 | Se entiende sin leer texto: cada guía tiene forma, color y trazo propios; con la herramienta cerrada no se ve ninguna | ≥ 4 de 5 jugadores nombran la guía activa viendo solo la captura, sin leyenda | **Usuario** (no se puede comprobar sin él) |
| C10 | Ruido visual: a lo sumo una guía activa con icono; las suprimidas se ven tenues y sin icono | Revisión del usuario | **Usuario** |

Veredicto: PROCEED si C2–C8 se cumplen y el usuario confirma C1, C9 y C10; PIVOT si fallan C1, C9 o C10 (otro esquema de teclas o de activación); KILL si el trazo con guías no es más rápido que el imán solo.

## Cómo ejecutarlo (jugable)
Ventana de 1280×720 (escala fija: 8 px por metro, el mapa son 160×90 m, vista cenital).

1. En `godot/`: `dotnet build` (Debug).
2. Una vez: `"C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path . --import`
3. Jugar: `"C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --path .`
4. Automático (inyecta ratón y teclado reales con `Input.ParseInputEvent`, imprecisión de ±3 px): `... --path . -- auto=guias out=<ruta>.txt shots=<carpeta>` y `auto=base` (línea base sin guías); `seed=<n>` cambia el ruido del ratón. Necesita ventana (las capturas).

### Teclas del prototipo
| Tecla | Acción |
|---|---|
| clic izquierdo | colocar punto (en modo libre: mantener y arrastrar) |
| Intro | terminar trazo (lo añade a los caminos y evalúa el reto) |
| Esc o clic derecho | volver: primero suelta guía y bloqueo; luego cancela el trazo |
| Ctrl+Z | quitar el último punto |
| **Z** | guía **paralela**: el tramo bajo el cursor es la referencia; la distancia sale del cursor en pasos de 1 m. Z otra vez la quita |
| **Y** | guía **perpendicular** al tramo bajo el cursor (o al tramo donde empezó el trazo). Sin punto previo, pega el primer punto al tramo |
| **Mayús** (mantener) | guía de **ángulo** por pasos de 15° desde el último punto, relativa al tramo donde empezó el trazo (o al eje X) |
| **J** | escribir el valor de la guía activa (distancia o ángulo): cifras, Intro aplica, Esc revierte |
| **K** | bloquear o soltar el valor de la guía activa (ángulo o distancia) |
| I / Alt (mantener) | alternar / suspender el imán |
| M | modo recto / libre |
| C | abrir o cerrar la herramienta (cerrada: no hay guías ni fantasma) |
| R | siguiente reto (1 paralelo a 6 m, 2 perpendicular, 3 a 45°) |
| F8 | activar o desactivar todas las guías (línea base) |
| F9 | activar o desactivar la perpendicular automática |

Las guías: **paralela** cian, rayas largas, icono de dos rayas con la distancia; **perpendicular** magenta, puntos, icono de ángulo recto; **ángulo** ámbar, raya y punto, icono de cuña con los grados; **bloqueada**: trazo continuo y candado. Imán: anillo (nodo), rombo (tramo), aspa (cruce de la guía con un tramo).

Parámetros de diseño en `alineacion.params.json` (no en el código).

## Qué no modela
Alturas (reglas 1 a 4 de `logistica/caminos`), solo trazado recto en planta (sin curva de tres puntos), sin plano ni confirmación en cola, sin cámara 3D. El radio mínimo de curva se comprueba en cada esquina del trazo recto; la separación mínima de nodos y el solape de bandas, también.

Resultados, capturas y veredicto: ver `INFORME.md`.
