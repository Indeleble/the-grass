---
name: design-system
description: "Redacta, sección a sección y con el usuario, la especificación de un subsistema (docs/10-sistemas/<sistema>/<subsistema>/especificacion.md) y su pruebas.md. Lee la descripción del juego, los pilares y las especificaciones de las dependencias; marca [PREGUNTA] lo que no está decidido."
argument-hint: "<sistema>/<subsistema> | retrofit <ruta-de-especificacion.md>"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# Design System

> **Ahorro de tokens (decisión del usuario, 2026-11-28).** Con Sonnet por defecto (Opus solo si quien lanza la sesión lo pide). Lee las dependencias por secciones (Grep de encabezados), no enteras. **Sin usuario delante** (sesión sin ventana): redacta de una vez y escribe en el texto la opción recomendada de cada punto abierto, marcándola `[PREGUNTA: aplicada la recomendada (a); alternativas …]` y repitiéndola en «Preguntas abiertas». Si el usuario responde «recomendadas», basta con quitar las marcas; solo las que cambie necesitan edición.

Paso 4 del flujo de entrada (§7b del paquete): por subsistema, un borrador de `especificacion.md` y una lista de `[PREGUNTA]` abiertas. El usuario responde y aprueba.

**Esta skill no lanza agentes.** Lo que cada especialista aportaría está en `references/lentes.md`, y lo aplicas tú en esta conversación.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- Nunca edites `docs/00-vision/descripcion-del-juego.md` ni un documento con `estado: aprobado`. Para cambiar uno aprobado: `/propagate-design-change`.
- **Lo que la descripción no decide se marca `[PREGUNTA]` y se pregunta. No se inventa.** Puedes proponer opciones, pero la elección es del usuario.
- Antes de crear el archivo y antes de escribir cada sección: "¿Puedo escribir…?". Sin un sí explícito, no se escribe.
- Todo lo que escribes nace con `estado: borrador`. Solo el usuario lo pasa a `aprobado`.
- La especificación dice **qué** hace el sistema, no **cómo** se programa. Una pregunta de implementación (ECS, hilos, formato de datos…) se anota como "→ ADR" y se sigue.
- Todo valor de diseño acaba en `data/`: la especificación da nombre, unidad y rango, y el valor inicial va como propuesta.

## 1. Argumentos
- `<sistema>/<subsistema>`: nombres en kebab-case, sin tildes ni eñes, como las carpetas de `docs/10-sistemas/`.
- Sin argumento: lee `docs/10-sistemas/mapa-de-sistemas.md`, toma el primer subsistema del orden de diseño sin especificación y pregunta si se empieza por él. Sin mapa: "Uso: `/design-system <sistema>/<subsistema>`. No hay mapa de sistemas; ejecuta `/map-systems`."
- Si la carpeta del subsistema no existe, para: las carpetas las crea `/desglosar-vision` con aprobación del usuario.
- **Retrofit** (`retrofit <ruta>` o una especificación existente): lee el archivo por secciones y lista las secciones escritas (no se tocan) y las que faltan o tienen `[Por diseñar]`. Pregunta si se rellenan las que faltan. Nunca se sobrescribe contenido existente. Si el documento está aprobado, para y remite a `/propagate-design-change`.

## 2. Contexto (antes de preguntar nada)
Lee por secciones (Grep `^#` y lectura por rangos):
- **Obligatorio:** `docs/00-vision/descripcion-del-juego.md`. Si no existe, para: "Falta tu descripción del juego."
- **Borradores del usuario (obligatorio):** en `docs/10-sistemas/trazabilidad-borradores.md`, las filas cuyo destino es este subsistema. Lee esas secciones enteras. Son la fuente principal de detalle: las reglas, cifras, listas y ejemplos que el usuario ya escribió se proponen tal cual, citados como (B: archivo §sección). No se resumen ni se sustituyen por otros sin preguntar. Si un borrador choca con la descripción, manda la descripción y se señala. Si no existe la trazabilidad, para: "Falta `trazabilidad-borradores.md`; ejecuta `/desglosar-vision actualizar`."
- La entrada del subsistema en `docs/10-sistemas/mapa-de-sistemas.md`: capa, prioridad y dependencias.
- `docs/00-vision/pilares.md` y `glosario.md` si existen. Usa los términos del glosario.
- **Dependencias:** de cada especificación de la que depende o que depende de esta, lee solo Dependencias, Fórmulas, Casos límite y Parámetros. Es el contrato entre sistemas.
- Valores ya existentes en `data/` que use este subsistema: son hechos que no se contradicen sin señalarlo.
- ADRs que lo afecten: `docs/40-decisiones/` y `decisiones/` del subsistema. Lee solo `## Decisión` y `### Pautas de implementación`.
- Investigación del paquete o de `investigacion/` del subsistema (p. ej. R-01 a R-07): son análisis, no decisiones.
- **Viabilidad técnica:** no hay referencia del motor en el repositorio. Si Context7 está configurado en `.mcp.json`, consulta la documentación de Godot 4.7 para lo que la especificación dé por supuesto. Si no, di "viabilidad no comprobada contra la documentación de Godot" y apúntalo para la arquitectura.

Presenta el resumen:
> **Diseñando: [sistema/subsistema]** · Prioridad y capa (del mapa)
> - Lo que dice tu descripción (citas con sección)
> - Lo que dicen tus borradores (secciones asignadas, con su estado en la trazabilidad)
> - Depende de / dependen de él (con especificación o sin ella)
> - Decisiones que hay que respetar (especificaciones, ADRs y `data/`)
> - Pilares que sirve
> - Lo que la descripción no cubre (será `[PREGUNTA]`)

Si una dependencia no tiene especificación: avisa. Se puede diseñar primero la dependencia o fijar aquí un contrato provisional, marcado como tal.
Pregunta si se empieza.

## 3. Esqueleto
Pregunta: "¿Puedo crear `docs/10-sistemas/<sistema>/<subsistema>/especificacion.md`?". Plantilla en `references/plantilla.md`. Si el usuario dice que no: **BLOCKED**.

## 4. Sección a sección
Orden: Visión general → Fantasía del jugador → Diseño detallado → Fórmulas → Casos límite → Dependencias → Parámetros → Requisitos visuales y sonoros, UI → Referencias cruzadas. Los criterios de aceptación van a `pruebas.md` (paso 5).

Ciclo por sección:
```
Contexto → Preguntas → Opciones → Decisión del usuario → Borrador → Aprobación → Escritura
```
1. **Contexto:** qué debe contener la sección y qué la limita (descripción, dependencias, ADRs).
2. **Preguntas** concretas de esa sección.
3. **Opciones:** 2-4 enfoques con pros y contras cuando haya una decisión de diseño.
4. **Decisión:** la toma el usuario. Si no decide, `[PREGUNTA]` en el texto y en "Preguntas abiertas".
5. **Borrador** en la conversación, con las suposiciones provisionales marcadas.
6. **Aprobación**, en la misma respuesta que el borrador, con `AskUserQuestion`: `Aprobar y escribir` / `Cambiar algo` / `Empezar de nuevo`.
7. **Escritura** con Edit, sustituyendo el `[Por diseñar]` de esa sección. Incluye la cabecera de la sección en `old_string` para que sea único.
8. Tras Diseño detallado y Fórmulas: compara nombres y valores con `data/` y con las especificaciones de dependencias. Si algo choca, se señala antes de seguir.

Cómo hacer cada sección y qué lente aplicar: `references/secciones.md` y `references/lentes.md`. Lee el primero ahora; el segundo, cuando una sección lo pida.

## 5. Cierre
1. **Resumen** (2-3 frases) y la línea de referencia rápida. Se escriben al final, con el diseño ya hecho.
2. **Autorrevisión** leyendo el archivo (no la memoria): todas las secciones con contenido, fórmulas con tabla de variables, casos límite con resolución, dependencias con interfaz, y cada `[PREGUNTA]` también en "Preguntas abiertas".
3. **Cobertura de borradores:** recorre cada punto de las secciones asignadas y clasifícalo como `incluido` (con la sección de la especificación), `aplazado` (para quién o cuándo) o `descartado por el usuario` (con su decisión). Enseña la lista: ningún punto se omite sin que el usuario lo vea. Con su OK, actualiza las filas en `docs/10-sistemas/trazabilidad-borradores.md`.
4. **Revisión de pilares** con la lente del creative-director (`references/lentes.md`): APPROVE, CONCERNS o REJECT, con la sección que causa cada hallazgo. Sin pilares, NOT ASSESSED; nunca APPROVE por defecto. Se anota en el informe final, no en la cabecera.
5. **`pruebas.md`**: con la lente del qa-tester, criterios GIVEN/WHEN/THEN (al menos uno por regla y uno por fórmula, más los casos límite que podrían salir rotos y una interacción con una dependencia). Pregunta: "¿Puedo escribir `pruebas.md`?". El qa-tester lo revisará cuando la especificación esté aprobada (§15b).
6. **Resumen final:** secciones escritas, suposiciones provisionales, conflictos, número de `[PREGUNTA]`, cobertura de borradores (incluidos / aplazados / descartados) y veredicto de pilares.
7. **No ofrezcas `/design-review` en esta sesión.** Di: "Para revisarla de forma independiente, abre una sesión nueva y ejecuta `/design-review docs/10-sistemas/<sistema>/<subsistema>/especificacion.md`."

Siguiente paso: responder las `[PREGUNTA]`; `/design-review` en una sesión nueva; `/map-systems siguiente`; `/indexar-docs`.

## Reanudar
Si la sesión se corta, vuelve a ejecutar la skill con el mismo subsistema. Las secciones con contenido están hechas; se sigue por la primera que tenga `[Por diseñar]`. Si el contexto pasa del 70 %, avisa de que todo lo aprobado ya está en el archivo y de que se puede seguir en una sesión nueva.

## Protocolo
- Nunca se genera la especificación entera de golpe.
- Nunca se escribe una sección sin aprobar.
- Nunca se contradice una especificación aprobada, un ADR o `data/` sin señalarlo.
- Siempre se dice de dónde sale cada decisión: borrador, descripción, dependencia, pilar o elección del usuario.
- Nunca se pierde un punto de un borrador en silencio.

Verdict: **COMPLETE** (especificación escrita en borrador) o **BLOCKED**.
