# Prototipo: Guarda y enfriamiento de la pausa automática

Fecha: 2026-11-25 · Ruta: Godot C# · Tiempo invertido: no registrado

## Hipótesis y supuesto arriesgado

Hipótesis: si el jugador pulsa Espacio justo cuando salta una pausa automática, la guarda de 500 ms impide reanudar a ciegas; y con un enfriamiento de 2 días de juego, un aviso que reaparece no vuelve a pausar en bucle.

Supuesto arriesgado: que 500 ms basten para que el jugador vea el aviso antes de reanudar, y que 2 días eviten el bucle sin histéresis en el aviso.

Valores probados: `guarda_reanudar_tras_pausa_auto_ms` = 500 y `enfriamiento_pausa_auto_dias` = 2, a 1x, 10x y 50x.

## Qué se construyó (y qué se cortó)

- Un reloj de juego (4 min reales por día a 1x), con velocidades 1x, 10x y 50x.
- Un aviso crítico que cambia cada 6 horas de juego, sin histéresis, para forzar reapariciones.
- La pausa automática en el flanco de subida del aviso, con la regla de enfriamiento y la guarda en tiempo real para Espacio y las teclas de velocidad.
- Deslizadores en vivo para la guarda, el enfriamiento y el periodo del aviso.

Cortado: menús, guardado, arte, histéresis del aviso (es justo lo que se quería ver sin ella), y la guarda para los controles del ratón, porque la especificación la limita a teclado.

## Observaciones (las respuestas del debrief, literales)

1. Guarda: "La guarda funcionó bien, no me dejó pausar." Espacio quedó bloqueado durante la guarda, como se esperaba.
2. Enfriamiento: "Sí." Apareció un aviso que no pausó dentro del enfriamiento, y después hubo una pausa automática nueva.
3. Preguntas 2 (mejor momento), 3 (peor momento) y 4 (algo inesperado): no respondidas. El usuario no las recordaba.
4. Hipótesis: confirmada por observación directa en las dos partes.

## Veredicto: PROCEED

Los dos mecanismos funcionan con los valores probados. El prototipo no dice nada sobre si 500 ms o 2 días son los valores óptimos: solo confirma que la regla se comporta como la especificación describe.

## Qué se aprende para el diseño (sin código: reglas, valores orientativos, dudas)

- La guarda bloquea la reanudación por teclado durante el tiempo configurado, y el jugador percibe el bloqueo.
- El enfriamiento de 2 días impide la pausa en bucle con un aviso que oscila, a 1x y a 50x.
- Dudas que quedan abiertas: si 500 ms es suficiente con otros jugadores, si 2 días es el valor adecuado en juego normal, y si la guarda debería aplicarse también al ratón (la especificación dice que no).
- Lo que no se midió: tiempo de reacción real del jugador, y el comportamiento con histéresis en el aviso.

## Siguiente paso

`/quick-design` sobre `docs/10-sistemas/partida/tiempo`, para pasar los valores a la especificación. El código de producción se escribe de cero con TDD, sin copiar nada de este prototipo.

## Destino
Escrita el 2026-12-20 (sesión r439, `.claude/rules/spikes.md`). Especificación: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 9. Historias de `production/stories/bucle-y-hash/`. La histéresis de los avisos críticos no sale de aquí (el prototipo la quitó a propósito; la decidió el usuario el 2026-11-24, `partida/tiempo/especificacion.md:102`, y es de `interfaz/avisos`, regla 13).

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| G1 | Guarda contra el reflejo: tras una pausa automática, el teclado no reanuda durante `guarda_reanudar_tras_pausa_auto_ms` = 500 (solo teclado, no ratón) | `partida/tiempo/especificacion.md:108-112` (regla 9); `data/game/time/presentation.jsonc` (`resume_guard_ms`) | bucle-y-hash | 019 | A |
| G2 | Enfriamiento de la pausa automática: `enfriamiento_pausa_auto_dias` = 2 | `partida/tiempo/especificacion.md` regla 9; `presentation.jsonc` (`auto_pause_cooldown_days`) | bucle-y-hash | 018 | A |
| G3 | Dudas sin medir: si 500 ms y 2 días son óptimos con otros jugadores | — | bucle-y-hash | ninguna | D (motivo: el prototipo solo confirma la regla; los valores viven en `data/` y se ajustan en playtest, sin historia propia) |
