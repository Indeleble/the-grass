---
name: design-review
description: "Revisa una especificación (y su pruebas.md): si está completa, si es coherente, si se puede implementar y si encaja con la descripción, los pilares, las dependencias y data/. Ejecútala en una sesión distinta de la que escribió la especificación."
argument-hint: "<ruta-de-especificacion.md> [--review full|focal|lean]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion, Bash(git hash-object *)
model: sonnet
---

# Design Review

> **Ahorro de tokens graduado (decisión del usuario, 2026-11-29).** Todo con Sonnet salvo que quien lanza la sesión pida Opus.
> - **Primera revisión de un sistema núcleo** (colonos, trabajo, necesidades, agua, suelo, economía y producción, construcción): `focal`, con 1–2 especialistas elegidos por el riesgo principal (economía → economy-designer; criterios → qa-tester; simulación o determinismo → ai-programmer o systems-designer; mundo y agua → world-builder).
> - **Re-revisiones y sistemas pequeños o de interfaz:** `lean`, sin especialistas; se comprueba que lo señalado está resuelto.
> - **Antes de la arquitectura:** `/review-all-gdds` recoge lo que las revisiones ligeras dejen pasar entre sistemas.
> - `full` (todos los especialistas que toquen) solo si se pide expresamente. Lee las dependencias por secciones (Grep de encabezados), no enteras. Sin usuario delante: arregla los errores de una sola lectura, escribe en el texto la opción recomendada de cada decisión pendiente marcándola `[PREGUNTA: aplicada la recomendada (a); alternativas …]` y lista las decisiones en el informe; así, si el usuario responde «recomendadas», no hace falta otra sesión para aplicarlas.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- La revisión no escribe en la especificación. Solo escribe, si el usuario lo aprueba, en el registro de revisiones, y en la especificación únicamente si el usuario elige revisar ahora (fase 5).
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- **El veredicto APPROVED de esta revisión no es `estado: aprobado`.** El estado lo cambia solo el usuario. Si te lo pide de forma explícita, lo cambias tú; recuerda que después el hook bloquea editar el documento salvo en modo admin.
- Si la especificación se escribió en esta misma sesión, avisa: la revisión no es independiente. Recomienda una sesión nueva.

## Fase 0: Modo
- `full`: revisión completa con todos los especialistas que toquen, en paralelo (fase 3b). Solo si se pide (`--review full`).
- `focal`: como `full` pero con 1–2 especialistas elegidos por el riesgo principal. **Por defecto en la primera revisión de un sistema núcleo.**
- `lean`: las mismas fases, pero aplicas tú las lentes de `.claude/skills/design-system/references/lentes.md`, sin especialistas. **Por defecto en re-revisiones y en sistemas pequeños o de interfaz.**
- **Re-revisión ligera.** Si `revisiones.md` ya tiene dos o más revisiones, el modo por defecto es `lean` (salvo que se pida `--review full`). En lean de re-revisión: se comprueba que los bloqueos de la última revisión están resueltos y que las decisiones aplicadas son coherentes con las especificaciones de las que depende; no se buscan hallazgos nuevos salvo contradicciones claras. Se usan como mucho dos especialistas: el creative-director para la síntesis y, si hace falta, el más relevante para el dominio.
- **Aceptar antes.** Si la revisión solo deja recomendaciones menores (ningún bloqueo), el veredicto es APPROVED y esas recomendaciones se anotan en `revisiones.md` para que las aplique la historia correspondiente; no piden otra revisión.

## Fase 1: Cargar
**Comprobación de cambios.** El registro de revisiones está en `revisiones.md`, en la carpeta del subsistema. Si existe, lee la última entrada y compara sus huellas con `git hash-object <archivo>` de cada archivo anotado: especificación, `pruebas.md`, especificaciones de dependencias, pilares, descripción y esta skill.
- **Todo igual** y la última revisión dio APPROVED en un modo igual o más profundo: ofrece usar ese veredicto o revisar de nuevo.
- **Todo igual** y dio NEEDS REVISION o MAJOR REVISION NEEDED: el documento no ha cambiado desde que suspendió. Los hallazgos siguen en pie; lo siguiente es revisarlo, no volver a evaluarlo. Ofrece mostrarlos.
- **Cambió solo una dependencia, los pilares o la descripción:** el veredicto anterior se mantiene salvo en lo que crucen documentos. Revisa esos cruces y, si aparece un conflicto, haz la revisión completa.
- **Cambió la especificación, `pruebas.md` o esta skill, o no hay registro:** revisión completa. Nunca una revisión parcial que se salte secciones sin cambios.

Lee la especificación entera por secciones (Grep `^#` y rangos), su `pruebas.md` y `CLAUDE.md`.
Para cruzar hechos: lee la descripción del juego y los pilares; de cada dependencia que se nombra, solo sus secciones de Dependencias, Fórmulas, Casos límite y Parámetros; los valores de `data/` que la especificación usa; y los ADRs que la afecten. No leas todas las especificaciones.
**Dependencias:** comprueba con Glob que existe la especificación de cada dependencia. Las que no existen son referencias rotas.

## Fase 2: ¿Está completa?
Con Grep `^## ` lista las secciones presentes y las que solo tienen `[Por diseñar]` (cuentan como ausentes). Abre las secciones de las que depende el veredicto: un título sin contenido no cuenta.
Obligatorias (si faltan, bloquean): Resumen, Origen en la descripción, Visión general, Diseño detallado, Fórmulas (si hay alguna regla numérica), Casos límite, Dependencias, Parámetros, Preguntas abiertas y `pruebas.md`.
Obligatorias según el caso: Requisitos visuales y sonoros (si el jugador ve el sistema), Referencias cruzadas (si Dependencias nombra otra especificación).
Recomendadas: Fantasía del jugador (si el sistema es interno, basta una línea que lo diga).

## Fase 3: Coherencia e implementabilidad
**Interna:** ¿las fórmulas dan lo que describen las reglas? ¿algún caso límite contradice una regla? ¿las dependencias son bidireccionales?
**Implementable:** ¿se puede programar sin adivinar? ¿hay secciones que pasan de puntillas? ¿se ha pensado en el rendimiento a escala (mapa de 8 km, miles de ciudadanos, agua continua)? ¿qué avanza por tick, por día o por evento, y es determinista? ¿cada criterio de `pruebas.md` se puede comprobar por sí solo? Cita los que no y propón una reescritura medible.
**Reglas del proyecto:**
- Cada variable de fórmula tiene origen (`data/`, calculado o constante universal) y unidad. Ningún valor de diseño es "fijo en el código".
- Los cambios de estado entre sistemas son comandos.
- Nada de implementación disfrazada de diseño: eso va a "Pendiente de arquitectura".
**Entre documentos:**
- ¿Contradice la descripción del juego o un pilar? Cita ambos textos.
- ¿Choca con una especificación aprobada, un ADR o un valor de `data/`? Busca en todo el documento (no solo en Fórmulas) los nombres y valores de las dependencias y de `data/`, sin distinguir mayúsculas. Un valor distinto en cualquier tabla o variante es un conflicto: anótalo con su número de línea.
**Preguntas abiertas:** cuenta las `[PREGUNTA]`. Una que afecte a reglas, fórmulas o criterios impide APPROVED, salvo que el usuario la aplace de forma explícita y la deje anotada.

## Fase 3b: Especialistas (solo en full)
Avisa: "Revisión completa: lanzo especialistas en paralelo; tarda varios minutos. Usa `--review lean` para una revisión más rápida."
Elige los agentes según lo que toque la especificación, con la tabla de lentes de `design-system/references/lentes.md`: economía → economy-designer; agua, suelo o mapa → world-builder; reglas y fórmulas → systems-designer (siempre que haya fórmulas); ciudadanos → ai-programmer; interfaz → ux-designer; render → technical-artist; criterios → qa-tester (siempre). Solo los que existan en `.claude/agents/`.
Lánzalos **a la vez**, cada uno con este encargo: "Esta es la especificación de [subsistema] y los hallazgos estructurales de la revisión. Tu trabajo no es validarla, es encontrarle problemas desde tu especialidad. Lee por secciones. No escribas archivos." Además:
- systems-designer: prueba cada fórmula con valores de frontera.
- qa-tester: revisa todos los criterios de `pruebas.md`.
Después lanza **creative-director** como revisor principal, con la especificación y todos los hallazgos: que los sintetice y dé el veredicto (APPROVED, NEEDS REVISION o MAJOR REVISION NEEDED).
Los desacuerdos se presentan; no se resuelven en silencio. Cada hallazgo lleva su fuente: `[systems-designer]`, `[revisión]`…

## Fase 4: Informe (no escribe nada)
```
## Revisión de diseño: [título]
Modo: full/lean · Especialistas: [lista] · Re-revisión: [sí, veredicto anterior X el AAAA-MM-DD / no]
### Completitud: [X/N obligatorias]
### Dependencias: ✓ existe / ✗ no existe, una por dependencia
### Cruces con data/, dependencias y ADRs: qué se buscó, cuántas coincidencias y cada conflicto con su línea
### Preguntas abiertas: N (cuáles bloquean)
### Obligatorio antes de implementar (con su fuente)
### Revisiones recomendadas
### Desacuerdos entre especialistas
### Detalles menores
### Síntesis [creative-director o revisión]
### Tamaño aproximado: S / M / L / XL (por dependencias, fórmulas, sistemas tocados y ADRs nuevos probables). El producer lo verifica.
### Verdict: [APPROVED / NEEDS REVISION / MAJOR REVISION NEEDED / NOT ASSESSED]
```
**NOT ASSESSED** si el documento no existe, está vacío o falta algo sin lo que no se puede juzgar (por ejemplo, la descripción del juego). Di qué faltaba y qué skill lo produce. NOT ASSESSED va por delante de APPROVED y por detrás de los dos veredictos de revisión.

## Fase 5: Después (siempre con AskUserQuestion)
- **NEEDS REVISION o MAJOR:** [A] Revisar ahora (primero se reúnen en una sola pregunta todas las decisiones de diseño necesarias, luego se edita y se muestra la tabla bloqueo → arreglo); [B] Parar y revisar en otra sesión; [C] Aceptar tal cual (solo si no hay nada obligatorio). Revisar ahora solo es posible si el documento no está aprobado.
- **Registro:** pregunta si se añade la entrada a `revisiones.md`:
```
## Revisión — AAAA-MM-DD — Verdict: …
Modo: full/lean · Tamaño: S/M/L/XL · Especialistas: …
Bloqueos: N · Recomendaciones: N · Veredicto anterior resuelto: sí/no/primera
Resumen: 2-3 frases
Hallazgos:
- [BLOQUEO] <sección>: <hallazgo>
- [RECOMENDADO] <sección>: <hallazgo>
Huellas (git hash-object):
- <ruta>: <hash>   (una línea por cada archivo leído para la revisión)
```
- **APPROVED:** ofrece que el usuario cambie `estado:` a `aprobado` (solo con su sí explícito), anotar la entrada en el registro y ejecutar `/indexar-docs`.
- **Cierre:** siguiente paso según el estado del proyecto: otra especificación pendiente de revisar, `/review-all-gdds` (si hay 2 o más especificaciones), `/design-system <siguiente del orden>` o parar.
