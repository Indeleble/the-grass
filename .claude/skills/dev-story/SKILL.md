---
name: dev-story
description: "Implementa una historia con TDD estricto: rama propia, tests desde los criterios, fallo inicial comprobado y en su commit, implementación mínima en verde, refactor aparte. Coordina al agente programador y deja las evidencias en la historia. Solo la arranca el usuario."
argument-hint: "<ruta-de-historia>"
user-invocable: true
disable-model-invocation: true
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion, Bash(dotnet build *), Bash(dotnet test *), Bash(dotnet format *), Bash(dotnet run --project tools/SimCli *), Bash(git status*), Bash(git branch*), Bash(git checkout -b *), Bash(git switch *), Bash(git add *), Bash(git commit *), Bash(git log *), Bash(git diff *)
model: sonnet
---

# Dev Story

Implementa una historia siguiendo el ciclo de §15b y de `CLAUDE.md`. **La skill controla el ciclo; el agente solo escribe.** Los tests y la implementación se piden en encargos separados, y entre uno y otro la skill ejecuta los tests y hace el commit. Así el historial de la rama demuestra que el test fue primero.

## Reglas del proyecto
- Lee `CLAUDE.md`, `.claude/rules/codigo.md`, `.claude/rules/tests.md` y la regla del ensamblado que toque (`simulation.md` o `game.md`).
- **Más de 6 archivos (los de test no cuentan) o algo fuera del alcance de la historia: se para y se consulta** (`CLAUDE.md`).
- Todo valor de diseño nuevo va a `data/`, con la unidad en el nombre; nunca un literal en el código.
- Una decisión de arquitectura que el ADR no cubre no se toma: se informa.
- Commits pequeños, en la rama de la historia. Nunca en `main`/`master`. Nunca `push`.

## Modo sin ventana
Si no hay usuario (sesión `claude -p`), no se espera ninguna respuesta: cada pregunta de esta skill, incluidas las que devuelva un agente, se resuelve con la opción recomendada, se marca `[PREGUNTA: aplicada la recomendada …]` y se lista en el informe final. Las respuestas que ya traiga el prompt mandan sobre la recomendada. Esto no salta las condiciones de BLOCKED de la fase 2 ni autoriza nada que las reglas prohíban.

## Fase 1: La historia
La ruta que se escribe tras el nombre de la skill. Sin ruta: lista las historias `Lista` y pregunta. Si no hay ninguna, remite a `/create-stories`. Lee la historia entera. **Antes de abrir ninguna especificación, ADR o el manifiesto,** ejecuta `powershell -NoProfile -File "<raíz del repositorio o worktree>\tools\contexto-historia.ps1" -Historia <ruta de la historia>`: te da qué leer y en qué líneas (filas TR, rangos de ADR y secciones del manifiesto). Lee solo eso con `Read` (offset y limit); los documentos grandes no se leen enteros salvo que la tarea lo exija.

## Fase 2: ¿Puede empezar?
Si algo de esto falla, no se lanza ningún agente: la historia queda **BLOCKED** y se dice qué la desbloquea.
- Estado `Lista`. Si está `Bloqueada`, se dice el motivo.
- La especificación citada tiene `estado: aprobado`.
- Cada ADR citado tiene `estado: aprobado`. En borrador: `/architecture-decision aprobar ADR-NNNN`. `sustituido`: apuntar la historia al ADR nuevo.
- Las dependencias están `Hecha`. Si no, pregunta: seguir asumiendo el riesgo (se anota en Desviaciones) / parar / ya está hecha y el estado no se actualizó (se pide permiso para corregirlo).
- **Versión del ADR:** compara la de la historia con la `## Última verificación` (o `## Fecha de la decisión`) del ADR. Si difieren, pregunta: (a) releer `## Decisión` y `### Pautas de implementación` y actualizar la historia (Versión del ADR y Notas de implementación), *recomendado*; (b) seguir con el resumen de la historia aceptando la diferencia (se anota en Desviaciones); (c) parar.
- **Versión del manifiesto:** si difiere de la del manifiesto, lo mismo: actualizar las reglas de la historia, *recomendado* / seguir con las antiguas aceptando el riesgo / parar.
- Si `/story-readiness` no se ha ejecutado o no dio READY, avísalo; el usuario decide si sigue.

## Fase 3: Rama y estado (una sola pregunta)
"¿Puedo crear la rama `<Rama de la historia>` desde `<rama actual>`, marcar la historia `En curso` y hacer en ella los commits del ciclo (test, implementación, si hace falta refactor, y las evidencias)?"
Si la rama actual es `sesion/*` (sesión en paralelo en su worktree), esa es la rama de la historia: no se crea otra, y la pregunta lo dice en lugar de "crear la rama".
Con el sí:
- `git status` limpio. Si no lo está, para y pregunta: la red de seguridad de §14 pide empezar cada historia desde un estado limpio.
- En `sesion/*`: se actualiza el campo `Rama` de la historia con la rama actual. En cualquier otra: `git checkout -b <rama>`; si ya existe, `git switch <rama>` para retomar.
- La historia pasa a `En curso` y se rellena la `Última actualización`.
Si dice que no: no se toca nada y la skill para (sin rama no hay TDD verificable).

## Fase 4: Quién implementa
| Historia | Agente |
|---|---|
| Por defecto (Simulation, Game, tools) | `godot-csharp-specialist` |
| Ciudadanos: comportamiento, necesidades, rutas | `ai-programmer` |
| UI | `ui-programmer` |
| Shaders y materiales | `godot-shaders-specialist` |
| Generadores de mallas (vegetación, edificios, canales) | `technical-artist` |
| Tipo Datos | ninguno: se muestra cada valor (antes → después), se pide permiso y se edita `data/`. El test de esquema hace de test. |
Si el agente no existe, implementa esta misma sesión siguiendo exactamente los mismos pasos, y dilo.

**Reanudar un agente:** al reanudarlo con `SendMessage` corre en segundo plano. Se espera su único aviso de fin: sin monitores, sondeos ni esperas repetidas, y sin dar el paso por hecho antes.

## Fase 5: Rojo — los tests primero
**Encargo 1 al agente (solo tests):**
- Objetivo: escribir los tests de [historia] desde sus **Criterios de aceptación** y **Casos de prueba**, nada más. Al menos un test por criterio, y valores de frontera.
- Fuentes: la historia; las filas de sus TR en `requisitos-tecnicos.md`; las notas del ADR **copiadas en el encargo** (lo relevante de `## Decisión` y `### Pautas de implementación`; el agente no relee el ADR entero salvo duda concreta); las reglas de su capa del manifiesto.
- Es un encargo de **solo tests**: dilo con esas palabras, porque está exento de "tests en verde antes de terminar".
- Reglas: xUnit en `tests/Simulation.Tests/<Sistema>/`. Semilla fija. Sin tiempo real, sin red, sin E/S. Agua y suelo: propiedades con tolerancia (de `data/` o de `pruebas.md`). Determinismo: dos ejecuciones con la misma semilla dan el mismo resultado.
- Para que compile, puede crear **solo firmas** (tipos y métodos vacíos o con `throw new NotImplementedException()`), sin ningún comportamiento.
- Respuesta: archivos tocados, tests escritos (uno por criterio) y dudas.
- Que **no** implemente comportamiento ni haga commits.

**La skill comprueba:**
1. Que los archivos que dice el agente existen. Si falta uno, el paso ha fallado: se reanuda el agente nombrando lo que falta.
2. `dotnet build`. Debe compilar: un error de compilación no es el fallo esperado; se corrige pidiendo las firmas que falten.
3. `dotnet test TheGrass.sln --filter <los tests nuevos> --logger "console;verbosity=minimal"`. **Deben fallar, y por la razón esperada:** una aserción del criterio o un `NotImplementedException`. Un test que pasa sin implementación no prueba nada; un test que falla por otra razón (configuración, nulo inesperado) está mal escrito. En ambos casos vuelve al agente.
4. Copia en la historia, en **Evidencias → Fallo inicial**, el comando, los tests y **solo las líneas** de salida que muestran el fallo (no la salida entera).
5. Commit: `test(<epica>-NNN): <qué se prueba>` con los tests, las firmas y la historia. Mensaje con la línea de coautoría del proyecto.

## Fase 6: Verde — implementación mínima
**Encargo 2 al agente:**
- Objetivo: lo **mínimo** para que pasen esos tests, dentro del alcance de la historia (y de lo que está fuera de alcance).
- Fuentes: las de la fase 5, más los tests ya escritos, que **no se modifican** salvo que estén mal (en ese caso lo dice y para).
- Reglas: las de la regla de su ensamblado. Valores en `data/`. Sin abstracciones para un solo uso ni manejo de errores imposibles (solo se valida en las fronteras: entrada y `data/`). Nunca un caso especial para que pase un test.
- Respuesta: archivos tocados; **decisiones propias** (cualquier valor, orden, nombre o caso que la historia y su especificación no decían, una línea cada una y dónde está); dudas; si ha terminado o no.

**La skill comprueba:**
1. Que los archivos existen, y que **no hay más de 6** sin contar los de test. Si hay más, para y consulta.
2. `dotnet build` sin warnings, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln` **entero** (no solo los nuevos: no se puede romper lo anterior).
3. Si falla algo, vuelve al agente una vez con el error. Si sigue fallando, la historia queda **INCOMPLETE**.
4. Commit: `feat(<epica>-NNN): <qué hace>`.

## Fase 7: Refactor (si hace falta)
Si el código tiene duplicación, nombres poco claros o se pasa de los umbrales de `.claude/rules/codigo.md`, haz un **encargo 3**: refactorizar sin cambiar el comportamiento y sin tocar los tests. Comprueba de nuevo build, format y tests en verde. Commit aparte: `refactor(<epica>-NNN): …`. Si no hace falta, dilo.

## Fase 8: Verificaciones según el tipo
- **Cambia la simulación:** avisa de que hace falta `/soak-test` antes de `/story-done`. Si existe SimCli, haz una ejecución corta con semilla fija para comprobar que arranca y anota el hash; la prueba completa es la de `/soak-test`.
- **Visual o UI:** captura con godot-mcp-runtime de la escena que toca la historia, en `production/informes/evidencias/<epica>-NNN/`. Ábrela y compárala con los criterios. Si godot-mcp-runtime no está configurado en `.mcp.json`: `Captura: NO VERIFICADA — godot-mcp-runtime sin configurar`. La revisión es del usuario; la skill no la da por hecha.
- **Revisión de motor:** si el código toca APIs de Godot y el agente programador no era `godot-csharp-specialist`, pídele a este que revise los archivos cambiados (que no edite). Lo que rompa un criterio vuelve al programador; el resto va al resumen.

## Fase 9: Cerrar
**¿Ha terminado el agente?** Si se paró antes, se quedó sin contexto o su informe acaba a medias: **INCOMPLETE**. Se dice lo que existe y lo que falta, y se ofrece reanudar. Nunca se escribe "Implementada" encima.
Actualiza la historia (pide permiso en la misma pregunta de la fase 3, que ya lo cubría):
- `## Archivos`: los archivos reales cambiados.
- **Evidencias → Verde final:** comando y resumen.
- Criterios: `[x]` con el test que los cubre, o con la captura.
Commit propio de esa actualización: `docs(<epica>-NNN): evidencias y decisiones`.
```
## Historia implementada: <título>
Rama: <rama> · Commits: test <hash> → feat <hash> [→ refactor <hash>] → docs <hash>
Archivos (N de 6 como máximo): …
Fallo inicial: <test> — <motivo>
Verde: dotnet test — N pasan, 0 fallan · build sin warnings · format OK
Criterios: [x] CA-01 — <Test> · [ ] … — pendiente de captura o soak
Desviaciones: …
Decisiones propias: … (/story-done te preguntará si se quedan o se cambian)
Bloqueos: …
```
Última línea:
```
Historia: <ruta> — Implementada | INCOMPLETE — <qué falta> | BLOCKED — <motivo>
Siguiente paso: /revisar-codigo <archivos> <ruta> → [/soak-test si cambió la simulación] → /story-done <ruta>
```
`/revisar-codigo` y `/story-done` los arranca el usuario: se escriben como línea, nunca se ofrecen como opción.
**Si la misma sesión hace la revisión** (sesión sin ventana que encadena implementar, revisar y cerrar), escribe el bloque «Para la historia» de `/revisar-codigo` en la sección `## Revisión de código` de la historia, con su commit, antes de terminar. Si el informe final dice «sugerencias pendientes», esa sección tiene que existir con ellas.
**Piloto:** si es la primera historia de la Base, pregunta al usuario cómo ha ido el ciclo y anota en la memoria del proyecto lo que haya que ajustar en las skills.
