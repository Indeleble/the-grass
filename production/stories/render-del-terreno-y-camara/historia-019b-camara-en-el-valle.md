# Historia 019b: La cámara en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a la 019a; permiso P-S pendiente de confirmar por el usuario)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019b-camara-en-el-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte 2 de 3 de la [019](historia-019-escena-del-valle.md): la cámara fija de la 019a pasa a ser la de órbita de `Presentation`, movida con los controles.

**Condición previa**: `[PREGUNTA]` permiso para `src/Game/Valley/`, **pendiente de confirmar por el usuario** (el mismo de la 019a).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–7 y requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): el recorrido a mano de los controles (CA-46b es de la 020)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D6; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: la lógica de cámara está en `Presentation`; `Game` copia la cámara efectiva y su recorte a `Camera3D`.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Camera3D` (`near`, `far`), `Control.MouseFilter`, margen de recorte de Terrain3D (comprobar el nombre en el complemento instalado)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la cámara de Godot copia la de `Presentation`.
- Prohibido: lógica de cámara en `Game`; reservar memoria por fotograma en `_Process`; nombrar tipos de Terrain3D fuera del adaptador.
- Límite: 60 fps a 1080p en el equipo de desarrollo (se mide en la 019c).

## Criterios de aceptación
- [ ] CA-H019b-1: al aparecer el terreno, la vista es la del punto de inicio de `data/game/camera/` (captura).
- [ ] CA-H019b-2: con entrada simulada (godot-mcp-runtime): W, arrastre derecho, Q, R, arrastre central y rueda cambian cada uno el valor de cámara que le toca (lectura antes y después, anotada en el informe). Cubre la comprobación visual que la 018 dejó aplazada a la 019.
- [ ] CA-H019b-3: mientras se orbita se ve la marca del pivote (captura), y al soltar deja de verse.
- [ ] CA-H019b-4: ningún nodo de la escena se queda los clics ni la rueda: los controles de CA-H019b-2 actúan con el puntero sobre el terreno en el centro y en las cuatro esquinas de la ventana (punto 4 de la revisión de la 018, `MouseFilter.Ignore`).
- [ ] CA-H019b-5: deuda de `cull_margin` (punto 4 de la revisión de la 016). `Terrain3DView` fija el margen de recorte de modo que el relieve no desaparezca: capturas a `distancia_max_m`, a ras de suelo y mirando hacia la ladera más alta del valle, antes y después, sin trozos que falten. Se anota la causa si se confirma. `[PREGUNTA: aplicada la recomendada: el margen es un valor técnico del adaptador, con comentario que lo justifica, calculado del rango de alturas de la réplica; no va a data/]`
- [ ] CA-H019b-6: la altura bajo la cámara y el pivote salen de `TerrainHeightSampler` sobre la réplica de la 019a: acercándose a una ladera, la cámara no atraviesa el terreno dibujado (captura).
- [ ] CA-H019b-7: capturas en `production/informes/capturas/` revisadas por el usuario.

## Notas de implementación
- Cableado: `GodotInputAdapter` → `ActionResolver` y `GestureRecognizer` → `CameraRig`; cámara efectiva y recorte de `Presentation` → `Camera3D`.
- Controles, distribuciones y cámara salen de `BaseGameContent` por lo que expone `HostedGame` (019a).
- `TheGrass.Game.Input` oculta `Godot.Input` dentro de `TheGrass.Game` (punto 3 de la revisión de la 018).

## Fuera de alcance
- Medidas de p99 y fps (019c), colores, faldón, niebla, agua, caminos, plantas, interfaz.

## Archivos
- src/Game/Valley/CameraNode.cs (nuevo)
- src/Game/Valley/PivotMarker.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/Valley/Valley.tscn (de 019a)
- src/Game/Terrain/Terrain3DView.cs

5 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime y revisión del usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019a](historia-019a-valle-en-pantalla.md) (y por ella, de la 027 y de la remedición del p99 de la 017).
- Ya disponibles: 006a, 006b, 011, 013, 014, 015a y 018.
- Comparte `Terrain3DView.cs` con 027, 028b y 023b: en serie.
- Desbloquea: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md), 020 y 026.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
