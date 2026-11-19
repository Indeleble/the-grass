---
name: create-control-manifest
description: "Genera el manifiesto de control: la hoja corta de 'debe' y 'no debe nunca' por ensamblado y capa, sacada de los ADRs aprobados. Las historias lo citan por versión. Se regenera cada vez que se aprueba o sustituye un ADR."
argument-hint: "[actualizar]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Agent, AskUserQuestion
model: sonnet
---

# Create Control Manifest

El manifiesto es una hoja de reglas para programar: qué hacer y qué no hacer nunca, por ensamblado y capa. **Los ADRs explican el porqué; el manifiesto dice el qué.**
Se escribe en `docs/20-arquitectura/manifiesto-de-control.md`. Se ejecuta después de que `/architecture-review` pase y los ADRs estén aprobados, y otra vez cada vez que se aprueba o se sustituye un ADR.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/` antes de empezar.
- **Cada regla tiene una fuente** (un ADR, `CLAUDE.md` o un documento de `docs/20-arquitectura/`). No se inventa ninguna ni se parafrasea cambiando el sentido.
- No dupliques las reglas de `CLAUDE.md` ni de `.claude/rules/`: ya se cargan solas. El manifiesto las **enlaza** en una línea y se centra en lo que deciden los ADRs.
- Es un documento **derivado:** se regenera entero; no se edita a mano. Lleva `estado: borrador` y no se aprueba, porque lo que se aprueba son los ADRs de los que sale.
- Antes de escribir: "¿Puedo escribir…?".

## Fase 1: Entradas
Glob `docs/**/adr-*.md` y lee las cabeceras (`estado`). Decide con los recuentos antes de leer nada más:
| Situación | Acción |
|---|---|
| No hay ADRs | "No hay ADRs; ejecuta `/architecture-decision` antes." **BLOCKED** |
| Hay al menos uno aprobado | El conjunto A son los aprobados. Los demás se nombran en la vista previa, con su estado, para que el usuario sepa qué queda fuera. |
| Ninguno aprobado | "Hay N ADRs y ninguno aprobado: el manifiesto recogería decisiones que aún pueden cambiar." Pregunta si se sigue con los borradores (marcándolos así en cada regla) o se para. Nunca se escribe un manifiesto vacío sin decirlo. |
| Ningún ADR tiene `estado` | Es un problema de formato: `/architecture-decision retrofit` en cada uno. **BLOCKED** |
Los ADRs `sustituido` nunca entran.
Lee también `docs/20-arquitectura/vision-general.md` (ensamblados y capas) y `rendimiento.md` (presupuestos), si existen, y el manifiesto anterior si existe.

## Fase 2: Reglas de cada ADR
De cada ADR de A, solo estas secciones:
- `### Pautas de implementación` y `## Decisión`: cada "debe", "siempre" o "obligatorio", y cada patrón que imponen. **No busques solo la subsección de pautas:** muchos ADRs dan sus mandatos directamente en la Decisión.
- `## Alternativas consideradas`: cada alternativa descartada se convierte en "no … nunca, porque …".
- `## Rendimiento`: presupuestos (coste por tick por sistema, memoria, tamaño del guardado).
- `## Compatibilidad con el motor`: APIs de Godot sin verificar y comportamientos que hay que probar.
- `## Determinismo y mods`: reglas de reproducibilidad y de la API de mods.
Una sección que falta en un ADR se anota y se sigue. Si falta en **todos**, dilo: esa categoría del manifiesto quedará vacía.
**Dónde va cada regla:** en el ensamblado y la capa del sistema al que afecta, según la tabla de compatibilidad del ADR. Un ADR que abarca varias capas pone su regla en cada una.

## Fase 3: Reglas globales
- **Enlaces, sin copiar:** premisas de `CLAUDE.md` (arquitectura, datos y mods, calidad) y las reglas de `.claude/rules/`.
- **Convenciones de nombres:** solo si un ADR o `.editorconfig` las fija. Si no, "sin convención aprobada" (no se inventa ninguna).
- **Presupuestos de rendimiento:** de `rendimiento.md` o de los ADRs. Sin presupuesto aprobado: "sin presupuesto aprobado" (la pregunta abierta de R-04 sobre hardware y FPS).
- **Librerías aprobadas:** solo las que decide un ADR (ECS, ruido, Terrain3D…). Cualquier otra dependencia, se pregunta (`CLAUDE.md`).
- **APIs de Godot sin verificar:** la unión de las de los ADRs, cada una con el ADR que la cita.

## Fase 4: Vista previa y revisión
```
## Vista previa del manifiesto
ADRs incluidos: … · ADRs fuera: ADR-… (borrador), …
Reglas: Simulation/Base: N obligatorias, M prohibidas, P límites · Núcleo · Funcionalidad · ModApi · Game/Presentación · tools y tests · Globales
Sin resolver: …
```
Pregunta: ¿está completo? Opciones: escribir / añadir reglas / quitar reglas / parar.
Si existe `technical-director`, pídele que compruebe que están todos los mandatos, que cada prohibición tiene la fuente correcta y que ninguna regla carece de fuente (que no escriba archivos). APPROVE, CONCERNS, REJECT o NOT ASSESSED; NOT ASSESSED no es una aprobación. Con REJECT no se escribe. Si no existe el agente, dilo y haz tú esa comprobación.

## Fase 5: Escribir
```markdown
---
titulo: Manifiesto de control
sistema: transversal
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [<ADRs incluidos>, vision-general.md]
---
# Manifiesto de control
> **Versión del manifiesto:** <AAAA-MM-DD> (las historias guardan esta versión; `/story-readiness` detecta las escritas con reglas antiguas)
> **ADRs incluidos:** … · **Regenerar con:** `/create-control-manifest actualizar`
> Documento derivado: no se edita a mano. El porqué de cada regla está en su ADR.

## Globales
- Premisas y reglas por carpeta: `CLAUDE.md` y `.claude/rules/` (no se repiten aquí)
- Convenciones de nombres · Presupuestos · Librerías aprobadas · APIs de Godot sin verificar

## Simulation — Base
### Obligatorio
- **<regla>** — fuente: ADR-NNNN
### Prohibido
- **Nunca <…>**: <por qué> — fuente: ADR-NNNN
### Límites de rendimiento
- **<sistema>:** <presupuesto> — fuente: ADR-NNNN
## Simulation — Núcleo
## Simulation — Funcionalidad
## ModApi (API pública con versión)
## Game — Presentación
## tools/SimCli y tests
```
Pregunta: "¿Puedo escribir `docs/20-arquitectura/manifiesto-de-control.md`?". Si ya existe, se sustituye entero; antes muestra qué reglas cambian, sobre todo las prohibiciones nuevas.

## Fase 6: Siguiente paso
- Sin épicas todavía: `/gate-check` y después `/create-epics` empezando por la Base. Las historias guardan las reglas y la versión del manifiesto.
- Si es una regeneración: avisa de las reglas cambiadas y de las historias abiertas con una versión anterior (`/story-readiness`).
Verdict: **COMPLETE** (manifiesto escrito) o **BLOCKED** (motivo).
