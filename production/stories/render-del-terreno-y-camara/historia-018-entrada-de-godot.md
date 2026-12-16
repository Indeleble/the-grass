# Historia 018: Adaptador de la entrada de Godot

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-018-entrada-de-godot
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permiso del usuario para la carpeta `src/Game/Input/`.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15 y 20, casos límite
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-34, CA-41, CA-41b en el motor
**Requisitos**: TR-camara-002, TR-camara-007
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: `Game` solo traduce eventos del motor a la entrada de `Presentation`.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Game
**APIs de Godot**: `InputEventKey` (código físico y letra), `InputEventMouseButton`, `InputEventMouseMotion`, notificación de pérdida de foco, `Control.focus_mode`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin lógica de decisión en `Game`.
- Prohibido: usar el `InputMap` del motor para la asignación.
- Límite: ninguno.

## Criterios de aceptación
- [x] Cada tecla llega con código físico, código lógico y modificadores; la rueda con su fracción.
- [x] Un evento sobre un control de la interfaz no llega a la cámara; un control con foco no se queda con Espacio, Tab ni flechas, salvo un campo de texto.
- [x] Al perder el foco la ventana se envía la liberación de todo lo mantenido.

## Notas de implementación
- Comprobar con la documentación de Godot 4.7 (Context7) cómo se obtiene la letra según la distribución.

## Fuera de alcance
- Ayuda de controles y nombres de teclas.

## Archivos
- src/Game/Input/GodotInputAdapter.cs
- src/Game/Input/KeyCodeMap.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: prueba con entrada simulada por godot-mcp-runtime, descrita en el informe.
**Fallo inicial** (lo rellena /dev-story): escena sonda temporal (`src/Game/Input/Probe/`, borrada) con el adaptador vacío; `simulate_input` envió W y un clic y la sonda no registró nada.
**Verde final** (lo rellena /dev-story): 2026-12-14, con `godot-mcp-runtime` en modo `attach` (Godot lanzado aparte, con tiempo máximo, y cerrado). Build sin warnings, `dotnet format` limpio, pruebas rápidas 1363 + 7772 en verde. Soak N/A (no cambia la simulación).
- Teclas: llegan con código, letra y Ctrl/Mayús; `KeyW` con Ctrl y letra `z` (AZERTY, evento inyectado); Alt derecho como `AltRight`; el eco no se repite.
- Rueda: `-0.25` con `Factor` 0,25 (inyectada); sobre un panel no llega (sin la comprobación del control bajo el cursor sí llegaba).
- Interfaz: un clic en un botón no da pulsación a la cámara; un arrastre empezado fuera sigue entregando movimiento y suelta sobre el panel.
- Foco: con un botón enfocado, Espacio, Tab y flecha llegan al juego y no activan el botón; en un campo de texto se escribe "a b" y Tab cambia de control.
- Pérdida de foco (notificación enviada al adaptador): sueltan `KeyW` y `AltRight` y después `FocusLost`; la suelta real posterior no repite.
- No comprobado: una distribución AZERTY real del sistema ni el cambio de ventana real.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Game/Input/GodotInputAdapter.cs`, `KeyCodeMap.cs` (revisión propia, sin subagentes)
1. `[PREGUNTA: aplicada la recomendada]` Intro sigue siendo del control con foco, como dice el criterio (Espacio, Tab, flechas); la especificación (Pendiente de arquitectura) nombra también Intro — Consecuencia: con un botón enfocado, Intro lo activa y además llega al juego (doble acción) — Propuesta: deuda (disparador: primera interfaz con botones enfocables).
2. Los nombres de tecla de `KeyCodeMap` son los que debe usar la asignación de `data/` — Consecuencia: una asignación con otro nombre no actúa nunca — Propuesta: deuda (disparador: historia 006a, `KnownInputs`).
3. El espacio de nombres `TheGrass.Game.Input` oculta `Godot.Input` dentro de `TheGrass.Game` — Consecuencia: quien escriba `Input.X` en `Game` no compila; hay que poner `Godot.Input` — Propuesta: deuda (disparador: historia 019).
4. Todo control que no ignore el ratón cuenta como interfaz — Consecuencia: un nodo raíz a pantalla completa de la escena del valle dejaría la cámara sin clics ni rueda — Propuesta: deuda (disparador: historia 019, `MouseFilter.Ignore`).
5. Sin tests automáticos: `Game` no tiene proyecto de pruebas y la sonda no se guarda — Consecuencia: una regresión del adaptador solo se ve a mano — Propuesta: deuda (disparador: recorrido de controles de la historia 019).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-004-resolutor-de-acciones.md y production/stories/render-del-terreno-y-camara/historia-005-gestos-de-raton.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
