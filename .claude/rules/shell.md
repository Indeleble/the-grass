# Reglas: comandos de shell y acceso a ficheros

Se aplican siempre, en la sesión principal y en los subagentes.

- Leer, escribir y editar ficheros con Read, Write y Edit. Buscar con Glob y Grep. No usar `cat`, `head`, `type`, `Get-Content`, `echo >>`, `tee` ni `Set-Content` para eso.
- En Bash y PowerShell, rutas siempre literales y completas. Nada de variables (`$C`, `$env:X`), `$(...)`, comillas invertidas ni comodines construidos en la ruta. El bloqueo `blockReadsOutsideWorkingDirectories`/`blockWritesOutsideWorkingDirectories` no puede comprobar una ruta que se calcula al ejecutar y pide confirmación al usuario, incluso en modo bypass.
- Un comando por llamada. No encadenar con `;`, `&&` ni `|` operaciones sobre ficheros distintos. Si hacen falta varias, lanzar varias llamadas en paralelo.
- La shell queda para lo que no tiene herramienta propia: `dotnet`, `git`, Godot headless y `SimCli`.
