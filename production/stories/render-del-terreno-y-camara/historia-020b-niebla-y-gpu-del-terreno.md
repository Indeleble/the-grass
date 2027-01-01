# Historia 020b: Niebla, barrido de zoom y GPU del terreno

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (2027-01-01: la [020a](historia-020a-faldon-y-borde-del-mapa.md) está Hecha; comparte `ValleyView.cs`, reclamado hoy por `r1354-calidad-015`). 3 archivos de producción contados contra `main` en `74c2833c` (2026-12-22, sesión r623). La medida de GPU pide la máquina en reposo: una sesión sin ventana la deja anotada como pendiente si no puede
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 2 de 2 de la [020](historia-020-faldon-niebla-y-capturas.md): niebla hasta la distancia de visión, el barrido de zoom de CA-46c y la medida de GPU de terreno y faldón.

**Permiso**: `src/Game/Valley/` (P-S), concedido por el usuario el 2026-12-17 (D128).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales («Lejos»)
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46c (sin vegetación ni caminos)
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D6 (niebla hasta `distancia_vision_m`)
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `Environment` (niebla de profundidad: `fog_mode`, `fog_depth_begin`, `fog_depth_end`), `RenderingServer` / `RenderingDevice` (marcas de tiempo de GPU)
**Reglas del manifiesto (esta capa)**:
- Prohibido: números de diseño en el código; reservar memoria por fotograma.
- Límite: terreno ≤ 2 ms de GPU a la distancia máxima.

## Criterios de aceptación
- [ ] CA-H020b-1 (niebla y pivote): dos capturas de la misma vista, con y sin niebla, a `initial_distance_m` y a la distancia máxima; en la primera no se aprecia diferencia alrededor del pivote y en la segunda el terreno alrededor del pivote conserva sus colores por sustrato distinguibles (revisión del usuario). `[PREGUNTA: aplicada la recomendada: comparación visual, sin umbral numérico de contraste, que la especificación no fija]`
- [ ] CA-H020b-2: la niebla termina en `view_distance_m` de `data/game/camera/` y empieza a la distancia de la cámara a su pivote, que `ValleyView` actualiza solo cuando cambia (sin reservas por fotograma). Su color es el del fondo de `Valley.tscn` (el cielo de hoy), hasta que el ciclo de luz lo lleve (ADR-0019). `[PREGUNTA: aplicada la recomendada: comienzo y fin derivados de la cámara y de `data/`, sin un valor de diseño nuevo]`
- [ ] CA-H020b-3 (CA-46c): barrido de zoom de `min_distance_m` a la distancia máxima sin saltos ni costuras, con el faldón de la 020a (grabación revisada por el usuario).
- [ ] CA-H020b-4 (GPU): a la distancia máxima, a 1080p, sin sincronía vertical y con la máquina en reposo, terreno y faldón juntos cuestan ≤ 2 ms de GPU por fotograma. Tres pasadas de 600 fotogramas con `--terrain-gpu-probe`; se anotan método, equipo, p50 y p99 de cada una y se compara la mediana de los tres p99. `[PREGUNTA: aplicada la recomendada: p99, mediana de las tres pasadas, como en los demás presupuestos por fotograma]` Si no cumple, se propone historia de arreglo (p. ej. agrupar celdas del faldón).

## Notas de implementación
- La sonda de GPU es propia (la de la 019c mide el fotograma entero): `TerrainGpuProbe.cs`, activa solo con un argumento de línea de órdenes, como `ValleyFrameProbe`. Si el motor no permite aislar el pase del terreno, se mide el fotograma de GPU con y sin terreno visible y se anota el método.
- Con la niebla, el `pitch` lejano de la cámara (`pitch_far_distance_m`) no cambia: si la captura de lejos muestra que la niebla tapa el valle entero, se anota para el usuario, no se toca la cámara.

## Fuera de alcance
- Color de la niebla del ciclo de luz (ADR-0019). Faldón y línea del borde (020a).

## Archivos
- src/Game/Valley/Valley.tscn (de 019a: niebla del `Environment`)
- src/Game/Valley/ValleyView.cs (de 019a: comienzo y fin de la niebla, y la sonda)
- src/Game/Terrain/TerrainGpuProbe.cs (nuevo)

3 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas, grabación y medida en `production/informes/`, revisión del usuario (excepción TDD de CLAUDE.md).
**Fallo inicial**: N/A (presentación pura)
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [020a](historia-020a-faldon-y-borde-del-mapa.md).
- Comparte `ValleyView.cs` con 023b-2, 023c, 026 y 036: en serie.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
