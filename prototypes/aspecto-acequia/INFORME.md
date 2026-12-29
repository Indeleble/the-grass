<!-- PROTOTIPO — NO PARA PRODUCCIÓN. Pregunta: ¿se lee la acequia de 0,5 y 1 m como un surco liso con su agua, sin ver la rejilla de 2 m? Fecha: 2026-12-29 -->
# Prototipo: aspecto de la acequia

2026-12-29 · Ruta Godot (base v1.1, copiada a mano) · Sesión r1108, sin ventana · Ficha y criterios: [README.md](README.md)

## Veredicto: NOT ASSESSED — construido, sin jugar
Lo que sigue es lo que la sesión ve en sus capturas, no un veredicto. Falta que el usuario mire las capturas o la escena.

## Verlo en vivo
```
dotnet build "C:\GameDev\The Grass\.claude\worktrees\r1108-aspecto-acequia\prototypes\aspecto-acequia\godot\AspectoAcequia.csproj" -m:1
& "C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --path "C:\GameDev\The Grass\.claude\worktrees\r1108-aspecto-acequia\prototypes\aspecto-acequia\godot"
```
Una vez integrada la rama, las rutas son las de `C:\GameDev\The Grass\prototypes\aspecto-acequia\godot`; la primera vez hay que importar (abrir con el editor, o `--headless --import`).

| Tecla | Hace |
|---|---|
| 1–6 | Opción: A, B, B1, C, E, E1 |
| Tab / C | Caso siguiente / cerca o a 40 m |
| N | Agua seca, media, llena |
| M | Muestra del campo: 0,5 · 0,25 · 0,125 m |
| G / H | Rejilla de 2 m / ocultar rótulo |
| WASD, botón derecho, rueda | Mover, girar, acercar |

## Opciones construidas
| | Zanja | Agua |
|---|---|---|
| A | Color y normales sobre el terreno liso | Pintada en el terreno |
| B | Hueco en el terreno y pieza propia a lo largo del trazo | Nivel interpolado a lo largo del trazo |
| B1 | Como B | Un nivel por celda de 2 m, interpolado como la lámina del juego |
| C | Dos caballones sobre el terreno, sin hueco | Sobre el suelo |
| E | **Tallada por píxel**, copia de la técnica de las zanjas del juego | Como B |
| E1 | Como E | Como B1 |

## Capturas
Cada hoja lleva el rótulo de la opción en cada foto. «Cerca» es de 8 a 16 m.

| Hojas en `capturas/` | Contenido |
|---|---|
| `1-recta`, `2-diagonal45`, `3-diagonal20`, `4-union`, `5-curvas`, `6-rio` (`-cerca`, `-40m`) | Las seis opciones; 0,5 y 1 m, agua a media zanja |
| `7-camara-baja-B-E` | 20° de picado, a 10 y 40 m |
| `8-150m` | A, B, C y E a 150 m |
| `9-muestra-E` | E con muestra de 0,5, 0,25 y 0,125 m |
| `10-seca-y-llena-B-E` | Unión seca y llena |

## Lo que se ve (juicio de la sesión)
- **E es viable** y de cerca y a 40 m da bordes lisos en recto, a 45°, a 20°, en arcos de 2, 5 y 20 m y en uniones en T, Y y cruce. 0,5 y 1 m se distinguen a 40 m.
- **E con la muestra de hoy (0,5 m) no sirve:** la de 0,5 m sale a trozos (`9-muestra-E`). Con 0,25 m sale entera; 0,125 m no añade nada visible.
- **Lejos, las líneas finas salen a rayas** en A, B y E (fondo de las fotos cercanas, a partir de unos 60 m). En E se probó a repartir el color por la parte del píxel y no bastó. C se ve continua.
- **B tiene huecos en las uniones** (se ve el cielo por el cruce): la pieza y el recorte son dos geometrías que tienen que coincidir. Se puede pulir, pero es trabajo que E no pide.
- **A** se lee plana, como anticipaba la ficha. **C** se lee bien de lejos, pero es un canal encima del suelo, con el agua más alta que el terreno: no es lo que simula la acequia.
- **Agua por celdas o por el trazo (B/B1, E/E1):** con escalones de 1,5 a 3 cm no se ve diferencia. Ojo: es el nivel de cada celda **de la cadena**, inventado; no la lámina de la celda.

## Medidas
| Criterio | Resultado |
|---|---|
| V3, agua fuera del ancho (en planta, 1600×900, cuatro encuadres) | B, B1, E, E1: 0 píxeles. C: 17 de 370 767. A no tiene lámina (`capturas/v3-agua-fuera.txt`) |
| V6, GPU | Tabla siguiente (`capturas/coste.txt`). No son 40 km: es la pantalla llena de acequias cada 4 m. Con otra sesión compilando |

| GPU, mediana a 1600×900 | Terreno liso | A | B | C | E |
|---|---|---|---|---|---|
| a 40 m | 0,74 ms | 0,74 | 1,12 | 1,20 | 1,22 |
| a 10 m | 0,79 ms | 0,79 | 1,07 | 1,17 | 1,27 |

B, C y E incluyen una lámina de 263 000 vértices; A no tiene lámina. La escena no usa Terrain3D.

## Coste de llevar E al juego
Sobre `docs/30-investigacion/zanjas-estrechas-2026-12-29.md` §2 «Dibujo»:

| Qué no sirve tal como está | Qué hizo el prototipo |
|---|---|
| Campo cada 0,5 m | 0,25 m: **4 veces más texels** (con el formato de hoy, 8 B: 1,28 MB por hectárea cubierta frente a 0,32) |
| Pie del talud fijo de 0,3 m | El campo guarda la distancia al pie del talud, así cada ancho tiene el suyo |
| Paso del rayo de hasta 1 m y 32 pasos | 0,1 m y 64 pasos, o el rayo salta la zanja |
| La forma sale de las celdas excavadas | Sale del trazo; con canal de cara el terreno no baja y no hace falta reconstruir el suelo |
| La lámina supone al menos 2 m (`water_surface.gdshader`) | Lámina propia de malla de 0,25 m. **No vale para el mapa entero: sin resolver** |

- **GPU:** +0,48 ms en el peor caso probado. El presupuesto de terreno de la investigación (≤ 2 ms, hoy 1,95) no lo admite tal cual; hay que medir en la escena real.
- **CPU:** generar el campo de 3,4 km de acequia en 128×128 m: 31 ms a 0,5 m, 122 ms a 0,25 m (un hilo, código de prototipo; en el juego sería por tesela).
- **Sin probar:** Terrain3D, relieve irregular por celda, convivencia con las zanjas talladas de 2 m, sombras a distancia, actualización por teselas.
- Usar el campo pide una nota a ADR-0017 D5, que aprueba el usuario.

## Recomendación (decide el usuario)
**E con muestra de 0,25 m y el nivel por celda de la cadena**: mismo aspecto que las zanjas de 2 m que ya están aprobadas y uniones limpias sin geometría aparte. Antes de partir la OH 017 quedan dos cosas: ver si las rayas de lejos molestan, y decidir la lámina (lo más barato parece una cinta por trazo, algo más ancha que la zanja y recortada por la profundidad; sin probar). Reserva si el coste no cabe: A.

## Preguntas para el usuario
1. `[PREGUNTA]` ¿Qué opción? E **(recomendada)** / B / C / A.
2. `[PREGUNTA]` ¿Molestan las rayas a partir de unos 60 m (`4-union-cerca`, fondo)? Si sí, hace falta otra pasada para E.
3. `[PREGUNTA]` ¿Talud casi vertical (1:2) y 0,3 m de hondo, como en las capturas? Aplicado el valor de `profundidad_acequia_m`; el talud es de prototipo.
