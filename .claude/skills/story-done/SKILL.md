---
name: story-done
description: "Cierra una historia terminada: comprueba la Definición de hecho de CLAUDE.md (build sin warnings, tests en verde, test antes que implementación en el historial, soak, captura revisada por el usuario, /revisar-codigo), cada criterio, el alcance y las decisiones propias del agente. Una a una, o en lote por épica (`/story-done lote <épica>`, la forma habitual con sesiones sin ventana). La arranca el usuario o la sesión principal cuando el usuario lo pide (decisión del usuario, 2026-12-24); nada pasa a Hecha sin su sí."
argument-hint: "<ruta-de-historia>"
user-invocable: true
disable-model-invocation: false
allowed-tools: Read, Glob, Grep, Write, Edit, Agent, AskUserQuestion, Bash(powershell -NoProfile -File *comprobar-historia.ps1*), Bash(dotnet build *), Bash(dotnet test *), Bash(dotnet format *), Bash(git status*), Bash(git log *), Bash(git diff *), Bash(git branch*), Bash(git add *), Bash(git commit *), Bash(git switch *), Bash(git merge *)
model: sonnet
---

# Story Done

Cierra una historia: comprueba cada criterio contra pruebas reales, informa de las desviaciones como hechos y marca la historia `Hecha` solo con el sí del usuario.

## Reglas del proyecto
- Lee `CLAUDE.md` (Definición de hecho) y `.claude/rules/production.md`.
- **Nunca arregles nada desde aquí.** Si algo falla, se informa y se pregunta. Arreglar es `/dev-story`.
- Lo que el código *dice* que pasa no prueba lo que el juego *hace*: un criterio de comportamiento se demuestra con un test que pasa, una captura o la respuesta del usuario.

## Modo lote: `/story-done lote <épica>` (decisión del usuario, 2026-12-16)
Es la forma oficial de cerrar historias que vienen de sesiones sin ventana. Cierra todas las `Implementada` de una épica en una pasada, con lo humano en una sola tabla. Sustituye a la fase 2 por historia; el resto de reglas (nunca arreglar desde aquí, nada de cerrar sin el sí del usuario) se mantiene.

**Ahorro de tokens: lo mecánico lo hace un script, no tú.** Ejecuta `powershell -NoProfile -File "C:\GameDev\The Grass\tools\cerrar-lote.ps1" -Epica <épica>` y trabaja solo con su salida (una línea por historia: COMPLETE, NOT ASSESSED o BLOCKED, con el motivo). No leas las fichas enteras: solo las secciones de las que necesites una línea para preguntar al usuario. Los puntos 1 y 2 siguientes describen lo que el script comprueba; no lo repitas a mano. Para cerrar: `… -Epica <épica> -Cerrar <ids> -Notas "<lo que aceptó el usuario>"` (un solo commit; rechaza lo que no sea COMPLETE).
1. **Lista:** las historias `Implementada` de la épica (cabecera de cada ficha, no la tabla). Si son más de 15, hazlas por grupos de la misma carpeta de código.
2. **Mecánico, sin preguntar (lo comprueba `cerrar-lote.ps1`):**
   - `powershell -NoProfile -File "C:\GameDev\The Grass\tools\comprobar-historia.ps1" -Epica <épica>`: evidencias (fallo inicial y verde final) y sección `## Revisión de código`.
   - Batería y soak: no se repiten por historia. Se cita el último registro de `production/informes/baterias/` (commit y fecha) y se comprueba que el código no ha cambiado desde entonces: `git diff --stat <commit del registro> HEAD -- src tests data` vacío. Si ha cambiado, o no hay registro, **NOT ASSESSED** y se pide a la principal que pase la batería (no la pasas tú).
   - Test antes que implementación: `git log --oneline --reverse` de los archivos de `## Archivos` de la historia; el primer `test(...)` va antes del primer `feat/fix`. Excepciones de `CLAUDE.md` (Datos, presentación pura, shaders).
   - Alcance: archivos de `## Archivos` frente a los cambiados; más de 6 de `src` sin la aprobación anotada es **BLOCKED**.
   - Premisas: `using Godot` en `src/Simulation` o `src/ModApi`, `DateTime.Now` o `Random` sin semilla en la simulación, literales de diseño fuera de `data/`.
   - Soak: si la historia cambia la simulación, el registro de soak cita un commit posterior al último de la historia; si no, **NOT ASSESSED** (no es BLOCKED: lo pasa la principal una vez para todo el lote).
3. **Humano, en una sola tabla por épica** (una pregunta por tanda de hasta cuatro): una fila por cosa que el usuario debe responder.
   - **Capturas:** las historias visibles; enséñalas y pregunta «¿las das por buenas?» (`Sí` / `No: <qué>` / `No las he revisado`).
   - **Decisiones propias del agente:** una línea por decisión que el jugador pueda notar (de los informes de las sesiones y las secciones de la ficha). Pregunta por cada grupo: `Todas se quedan` / `Se cambia: <cuál>`.
   - **Criterios sin test** de comportamiento: `Sí, se cumple` / `No` / `Lo compruebo jugando` (DEFERRED).
4. **Informe del lote:** una fila por historia con su veredicto (`COMPLETE`, `COMPLETE WITH NOTES`, `NOT ASSESSED`, `BLOCKED`) y el motivo. Las `BLOCKED` y `NOT ASSESSED` no se cierran; se dice qué las resuelve (casi siempre: una revisión que falta, o la batería y el soak).
5. **Cerrar solo con el sí del usuario** sobre el informe entero (o por filas). Para cada `COMPLETE` / `COMPLETE WITH NOTES` aceptada: fase 6, puntos 1 a 3 (estado `Hecha`, `## Notas de cierre`, fila de la épica y deuda si procede). **Un solo commit por épica** (`docs(<épica>): cierra N historias`), solo con esos archivos. No se fusiona nada: el lote se ejecuta en `main` con el árbol limpio.
6. **Contador:** al terminar, actualiza el recuento de «sin cerrar» de `production/estado.md`.

## Fase 1: La historia
La ruta que se escribe tras el nombre de la skill. Sin ruta: las historias `En curso`; si hay varias, pregunta. Lee la historia entera y localiza su rama.

## Fase 2: Definición de hecho (se ejecuta, no se supone)
**Varias historias seguidas:** build, tests y format (puntos 2 a 4) se pasan una vez y valen para las siguientes mientras no cambie el código. Anota el commit de esa pasada (`git log -1 --format=%h`); antes de reutilizarla, `git status` limpio y `git diff --stat <ese commit> HEAD -- . ':(exclude)production' ':(exclude)docs'` vacío. Si sale algo (otra rama, una fusión, una corrección), se vuelven a pasar. Los puntos 1 y 5 a 8 son de cada historia.

1. **Rama:** estás en la rama de la historia y `git status` está limpio. Si hay cambios sin commit, son trabajo sin terminar: **BLOCKED**.
2. **Build:** `dotnet build` sin warnings.
3. **Tests:** `dotnet test TheGrass.sln` entero, en verde. Un test en cuarentena (`tests/suite-de-regresion.md`) se nombra.
4. **Format:** `dotnet format --verify-no-changes`.
5. **Test antes que implementación:** `git log --oneline --reverse <rama principal>..HEAD`. El primer commit con los tests (`test(…)`) tiene que ir antes que el de la implementación (`feat(…)`), y los refactors ir aparte. La sección Evidencias de la historia tiene el **Fallo inicial** y el **Verde final**. Si falta algo: **BLOCKED** ("el historial no muestra el test antes que la implementación"). Excepciones de `CLAUDE.md`: el tipo Datos, y la presentación pura o los shaders, que se verifican con captura.
6. **Soak:** si la historia cambia la simulación (archivos en `src/Simulation` o `data/`), hace falta un `production/informes/soak/soak-*.md` con veredicto PASS o PASS WITH CONCERNS y **posterior al último commit** de la rama. Si no existe o es anterior: **BLOCKED**, `/soak-test`. Si su veredicto es NOT ASSESSED (por ejemplo, porque aún no existe SimCli): **NOT ASSESSED**, nunca PASS.
7. **Captura:** si cambia lo visible (Visual, UI o `src/Game` con algo que se vea), tiene que haber una captura en `production/informes/evidencias/<epica>-NNN/`. **El revisor es el usuario:** ábrela, enséñasela y pregunta "¿Das por buena esta captura para los criterios X?" (`Sí` / `No: <qué falla>` / `No la he revisado`). Sin captura o sin revisión: **BLOCKED**. "No la he revisado" es NOT ASSESSED.
8. **Revisión de código:** pregunta por el resultado de `/revisar-codigo` sobre estos archivos (APPROVED, APPROVED WITH SUGGESTIONS, CHANGES REQUIRED o no ejecutada). CHANGES REQUIRED: **BLOCKED**. No ejecutada: **BLOCKED** (forma parte de la definición de hecho). Con APPROVED WITH SUGGESTIONS, la historia debe tener la sección `## Revisión de código` con las sugerencias y su consecuencia; si no la tiene, pídelas a quien revisó o repite `/revisar-codigo` y escríbelas tú: sin esa lista no se cierra, porque la deuda se decide sobre ella (fase 5, «anotar como deuda»). Si existe el agente `lead-programmer`, puedes ofrecerle hacer la revisión ahora (que no edite).
8b. **Deuda técnica vencida:** ejecuta `tools/comprobar-deuda.ps1 -Archivos "<archivos de la historia>"` y, de cada deuda EXACTA, comprueba que la historia la pagó (commit `refactor`) o que pasó a historia `Lista`; una deuda EXACTA con el disparador cumplido que sigue en «Espera» es **BLOCKED** hasta darle destino. Al anotar deuda nueva exige archivos concretos (ver «Deuda técnica: nada se escapa» en `.claude/rules/sesiones.md`).

## Fase 3: Cada criterio
- **Con test:** el test existe, cubre el criterio y pasó en la fase 2. Indica cuál.
- **Visible:** en la captura que el usuario ha revisado.
- **Comportamiento o sensación sin test:** pregunta al usuario, en tandas de hasta cuatro: `Sí, se cumple` / `No` / `Lo compruebo jugando` (DEFERRED, no bloquea) / `No lo he probado` (NOT ASSESSED).
```
| Criterio | Cubierto por | Estado |
| CA-01 | tests/Simulation.Tests/…::<Test> | CUBIERTO |
| CA-02 | production/informes/evidencias/…/01.png (revisada por el usuario) | CUBIERTO |
| CA-03 | — | SIN PROBAR |
```
Un criterio sin probar de Lógica o Integración es **BLOCKED**: la regla de TDD exige un test por criterio.

## Fase 4: Desviaciones y alcance
- **Alcance:** `git diff --name-only <rama principal>..HEAD` comparado con `## Archivos`. Un archivo de más está **FUERA DE ALCANCE**. **Más de 6 archivos** sin contar los de test, salvo que el usuario lo aprobara durante `/dev-story`: **BLOCKED** (`CLAUDE.md`).
- **Premisas:** en los archivos cambiados, `using Godot` o tipos de Godot en Simulation o ModApi (**BLOCKING**); `DateTime.Now` o `Random` sin semilla en la simulación (**BLOCKING**); literales de diseño fuera de `data/` sin comentario que los justifique (**BLOCKING**).
- **Especificación y ADR:** busca en los archivos cambiados los nombres y patrones que la especificación define y que el ADR o el manifiesto prohíben. Contradecirlos es **BLOCKING**; apartarse sin romper nada es **ADVISORY** (decide el usuario).
- **Manifiesto:** si la versión de la historia es anterior a la del manifiesto, **ADVISORY**.

**Decisiones propias del agente.** Al implementar se eligen cosas que el diseño no decía: un valor, un orden dentro del tick, qué pasa en un caso no previsto, un texto en pantalla. Léelas en el informe de `/dev-story` y en los archivos cambiados, comparando con la especificación. Lista cada una que el jugador pueda notar o que otra historia tenga que respetar (una línea y dónde está). La estructura del código y los nombres no cuentan. **Pregunta por cada una** y espera la respuesta: `Se queda` / `Se cambia: <cómo>`.
- Se queda: se anota en la historia al cerrar. **Si es un valor de diseño, debería estar en `data/`;** si además debería estar en la especificación, se anota un `/quick-design` o un `/propagate-design-change` pendiente.
- Se cambia: **BLOCKING**; vuelve a `/dev-story`.

## Fase 5: Informe y veredicto
```
## Cierre de historia: <título>
Ruta · Tipo · Rama · Fecha
### Definición de hecho
Build ✅/❌ · Tests N/N ✅/❌ · Format ✅/❌ · Test antes que implementación ✅/❌ · Soak ✅/❌/N/A · Captura revisada ✅/❌/N/A · /revisar-codigo <resultado>
### Criterios: X de Y (tabla)
### Desviaciones (BLOCKING / ADVISORY / FUERA DE ALCANCE)
### Decisiones propias: se quedan · se cambian
### Verdict: COMPLETE | COMPLETE WITH NOTES | NOT ASSESSED | BLOCKED
```
Gana el primero que se cumple: **BLOCKED** (algo falla o hay un bloqueo) → **NOT ASSESSED** (algo no se pudo comprobar; di qué lo resolvería) → **COMPLETE WITH NOTES** (avisos) → **COMPLETE**.

Pregunta: `Cerrar la historia (recomendado)` / `Cerrar y anotar los avisos como deuda técnica` / `Todavía no, primero arreglo` / `Cerrar igualmente aceptando las desviaciones`. Con BLOCKED o NOT ASSESSED, recomienda "Todavía no". Cerrar una historia bloqueada es decisión del usuario y queda anotado.

## Fase 6: Cerrar (solo con el sí)
1. La historia pasa a `Estado: Hecha` y se actualiza la fecha. Se añade al final:
```markdown
## Notas de cierre
**Cerrada**: <fecha> · **Criterios**: X de Y (aplazados: …) · **Desviaciones**: … · **Evidencias**: <tests, soak, capturas>
**Revisión**: /revisar-codigo <resultado> · **Captura revisada por**: el usuario, <fecha> | N/A
## Decisiones fuera del diseño
- <decisión> (dónde está) · se queda, <fecha> | ninguna
```
2. Si se eligió "anotar como deuda": una fila por aviso con consecuencia en `production/informes/deuda-tecnica.md`, con el formato de `/tech-debt`. Lo marcado «medir con SimCli» va todo a **una sola entrada** abierta «Medir con SimCli»: se añade allí (archivo y qué medir) y solo se crea si no existe. Un defecto real no se anota: se arregla antes de cerrar, salvo que la revisión diga por qué queda como deuda.
3. En la tabla de historias de la épica, el estado pasa a `Hecha`. Si todas sus historias están hechas, propón cerrar la épica.
4. **Commit** del cierre en la rama: `docs(<epica>-NNN): cierra la historia`. Solo los archivos de este cierre, nunca `git add -A`.
5. **Fusión:** pregunta "¿Fusiono `<rama>` en `<rama principal>`?" (`Sí, fusionar` / `Todavía no`). Con el sí: `git switch <principal>` y `git merge --no-ff <rama>`. Nunca `push`, y nunca se borra la rama sin preguntar.

Si se elige "Todavía no": no se toca nada. Se listan los bloqueos y el siguiente paso es `/dev-story <ruta>`.

## Fase 7: Siguiente
- **La siguiente historia:** la primera `Lista` de la épica con sus dependencias Hechas. Si no hay, la épica siguiente de la capa.
- **Piloto TDD:** si era la primera historia de la Base, pregunta qué ha ido mal o ha sobrado en el ciclo (`/dev-story`, `/revisar-codigo` y `/story-done`) y anótalo en la memoria del proyecto para ajustar las skills antes de seguir.
- `/regression-suite update` si la historia corrigió un bug.
```
Verdict: <…> — <ruta>
Historia: cerrada (Hecha) | abierta (<estado>)
Siguiente paso: /story-readiness <siguiente> → /dev-story <siguiente> | <el arreglo>
```
`/dev-story` y `/story-done` los arranca el usuario: se escriben como línea, nunca se ofrecen como opción.
