---
name: create-epics
description: "Convierte las especificaciones aprobadas y la arquitectura en épicas, una por módulo de arquitectura y por capa (Base, Núcleo, Funcionalidad, Presentación). Una épica dice qué se construye y qué decisiones la gobiernan; no escribe historias."
argument-hint: "[<sistema>/<subsistema> | capa: base|nucleo|funcionalidad|presentacion | todo]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion
model: sonnet
---

# Create Epics

Una épica es un bloque acotado de trabajo para un módulo de arquitectura: **qué** se construye y qué decisiones lo gobiernan. **Cómo** se construye lo dicen las historias. Se ejecuta capa a capa, a medida que el desarrollo llega a cada una: épicas de Funcionalidad escritas antes de terminar el Núcleo describirán un diseño que habrá cambiado.

Escribe `production/epics/<slug>.md` y su fila en `production/epics/indice.md`. Después: `/create-stories <slug>`. Esta skill nunca escribe historias.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/production.md` antes de empezar.
- **Sin puerta no hay épicas** (§15a, paso 6): comprueba que el último informe de `production/informes/puertas/` es Arquitectura → Producción con PASS, o CONCERNS con los riesgos aceptados. Si no, para y remite a `/gate-check produccion`.
- Todo sale de las especificaciones, los ADRs y la arquitectura. Nada se inventa.
- Cada épica se aprueba **cuando el usuario la ve**: una pregunta por épica. Un "sí a todo" vale solo para la épica que se está mostrando.

## Fase 1: Alcance
`todo` (todas, en orden de capa), `capa: <capa>` o un subsistema. Sin argumento, pregunta.

## Fase 2: Entradas
1. `docs/10-sistemas/mapa-de-sistemas.md` (capas y orden) y `docs/20-arquitectura/vision-general.md` (módulos y dueños). Sin la visión general, para: no se inventan fronteras de módulos.
2. Por cada subsistema del alcance, por secciones: `## Resumen`, `## Visión general` y la cabecera (`estado`) de su `especificacion.md`, más su `pruebas.md`. Solo entran especificaciones `aprobado`; las demás se nombran como excluidas.
3. Las filas de `requisitos-tecnicos.md` de esos sistemas.
4. ADRs que citan esos TR (Grep en `## Requisitos que cubre`): de cada uno, la cabecera (`estado`), `## Resumen` y la tabla de compatibilidad.
5. La versión de `manifiesto-de-control.md`.
Informa antes de proponer nada: "Cargadas N especificaciones (M en el alcance) · K ADRs (A aprobados, B en borrador) · manifiesto v<fecha | no existe>".

## Fase 3: Cada épica, una pregunta por épica
Orden: Base, Núcleo, Funcionalidad, Presentación; dentro de cada capa, el orden del mapa de sistemas.
**Cobertura de requisitos:** un TR está **cubierto** si lo cubre un ADR `aprobado`. Uno cubierto solo por un ADR en borrador está **sin cubrir**; su fila dice `❌ sin ADR aprobado (ADR-NNNN en borrador)`, para que `/create-stories` bloquee sus historias.
```
## Épica: <nombre>
Capa · Especificación(es) · Módulo (de vision-general) · ADRs que la gobiernan (aprobados)
Requisitos cubiertos por ADRs aprobados: n de total
Requisitos sin cubrir: TR-… (por qué)
```
Si hay requisitos sin cubrir de la Base o el Núcleo: "⚠️ N requisitos sin ADR aprobado: sus historias quedarán bloqueadas. Ejecuta `/architecture-decision` (o `aprobar`) antes, o sigue y acepta el hueco."
Pregunta: "¿Creo la épica <nombre>?" Opciones: `Sí, crearla` / `Saltar esta` / `Pausa, primero escribo ADRs`. Solo después de la respuesta se muestra la siguiente.

## Fase 4: Revisión del producer
Si existe el agente `producer`, cuando estén definidas todas las épicas del alcance y antes de escribir nada, pídele que juzgue si la estructura es realista: que ninguna épica sea demasiado grande o demasiado pequeña, y que las historias puedan quedarse en 6 archivos o menos. Respuestas: REALISTIC, CONCERNS, UNREALISTIC o NOT ASSESSED. Que no escriba archivos. Con UNREALISTIC, se reorganiza y se vuelve a revisar. Si no existe el agente, dilo.

## Fase 5: Escribir cada épica
- **Ya existe `<slug>.md`:** nunca se sobrescribe. Pregunta si se actualiza en su sitio o se salta. Al actualizar, no se toca la tabla de historias (la escribe `/create-stories`).
- **Nueva:** una pregunta por épica: "¿Puedo escribir `production/epics/<slug>.md` y su fila en `indice.md`?". El sí de la fase 3 aprobó la épica, no la escritura.
```markdown
# Épica: <nombre>
> **Capa**: … · **Estado**: Lista · **Historias**: sin crear — `/create-stories <slug>`
> **Especificación**: `docs/10-sistemas/…/especificacion.md` · **Módulo**: …
## Visión general
<Qué implementa, sacado de la Visión general de la especificación y de las responsabilidades del módulo>
## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
## Requisitos
| TR-ID | Requisito | ADR (✅ aprobado / ❌ sin ADR aprobado) |
## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Todos los casos de `pruebas.md` del subsistema verificados (test o captura)
- /soak-test sin regresiones si la épica toca la simulación
```
`production/epics/indice.md`: una fila por épica (`Épica | Capa | Subsistema | Historias | Estado`). Una épica que ya tiene fila la conserva: se actualiza, nunca se duplica.

## Fase 6: Cierre
```
Verdict: COMPLETE — N épicas escritas: <slugs>
Revisión del producer: <veredicto | sin agente>
Siguiente paso: /create-stories <primera épica de la Base>
Recuerda: la primera historia de la Base hace de piloto del flujo TDD (§15b).
```
Si el usuario no aceptó ninguna: **BLOCKED** y el motivo.
