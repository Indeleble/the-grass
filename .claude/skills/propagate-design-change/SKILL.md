---
name: propagate-design-change
description: "Cuando cambia la descripción del juego o una especificación (o se quiere cambiar una aprobada), encuentra todo lo afectado: especificaciones dependientes, requisitos técnicos, ADRs, data/, historias y tests. Lo clasifica y acompaña al usuario a resolver cada cosa. Es el único camino para cambiar un documento aprobado."
argument-hint: "descripcion | <ruta-de-especificacion.md> [--propuesta]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion, Bash(git diff *), Bash(git log *), Bash(git show *)
model: sonnet
---

# Propagate Design Change

Cuando cambia un documento de diseño, lo que se escribió a partir de él puede dejar de valer. Esta skill encuentra cada cosa afectada, compara lo que suponía con lo que dice ahora el documento y recorre cada caso con el usuario.

Tres entradas (§7b paso 6, `.claude/rules/docs.md`):
- **`descripcion`**: el usuario ha cambiado o ampliado `docs/00-vision/descripcion-del-juego.md`. ¿Qué especificaciones quedan afectadas y qué sistemas nuevos aparecen?
- **`<especificación>`**: la especificación ya ha cambiado (está en borrador, o el usuario la cambió). ¿Qué queda afectado aguas abajo?
- **`<especificación> --propuesta`**: se quiere cambiar una especificación **aprobada**. Se redacta el cambio como propuesta, se mide su impacto y el usuario decide.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- Nunca edites `descripcion-del-juego.md`.
- **Un documento aprobado no se edita sin el OK explícito del usuario.** Además, el hook `proteger-documentos-aprobados` lo bloquea salvo en modo admin. Por eso esta skill, en modo diario, **propone y no aplica** los cambios en documentos aprobados: deja el cambio redactado (texto antiguo → texto nuevo) en el informe, y lo aplica el usuario o una sesión admin (decisión del usuario, 2026-11-19).
- Lo que no esté claro: `[PREGUNTA]`. No decides qué documento tiene razón.
- Antes de escribir cada archivo: "¿Puedo escribir…?".

## Fase 1: Qué ha cambiado
Pregunta a git; nunca compares dos documentos completos a ojo.
- `git diff HEAD -- <archivo>`. Si sale vacío, el cambio puede estar ya en un commit: `git diff HEAD~1 HEAD -- <archivo>`, o pregunta desde qué commit o fecha comparar (`git log --oneline -- <archivo>`).
- Sin historial en git: es un documento nuevo; no hay nada que propagar. Para, salvo en el modo `descripcion`, donde se trata como una descripción nueva entera.
- **`--propuesta`:** no hay diff. Redacta con el usuario el cambio (texto antiguo → texto nuevo, por sección) y úsalo como diff.
Las cabeceras `@@` del diff dicen en qué sección está cada cambio. Lee la sección completa solo si un fragmento no se entiende solo.

```
## Resumen del cambio: <archivo>
Fecha · Commit o propuesta
Secciones cambiadas: <sección>: <qué cambió: regla nueva, regla quitada, fórmula modificada, valor>
Secciones sin cambios: …
Cambios que probablemente afectan a otros documentos: …
```

## Fase 2: Qué queda afectado
Primero el denominador (cuánto hay de cada tipo) y luego las coincidencias. Lo que no coincide queda fuera de esta comprobación; nunca se dice que está "verificado sin cambios".

**Si cambia la descripción:**
- Cada especificación cuya sección "Origen en la descripción" cite una parte cambiada (Grep de los títulos o frases citadas).
- Partes nuevas de la descripción que ninguna especificación recoge: posibles sistemas nuevos para `/desglosar-vision`.
- Pilares y glosario que dependan de lo cambiado.

**Si cambia una especificación:**
- **Especificaciones dependientes:** las que la nombran en Dependencias o en Referencias cruzadas, y las que usan un parámetro, una fórmula o una regla cambiados.
- **Requisitos técnicos:** filas de `docs/20-arquitectura/requisitos-tecnicos.md` cuyo origen es esta especificación (sus TR-ID).
- **ADRs:** los de `docs/40-decisiones/` y `decisiones/` que citan esos TR-ID o esta especificación (Grep por TR-ID y por ruta). Lee de cada uno Contexto, Decisión y Consecuencias.
- **`data/`:** claves cuyo valor, rango o unidad cambia.
- **Producción:** épicas e historias de `production/` que enlazan esta especificación, sobre todo las no terminadas.
- **Tests:** casos de `pruebas.md` y tests de `tests/` que comprueban una regla o fórmula cambiada.

Informa: "Revisados N documentos de cada tipo; M afectados (X por referencia explícita y Y solo por texto)."

## Fase 3: Impacto
Para cada afectado: qué suponía (cita), qué dice ahora el origen (cita), si sigue valiendo y qué acción se recomienda.
| Estado | Significado |
|---|---|
| ✅ **Sigue valiendo** | el cambio no toca lo que decidió |
| ⚠️ **Revisar** | puede afectarle; hace falta criterio del usuario |
| 🔴 **Probablemente obsoleto** | el cambio contradice lo que suponía |

## Fase 4: Informe y revisión técnica
Muestra el informe completo antes de pedir nada:
```
## Impacto del cambio de diseño
Origen: <archivo> · Fecha · Secciones cambiadas: N
### Sin efecto
### Revisar (N) — por tipo: especificaciones, requisitos, ADRs, data/, historias, tests
### Probablemente obsoleto (N)
### Cambios propuestos en documentos aprobados (texto antiguo → texto nuevo, listos para aplicar)
```
Si hay ADRs afectados y existe el agente `technical-director`, pídele que revise el informe: que ningún ADR quede infraclasificado, que las acciones sean sensatas y que no falte ningún efecto en cadena. Que no edite archivos. Su respuesta es APPROVE, CONCERNS, REJECT o NOT ASSESSED; NOT ASSESSED no es una aprobación. Si el agente no existe, dilo.

## Fase 5: Resolver cada caso, uno a uno (AskUserQuestion)
- **Especificación en borrador:** [A] actualizarla ahora con el usuario (`/design-system retrofit` o una edición acordada); [B] anotar una `[PREGUNTA]` en sus Preguntas abiertas; [C] dejarla; [D] dejarla para después.
- **Especificación o ADR aprobados:** [A] dejar el cambio redactado en el informe para aplicarlo en modo admin; [B] sustituir el ADR (después, `/architecture-decision` escribe el nuevo); [C] dejarlo, porque no le afecta; [D] dejarlo para después.
  Un ADR reemplazado pasa a `estado: sustituido` y se le añade `sustituido_por: <ruta del ADR nuevo>` en la cabecera. Su contenido no se toca. Como es un ADR aprobado, ese cambio también se aplica en modo admin.
- **`data/`:** el cambio de valor se convierte en historia (`/quick-design` de ajuste). No se edita `data/` desde aquí.
- **Historias no terminadas:** marcarlas para `/story-readiness` de nuevo; si ya están en curso, avisar al usuario.
- **Tests:** anotar el caso que hay que reescribir en la historia correspondiente.
- **Requisitos técnicos:** anotar en `requisitos-tecnicos.md` el requisito cambiado (si no está aprobado), o dejarlo en el informe.

## Fase 6: Guardar
Pregunta: "¿Puedo escribir `production/informes/cambios-de-diseno/impacto-<AAAA-MM-DD>-<slug>.md`?" Incluye el resumen del cambio, el análisis, la resolución elegida para cada caso y los cambios redactados para documentos aprobados.

## Siguiente paso
- Hay ADRs que sustituir: `/architecture-decision <título>` y después repetir esta skill para comprobar la cobertura.
- Hay muchas cosas afectadas: `/review-all-gdds desde-la-ultima` y, si hay ADRs, `/architecture-review`.
- Hay sistemas nuevos en la descripción: `/desglosar-vision`.
- Siempre: `/indexar-docs`.
Verdict: **COMPLETE** (informe guardado), **BLOCKED** (el usuario no aprobó la escritura) o **NOT ASSESSED** (no hay nada que comparar; di por qué).
