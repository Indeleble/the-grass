---
name: next-step
description: "Dice el siguiente paso concreto del proyecto según la fase (visión, diseño, arquitectura, producción) y el estado real de docs/ y production/. Solo lectura. Úsala cuando no sepas qué toca ahora o te hayas atascado."
argument-hint: "[opcional: lo que acabas de terminar o dónde te has atascado]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(git log *), Bash(git status*), Bash(git branch*)
model: sonnet
---

# Next Step

Solo lectura: averigua dónde está el proyecto y dice **un** siguiente paso (más, como mucho, dos alternativas). No es una auditoría completa: para eso están `/gate-check` y las revisiones.

## Reglas del proyecto
- Lee `CLAUDE.md`: el flujo es descripción → `/desglosar-vision` → `/map-systems` → `/design-system` → `/design-review` → `/review-all-gdds` → arquitectura (`/create-architecture`, spikes, `/architecture-decision`, `/architecture-review`, `/create-control-manifest`) → `/gate-check` → `/create-epics` → `/create-stories` → `/story-readiness` → `/dev-story` → `/revisar-codigo` → `/story-done`.
- No arranques ninguna skill: el paso se escribe como línea, para que la ejecute el usuario.

## 1. Contexto
- El argumento, si lo hay (lo que acaba de terminar o dónde está atascado).
- `git branch --show-current` y `git status`: si estás en una rama `historia/…` con cambios, lo más probable es que haya una historia a medias.
- La fase vigente: la del último informe superado en `production/informes/puertas/`. Si no hay ninguno, se deduce de lo que existe (la condición más avanzada que se cumpla):
  - hay historias en `production/stories/` → producción;
  - hay ADRs → arquitectura;
  - hay especificaciones en `docs/10-sistemas/` → diseño;
  - existe `docs/00-vision/descripcion-del-juego.md` → visión;
  - nada → empezar.

## 2. El siguiente paso (el primero que aplique)
**Una historia a medias** (rama `historia/…`, o una historia `En curso`): si tiene commit `feat`, pero no hay revisión ni cierre → `/revisar-codigo` y luego `/story-done <ruta>`. Si solo tiene commit `test` → `/dev-story <ruta>` para seguir.

**Visión**
1. No hay descripción → escríbela en `docs/00-vision/descripcion-del-juego.md`. Es tuya; ninguna skill la escribe. `/brainstorm` ayuda a pensar.
2. No hay árbol en `docs/10-sistemas/` → `/desglosar-vision`.
3. No hay `mapa-de-sistemas.md` → `/map-systems`.
4. Todo lo anterior existe → `/gate-check diseno`.

**Diseño**
1. Subsistemas del MVP sin especificación → `/design-system <primero del orden de diseño>`.
2. Especificaciones con `[PREGUNTA]` abiertas → responderlas (di cuántas hay y en qué documentos).
3. Especificaciones en borrador sin entrada en `revisiones.md` → `/design-review <ruta>` **en una sesión nueva**.
4. Revisadas con APPROVED pero aún en borrador → decidir si las apruebas (cambiar `estado: aprobado` es tuyo).
5. Todas las del MVP aprobadas, sin revisión cruzada posterior → `/review-all-gdds`.
6. Revisión cruzada sin FAIL → `/gate-check arquitectura`.

**Arquitectura**
1. No hay `requisitos-tecnicos.md` ni `vision-general.md` → `/create-architecture`.
2. Spikes propuestos sin hacer → `/spike R-0N` o `/spike "<pregunta>"` (R-01 y R-04 primero). Spike a medias → `/spike continuar <ruta>`.
3. ADRs necesarios sin escribir (según `vision-general.md`) → `/architecture-decision "<título>"`, empezando por la Base.
4. ADRs en borrador → decidir y `/architecture-decision aprobar ADR-NNNN`.
5. Sin revisión de arquitectura posterior al último ADR → `/architecture-review` en una sesión nueva.
6. Sin manifiesto, o con uno anterior al último ADR aprobado → `/create-control-manifest`.
7. Falta el esqueleto técnico de la Fase B → `/setup-engine` (solución .NET y Godot) y luego `/test-setup` (xUnit). SimCli no es de una skill: es una historia de la épica Base. `/start` da la lista completa del entorno.
8. Todo listo → `/gate-check produccion`.

**Producción**
1. Capas sin épicas (empezando por la Base) → `/create-epics capa: <capa>`.
2. Épicas sin historias → `/create-stories <slug>`.
3. Historias `Lista` sin `/story-readiness` → `/story-readiness <ruta>`.
4. La siguiente historia `Lista` con las dependencias Hechas → `/dev-story <ruta>`. Si es la primera de la Base, recuerda que es el piloto TDD.
5. Historias `Bloqueada` → di qué las bloquea (un ADR sin aprobar, una dependencia).
6. Épica terminada → `/retrospective <épica>` y la siguiente épica.

## 3. Respuesta
```
Fase: <fase> (según <informe de puerta | lo que existe>)
Lo último: <lo que se ve en git o en el argumento>
→ Siguiente: <comando o acción> — <por qué, en una línea>
Alternativas: <hasta 2>
Pendiente de ti: <decisiones que solo tomas tú: aprobar documentos, responder [PREGUNTA], revisar capturas>
```
Archivos cambiados: ninguno.
