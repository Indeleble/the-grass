---
name: map-systems
description: "Mapa de sistemas: dependencias entre sistemas y subsistemas, capas, sistemas cuello de botella, prioridad (MVP…) y orden de diseño. Trabaja sobre el árbol que crea /desglosar-vision y escribe docs/10-sistemas/mapa-de-sistemas.md."
argument-hint: "[siguiente | <sistema>]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# Map Systems

Reparto de papeles con las otras dos skills de diseño:
- `/desglosar-vision` decide **qué** sistemas y subsistemas hay (el árbol de `docs/10-sistemas/`).
- `/map-systems` decide **cómo se relacionan y en qué orden** se diseñan: dependencias, capas, riesgos y prioridad.
- `/design-system` escribe la especificación de cada subsistema.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/docs.md` antes de empezar.
- Nunca edites `docs/00-vision/descripcion-del-juego.md` ni un documento con `estado: aprobado`.
- Lo que no esté claro se marca `[PREGUNTA]` y se pregunta. No se inventa.
- Antes de escribir cada archivo: "¿Puedo escribir `<ruta>`?". Sin un sí explícito, no se escribe.
- No crees carpetas de sistemas: eso lo hace `/desglosar-vision` con la aprobación del usuario. Si falta un sistema, propónlo y redirige allí.

## Modos
- Sin argumento: crear o actualizar el mapa (fases 1-5).
- `siguiente`: elegir el subsistema sin especificación de mayor prioridad y pasar a `/design-system` (fase 6).
- `<sistema>`: actualizar solo ese sistema en el mapa.

## Fase 1: Leer
- Obligatorio: `docs/00-vision/descripcion-del-juego.md` y el árbol `docs/10-sistemas/` (carpetas y README). Si no existe el árbol, para: "No hay árbol de sistemas. Ejecuta `/desglosar-vision` primero."
- Opcional: `docs/00-vision/pilares.md`, `docs/10-sistemas/mapa-de-sistemas.md` (si existe, se actualiza, no se rehace), y el `estado` de cada `especificacion.md`.
- Lee por secciones (Grep `^#` y lectura por rangos).

## Fase 2: Sistemas implícitos
Revisa si el árbol olvida sistemas que los explícitos implican. Ejemplos para un city builder: "agua simulada" implica rejilla del terreno, reloj hidrológico, guardado del estado del agua y capas de información en la UI; "ciudadanos" implica necesidades, rutas, empleo y vivienda; "mods" implica registro de contenido y API versionada. Explica por qué cada uno es necesario. Si el usuario acepta alguno, se apunta para `/desglosar-vision`; aquí no se crean carpetas.

## Fase 3: Dependencias
- A depende de B si A no puede funcionar sin que B exista: datos que produce B, marco en el que se enchufa A, o UI que envuelve un sistema de juego.
- Capas: **Base** (sin dependencias), **Núcleo**, **Funcionalidad**, **Presentación** (UI y respuesta visual) y **Pulido**.
- Detecta ciclos y propón cómo romperlos (contrato o interfaz entre los dos, diseño simultáneo).
- Señala cuellos de botella (muchos dependen de ellos) y hojas.
- Coherencia con el paquete: R-01 y R-04 comparten la rejilla del terreno; agua y suelo están acoplados (R-05). Si el usuario no lo ha confirmado en su descripción, `[PREGUNTA]`.
Pregunta si las dependencias son correctas. Repite hasta que el usuario las apruebe.

## Fase 4: Prioridad y orden de diseño
- Niveles: **MVP**, **Vertical slice**, **Alpha** y **Visión completa**. Con la descripción como fuente; lo que no diga, `[PREGUNTA]`.
- Razona cada asignación con necesidad técnica y experiencia del jugador, citando el pilar si existe. Usa el vocabulario de The Grass, no ejemplos de otros juegos.
- Orden de diseño: capas Base, Núcleo y Funcionalidad del MVP; luego el vertical slice, y así sucesivamente.
Pregunta si las prioridades encajan con su visión.

## Fase 5: Escribir el mapa
Muestra un resumen (sistemas por capa, número en MVP, los tres primeros del orden y los riesgos). Pregunta: "¿Puedo escribir `docs/10-sistemas/mapa-de-sistemas.md`?".

```markdown
---
titulo: Mapa de sistemas
sistema: transversal
estado: borrador
fecha: <AAAA-MM-DD>
relacionados: [docs/00-vision/descripcion-del-juego.md]
---
# Mapa de sistemas
## Resumen
## Sistemas y subsistemas
| # | Sistema/subsistema | Capa | Prioridad | Estado de la especificación | Depende de |
## Dependencias (por capas)
## Ciclos y cómo se rompen
## Cuellos de botella y riesgos
## Orden de diseño recomendado
| Orden | Subsistema | Prioridad | Capa | Agente responsable | Esfuerzo estimado |
## Preguntas abiertas
```
La columna de estado se lee de la cabecera de cada `especificacion.md`, no se inventa. No se añaden columnas sin acordarlo con `/design-system` e `/indexar-docs`.

## Fase 6: Pasar a /design-system
Con `siguiente` o un nombre, elige el subsistema y pregunta: diseñarlo ahora, elegir otro o parar. Si sí, ejecuta `/design-system <sistema>/<subsistema>`. No dupliques su trabajo.

## Siguiente paso
- `/design-system <primero del orden>`.
- `/indexar-docs` para que los README reflejen el mapa.
Verdict: **COMPLETE** — mapa escrito en `docs/10-sistemas/mapa-de-sistemas.md` (o **BLOCKED** si el usuario no aprobó la escritura).
