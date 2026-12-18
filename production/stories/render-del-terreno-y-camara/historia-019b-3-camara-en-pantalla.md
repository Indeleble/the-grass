# Historia 019b-3: La cámara en pantalla

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (019b-2 Implementada e integrada el 2026-12-18; 019a Implementada e integrada el 2026-12-18; permiso P-S concedido el 2026-12-17, D128)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019b-3-camara-en-pantalla
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18 (partida de la 019b)

## Contexto
Parte 3 de 4 de la [019b](historia-019b-camara-en-el-valle.md): la cámara fija de la 019a pasa a ser la de órbita de `Presentation`, movida con los controles. Solo nodos y escena: la lógica es de la [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md).

**Condición previa: permiso P-S para `src/Game/Valley/`, concedido el 2026-12-17 (D128)**; es el de la 019a. Con esta hecha quedan libres de la 019b la 019c, la 020, la 026 de render y la 026 de herramientas (cada una con sus demás dependencias).

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–7 y requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): el recorrido a mano de los controles (CA-46b es de la 020)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (aprobado); ADR-0017 (aprobado), D6; ADR-0029 (aprobado), D1
**Resumen del ADR**: la lógica de cámara está en `Presentation`; `Game` copia la cámara efectiva y su recorte a `Camera3D`.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Camera3D` (`near`, `far`), `Control.MouseFilter`, `GodotInputAdapter` (eventos)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la cámara de Godot copia la de `Presentation`.
- Prohibido: lógica de cámara en `Game`; reservar memoria por fotograma en `_Process`; nombrar tipos de Terrain3D fuera del adaptador.
- Límite: 60 fps a 1080p en el equipo de desarrollo (se mide en la 019c).

## Criterios de aceptación
(copiados de la 019b original, menos CA-H019b-5, que pasa a la 019b-4)
- [ ] CA-H019b-1: al aparecer el terreno, la vista es la del punto de inicio de `data/game/camera/` (captura).
- [ ] CA-H019b-2: con entrada simulada (godot-mcp-runtime): W, arrastre derecho, Q, R, arrastre central y rueda cambian cada uno el valor de cámara que le toca (lectura antes y después, anotada en el informe). Cubre la comprobación visual que la 018 dejó aplazada a la 019.
- [ ] CA-H019b-3: mientras se orbita se ve la marca del pivote (captura), y al soltar deja de verse.
- [ ] CA-H019b-4: ningún nodo de la escena se queda los clics ni la rueda: los controles de CA-H019b-2 actúan con el puntero sobre el terreno en el centro y en las cuatro esquinas de la ventana (punto 4 de la revisión de la 018, `MouseFilter.Ignore`).
- [ ] CA-H019b-6: la altura bajo la cámara y el pivote salen de `TerrainHeightSampler` sobre la réplica de la 019a: acercándose a una ladera, la cámara no atraviesa el terreno dibujado (captura).
- [ ] CA-H019b-7: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- `CameraNode` (hijo de la escena) crea el `CameraController` de la 019b-2 cuando `ValleyView` le da el `TerrainHeightSampler`, el `TerrainHeightLayout` y el contenido de `HostedGame`; se suscribe a los eventos de `GodotInputAdapter` (nodo de la escena); en `_Process` llama a `Tick` y copia `Effective`, el recorte y `Fov` a `Camera3D` sin asignar memoria. `PivotMarker` dibuja la marca en `OrbitPoint`.
- El agua es `WaterCeilingMirror` sin publicar hasta la render 026. `[PREGUNTA: aplicada la recomendada: sin agua la cámara solo respeta el suelo; la 026 de render conecta la publicación]`
- El encuadre inicial de la 019a (`FrameTheValley`, `PlaceCameraSettings`) se sustituye por el estado inicial de `CameraRig.NewGame` / el punto de inicio de `data/game/camera/`; observación 1 de la revisión de la 019a (`_ground!`, `_game!`): se ordena aquí.
- Todos los nodos de la escena que no sean interfaz llevan `MouseFilter.Ignore`.

## Fuera de alcance
- Recorte vertical del relieve (019b-4), medidas de p99 y fps (019c), colores, faldón, niebla, agua, caminos, plantas, interfaz, acciones globales (herramientas 026).

## Archivos
- src/Game/Valley/CameraNode.cs (nuevo)
- src/Game/Valley/PivotMarker.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/Valley/Valley.tscn (de 019a)

4 archivos de producción, recontados el 2026-12-18; la conversión, el mapa de acciones y el controlador están en la 019b-2.
**Hash**: no toca simulación; el del día 1 12:00 no cambia. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime y revisión del usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019b-2](historia-019b-2-conversion-de-datos-y-controlador-de-camara.md) (y por ella, de la 019b-1); [019a](historia-019a-valle-en-pantalla.md) Implementada e integrada.
- Ya disponibles: 006a, 006b, 011, 013, 014, 015a y 018.
- Comparte `ValleyView.cs` en serie con 019c, 028b-2, 020, 023b, 023c y 026.
- Desbloquea: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md), 020, render 026, 028b-2, herramientas-de-trazado 018a-1 y 026 (cableado), y la [019b-4](historia-019b-4-recorte-vertical-del-relieve.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
