# Revisión previa: `sesion/r744-proto-suavizado`

2026-12-24 · sesión `r746-previa-r744` · ligera, sin `dotnet` ni Godot · commits `c8f43852`..`63fa0ab2`. El código del prototipo no se ha revisado.

Veredicto: APROBADA
Hallazgos abiertos: 0

(Cuenta solo serios y medios, los que bloquean según el encargo. Hay 4 menores y un pendiente de la principal, abajo.)

## Comprobado
- **Alcance:** los 149 archivos del diff están dentro de `prototypes/suavizado-del-terreno/`.
- **Cifras:** las tablas de fidelidad, de volumen por ancho y de coste coinciden con `resultados/` y `resultados/v2/`. Lo estimado (casillas de 1 y 0,5 m) y lo no medido (Terrain3D, texturas, sombras) está dicho como tal.
- **Capturas:** existen las citadas y los recuentos (22 y 69) cuadran. He abierto cinco de la v2: respaldan pintada recta, tallada en zigzag a 0,25 m y línea punteada a 150 m.
- **Decisiones del usuario:** A+B adoptado y «Pasamos a acequias» (sin estudio de casillas de 1 m) coinciden con la memoria de la principal. Lo no decidido (pintada o tallada, esquinas, orilla) sigue como `[PREGUNTA]`.
- **Destino:** 12 filas sin celdas vacías; las D llevan motivo; las historias que cita S10 (A) están en la épica.

## Pendiente de la principal (no bloquea)
- **P1. El spike no queda cerrado.** S1–S6 y S8 están en «Sin destino», estado que `spikes.md` no admite. El informe lo declara y la rama no puede arreglarlo: hace falta una épica aplazada o historias, que escribe la principal. S1–S4 son lo que el usuario ya adoptó. **`tools/comprobar-spikes.ps1` no avisará:** solo mira los estados que empiezan por B o D.
- **P2.** Falta la fila en `prototypes/indice.md` (el informe ya lo avisa); debe decir «Destino incompleto».

## Menores (no bloquean)
- **M1.** Destino, S9: estado B con «épica aplazada: obras-hidraulicas», pero esa épica está Abierta. Además el script busca `epica` sin tilde y marcará la fila. Encaja mejor como A con la historia 017 (bloqueada, fila AA).
- **M2.** «Observaciones» dice «Nadie ha mirado el prototipo: no hay respuestas del usuario»; quedó de la primera vuelta y choca con el veredicto que va justo debajo.
- **M3.** Orilla v2 «en curva limpia»: en `p1-orilla-1-v2-tallada-malla05.png` la orilla del río conserva una ondulación suave en los tramos diagonales. Que el usuario la mire antes de darla por buena para D37 (el informe ya pregunta por la orilla y avisa de que no abrió esa versión final).
- **M4.** «Ensanchada»: se cita el 85 % del agua, pero no que el centro de 51 de 120 casillas mojadas sigue viéndose seco, igual que sin ensanchar (`fidelidad-escena1-ensanchada.txt`, modo 4). El texto solo dice que queda «justo en el borde del agua, no dentro».
