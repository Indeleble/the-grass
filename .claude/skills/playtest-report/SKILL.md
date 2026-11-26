---
name: playtest-report
description: "Plantilla de informe de playtest, o convierte notas sueltas de una partida en un informe estructurado y reparte los hallazgos (diseño, balance, bugs, pulido)."
argument-hint: "[new | analyze <ruta-de-notas>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion
model: sonnet
---

# Playtest Report

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa: lo que no dicen las notas queda vacío o marcado.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".

## Modos
- `new`: muestra la plantilla en blanco y termina. No guarda nada.
- `analyze <ruta>`: lee las notas y rellena la plantilla.
Sin argumento, pregunta.

## Plantilla
```markdown
# Playtest
## Sesión
- Fecha · Commit/build · Hash de data/ · Mods · Semilla del mapa · Duración · Quién juega · Tipo (primera vez / repetida / prueba dirigida)
## Qué se probaba
## Primeros minutos
- ¿Entendió el objetivo? ¿Y los controles? · Reacción · Notas
## Juego
### Lo que funcionó
### Puntos de dolor (gravedad Alta/Media/Baja)
### Confusiones
### Momentos buenos
## Bugs encontrados
| # | Descripción | Gravedad | ¿Reproducible? (semilla y momento) |
## Por sistema
### [sistema] — ¿se entendió? ¿engancha? sugerencias
## Datos (si hay)
- Población, recursos, tiempo de juego, qué se descubrió y qué no
## Valoración
- ¿Volvería a jugar? · Dificultad · Ritmo · Duración de la sesión
## Tres prioridades
```

## analyze
Lee las notas y contrástalas con la descripción del juego, los pilares y las especificaciones de los sistemas tocados (por secciones). Señala lo que choque con la intención de diseño. Lo que es un defecto (cuelgue, bloqueo, caída de FPS, algo que se rompe) va a la tabla de bugs, no a puntos de dolor. Los puntos de dolor son para cómo se siente jugarlo.

## Reparto
- **Cambios de diseño** → `/propagate-design-change <especificación>` antes de tocar nada.
- **Balance** → `/balance-check <sistema>`.
- **Bugs** → `/bug-report`, uno por bug.
- **Pulido** → `/tech-debt add` o una historia futura, según decida el usuario.

## Guardar
Pregunta: "¿Puedo escribir `production/informes/playtests/playtest-<AAAA-MM-DD>-<quién>.md`?".
Verdict: **COMPLETE** — informe generado (guardado si se aprobó).
