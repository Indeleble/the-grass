# Historia 017: Carpeta de usuario propia y barrido de temporales al arrancar

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Lista — la 009 está hecha e integrada (2026-12-06). Ejecutar `/story-readiness`. **Incluir** (sugerencia 1 de la revisión de la 009): el predicado `isTaken` que `Game` pasa a `SaveFiles.NewFileName` compara **sin distinguir mayúsculas** (en Windows `A` y `a` son el mismo archivo).
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/guardado-y-carga-017-carpeta-de-usuario-y-barrido-al-arrancar
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 24 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-36 (parte de arranque: el archivo a medias no aparece) y CA-32 (parte de carpeta: el guardado anterior y los demás archivos no se tocan)
**Requisitos**: TR-guardado-007
**ADR**: ADR-0025 — Archivos de guardado (estado: aprobado, 2026-12-06), D1 y D4; ADR-0012 — Guardado y carga (estado: aprobado), D7
**Resumen del ADR**: `Game` activa la carpeta de usuario propia de Godot (`%APPDATA%\The Grass`) y guarda en `user://saves/`; resuelve la ruta absoluta una vez y la pasa al resto. Al arrancar, `Game` barre en esa carpeta, sin entrar en subcarpetas, los archivos que cumplen el patrón exacto del temporal; un fallo al borrar uno se ignora. La lista solo toma archivos que `IsSaveFile` acepta.
**Versión del ADR**: 2026-12-06 (ADR-0025)
**Ensamblado**: Game (usa `Content`: `src/Content/Saves/` de la historia 009)
**APIs de Godot**: sin verificar en el juego real. Consultadas con Context7 (docs de Godot 4.7): `ProjectSettings` `application/config/use_custom_user_dir` (bool, por defecto `false`; solo efectivo en escritorio) y `application/config/custom_user_dir_name`; en Windows `user://` pasa a `%APPDATA%\[custom_user_dir_name]` (si el nombre está vacío, usa el nombre del proyecto). Para obtener la ruta absoluta: `OS.GetUserDataDir()` o `ProjectSettings.GlobalizePath("user://saves")`. Hay que comprobar al ejecutar `/dev-story` que `%APPDATA%\The Grass` es la carpeta real (CLAUDE.md: APIs sin verificar se marcan).
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo guardado pasa por `AtomicFileWrite`; la ruta se resuelve en `Game` una vez, a ruta absoluta, y se pasa al resto.
- Prohibido: rutas, carpetas o nombres de archivo en `Simulation`; que el barrido borre algo que no cumpla el patrón exacto del temporal o entre en subcarpetas.
- Límite: solo Windows se comprueba en el MVP (decisión A9).

## Criterios de aceptación
- [ ] CA-36 (arranque): GIVEN la carpeta `saves` con un guardado válido y un temporal huérfano (`<archivo>.tgsave.<token>.tmp`) dejado por una escritura interrumpida WHEN arranca el juego THEN el temporal se borra, la lista no lo muestra y el guardado válido sigue cargable e intacto.
- [ ] Barrido acotado (ADR-0025 D4): GIVEN en `saves` un archivo que no cumple el patrón exacto del temporal (p. ej. `notas.txt`, `x.tgsave`, `x.tgsave.tmp` sin token) y una subcarpeta con un temporal dentro WHEN arranca el juego THEN no se borra ninguno de ellos. Un temporal que no se puede borrar (abierto o de solo lectura) no impide el arranque.
- [ ] Carpeta propia (ADR-0025 D1): GIVEN `project.godot` WHEN se arranca en Windows THEN `use_custom_user_dir` es `true`, `custom_user_dir_name` es `The Grass`, la carpeta de partidas es `%APPDATA%\The Grass\saves`, se crea si no existe y `Game` la resuelve una sola vez a ruta absoluta (comprobado con una ejecución headless de Godot que escribe la ruta resuelta).
- [ ] CA-32 (carpeta): GIVEN archivos de partida en `saves` WHEN arranca el juego THEN el barrido no borra ni mueve ningún guardado (`.tgsave`).
- [ ] Determinismo: no toca la simulación.
- [ ] Rendimiento: sin impacto esperado — un único listado de carpeta al arrancar.

## Notas de implementación
- ADR-0025 D1: ajustes `application/config/use_custom_user_dir = true` y `custom_user_dir_name = "The Grass"`; subcarpeta `saves`. SimCli no usa esta carpeta: recibe la ruta por parámetro.
- ADR-0025 D4: el barrido lo implementa la historia 009 en `Content`; esta historia solo decide cuándo se llama (al arrancar, antes de que exista la lista de partidas) y con qué carpeta, y no traduce errores (los ignora).
- Los literales `The Grass` y `saves` son valores técnicos internos de arranque; el nombre de la carpeta de usuario va en `project.godot`, y `saves` en una constante con comentario que cite ADR-0025 D1.
- Si el barrido de la 009 no admite una ruta ya resuelta o no es invocable desde `Game`, para y consulta (no se rehace aquí).
- Puntos que no se deciden aquí: nombre del archivo de arranque y su carpeta en `src/Game/` (ver la estructura existente; no se crea carpeta nueva sin preguntar).

## Fuera de alcance
- Historia 009: `AtomicFileWrite`, `IsSaveFile`, saneado de nombres y la lógica del barrido.
- Lista de partidas, rotación, diálogos de fallo y mensajes: épica de Presentación del guardado.
- Migrar partidas o mods de la carpeta antigua (`user://` por defecto): la ubicación de `user://mods/` cambia por D1 y se trata en la épica de mods.
- Linux y macOS: no se comprueban en el MVP.

## Archivos
*Previstos (4, sin contar tests):*
- `project.godot` (ajustes de carpeta de usuario)
- `src/Game/` — clase de arranque que resuelve la carpeta `saves` y llama al barrido (ruta exacta por decidir al ejecutar `/dev-story`)
- `tests/Simulation.Tests/Saves/` — pruebas del barrido contra una carpeta temporal (si la 009 no las cubre ya con estos casos) y comprobación de los ajustes de `project.godot`

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes que la implementación y en verde; comprobación headless de Godot de la ruta resuelta en Windows (salida anotada en el informe).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: `production/stories/guardado-y-carga/historia-009-escritura-en-temporal-y-renombrado.md` (debe estar Hecha e integrada)
- Desbloquea: guardado mínimo en el juego y lista de partidas (épica de Presentación del guardado)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
