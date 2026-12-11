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
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46b y el recorrido a mano de los controles
**Requisitos**: TR-render-001, TR-render-002
**ADR**: ADR-0011 (estado: aprobado); ADR-0017 (estado: aprobado), D6; ADR-0019 (estado: aprobado), lo mínimo de luz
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
- [ ] Teclado, arrastres, órbita y zoom mueven la cámara como en sus historias.
- [ ] CA-46b: a `distancia_max_m` se ve el valle entero (captura).
- [ ] Mientras se orbita se ve la marca del pivote.

## Notas de implementación
- La luz es provisional; la épica de luz y ciclo es aparte.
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
- Depende de: historias 006, 011, 013, 014, 015, 016, 017 y 018 de `production/stories/render-del-terreno-y-camara/`; para el valle real, la generación del mapa y la composición de la partida (sin ellas, relieve de prueba)
- Desbloquea: historia 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
