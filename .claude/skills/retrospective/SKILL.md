---
name: retrospective
description: "Retrospectiva de una épica (o de un tramo de historias): qué se planificó y qué se hizo, bloqueos, estimación, deuda, cumplimiento del flujo (TDD, revisión, soak) y acciones para la siguiente."
argument-hint: "[épica | desde:<AAAA-MM-DD>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(git log *)
model: sonnet
---

# Retrospective

En The Grass no hay sprints: se trabaja por épica e historia, una historia por rama. La retrospectiva se hace al cerrar una épica o sobre las historias cerradas desde una fecha.

## Reglas del proyecto
- Lee `CLAUDE.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?".

## Si faltan datos, no hay informe
Marca ENCONTRADO o AUSENTE: épica, historias, informes de historia, `git log` y retrospectivas anteriores. Una sección sin sus datos es `NOT ASSESSED — SIN DATOS`. Sin retrospectiva anterior, la tendencia es NOT ASSESSED y no se inventan filas.

## Fase 1: Alcance y retrospectiva previa
- `épica`: `production/epics/<épica>.md` y sus historias en `production/stories/`.
- `desde:<fecha>`: historias cerradas desde esa fecha.
Si ya existe `production/informes/retrospectivas/retro-<alcance>-*.md`, pregunta si se actualiza o se empieza de nuevo. Empezar de nuevo archiva la anterior con el sufijo `-archivada-<fecha>`. Ese renombrado también es una escritura y se pide junto con la escritura nueva.

## Fase 2: Datos
- Historias: planificadas, cerradas, añadidas a mitad, divididas y descartadas. Estimación frente a real, si las historias lo registran.
- `git log --oneline` del periodo, por rama de historia.
- Informes de historia (`/story-done`): fallo inicial del test y verde final, `/revisar-codigo`, `/soak-test` y capturas.
- Bugs de `production/informes/bugs/` abiertos y cerrados en el periodo.
- `TODO`, `FIXME` y `HACK` en `src/`, y `production/informes/deuda-tecnica.md`.
- Retrospectivas anteriores: ¿se cumplieron sus acciones? ¿Se repiten los problemas?

## Fase 3: Retrospectiva
```markdown
## Retrospectiva: [épica o periodo]
Periodo · Generada
### Cifras
| Métrica | Plan | Real | Diferencia |
| Historias | | | |
| Añadidas a mitad | — | | |
| Bugs abiertos/cerrados | — | | |
| Commits | — | | |
### Cumplimiento del flujo
| Historia | Test antes que la implementación | /revisar-codigo | /soak-test (si tocó la simulación) | Captura (si tocó lo visible) | ≤ 6 archivos |
### Lo que fue bien (con datos)
### Lo que fue mal (impacto medible; causas del sistema, no de personas)
### Bloqueos
| Bloqueo | Duración | Cómo se resolvió | Cómo evitarlo |
### Estimación
| Historia | Estimado | Real | Desviación | Causa probable |
### Deuda técnica: TODO/FIXME/HACK ahora frente a antes, y tendencia
### Acciones anteriores
| Acción | Hecha / En curso / Sin empezar | Notas |
### Acciones para la siguiente épica (3-5)
| # | Acción | Responsable (agente o usuario) | Prioridad | Cuándo |
### Mejoras del proceso (2-3)
### Resumen (2-3 frases: ¿fue bien? ¿qué es lo más importante que hay que cambiar?)
```

## Fase 4: Guardar
Muestra las cifras clave, el bloqueo principal y la acción principal. Pregunta: "¿Puedo escribir `production/informes/retrospectivas/retro-<épica-o-periodo>-<AAAA-MM-DD>.md`?".
Verdict: **COMPLETE**, **BLOCKED** (el usuario no aprobó la escritura) o **NOT ASSESSED**.

## Siguiente paso
Las acciones que afecten al proceso (skills, reglas, CLAUDE.md) se proponen al usuario; no se aplican desde aquí. Las de producto se convierten en historias con el producer.
