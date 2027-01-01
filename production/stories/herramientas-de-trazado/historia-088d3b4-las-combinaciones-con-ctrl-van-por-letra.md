# Historia 088d3b4: las combinaciones con Ctrl y las demás letras van por letra

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1047-088d3b3
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-28

## Contexto
Arreglo de la revisión previa `production/informes/revisiones/previa-r1047-088d3b3.md`: la conversión de los controles daba base «posición» a todas las asignaciones, así que en AZERTY Ctrl+Mayús+Z (088d3b3) estaba en la tecla de la W, no cancelaba y movía la cámara.
**Especificación**: `interfaz/camara-y-controles` (aprobada), reglas 15 y 20.
**Ensamblados**: Game y `data/` (solo comentarios) · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [x] Regla 20: las teclas de movimiento (W A S D, Q E R F) van por posición; las demás letras y las combinaciones con Ctrl (entre ellas Ctrl+S y Ctrl+Mayús+Z) van por letra. Dígitos, +, −, teclas F, Intro, Supr, Tab, AvPág, RePág y º siguen por posición.
- [x] Regla 20: en AZERTY Ctrl+Mayús+Z es la tecla física `KeyW` y en QWERTZ la `KeyY`; las teclas que escriben otra letra no cancelan.
- [x] Regla 20: las asignaciones de la base pasan el validador con las tablas de QWERTY, AZERTY y QWERTZ.
- [x] Regla 15: una tecla de movimiento con los modificadores exactos de una acción del perfil activo es de esa acción y no mueve la cámara (AZERTY, herramienta de terreno, Ctrl+Mayús+Z).
- [x] Regla 15: si el perfil activo no tiene acción con esos modificadores, la tecla sigue moviendo la cámara.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Valley/ControlsDataConversion.cs (la base de cada asignación según la regla 20)
- src/Game/Valley/CameraActions.cs (una tecla de movimiento que el perfil activo reclama no se retiene)
- src/Game/Valley/CameraController.cs (recibe el perfil activo)
- src/Game/Valley/CameraNode.cs (lo entrega)
- data/game/controls/controls.jsonc (comentarios, hallazgo 2 de la previa)

## Fuera de alcance
El validador de asignaciones en el arranque del juego (regla 16): hoy solo lo ejercen los tests.

## Dependencias
- Depende de: [088d3b3](historia-088d3b3-ctrl-mayus-z-cancela-el-encargo-de-terreno.md) (misma rama).

## Evidencias
**Tipo**: Integración · **Exigido**: test antes y prueba en el juego.
**Fallo inicial** (`7d38134be`; `dotnet test tests/Presentation.Tests` filtrado a las cuatro clases tocadas, `-m:1`; 16 fallan, 79 pasan):
- `BaseData_CtrlShiftZ_FollowsTheLetterOfTheLayout` (AZERTY y QWERTZ, 4 casos) → `Assert.Equal() Failure` (`Expected: True, Actual: False` y al revés).
- `Convert_BaseData_NamesTheOtherLettersByTheirLetter` → `Expected: (Letter, "z"), Actual: (Position, "KeyZ")`.
- `KeyChanged_MovementKeyWithModifiers_…` (terreno, `z`) → `Expected: False, Actual: True` (la cámara avanzaba).

**Verde final** (`b8d10201d`): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3364 pasan, Simulation 11052 pasan y 1 omitida, 0 fallan. Lentas de Content en Release: 381 pasan. Sin hash ni más lentas: en `data/` solo cambian comentarios de `data/game/controls/**` y `src/Simulation` no se toca.

**Pendiente en el juego (para la principal, con el MCP de Godot), con la distribución AZERTY en Windows:**
1. Partida nueva, T, Excavar, confirmar una zanja y Ctrl+Mayús+Z (tecla rotulada Z): se cancela y la cámara no avanza.
2. Sin herramienta, la tecla rotulada Z sigue avanzando la cámara; M (a la derecha de la L) cambia el modo en planta en Trazar.
3. En QWERTY, C, T, G, B, I, M, X y Ctrl+Mayús+Z hacen lo de siempre.

## Revisión de código
Autorrevisión de `b8d10201d` (no sustituye el repaso del revisor). Sin defectos encontrados.
- La base sale de la regla 20 en la conversión, sin campo nuevo en `data/` ni cambio de esquema: es un comportamiento fijo, no un valor de diseño.
- La cámara solo descarta una tecla de movimiento que el perfil activo resuelve como pulsación; soltar se procesa siempre.
- El paso del perfil desde `CameraNode` no tiene test unitario (nodo de Godot): lo cubre la prueba 1.

**Decisiones propias**
- Sin base por asignación en `controls.schema.json`, que proponía la previa: la regla 20 la determina por la tecla y los modificadores.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
