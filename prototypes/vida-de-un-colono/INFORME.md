# Prototipo: vida de un colono (día observable con rendimiento escalado)

PROTOTIPO — NO PARA PRODUCCIÓN. Fecha: 2026-11-30. Sesión `proto-tiempo`.
Análisis: `docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md`.

## Pregunta
¿Se puede seguir el día de un colono como un día completo y que lo que hace cuente como los días de simulación que pasan (k = `factor_calendario` = 6,0875), sin que se vea raro?

## Hipótesis falsable
Con la opción C (trabajo a ritmo k), a 1x con el día de 240 s, el usuario:
1. sigue el día del colono (sale, tala, acarrea, come y vuelve) sin perderlo;
2. no percibe como incoherente que tale un árbol cada ~1,8 s reales mientras anda a 300–500 m/s;
3. y el contador da unos 4,8 m³ por día natural (8 árboles × 0,6 m³ menos el acarreo) frente a los ~0,8 de la opción A.

Se refuta si el usuario dice que la tala a ritmo k se ve frenética o ilegible (entonces B), si prefiere el lote de B, o si ninguna de las dos se lee como «la vida de un colono» (KILL del modelo: se queda A).

## Qué hay
Vista cenital greybox (Node2D): casa (marrón), pila de madera (crece con la raíz de lo acumulado), camino y un soto de 260 chopos (semilla fija). Un colono (naranja) con jornada de `colonos/necesidades`: duerme de 22 a 6, come a las 6, a las 12 y a las 19, trabaja de 7:30 a 12 y de 13:30 a 17, y tiene ocio de 17 a 22. Usa F1 de `partida/tiempo` con las franjas propuestas a 1x.
- **A · Día literal:** 1 árbol por hora (`horas_retirar_planta` = 1) y un viaje por árbol.
- **B · Día tipo en lote:** 1 árbol visible por hora; al caer, caen también los k − 1 más cercanos (destello rojo una hora) con un acumulador racional (6 o 7). El fardo lleva k árboles.
- **C · Trabajo a ritmo k:** un árbol cada 1/k h (9,9 min de mundo); cada árbol se ve talar; el fardo se llena con 6 o 7 árboles (acumulador) y se lleva de una vez.
- En las tres, la naturaleza ya va ×k (días naturales) y la ración retirada vale ×1 (A) o ×k (B, C).

El HUD muestra la opción, la velocidad, la duración del día, la hora, los días de simulación (naturales), la madera real acumulada (total y por día natural), los árboles vistos frente a los del lote y la comida retirada por día natural (la real es 1,5 kg).

## Cómo probarlo
1. Compilar: `dotnet build "C:\GameDev\The Grass\prototypes\vida-de-un-colono\VidaDeUnColono.csproj"` (o abrir el proyecto en el editor de Godot 4.7.2 mono y pulsar «Build»).
2. Ejecutar: abrir `prototypes/vida-de-un-colono/project.godot` con `Godot_v4.7.2-stable_mono_win64.exe` y pulsar F5, o
   `Godot_v4.7.2-stable_mono_win64.exe --path "C:\GameDev\The Grass\prototypes\vida-de-un-colono"`.
3. Teclas: **A / B / C** cambian de opción (y reinician); **1 / 2 / 5**, velocidad 1x, 2x o 5x; **D** alterna el día de 240, 600 o 900 s; **Espacio**, pausa; **R**, reiniciar.
4. Argumentos opcionales para saltar o capturar: `-- --opcion=C --vel=1 --dia=600 --horas=26` (salta 26 h de mundo) `"--captura=res://x.png"` (guarda una captura y sale).
5. Qué mirar: un día entero a 1x en cada opción (4 min), después C a 600 s, y comparar la madera por día natural.

## Resultados medidos (capturas, día de juego 3 a las 15:30, 14,6 días naturales, 1x, 240 s)

| Opción | Árboles vistos | Árboles en lote | Madera en pila | m³ por día natural | Comida, kg por día natural |
|---|---|---|---|---|---|
| A | 21 | 0 | 12,6 m³ | 0,86 | 0,27 |
| B | 20 | 101 | 72,6 m³ | 4,98 | 1,67 |
| C | 119 | 0 | 69,0 m³ | 4,73 | 1,67 |

- B y C dan la cifra real de la especificación (8 h × 1 árbol/h × 0,6 m³ = 4,8 m³ por jornada, menos el andar). A da 1/k de eso. La comida pasa de 1,67 a 1,5 al cerrar días enteros (la captura cae a media tarde, con tres comidas ya hechas).
- B y C talan el mismo soto con el mismo ritmo de clareo; cambia solo cómo se ve: en B, a saltos (puntos rojos), y en C, árbol a árbol.
- Capturas: `captura-a.png`, `captura-b.png`, `captura-c.png`. La sensación en movimiento no se puede juzgar con capturas: la juzga el usuario.

## Veredicto
**PROCEED con la opción C** (decidido por el usuario el 2026-11-30, tras probar las escenas `main` y `mapa1km`): trabajo a ritmo k = `factor_calendario`, día de 600 s a 1x y modo adaptativo. Fuente: `docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md:18` («ADOPTADA (usuario, 2026-11-30)») y `docs/10-sistemas/partida/tiempo/especificacion.md:39` y regla 4. Las velocidades 0,1x y 0,25x están en `data/game/time/presentation.jsonc` (`speeds`).

Anotado el 2026-12-20 (sesión r437, H9 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`). El texto de la sesión del prototipo decía: «PENDIENTE DEL USUARIO (PROCEED / PIVOT / KILL). Recomendación de la sesión: PROCEED con C si la tala a ritmo k se lee bien a 1x; PIVOT a B si se ve frenética; KILL del modelo (se queda A) si ninguna se lee como "la vida de un colono"».

## Lo que no prueba
- Solo hay un colono y un oficio: el acarreo, la obra y la cosecha a ritmo k no se ven.
- No hay 50x, ni franjas a 2x o 5x (como en la especificación), ni el paso de 60 s: el prototipo integra a 10 s de mundo.
- La carga por viaje × k no tiene límite físico. El fardo de C es de ~3,6 m³ (~2 t de madera), así que hace falta decidir cómo se representa (carretilla, varios viajes que se ven como uno…).

## Destino
Escrita el 2026-12-20 (sesión r437, `.claude/rules/spikes.md`; H9 de la auditoría). Lo del bucle está hecho en `production/stories/bucle-y-hash/`; lo de los colonos espera a que entren en el juego (D129: MVP sin colonos).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| V1 | Opción C: lo visible va a su ritmo y la actividad cuenta por k = `factor_calendario` (quinta clase de procesos, los flujos de la actividad) | `docs/10-sistemas/partida/tiempo/especificacion.md` regla 4 (líneas 39 y 63); ADR-0002 | bucle-y-hash | 003 (días naturales y factor) | A |
| V2 | Día de 600 s a 1x (`duracion_dia_real_s`, `day_real_s` en `data/game/time/presentation.jsonc`) | `partida/tiempo` «Parámetros»; `pruebas.md:12` | bucle-y-hash | 014 (duraciones reales, franjas y velocidades) | A |
| V3 | Velocidades 0,1x y 0,25x además de 1x, 5x y 50x (`speeds`) | `partida/tiempo` regla 7 (línea 88; decisión del usuario, 2026-11-30); `data/game/time/presentation.jsonc` | bucle-y-hash | 014 | A |
| V4 | Modo adaptativo: al seguir a un colono que anda, el reloj se frena a N veces lo real; es presentación y no cambia el resultado | `partida/tiempo` (línea 92); `interfaz/camara-y-controles` regla 21; ADR-0002 D9 | bucle-y-hash | 021 (tramos largos, modo adaptativo e interpolación), 022 (la velocidad no cambia el resultado) | A |
| V5 | Opciones A (día literal) y B (día tipo en lote) | `docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md` (línea 125) | — | — | D (motivo: el usuario eligió C el 2026-11-30; B quedaba de respaldo si C se veía frenética y no lo fue) |
| V6 | Cómo se representa la carga por viaje × k (fardo de C de ~3,6 m³) `[PREGUNTA]` | «Lo que no prueba» 3 de este informe | rutas-y-transporte-de-colonos | ninguna todavía | B (epica aplazada: rutas-y-transporte-de-colonos, fila RT14) |
