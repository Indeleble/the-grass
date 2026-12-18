# Historia 019b: La cámara en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (019a Implementada e integrada el 2026-12-18; p99 de la 017 resuelto por la 030; permiso P-S concedido el 2026-12-17, D128). /story-readiness del 2026-12-17: sin otra pega
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-019b-camara-en-el-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17 (/story-readiness)

## Contexto
Parte 2 de 3 de la [019](historia-019-escena-del-valle.md): la cámara fija de la 019a pasa a ser la de órbita de `Presentation`, movida con los controles.

**Condición previa: permiso P-S para `src/Game/Valley/`, concedido por el usuario el 2026-12-17 (D128)**; es el mismo de la 019a.
- Con P-S se pueden escribir `CameraNode.cs`, `PivotMarker.cs` y los cambios en `ValleyView.cs` y `Valley.tscn`, y con esta hecha quedan libres de ella la 019c, la 020 y la 026.
- P-S no quita la dependencia de la 019a.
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
- [ ] CA-H019b-5: el relieve no desaparece con la cámara real. Estado de partida: la 027 ya fija `cull_margin` en el adaptador, igual al desplazamiento de media celda (`Terrain3DView.cs:139`), que cubre el desplazamiento **horizontal** del sombreador. Lo que sigue sin comprobar es el punto 4 de la revisión de la 016: que el rango **vertical** con el que Terrain3D recorta no siga a las alturas escritas directamente en la imagen (allí un pico de 200 m no se dibujó; causa UNVERIFIED). Se comprueba primero, sin cambiar nada, con capturas a `distancia_max_m`, a ras de suelo y mirando hacia la ladera más alta del valle:
  - si no falta ningún trozo, se anota con las capturas, se cierra la deuda y `Terrain3DView.cs` no se toca;
  - si falta alguno, se corrige en `Terrain3DView` sin bajar del margen de la 027, se repiten las capturas (antes y después) y se anota la causa si se confirma. `[PREGUNTA: aplicada la recomendada: si hace falta más margen, es un valor técnico del adaptador, con comentario, calculado del rango de alturas de la réplica; no va a data/]`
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
- src/Game/Terrain/Terrain3DView.cs (solo si CA-H019b-5 encuentra trozos que faltan)

5 archivos de producción como máximo, recontados contra `main` en 92144009 (2026-12-17): `src/Game/Valley/` aún no existe (lo crea la 019a); `CameraRig`, `ActionResolver` y `GestureRecognizer` ya están en `src/Presentation/`; 4 si el recorte está bien con el margen de la 027.
**Hash**: no toca simulación; el del día 1 12:00 sigue siendo `b8dd4e089ab7259d`. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: presentación pura: capturas con godot-mcp-runtime y revisión del usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019a](historia-019a-valle-en-pantalla.md) (y por ella, de la 027 y de la remedición del p99 de la 017).
- Ya disponibles: 006a, 006b, 011, 013, 014, 015a y 018.
- Comparte `Terrain3DView.cs` con 027, 028b-1 y 023b: en serie.
- Desbloquea: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md), 020, 026, 028b-2 y herramientas-de-trazado 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
