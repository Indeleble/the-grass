---
name: integrar
description: "Solo en la sesión principal. Integra en main la rama de una sesión en paralelo: comprueba que esté limpia y dentro de sus reclamos, fusiona, hace lo que el informe de la sesión deja para la principal (índices, propagaciones, memoria), libera los reclamos y retira el worktree."
argument-hint: "<nombre de la sesión> [--mantener]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Edit, Write, Bash(git *), PowerShell, Skill, AskUserQuestion
model: sonnet
---

# Integrar

Integra la rama `sesion/<nombre>` en `main` según `.claude/rules/sesiones.md`. Solo se ejecuta en la sesión principal: si `git branch --show-current` no es `main`, para y dilo.

## Vía rápida (la normal)
1. Lee el informe de la sesión **antes** de fusionar y escribe en un archivo temporal las líneas de atribución de commit vigentes.
2. Una sola llamada:
   `powershell -NoProfile -File "C:\GameDev\The Grass\tools\integrar.ps1" -Sesion <nombre> -Resumen "<resumen>" -PieArchivo "<archivo>" [-Epica <epica> -Historias <ids implementadas>]`
3. El script comprueba main y el worktree limpios y los reclamos, fusiona, libera, retira worktree y rama, marca las historias y pasa `validar-docs.ps1`. Código 1: ha parado sin cambiar nada (archivos fuera de reclamos: enséñalos y pregunta antes de repetir con `-PermitirFuera`; conflicto: sigue la sección 2). Código 2: fusionado, pero falló un paso posterior; arregla lo que diga.
4. Sigue con la sección 3. El historial test-antes-que-implementación lo sigues comprobando tú cuando el informe no lo diga.

Las secciones 1, 2 y 4 son el detalle de lo que hace el script y sirven cuando para.

## 1. Comprobar
- `main` está limpia: `git status --short`. Si no, para: primero se hace commit o se aparta lo de la principal.
- El worktree de la sesión está limpio: `git -C "C:/GameDev/The Grass/.claude/worktrees/<nombre>" status --short`. Si no, la sesión no ha terminado: para y dilo.
- Qué trae: `git log --oneline main..sesion/<nombre>` y `git diff --stat main...sesion/<nombre>`.
- Si trae cambios en `docs/` o `production/`: tras fusionar, `tools/validar-docs.ps1` (sin modelo) y arregla lo que rompa.
- Los archivos cambiados están dentro de los reclamos de la sesión (`tools/reclamos.ps1 -Accion listar`) y ninguno es de los reservados a la principal. Si alguno se sale, enséñalo y pregunta antes de seguir.
- El informe de la sesión: si el usuario no lo ha pegado, pídeselo.
- Si toca `src/`, `tests/`, `tools/` o `data/`: el historial de la rama muestra el test antes que la implementación (CLAUDE.md).
- Si toca `src/ModApi/` o `tests/Simulation.Tests/Architecture/modapi-surface.txt`: `powershell -NoProfile -File "C:\GameDev\The Grass\tools\comprobar-superficie-modapi.ps1" -Desde main -Hasta sesion/<nombre>` (ADR-0021 D6; TD-105). Si sale con 1, para: la versión no corresponde al cambio de superficie.

## 2. Fusionar
- `git merge --no-ff sesion/<nombre> -m "Integra la sesión <nombre>: <resumen>"`, con las líneas de atribución de commit vigentes.
- Si hay conflictos, no los resuelvas a ciegas. Muéstralos con su contexto, propón una resolución y aplícala solo con el sí del usuario. Si hay dudas, `git merge --abort`.

## 3. Lo que deja para la principal
Sigue el bloque «Para la principal» del informe, en este orden, y pregunta antes de cada skill que cambie documentos:
- índices y agregados → `/indexar-docs`, si cambió algo en `docs/`;
- propagaciones → `/propagate-design-change`;
- si cambió código → `/smoke-check`;
- memoria → actualízala tú: la sesión no puede escribirla; y pon al día `production/estado.md` (historias hechas, tests, ADR, en curso) con lo que haya cambiado;
- pendiente → anótalo donde corresponda (acciones pendientes de la especificación o memoria) para el próximo `/repartir`.

## 4. Cerrar la sesión
Salvo con `--mantener` (la sesión sigue trabajando, con sus reclamos):
- `powershell -NoProfile -File "C:\GameDev\The Grass\tools\reclamos.ps1" -Accion liberar -Sesion <nombre>`;
- `git worktree remove "C:/GameDev/The Grass/.claude/worktrees/<nombre>"`; si falla porque la sesión sigue abierta, pide al usuario que la cierre;
- `git branch -d sesion/<nombre>`; ya está fusionada, así que `-d` basta.

Si otras sesiones siguen vivas y necesitan lo que se acaba de integrar, di cuál y dale al usuario la línea para ellas: «trae main con `git merge main`».

## 5. Respuesta
- Qué se integró: commits y archivos.
- Qué se hizo de la parte de la principal y qué queda.
- Estado de las sesiones: `tools/reclamos.ps1 -Accion listar`.
- Siguiente: otra `/integrar`, o `/repartir`.
