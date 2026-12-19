---
name: repartir
description: "Solo en la sesión principal. Mira el estado del proyecto y de las sesiones en paralelo, propone tareas que se pueden hacer a la vez sin pisarse, reserva sus rutas y da al usuario, para cada una, el comando de arranque y el prompt listo para pegar. No ejecuta las tareas."
argument-hint: "[opcional: número de sesiones, o tareas concretas que quieres repartir]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(git *), PowerShell
model: sonnet
---

# Repartir

Reparte trabajo entre sesiones en paralelo según `.claude/rules/sesiones.md`. Solo se ejecuta en la sesión principal: si `git branch --show-current` no es `main`, para y dilo.

## 1. Estado
- **Hallazgos abiertos:** lee `production/informes/revisiones/hallazgos-abiertos.md`. Lo abierto (serio o medio) de un módulo va delante de trabajo nuevo de ese módulo, y una historia no se construye sobre un módulo con un hallazgo serio abierto (`.claude/rules/sesiones.md`, «Revisión independiente y agentes especialistas»).
- Sesiones vivas y reclamos: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion listar`.
- Ramas `sesion/*` sin integrar: `git branch --list "sesion/*"` y `git log --oneline main..<rama>` para cada una.
- Qué toca en el proyecto: el mismo análisis que `/next-step` (fase, especificaciones sin revisar, preguntas, propagaciones pendientes). Mira también las «Acciones pendientes» de las especificaciones, la última entrada de cada `revisiones.md` que esté en NEEDS REVISION y la memoria.
- El argumento del usuario, si lo hay, manda sobre lo que deduzcas.

## 2. Elegir tareas
- Por defecto, hasta 3 tareas, una por sesión.
- Son independientes si no comparten rutas (los reclamos no se solapan) y si ninguna depende del resultado de otra. Por ejemplo, no se revisa una especificación mientras se propaga un cambio hacia ella.
- No se reparte lo que es de la principal (lista de `sesiones.md`): `/indexar-docs`, `/propagate-design-change`, el modo admin, la memoria, los índices y los agregados. Eso lo hace la principal, entre integraciones.
- Una revisión de diseño (`/design-review`) va en una sesión distinta de la que escribió el documento. Una sesión en paralelo cuenta como sesión independiente.
- Las revisiones de diseño no se reparten todas a la vez: primero las de los subsistemas que bloquean a otros (según los cuellos de botella de `mapa-de-sistemas.md`) y las demás después.
- Una tarea cabe en una sesión: una historia, una revisión con sus correcciones o una especificación. Si no cabe, pártela.
- Presenta la propuesta en una tabla: sesión (nombre kebab-case), tarea, rutas a reclamar y por qué no choca con las demás. Pide confirmación con AskUserQuestion antes de reservar.

## 3. Reservar
Para cada tarea confirmada, reclama sus rutas en nombre de la sesión:
`powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion reclamar -Sesion <nombre> -Tarea "<tarea>" -Rutas '<patron>,<patron>'`
Si hay conflicto, quita esa tarea y dilo.

## 4. Entregar
Por cada sesión, un bloque así:

````
### Sesión <nombre>
Arranque (terminal nueva, en C:\GameDev\The Grass):
    tools\claude-grass.cmd <nombre>
Prompt:
```
Eres la sesión en paralelo «<nombre>» (.claude/rules/sesiones.md). Tus rutas reclamadas: <patrones>.
Tarea: <comando de skill o descripción acotada, con su contexto: decisiones previas, qué no reabrir, en qué centrarse>.
Límites: escribe solo en tus rutas; lo compartido o reservado a la principal, como propuesta en el informe. Commits con `git commit -- <rutas>` en tu rama.
Al terminar: deja el árbol limpio y responde con el «Informe de sesión» de sesiones.md.
```
````

Al final, recuerda:
- Las sesiones parten del `main` actual. Lo que no esté en commit en la principal no lo ven.
- Cuando una sesión termine, pega su informe aquí y ejecuta `/integrar <nombre>`.

Archivos cambiados: solo el registro de reclamos (fuera de git).
