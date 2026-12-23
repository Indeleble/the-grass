# Historia 088a: Datos de la herramienta de terreno: paso de altura, área mínima y sus teclas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r680)

## Contexto
**Origen**: plan del MVP, H3. La herramienta de terreno necesita dos parámetros de la especificación que no están en `data/` y las teclas de subir y bajar la cota.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Parámetros»: `paso_altura_m` (0,25; rango 0,05–1; regla 19) y `area_min_m2` (4; rango 1–50; casos límite); `interfaz/camara-y-controles` (aprobada), tabla de la regla 15: «Herramientas, común (3)»: AvPág RePág, subir y bajar un paso.
**Pruebas**: CA-58 (el valor de 0,25 m que usa).
**Requisitos**: ninguno propio.
**ADR**: ADR-0007 (aprobado), parámetros en `data/` y datos de presentación fuera del hash (decisión 11); ADR-0026 (aprobado), nombres en inglés.
**Ensamblado**: Content · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `bb8ae57a`)
- `data/game/tools/drawing.jsonc` y su esquema guardan los parámetros del imán y de las guías; `DrawingToolBinding` (`src/Content/DrawingToolBinding.cs:9-40`) los convierte en `DrawingToolParameters`, como tabla de presentación (fuera del hash).
- `data/game/controls/controls.jsonc:36-41` tiene los contextos `global` (1), `camera` (2) y `draw` (4); no hay contexto de nivel 3 ni acciones de altura. Los perfiles `terrain_*` (`:52-57`) solo llevan `global` y `camera`.

## Criterios de aceptación
- [ ] `drawing.jsonc` tiene `height_step_m: 0.25` y `min_area_m2: 4`, con rango en el esquema (0,05–1 y 1–50) y `x-class`; `DrawingToolParameters` los da. `[PREGUNTA: aplicada la recomendada: nombres ingleses propuestos; el glosario no los tiene y la principal añade sus filas]`. Test antes que la implementación (aserción que falla: `Assert.Equal(0.25, parameters.HeightStepM)`).
- [ ] Un valor fuera de rango (0,04 y 51) no carga, con el error de esquema de siempre (un caso por parámetro).
- [ ] `drawing.jsonc` tiene `default_wall_material: "stone"`, el material con el que la herramienta dibuja el muro libre (088d), con `x-ref` a las claves de `wall_materials` de `data/world/terraforming/terraforming.jsonc` (hoy `wood` y `stone`, con su `max_wall_height_m`) y no a los recursos en general; un id que no es material de muro no carga (así 088d no lo rechaza luego con `unknown_wall_material`). `DrawingToolBinding` lee esa tabla de otro archivo de datos: es lectura de una tabla de simulación para una tabla de presentación y no mete la de presentación en el hash; el test de la suma de contenido lo comprueba. `[PREGUNTA: aplicada la recomendada: parámetro nuevo que la especificación no tiene (la regla 9 habla de «material del muro» como opción recordada, sin valor inicial); piedra porque sube hasta 3 m y la madera solo 1,5 m; la opción para cambiarlo llega con la barra de opciones]`
- [ ] `controls.jsonc` tiene el contexto `tools` (nivel 3) con `height_step_up` (PageUp) y `height_step_down` (PageDown), y los perfiles `terrain_excavate`, `terrain_fill` y `terrain_wall` lo incluyen; el test de los controles por defecto sigue en verde (sin teclas repetidas en un mismo perfil). `[PREGUNTA: aplicada la recomendada: solo los tres perfiles que usa H3; los demás lo reciben con su subherramienta]`
- [ ] La suma de contenido (hash de datos) no cambia: las dos tablas son de presentación.

## Archivos
Producción: 4 (≤ 5).
- data/game/tools/drawing.jsonc
- data/game/tools/drawing.schema.json
- src/Content/DrawingToolBinding.cs
- data/game/controls/controls.jsonc
Tests: los de `DrawingToolBinding` y de los controles por defecto que ya existen, con los casos nuevos.

## Fuera de alcance
- `ancho_trazo_min_m`/`ancho_trazo_max_m` y `separacion_bordes_min_m` (modo lineal y plano inclinado, fuera de H3).
- Las teclas de escribir la cota (N) y del cuentagotas (P) en el terreno: fuera de H3 (ver 088b).

## Deuda
- `comprobar-deuda.ps1`: solo CARPETA de `src/Content/` (TD-028, TD-120, TD-123, TD-127, TD-238-240, TD-283, TD-293, TD-324, TD-327, TD-386, TD-392-395, TD-406, TD-422, TD-524); ninguna de `DrawingToolBinding.cs`. TD-386 (sin marca de presentación para parámetros sueltos) no aplica: es una tabla.

## Qué cambia en el hash, la huella y el soak
Nada: datos de presentación. Sin soak. Si cambió `data/`, la sesión pasa también las lentas de `Content`, `Session` y `SimCli` (`.claude/rules/sesiones.md`).

## Dependencias
- Depende de: nada.
- Desbloquea: 088b, 088c.
- En paralelo con: 086 y 087.

## Evidencias
**Tipo**: Datos · **Exigido**: test de carga y de esquema en verde (el fallo inicial se anota igual, con su aserción).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
