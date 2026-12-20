# Historia 064: Validación visual automática del trazado de caminos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (decisión del usuario 2026-12-20: carpeta `tests/visual/` autorizada; objetivo: automatizar lo máximo y que la principal gaste los mínimos tokens)
> **Capa**: Presentación (Game, solo de desarrollo) + herramientas
> **Tipo**: Visual / herramienta
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: las capturas `caminosmal2`, `3` y `4` (usuario) mostraron que mirar el trazado a mano es lento y que se puede juzgar una compilación vieja (diagnóstico `production/informes/diagnosticos/diagnostico-caminosmal3-2026-12-20.md`). **Qué hace**: un modo de desarrollo del propio juego que, sin intervención y sin modelo, monta una serie fija de trazados, toma una captura de cada uno, vuelca el estado del plano en JSON, compara con una referencia aprobada y escribe un informe corto. Solo si algo difiere se mira la imagen.
**Diseño** (el MCP de Godot no sirve para esto: lo manejan las herramientas del asistente, no un script): el juego se lanza con `--road-scenarios` (como `ValleyFrameProbe`, `--` en la línea de órdenes), un ejecutor de escenarios inyecta `InputEvent` reales (clics sobre el terreno con la cámara fijada cenital y en perspectiva), espera fotogramas, guarda `viewport.get_texture().get_image()` y el JSON, compara con `tests/visual/referencias/` y sale con código distinto de 0 si hay diferencias. `tools/captura-caminos.ps1` lo lanza, comprueba antes que la compilación de Godot es posterior al último commit de `src/` (si no, compila), y resume el resultado en ≤ 15 líneas.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); CA de las historias 018a, 039, 040, 057. **ADR**: ADR-0011 (Presentation en el hilo principal).

## Criterios de aceptación
- [ ] CA-H064-1: `--road-scenarios` es solo de desarrollo (nada en la partida normal; ni referencias a Godot en Simulation); semilla, hora (06:00, en pausa) y cámara fijas por escenario; dos ejecuciones dan las mismas capturas dentro de la tolerancia.
- [ ] CA-H064-2: los escenarios se definen en datos (`tests/visual/escenarios.jsonc`: nombre, cámara, lista de clics en coordenadas de mundo o de pantalla, esperas) y cubren: quiebros de 30° a 150°, un quiebro agudo rechazado, dos trazos que se cruzan (y en ladera), extremo sobre un nodo, trazos paralelos muy juntos, trazo demasiado corto, camino largo, cerca del río, deshacer y descartar.
- [ ] CA-H064-3: por escenario se escribe un JSON con el número de piezas, la clase de cada parte (`Unknown/Buildable/Adjusted/NotBuildable`), los motivos y si hay fallo de corte; las aserciones numéricas viven en `tests/visual/esperado/*.json` y se comparan sin imagen.
- [ ] CA-H064-4: comparación de imagen con tolerancia (porcentaje de píxeles que difieren más de un umbral, ambos en datos); informe `production/informes/capturas/auto/<fecha>/resumen.md` (≤ 15 líneas: escenario, OK/difiere, % de diferencia) y las imágenes que difieren junto a su referencia.
- [ ] CA-H064-5: `tools/captura-caminos.ps1` comprueba que la compilación de Godot es posterior al último commit que toca `src/` y, si no, compila; `-Aprobar <escenario>` promueve la captura a referencia.
- [ ] CA-H064-6 (el usuario): primera ejecución revisada por el usuario; las referencias se fijan solo con su visto bueno.

## Archivos
Producción (a recontar contra `main`; máximo 5): `src/Game/Valley/RoadScenarioRunner.cs` (nuevo, ejecutor), `src/Game/Valley/ValleyView.cs` (arranque del modo por argumento), `src/Presentation/Tools/PlanStateDump.cs` (nuevo, volcado a JSON del estado sin Godot, con test), y de herramientas: `tools/captura-caminos.ps1`, `tests/visual/escenarios.jsonc`, `tests/visual/README.md`.

## Fuera de alcance
Tomar capturas desde un worktree con el MCP (no se enlaza); capturas de otras herramientas (Terreno); soak.

## Dependencias
- Depende de: nada para la geometría; la clase por parte y el panel llegan con la 018b-1b (los escenarios la vuelcan como `Unknown` hasta entonces). En serie con la 018b-1b y la 063 por `ValleyView.cs`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
