# Historia 034: Teclas de la cámara con un campo de texto enfocado

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-034-teclas-de-la-camara-con-un-campo-de-texto-enfocado
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
`GodotInputAdapter.HandleKey` emite `KeyPressed` en cada pulsación (`GodotInputAdapter.cs:94-119`) y lo hace en `_Input`, antes que la interfaz; `CameraNode.OnKeyPressed` llama siempre a `_controller.KeyChanged` (`CameraNode.cs:131-138`) y solo las acciones del reloj reciben `TextFieldHasFocus` (`TimeActions.Handle`, línea 136). Escribir «w» o «+» en un `LineEdit` mueve o acerca la cámara. Falta que la cámara respete el mismo aviso.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas de entrada
**Requisitos**: TR-render-001
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D6
**Resumen del ADR**: la entrada se traduce en el adaptador y las reglas de cámara viven en `Presentation`.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game y Presentation (el controlador de la cámara se compila también en los tests)
**APIs de Godot**: Ninguna nueva (`Viewport.GuiGetFocusOwner` ya lo usa el adaptador)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la decisión de ignorar la pulsación se toma en código sin motor, para poder probarla.
- Prohibido: reglas de cámara en el nodo; dejar una tecla «pegada».
- Límite: sin coste por fotograma.

## Criterios de aceptación
- [ ] CA-H034-1: `CameraController.KeyChanged` recibe si hay un campo de texto enfocado; con `textFieldFocused = true` una **pulsación** no mueve ni acerca la cámara (ni `Moves()` ni el zoom por teclas). Tests en `Presentation.Tests/Valley/CameraControllerTests.cs` escritos antes: (a) pulsar la tecla de avanzar con el foco en texto y hacer `Tick` no mueve el pivote; (b) pulsar la de acercar no cambia la distancia.
- [ ] CA-H034-2: **la liberación siempre se procesa**, con o sin campo enfocado: se pulsa una tecla de movimiento, se enfoca el campo, se suelta, y la cámara deja de moverse (sin tecla pegada). Test.
- [ ] CA-H034-3: sin campo enfocado todo se comporta como hoy (los tests existentes de `CameraControllerTests` y `CameraActionsTests` en verde).
- [ ] CA-H034-4: `CameraNode.OnKeyPressed` pasa `_input.TextFieldHasFocus` al controlador y a las acciones del reloj (que ya lo reciben); el adaptador no consume la tecla (el `LineEdit` la sigue recibiendo). Comprobación manual en el valle con un `LineEdit` de prueba en Debug o anotación de que se verificará con el primer panel con campo (`[PREGUNTA: aplicada la recomendada: sin escena de prueba nueva; se anota en la ficha del primer panel con campo de texto]`).

## Notas de implementación
- Parámetro con valor por defecto `false` en `KeyChanged` para no tocar llamadas ni tests existentes (como `overInterface` en `ButtonChanged`).
- El adaptador ya mantiene `_heldKeys` y emite `KeyReleased` aunque el campo tenga el foco: no hace falta tocarlo. Si una tecla se pulsó con el foco en el campo, su `KeyReleased` llega al controlador, que lo ignora sin efecto (la tecla no estaba pulsada en `_actions`).

## Fuera de alcance
- Ratón sobre paneles (ya hay `overInterface` en `ButtonChanged`); atajos del reloj (ya reciben el aviso).

## Archivos
- src/Game/Valley/CameraController.cs
- src/Game/Valley/CameraNode.cs

2 archivos de producción, contados contra `main` en `ba1dad43` el 2026-12-18 (`GodotInputAdapter.cs` no cambia). Test, que no cuenta: `tests/Presentation.Tests/Valley/CameraControllerTests.cs`.
**Hash**: `b8dd4e089ab7259d`, sin cambio (no toca la simulación; sin soak).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (commit `3dbedf96`, firma con el parámetro ya compilando pero ignorado): `KeyChanged_WithATextFieldFocused_DoesNotMoveTheCamera` falla con `Assert.Equal() Failure: Expected: 2000, Actual: 1925` (pivote movido) y `KeyChanged_ZoomKeyWithATextFieldFocused_DoesNotZoom` con `Expected: 150, Actual: 120` (distancia). El de liberación pasa ya (CA-H034-2 es regresión).
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8593 correctas, 0 con error; `comprobar-premisas.ps1` sin hallazgos. Feat `100dbaf0`.
CA-H034-4: verificación manual aplazada al primer panel con campo de texto (`[PREGUNTA: aplicada la recomendada: sin escena de prueba nueva]`).

## Revisión de código
Autorrevisión según `/revisar-codigo` (una pasada, misma sesión): la decisión de ignorar la pulsación vive en `CameraController` (sin motor, probada); el nodo solo pasa el aviso, leído una vez por pulsación y compartido con las acciones del reloj; la liberación siempre se procesa (sin tecla pegada, test); sin números de diseño; test `3dbedf96` antes que feat `100dbaf0`. **Sin cambios obligatorios ni sugerencias.**

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (Hecha) y [018](historia-018-entrada-de-godot.md) (adaptador).
- Comparte `CameraController.cs` y `CameraNode.cs` con la [033](historia-033-reloj-y-camara-sin-asignaciones-por-fotograma.md): en serie.
- Desbloquea: el primer panel con campo de texto.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min); 028b-2 y 031 quedan Implementada (p99 de subida por encima de 2 ms; arreglo decidido: repartir entre fotogramas). Limites de 019c (60 Hz, 25 ms) y medida en el editor confirmados por el usuario el 2026-12-18.
