# The Grass

City builder en Godot 4 + C#. Inspiración: Workers & Resources: Soviet Republic, Banished, SimCity.
Sistemas núcleo: economía, IA de ciudadanos, recursos, agua y energía, mapa procedural.

## Roles
- El usuario dirige el diseño y la arquitectura. Tú ejecutas tareas acotadas.
- Antes de crear un sistema, dependencia o carpeta nueva: pregunta.
- `docs/00-vision/descripcion-del-juego.md` es del usuario. Solo la sesión principal la edita, y solo cuando el usuario lo pide explícitamente; los agentes y las skills nunca la editan, solo proponen.
- Los documentos con `estado: aprobado` y este archivo solo se cambian con aprobación explícita.
- Lo ambiguo no se inventa: se marca `[PREGUNTA]` y se pregunta.

## Ecosistema
- Usa solo los skills, agentes, hooks y MCP de este proyecto. Si ves alguno que no esté en `.claude/` ni en `.mcp.json`, no lo uses y avisa al usuario.

## Arquitectura (no negociable)
- `src/Simulation`: C# puro. Prohibido referenciar Godot.
- `src/Game`: solo presentación. Lee el estado de la simulación y le envía comandos.
- Simulación determinista: RNG con semilla inyectada; sin DateTime ni Random globales.
- Balance en `data/`, nunca valores hardcodeados.
- El ECS (Arch o Friflo, u otro) se decide en un ADR aprobado por el usuario. No lo elijas tú.

## Datos y mods
- Contenido y parámetros en datos: todo valor de balance, parámetro de diseño y definición de contenido (edificios, cultivos, recursos, materiales...) vive en `data/`, con esquema validado e IDs estables de texto. El código define comportamientos, no valores. Excepciones, con comentario que las justifique: constantes universales y valores técnicos internos.
- Los datos no contienen lógica. Se validan al arrancar y se convierten a estructuras tipadas.
- El juego admite mods de datos, de recursos y de código (ensamblados C#). Los mods de código solo referencian `TheGrass.ModApi` (API pública y con versión), nunca Godot ni lo interno de `Simulation`.
- Un mod no modifica el estado directamente: envía comandos. Un guardado registra los mods y sus versiones.

## Arquitectura a partir del diseño
- La arquitectura se deriva de la descripción del juego y de las especificaciones aprobadas, nunca al revés. Cada ADR cita los requisitos que lo motivan.
- No se programa un sistema sin especificación aprobada y sin los ADR que le afectan aprobados.

## Calidad de código
- TDD: primero un test que falle, escrito desde los criterios de aceptación de la historia. Ejecútalo y comprueba que falla por la razón esperada. Después implementa lo mínimo para pasarlo y refactoriza con los tests en verde. Tu informe muestra el fallo inicial. Excepciones: prototipos (se descartan y no pasan a `src/`) y presentación pura o shaders (se verifican con captura).
- Código limpio: nombres que dicen la intención, funciones pequeñas con una sola responsabilidad, sin duplicación, sin números de diseño en el código (van a `data/`), comentarios solo para explicar el porqué, dependencias hacia abstracciones. `.editorconfig`, analizadores y `dotnet format` son obligatorios.
- Los refactors van en commits separados de los cambios funcionales.

## Flujo de trabajo
GDD -> ADR -> épica -> historia -> /dev-story -> /revisar-codigo -> /story-done.
- Una historia por rama; commits pequeños.
- Si una tarea toca más de 6 archivos (los de test no cuentan) o sale del alcance de la historia: para y consulta.
- Haz /clear entre historias.
- Una historia no está hecha hasta `/story-done`; las sesiones sin ventana se cierran en lote (`/story-done lote <épica>`). Con 20 o más sin cerrar, se cierra un lote antes de repartir trabajo nuevo (`.claude/rules/sesiones.md`).
- Excepción: una sesión en paralelo sin ventana puede hacer seguidas hasta 2 historias del mismo módulo (3 si son muy pequeñas), según «Cadenas de historias» de `.claude/rules/sesiones.md`.

## Sesiones en paralelo
- La sesión principal (`tools\claude-grass.cmd`, en `main`) reparte el trabajo con `/repartir`, da los prompts de las demás sesiones, integra sus ramas con `/integrar` y es la única que escribe lo compartido: índices, agregados, visión, configuración y memoria.
- Cada sesión en paralelo (`tools\claude-grass.cmd <nombre>`) trabaja en su worktree y su rama `sesion/<nombre>`, reclama antes de escribir y termina con un informe para la principal.
- Reglas completas: `.claude/rules/sesiones.md`. Las hace cumplir el hook `reclamos.ps1`.

## Definición de hecho
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Entorno
- Proyecto: `C:\GameDev\The Grass`.
- Godot 4.7.2 stable (mono, C#), ejecutables en `C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64`.

## Comandos
- Build: `dotnet build`
- Tests: `dotnet test TheGrass.sln`
- Simulación headless: `dotnet run --project tools/SimCli -c Release -- --seed <n> --days <n>` (siempre en Release; ver «Tiempos» en `.claude/rules/sesiones.md`)

## Idioma
- Conversación, documentos de diseño, ADR, historias e informes: en español.
- Todo lo técnico, solo en inglés británico (salvo los nombres que imponen las API de .NET, Godot o librerías): código y comentarios; carpetas, archivos, claves y valores de `data/`; marcas de esquema; manifiesto y operaciones de mods; IDs de texto (contenido, procesos, comandos, propósitos de azar, avisos); secciones del guardado; SimCli; errores y diagnósticos. Los documentos citan esos identificadores en inglés (convención: ADR-0026; glosario: `docs/20-arquitectura/glosario-de-identificadores.md`).
- El texto que ve el jugador no se escribe en el código ni en los datos de simulación: va en archivos de idioma, `data/locale/<lang>/` (ADR-0027). Inglés es el idioma de referencia y de respaldo; el juego sale con inglés y español.
