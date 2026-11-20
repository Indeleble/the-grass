---
name: desglosar-vision
description: "Lee la descripción del juego del usuario y propone el árbol de sistemas y subsistemas de docs/10-sistemas/. No crea nada hasta que el usuario lo aprueba; después crea las carpetas y sus README. Al ampliarse la descripción, propone los cambios del árbol."
argument-hint: "[sin argumento | actualizar]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, AskUserQuestion, Bash(git diff *), Bash(git log *)
model: sonnet
---

# Desglosar la visión

Pasos 2 y 3 del flujo de entrada (§7b del paquete). Es propia de The Grass y está adaptada de `/map-systems`. El reparto:
- `/desglosar-vision` decide **qué** sistemas y subsistemas hay y crea sus carpetas.
- `/map-systems` decide **cómo se relacionan y en qué orden** se diseñan.
- `/design-system` escribe la especificación de cada subsistema.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- Nunca edites `docs/00-vision/descripcion-del-juego.md`: solo la lees.
- **Antes de crear un sistema o una carpeta nueva: pregunta** (`CLAUDE.md`). Esta skill no crea nada hasta que el usuario aprueba el árbol completo.
- Lo que no esté claro: `[PREGUNTA]`. No inventes sistemas que la descripción no pide. Los implícitos se proponen con su motivo y el usuario decide.
- Nombres en español, kebab-case, sin tildes ni eñes. Máximo 3 niveles bajo `10-sistemas/`. Solo las carpetas de primer nivel de `docs/` llevan prefijo numérico.

## Fase 1: Leer
- `docs/00-vision/descripcion-del-juego.md` entera, por secciones. Si no existe, para: "Primero escribe tu descripción del juego en `docs/00-vision/descripcion-del-juego.md`."
- `docs/00-vision/pilares.md` y `glosario.md` si existen.
- **Material de entrada del usuario (obligatorio):** todos los `.md` de `docs/00-vision/borradores/` y `docs/00-vision/lore.md`, por secciones (Grep `^#` y lectura por rangos). Son el detalle que la descripción resume. Si un borrador contradice la descripción, manda la descripción (sus decisiones D#).
- `docs/30-investigacion/sintesis-borradores-*.md` si existe: su §6 propone el destino de cada borrador. Es análisis, no decisión.
- El árbol actual de `docs/10-sistemas/` y `docs/10-sistemas/trazabilidad-borradores.md` si existen: modo actualizar.
- Como contexto, no como decisión: las secciones R-01 a R-07 del paquete (`C:\GameDev\_arranque\paquete-the-grass.md`) proponen sistemas como `mundo/generacion-del-mapa`, `mundo/agua`, `mundo/suelo`, `construccion/edificios-procedurales` y `arquitectura/mods`. Si la descripción del usuario no los cubre, se proponen como `[PREGUNTA]` y no se dan por hechos.

## Fase 2: Proponer el árbol (sin crear nada)
1. **Explícitos:** sistemas y mecánicas que la descripción nombra. Cita el párrafo de donde sale cada uno.
2. **Implícitos:** lo que esos sistemas necesitan aunque la descripción no lo diga. En un city builder, por ejemplo: tiempo de juego y velocidades, guardado, registro de contenido para los mods y capas de información. Explica por qué hace falta cada uno.
3. **Agrupación:** sistema (carpeta de primer nivel bajo `10-sistemas/`) → subsistema (carpeta con su especificación). Un subsistema es lo bastante pequeño para una especificación que se pueda revisar de una vez. Un tercer nivel solo si un subsistema es demasiado grande, y se justifica.
4. **Fuera de `10-sistemas/`:** lo transversal técnico (capas, ECS, determinismo, rejilla del terreno, generación procedural común) va a `20-arquitectura/`, no aquí. Si aparece, se anota para el technical-director.
5. **Trazabilidad de los borradores:** cada sección (`##` o `###`) de cada borrador y del lore recibe un destino: un subsistema del árbol, `aplazado` (citando la decisión de la descripción que lo aplaza), `descartado` (citando la decisión) o `contexto` (lore o ambientación sin mecánica). Una sección puede ir a varios subsistemas. Preséntala como tabla junto al árbol. **El árbol no se puede aprobar mientras quede una sección sin destino.**

Presenta la propuesta como lista:
```
10-sistemas/
  mundo/                          — <una línea>  [explícito: §<sección de la descripción>]
    generacion-del-mapa/          — <una línea>  [explícito]
    agua/                         — <una línea>  [explícito]
    suelo/                        — <una línea>  [implícito: lo pide agua + cultivos; ¿lo confirmas?]
  economia/
    ...
Transversal (→ 20-arquitectura/): ...
Preguntas abiertas: [PREGUNTA] ...
```
Pregunta: ¿falta algún sistema? ¿hay que unir o separar alguno? ¿sobra alguno? ¿algún destino de la trazabilidad está mal? Repite hasta que el usuario lo apruebe. En **actualizar**, enseña solo la diferencia con el árbol actual (añadidos, renombrados y eliminados) y asigna destino a las secciones de borradores nuevas o cambiadas. Renombrar o eliminar una carpeta que ya tiene documentos necesita aprobación aparte, y nunca se borra contenido.

## Fase 3: Crear (solo con el árbol aprobado)
Pregunta una vez, con la lista de rutas: "¿Puedo crear estas N carpetas y sus README?"
README de cada sistema y subsistema:
```markdown
# <Nombre legible>

<Resumen de una o dos frases, sacado de la descripción del juego.>

**Origen en la descripción:** <secciones citadas>

<!-- indice:inicio -->
<!-- indice:fin -->
```
El bloque entre las marcas `indice` lo rellena `/indexar-docs`. El texto de fuera es manual y nadie lo sobrescribe.

Con el árbol, crea (o en **actualizar**, amplía sin borrar filas) `docs/10-sistemas/trazabilidad-borradores.md`, con cabecera YAML y `estado: borrador`:
```markdown
| Borrador | Sección | Destino | Estado | Nota |
|---|---|---|---|---|
| water.md | ## Canales | mundo/agua | pendiente | |
```
Estado inicial de cada fila: `pendiente` si va a un subsistema; si no, `aplazado`, `descartado` o `contexto`. `/design-system` lo pasa a `incluido` cuando la especificación cubre ese contenido.
No se crean `especificacion.md`, `tecnica.md`, `pruebas.md`, `decisiones/` ni `investigacion/`: los crean las skills que los escriben, cuando hagan falta.

## Siguiente paso
- `/map-systems` para dependencias, prioridad y orden de diseño.
- `/indexar-docs` para el índice maestro.
- Los transversales anotados, para el technical-director cuando llegue la arquitectura.
Verdict: **COMPLETE** (árbol aprobado y creado), **BLOCKED** (el usuario no lo aprobó) o **NOT ASSESSED** (no hay descripción).
