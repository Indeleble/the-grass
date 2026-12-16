# Historia 019: Escena del valle con cámara

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: L
> **Rama**: historia/render-del-terreno-y-camara-019-escena-del-valle
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permiso del usuario para la carpeta `src/Game/Valley/` (escena principal).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 1–7 y requisitos visuales
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): el recorrido a mano de los controles (CA-46b es de la historia 020)
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D6; ADR-0019 (estado: aprobado), lo mínimo de luz; ADR-0029 (estado: aprobado), D1
**Resumen del ADR**: `Game` compone: datos → `Presentation`, publicaciones → réplica → terreno, cámara efectiva → `Camera3D`.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game
**APIs de Godot**: `Camera3D` (`near`, `far`), `DirectionalLight3D`, `WorldEnvironment`
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la cámara de Godot copia la de `Presentation`.
- Prohibido: lógica de cámara en `Game`.
- Límite: 60 fps a 1080p en el equipo de desarrollo.

## Criterios de aceptación
- [ ] Al arrancar se ve el valle generado (o, si la composición de la partida aún no existe, un relieve de prueba) desde el punto de inicio.
- [ ] Con entrada simulada (godot-mcp-runtime): W, arrastre derecho, Q, R, arrastre central y rueda cambian cada uno el valor de cámara que le toca (lectura antes y después, anotada en el informe).
- [ ] Mientras se orbita se ve la marca del pivote (captura).

## Notas de implementación
- La luz es provisional; la épica de luz y ciclo es aparte.
- Cableado de presentación que hace esta historia: `GodotInputAdapter` → `ActionResolver` y `GestureRecognizer` → `CameraRig`; cámara efectiva y recorte de `Presentation` → `Camera3D`; publicaciones → `ViewMirror` → `TerrainUploader` → `Terrain3DView`.
- Raíz de composición (ADR-0029): `Game` no carga `data/` con lista propia ni construye el mundo. Los datos de presentación (controles, distribuciones, cámara, terreno dibujado) salen de `BaseGameContent` (montaje 004 y 006a/015a); la partida, de `SessionHost` (montaje 013), que monta `GameSession` con su `TerrainPublisher` (montaje 010a).
- `[PREGUNTA: aplicada la recomendada: se permite el relieve de prueba mientras no haya composición de partida]`

## Fuera de alcance
- Agua, caminos, plantas, interfaz.

## Archivos
- src/Game/Valley/Valley.tscn
- src/Game/Valley/ValleyView.cs
- src/Game/Valley/CameraNode.cs
- src/Game/project.godot

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas con godot-mcp-runtime y revisión del usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historias 006a, 006b, 011, 013, 014, 015a, 015b, 016, 017, 018 y 027 (media celda del terreno: va antes que esta) de `production/stories/render-del-terreno-y-camara/` y production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Para el valle real (sin ellas, relieve de prueba): production/stories/montaje/historia-013-game-monta-con-hilo.md y la generación del mapa. La 013 y esta tocan `src/Game/project.godot`: en serie.
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
