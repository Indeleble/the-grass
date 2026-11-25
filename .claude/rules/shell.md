# Reglas: comandos de shell y acceso a ficheros

Se aplican siempre, en todas las sesiones (la principal y las de `.claude/rules/sesiones.md`) y en los subagentes.

- Leer, escribir y editar ficheros con Read, Write y Edit. Buscar con Glob y Grep. No usar `cat`, `head`, `type`, `Get-Content`, `echo >>`, `tee` ni `Set-Content` para eso.
- En Bash y PowerShell, rutas siempre literales y completas. Nada de variables (`$C`, `$env:X`), `$(...)`, comillas invertidas ni comodines construidos en la ruta. El bloqueo `blockReadsOutsideWorkingDirectories`/`blockWritesOutsideWorkingDirectories` no puede comprobar una ruta que se calcula al ejecutar y pide confirmación al usuario, incluso en modo bypass.
- Un comando por llamada. No encadenar con `;`, `&&` ni `|` operaciones sobre ficheros distintos. Si hacen falta varias, lanzar varias llamadas en paralelo.
- La shell queda para lo que no tiene herramienta propia: `dotnet`, `git`, Godot headless, `SimCli` y los reclamos de sesión (`tools/reclamos.ps1`, ver `sesiones.md`).
- En un worktree, la ruta completa es la del propio worktree (`C:\GameDev\The Grass\.claude\worktrees\<nombre>\...`), no la de la sesión principal.
