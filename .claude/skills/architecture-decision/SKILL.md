---
name: architecture-decision
description: "Redacta un ADR con el usuario: contexto, requisitos TR que lo motivan, alternativas, decisión y consecuencias. Nace en borrador; el modo 'aprobar' es el único camino a 'aprobado' y siempre pide confirmación. También completa ADRs incompletos (retrofit)."
argument-hint: "<título> [--sistema <sistema>/<subsistema>] | retrofit <ruta> | aprobar ADR-NNNN"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion
model: sonnet
---

# Architecture Decision

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/docs.md` y `.claude/rules/simulation.md` antes de empezar.
- **Cada ADR cita los requisitos que lo motivan** (`CLAUDE.md`): TR-IDs de `docs/20-arquitectura/requisitos-tecnicos.md` o, si es una premisa del proyecto (§15a: C# puro, `data/`, ModApi, agua en todo el mapa), la premisa citada. Sin requisito ni premisa no se escribe el ADR: primero hay que añadir el requisito.
- **Tú propones; el usuario decide.** Nunca eliges tú la opción ganadora de una decisión con coste (ECS, formato de datos, guardado, agua en CPU o GPU…).
- Todo ADR nace con `estado: borrador`. Solo el modo `aprobar`, con la confirmación explícita del usuario, lo pasa a `aprobado`. Un ADR aprobado no se edita (lo bloquea el hook): se sustituye por otro.
- Antes de escribir: "¿Puedo escribir…?".

## Modos
- `<título>`: ADR nuevo (pasos 1-6). Sin título, pregunta qué decisión se documenta.
- `retrofit <ruta>`: añade a un ADR en borrador las secciones que le faltan, sin tocar las que ya tiene. Si el ADR está aprobado, para.
- `aprobar ADR-NNNN`: ver al final.

## 1. Ubicación y número
- ADR **transversal**: `docs/40-decisiones/adr-NNNN-<slug>.md`. ADR **de un subsistema**: `docs/10-sistemas/<sistema>/<subsistema>/decisiones/adr-NNNN-<slug>.md`. Si no está claro, pregunta.
- La numeración es **única para todo el proyecto**: Glob `docs/**/adr-*.md` y usa el siguiente número al más alto. Nunca se reutiliza un número.

## 2. Contexto
- **Requisitos:** las filas de `requisitos-tecnicos.md` relacionadas con el título y sus especificaciones de origen (solo las secciones citadas).
- **Decisiones vigentes que no se pueden contradecir:** los ADRs `aprobado` del mismo dominio (Grep de las cabeceras `titulo` y `## Resumen`; lee `## Decisión` y `## Pautas de implementación` solo de los que importan) y `docs/20-arquitectura/manifiesto-de-control.md` si existe. Preséntalas al usuario como restricciones **antes** de diseñar.
- **Si lo que se propone choca con una de ellas, dilo y no sigas sin resolverlo:** (1) alinearse con la decisión existente, (2) sustituir el ADR anterior por uno nuevo de forma explícita, o (3) justificar una excepción y anotarla.
- **Spike:** si existe un spike para esta decisión (`investigacion/` o `docs/30-investigacion/`), lee su conclusión y sus métricas. Si la decisión depende de medir y no hay spike, propón hacer uno antes (`/spike`).
- **Motor:** Godot 4.7.2 mono. Si la decisión toca APIs de Godot (solo `src/Game`) y Context7 está configurado, contrástalas con él. Si no, márcalas "sin verificar" en la tabla de compatibilidad.
- `docs/20-arquitectura/vision-general.md`: la capa del sistema afectado.

## 3. Supuestos (confirmar o ajustar)
Antes de redactar, presenta con `AskUserQuestion`:
```
Problema: <una frase>
Requisitos: TR-… (o premisa §15a: …)
Alternativas: A) … B) … C) …  (de los requisitos, del spike o de patrones conocidos)
Depende de: ADR-… | DESCONOCIDO, confirmar | Ninguno
Estado: borrador
[A] Redactar con esto  [B] Cambiar alternativas  [C] Ajustar requisitos  [D] Añadir un presupuesto de rendimiento  [E] Otra cosa
```
**Las dependencias nunca se dan por "Ninguno" si la búsqueda no fue concluyente:** se escribe `DESCONOCIDO` y el usuario lo resuelve aquí. Las preguntas de diseño de esquemas o datos van después, en una pregunta aparte.

## 4. Redactar
Plantilla en `references/plantilla.md`. **La alternativa elegida la marca el usuario.** Si no ha elegido, el borrador presenta las alternativas con sus pros y contras y la Decisión queda como `[PREGUNTA]`.

## 5. Revisión antes de escribir
- **Especialista:** si existe el agente `godot-csharp-specialist` (o `technical-artist` si es de render), pásale Compatibilidad, Decisión e Interfaces: ¿es idiomático en Godot 4.7 y C#? ¿respeta la separación Simulation/Game? ¿qué riesgos faltan? Un bloqueo obliga a revisar la Decisión con el usuario. Las notas menores van a Riesgos.
- **technical-director**, si existe: coherencia con la arquitectura completa, cobertura de los TR y premisas. APPROVE, CONCERNS o REJECT. NOT ASSESSED no es una aprobación.
- Si no hay agentes, dilo y haz tú las dos revisiones de forma explícita.
- **Sincronía con las especificaciones:** compara los nombres de Interfaces y Decisión con los de las especificaciones citadas. Si hay nombres cambiados, muestra un aviso visible antes de escribir (en las especificaciones aprobadas el cambio se propone con `/propagate-design-change`). Si no se pudo comprobar, escribe "NOT ASSESSED" y el motivo; si no hay diferencias, una línea que lo diga.

## 6. Escribir y cerrar
Pregunta: "¿Puedo escribir `<ruta>`?". Después:
- Lista los ADRs necesarios que siguen sin escribir, según `vision-general.md`.
- Recuerda: "Para validar la cobertura, abre una sesión nueva y ejecuta `/architecture-review`. No la ejecutes en esta misma sesión."
- Las historias bloqueadas por este ADR siguen bloqueadas hasta que se apruebe: "Ejecuta `/architecture-decision aprobar ADR-NNNN` cuando la decisión esté tomada."

## Modo aprobar ADR-NNNN
1. Localiza el archivo con Glob `docs/**/adr-NNNN-*.md`. Si no hay ninguno o hay varios, para y dilo.
2. Si ya está `aprobado`, dilo y para. Si está `sustituido`, niégate: revivir una decisión sustituida es un ADR nuevo.
3. **Dependencias:** lee la tabla. Si falta, está vacía o dice `DESCONOCIDO`, niégate y remite a `retrofit`. Si depende de un ADR que no está `aprobado`, niégate y di cuál.
4. **Requisitos:** si no cita ningún TR existente ni una premisa, niégate.
5. Busca las historias de `production/` bloqueadas que citan este ADR, para decir cuántas se desbloquearían.
6. **Confirma siempre** con `AskUserQuestion`: "¿Aprobar ADR-NNNN — <título>? Desbloquea N historias." Opciones: `Sí, aprobarlo` / `Todavía no`. Aprobar es decisión del usuario, o del technical-director con su confirmación explícita; nunca de esta skill sola.
7. Con el sí: cambia en la cabecera `estado: aprobado` y `fecha` (deja `## Fecha de la decisión` como está). Luego desbloquea las historias encontradas. Informa de lo que ha cambiado.

## Sustituir un ADR aprobado
El ADR nuevo nace en borrador y lleva `sustituye: <ruta del anterior>`. Al aprobar el nuevo, el anterior pasa a `estado: sustituido` con `sustituido_por: <ruta>`. Como el anterior está aprobado, ese cambio se deja redactado y se aplica en modo admin (decisión del usuario del 2026-11-19). Su contenido no se toca.
