# Historia 088a: Datos de la herramienta de terreno: ancho y profundidad de la zanja, pasos y teclas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-24)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r683: zanja lineal; se mantienen `min_area_m2` y `default_wall_material` de la previa r682; tras la previa r684: ancho mínimo y paso de 2 m, `max_trench_depth_m`, glosario corregido)

## Contexto
**Origen**: plan del MVP, H3, y decisión del usuario del 2026-12-23 (zanja con ancho y profundidad ajustables). La herramienta necesita parámetros de la especificación que no están en `data/` y las teclas de la cota y del ancho. Lo del relleno por área (`min_area_m2`) y del muro (`default_wall_material`) va aquí también: son tres líneas de los mismos archivos y así la 089 y la 088d no vuelven a tocarlos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Parámetros»: `paso_altura_m` (0,25; 0,05–1), `ancho_trazo_min_m` / `ancho_trazo_max_m` (2 / 20; 0,5–50; mínimo y paso de 2 m, cambio admin 2026-12-23) y `ancho_trazo_paso_m` (2), `area_min_m2` (4; 1–50); reglas 9, 18 y 19; `interfaz/camara-y-controles` (aprobada), regla 15, «Herramientas, común (3)»: «AvPág RePág: subir y bajar un paso · Ctrl+rueda o Ctrl+AvPág/RePág: ancho».
**Pruebas**: CA-58 y CA-59b (los valores que usan).
**Requisitos**: ninguno propio.
**ADR**: ADR-0007 (aprobado), parámetros en `data/` y datos de presentación fuera del hash (decisión 11); ADR-0026 (aprobado), nombres en inglés.
**Ensamblado**: Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `7ce90638`)
- `data/game/tools/drawing.jsonc` y su esquema guardan los parámetros del imán y de las guías; `DrawingToolBinding` (`src/Content/DrawingToolBinding.cs`) los convierte en `DrawingToolParameters`, como tabla de presentación (fuera del hash), y hace las comprobaciones cruzadas al arrancar (p. ej. `max_snap_distance_m` ≥ `min_node_spacing_m`).
- `data/game/controls/controls.jsonc` tiene los contextos `global` (1), `camera` (2) y `draw` (4); no hay contexto de nivel 3. Los perfiles `terrain_*` solo llevan `global` y `camera`. El esquema admite `modifiers` y el gesto `wheel` en cualquier asignación.

## Criterios de aceptación
- [ ] `drawing.jsonc` tiene, con rango en el esquema y `x-class`: `height_step_m: 0.25` (0,05–1), `min_stroke_width_m: 2` y `max_stroke_width_m: 20` (0,5–50; nombres del glosario), `stroke_width_step_m: 2` (0,1–5), `default_trench_width_m: 2` y `default_trench_depth_m: 1` (0,05–`max_trench_depth_m`), `max_trench_depth_m: 5` (0,05–20; tope de la profundidad, H6 de la previa r684) y `min_area_m2: 4` (1–50); `DrawingToolParameters` los da. `[PREGUNTA: aplicada la recomendada: `stroke_width_step_m`, el ancho y la profundidad iniciales y `max_trench_depth_m` no están en la especificación; una zanja de 2 m (una celda) y 1 m de hondo, tope de 5 m (la captura de H3 pide ~3 m)]`. `[PREGUNTA: aplicada la recomendada (H1 de la previa r684): el mínimo y el paso del ancho son 2 m, el lado de la celda (`GridResolve.CellSizeMm`), para que lo elegido sea lo que se cava y lo dibujado sean sus celdas; confirmado por el usuario el 2026-12-23 y propagado: la especificación ya dice `ancho_trazo_min_m` 2 y `ancho_trazo_paso_m` 2 (informe `production/informes/cambios-de-diseno/2026-12-23-ancho-minimo-zanja.md`)]`. Los nombres `height_step_m` y `min_area_m2` ya tienen fila en el glosario (`glosario-de-identificadores.md`); las únicas filas nuevas son `default_trench_width_m`, `default_trench_depth_m`, `max_trench_depth_m`, `stroke_width_step_m` y `plan_changes_nothing` (la principal las añade; esta historia no le encarga nada más). Test antes que la implementación (aserción que falla: `Assert.Equal(0.25, parameters.HeightStepM)`).
- [ ] Un valor fuera de rango no carga, con el error de esquema de siempre (un caso por parámetro, en los dos extremos).
- [ ] Comprobaciones cruzadas al arrancar, con su error: `min_stroke_width_m` ≤ `default_trench_width_m` ≤ `max_stroke_width_m`, `default_trench_depth_m` ≥ `height_step_m`, `default_trench_depth_m` ≤ `max_trench_depth_m`, y `min_stroke_width_m` y `stroke_width_step_m` múltiplos de la celda (`GridResolve.CellSizeMm`; si `Content` no puede nombrarla, el múltiplo se comprueba contra un valor técnico con su comentario).
- [ ] `default_wall_material: "stone"`, el material con el que la herramienta dibuja el muro libre (088d), con `x-ref` a las claves de `wall_materials` de `data/world/terraforming/terraforming.jsonc` (hoy `wood` y `stone`) y no a los recursos en general; un id que no es material de muro no carga. `DrawingToolBinding` lee esa tabla de otro archivo de datos sin meter la de presentación en el hash; el test de la suma de contenido lo comprueba. `[PREGUNTA: aplicada la recomendada: piedra porque sube hasta 3 m y la madera solo 1,5 m]`. Nota para quien implemente: si el validador no admite como destino de `x-ref` una clave anidada de otro archivo, ampliarlo es parte de esta historia.
- [ ] `controls.jsonc` tiene el contexto `tools` (nivel 3) con `height_step_up` (PageUp), `height_step_down` (PageDown), `stroke_width_wheel` (Ctrl + `mouse_wheel`, gesto `wheel`), `stroke_width_up` (Ctrl+PageUp) y `stroke_width_down` (Ctrl+PageDown); los perfiles `terrain_excavate`, `terrain_fill` y `terrain_wall` lo incluyen `[PREGUNTA: aplicada la recomendada: solo los tres perfiles que usa H3]`. Test con el resolutor de acciones: en `terrain_excavate`, Ctrl+rueda da `stroke_width_wheel` y la rueda sola sigue dando `zoom_wheel`; el test de los controles por defecto sigue en verde (sin teclas repetidas en un mismo perfil).
- [ ] La suma de contenido (hash de datos) no cambia: las dos tablas son de presentación.

## Archivos
Producción: 4 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/DrawingToolBinding.cs
- data/game/controls/controls.jsonc
Tests: los de `DrawingToolBinding` y de los controles por defecto que ya existen, con los casos nuevos. Si un texto de acción nueva hace falta en `data/locale/*/` para la ayuda de controles (F12), es el quinto y sexto archivo: se para y se consulta.

## Fuera de alcance
- `separacion_bordes_min_m` (plano inclinado, fuera de H3).
- Las teclas de escribir la cota (N) y del cuentagotas (P) en el terreno, la forma (O) y el borde (U): fuera de H3.

## Deuda
- `comprobar-deuda.ps1`: solo CARPETA de `src/Content/` (TD-028, TD-120, TD-123, TD-127, TD-238-240, TD-283, TD-293, TD-324, TD-327, TD-386, TD-392-395, TD-406, TD-422, TD-524); ninguna de `DrawingToolBinding.cs`. TD-386 (sin marca de presentación para parámetros sueltos) no aplica: es una tabla.

## Qué cambia en el hash, la huella y el soak
Nada: datos de presentación. Sin soak. Como cambia `data/`, la sesión pasa también las lentas de `Content`, `Session` y `SimCli` (`.claude/rules/sesiones.md`).

## Dependencias
- Depende de: nada.
- Desbloquea: 088b, 088c, 089b, 088d.
- En paralelo con: 086, 087a, 087 y 088b0.

## Evidencias
**Tipo**: Datos · **Exigido**: test de carga y de esquema en verde (el fallo inicial se anota igual, con su aserción).
**Fallo inicial**: commit `69a4fd27`: `Assert.Equal(0.25, parameters.HeightStepM)` fallaba (el valor era 0 porque el binding rellenaba ceros).
**Verde final**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Drawing|FullyQualifiedName~Controls" -m:1`: 70 superadas; `tests/Presentation.Tests` filtro Controls: 81 superadas. Hash de contenido sin cambios (tablas de presentación). Build sin warnings.
**Batería final (2026-12-23, `-m:1`)**: `TheGrass.sln` filtro `Category!=Slow`: 0 fallos (Simulation 9217 superadas, 1 omitida). Lentas con `xUnit.MaxParallelThreads=4`: Content 381, Session 30, SimCli 27, todas superadas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Revisión de código
Autorrevisión de la sesión (sin subagentes, por norma): las comprobaciones cruzadas (ancho, profundidad, múltiplos de celda, material de muro) están en `DrawingRules`; sin valores de diseño en código. Pendiente la revisión independiente previa a integrar. Se quitó del test de extremos `stroke_width_step_m = 0.1` porque ya no es múltiplo de la celda.

## Notas de cierre
**Cerrada**: 2026-12-24 (cierre en lote) · **Evidencias**: 2026-12-24-bateria.md (commit 61e283c5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: usuario, 2026-12-24: cierra las de logica y datos con las decisiones de las sesiones tal como estan; acepta cerrar con hallazgos abiertos de la epica que no afectan a estas historias
