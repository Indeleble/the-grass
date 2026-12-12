# Historia 020: Faldón, niebla y capturas de lejos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (permisos de las historias 016 y 019)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-020-faldon-niebla-y-capturas
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Condición previa**: permisos de las historias 016 y 019.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales (borde del mapa, «Lejos»)
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46b, CA-46c (sin vegetación ni caminos)
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D6
**Resumen del ADR**: faldón que prolonga el borde con la altura del borde; niebla hasta `distancia_vision_m`.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game
**APIs de Godot**: `ArrayMesh`, `Environment` (niebla)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el faldón se genera una vez al cargar.
- Prohibido: simulación, plantas o agua en el faldón.
- Límite: terreno ≤ 2 ms de GPU a `distancia_max_m`.

## Criterios de aceptación
- [ ] CA-46b: a `distancia_max_m` se ve el valle entero, fuera del mapa se ve el faldón y el borde jugable se distingue (captura).
- [ ] Niebla y pivote: dos capturas de la misma vista, con y sin niebla, a `distancia_inicial_m` y a `distancia_max_m`; en la primera no se aprecia diferencia alrededor del pivote y en la segunda el terreno alrededor del pivote conserva sus colores por sustrato distinguibles (revisión del usuario). `[PREGUNTA: aplicada la recomendada: comparación visual, sin umbral numérico de contraste, que la especificación no fija]`
- [ ] CA-46c: barrido de zoom de 5 m a `distancia_max_m` sin saltos ni costuras (grabación revisada por el usuario).

## Notas de implementación
- La relación entre lo lejano y lo cercano la da `CameraClipping`.

## Fuera de alcance
- Color de la niebla del ciclo de luz (ADR-0019).

## Archivos
- src/Game/Terrain/MapSkirt.cs
- src/Game/Valley/ValleyView.cs
- src/Game/Valley/Valley.tscn

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas y medición en `production/informes/`, revisión del usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-019-escena-del-valle.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
