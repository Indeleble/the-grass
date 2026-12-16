# Historia 017: Carpeta de usuario propia y barrido de temporales al arrancar

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r3-guardado
> **Versión del manifiesto**: 2026-12-06b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), regla 24 y caso 10
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-36 (parte de arranque: el archivo a medias no aparece) y CA-32 (parte de carpeta: el guardado anterior y los demás archivos no se tocan)
**Requisitos**: TR-guardado-007
**ADR**: ADR-0025 — Archivos de guardado (estado: aprobado, 2026-12-06), D1 y D4; ADR-0012 — Guardado y carga (estado: aprobado), D7
**Resumen del ADR**: `Game` activa la carpeta de usuario propia de Godot (`%APPDATA%\The Grass`) y guarda en `user://saves/`; resuelve la ruta absoluta una vez y la pasa al resto. Al arrancar, `Game` barre en esa carpeta, sin entrar en subcarpetas, los archivos que cumplen el patrón exacto del temporal; un fallo al borrar uno se ignora. La lista solo toma archivos que `IsSaveFile` acepta.
**Versión del ADR**: 2026-12-06 (ADR-0025)
**Ensamblado**: Game (usa `Content`: `src/Content/Saves/` de la historia 009)
**APIs de Godot**: verificadas el 2026-12-11 con Godot 4.7.2 headless: `application/config/use_custom_user_dir`, `custom_user_dir_name` y `ProjectSettings.GlobalizePath("user://saves")`.
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo guardado pasa por `AtomicFileWrite`; la ruta se resuelve en `Game` una vez, a ruta absoluta, y se pasa al resto.
- Prohibido: rutas, carpetas o nombres de archivo en `Simulation`; que el barrido borre algo que no cumpla el patrón exacto del temporal o entre en subcarpetas.
- Límite: solo Windows se comprueba en el MVP (decisión A9).

## Criterios de aceptación
- [x] CA-36 (arranque): GIVEN la carpeta `saves` con un guardado válido y un temporal huérfano (`<archivo>.tgsave.<token>.tmp`) dejado por una escritura interrumpida WHEN arranca el juego THEN el temporal se borra, la lista no lo muestra y el guardado válido sigue cargable e intacto. — `AtomicFileWriteTests` + ejecución headless
- [x] Barrido acotado (ADR-0025 D4): GIVEN en `saves` un archivo que no cumple el patrón exacto del temporal (p. ej. `notas.txt`, `x.tgsave`, `x.tgsave.tmp` sin token) y una subcarpeta con un temporal dentro WHEN arranca el juego THEN no se borra ninguno de ellos. Un temporal que no se puede borrar (abierto o de solo lectura) no impide el arranque. — `DeleteOrphanTemporaries_*`
- [x] Carpeta propia (ADR-0025 D1): GIVEN `project.godot` WHEN se arranca en Windows THEN `use_custom_user_dir` es `true`, `custom_user_dir_name` es `The Grass`, la carpeta de partidas es `%APPDATA%\The Grass\saves`, se crea si no existe y `Game` la resuelve una sola vez a ruta absoluta (comprobado con una ejecución headless de Godot que escribe la ruta resuelta). — `GameUserFolderSettingsTests` + ejecución headless
- [x] CA-32 (carpeta): GIVEN archivos de partida en `saves` WHEN arranca el juego THEN el barrido no borra ni mueve ningún guardado (`.tgsave`). — `DeleteOrphanTemporaries_RemovesOnlyTheExactTemporaryPatternAndSkipsSubfolders`
- [x] Determinismo: no toca la simulación.
- [x] Rendimiento: sin impacto esperado — un único listado de carpeta al arrancar.

## Notas de implementación
- ADR-0025 D1: ajustes `application/config/use_custom_user_dir = true` y `custom_user_dir_name = "The Grass"`; subcarpeta `saves`. SimCli no usa esta carpeta: recibe la ruta por parámetro.
- ADR-0025 D4: el barrido lo implementa la historia 009 en `Content`; esta historia solo decide cuándo se llama (al arrancar, antes de que exista la lista de partidas) y con qué carpeta, y no traduce errores (los ignora).
- Los literales `The Grass` y `saves` son valores técnicos internos de arranque; el nombre de la carpeta de usuario va en `project.godot`, y `saves` en una constante con comentario que cite ADR-0025 D1.

## Fuera de alcance
- Historia 009: `AtomicFileWrite`, `IsSaveFile`, saneado de nombres y la lógica del barrido.
- Lista de partidas, rotación, diálogos de fallo y mensajes: épica de Presentación del guardado.
- Migrar partidas o mods de la carpeta antigua (`user://` por defecto): la ubicación de `user://mods/` cambia por D1 y se trata en la épica de mods.
- Linux y macOS: no se comprueban en el MVP.

## Archivos
- src/Game/project.godot
- src/Game/SaveFolderBootstrap.cs (nuevo, autoload `SaveFolder`)
- tests/Simulation.Tests/Saves/GameUserFolderSettingsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test escrito antes que la implementación y en verde; comprobación headless de Godot de la ruta resuelta en Windows (salida anotada en el informe).
**Fallo inicial** (commit ee04e0d9): 3 de 3 — `Not found: "config/use_custom_user_dir=true"`, `"config/custom_user_dir_name=…"` y `"SaveFolder=…"`.
**Verde final** (commit 53bdb732; batería completa al cerrar la sesión): 6198 + 697 tests en verde, build sin warnings, format sin cambios.
**Headless** (`APPDATA` redirigido a una carpeta temporal del worktree, con `City.tgsave` y un temporal huérfano sembrados):
```
Saves folder: C:/…/headless-check/appdata/The Grass/saves
New name: city (2).tgsave
Files: ["City.tgsave"]
```

## Desviaciones y decisiones
- El `project.godot` es el de `src/Game/`.
- La clase de arranque es un autoload en la raíz de `src/Game/` (sin carpeta nueva).
- `NewSaveFileName` aplica la comparación sin mayúsculas que pedía la revisión de la 009.
- `[PREGUNTA: aplicada la recomendada]` Si la carpeta no se puede crear o listar, el juego arranca con un aviso técnico; el fallo lo dará el guardado.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SaveFolderBootstrap, project.godot
1. `NewSaveFileName` y el autoload no tienen test automático (solo la ejecución headless) — Consecuencia: una regresión en las mayúsculas o en el orden de arranque pasaría inadvertida — Propuesta: deuda (disparador: lista de partidas o primera infraestructura de tests de `Game`).

## Dependencias
- Depende de: `production/stories/guardado-y-carga/historia-009-escritura-en-temporal-y-renombrado.md` (debe estar Hecha e integrada)
- Desbloquea: guardado mínimo en el juego y lista de partidas (épica de Presentación del guardado)

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
