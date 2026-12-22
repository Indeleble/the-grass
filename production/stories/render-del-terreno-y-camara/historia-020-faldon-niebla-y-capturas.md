# Historia 020: Faldón, niebla y capturas de lejos

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Partida (2026-12-22, sesión r623) en [020a](historia-020a-faldon-y-borde-del-mapa.md) (faldón y línea oscura del borde, Lista: 3-4 archivos) y [020b](historia-020b-niebla-y-gpu-del-terreno.md) (niebla, barrido de zoom y GPU: 3 archivos); no se ejecuta, este archivo queda como índice. Motivo: el usuario pidió quitar la línea del borde (revisión del 2026-12-22) y la medida de GPU en reposo no debe retrasarlo. Las dos premisas que la bloqueaban (019b-3 y 028b-2) están en `main`. Antes: Bloqueada (espera a 019b-3 y 028b-2; permiso P-S concedido el 2026-12-17, D128)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-020-faldon-niebla-y-capturas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa**: permiso P-S para `src/Game/Valley/`, **concedido por el usuario el 2026-12-17 (D128)**.
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales (borde del mapa, «Lejos»)
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-46b, CA-46c (sin vegetación ni caminos)
**Requisitos**: TR-render-001
**ADR**: ADR-0017 (estado: aprobado), D6 y nota del 2026-12-16 en D2 (margen de D125)
**Resumen del ADR**: faldón que prolonga el borde con la altura del borde; niebla hasta `distancia_vision_m`.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: `ArrayMesh`, `Environment` (niebla), `RenderingDevice.CaptureTimestamp` (medida)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el faldón se genera una vez al cargar.
- Prohibido: simulación, plantas o agua en el faldón.
- Límite: terreno ≤ 2 ms de GPU a `distancia_max_m`.

## Criterios de aceptación
- [ ] Revisión del usuario del 2026-12-22 (captura `2026-12-18-render-028b-2-borde.png`): en el borde del mapa no se ve la línea oscura fina que hoy se ve arriba y a la izquierda (el canto del terreno en sombra). Captura antes y después desde el mismo sitio. Le molesta: el faldón tiene que quitarla.
- [ ] CA-46b: a `distancia_max_m` se ve el valle entero, fuera del mapa se ve el faldón y el borde jugable se distingue (captura).
- [ ] Niebla y pivote: dos capturas de la misma vista, con y sin niebla, a `distancia_inicial_m` y a `distancia_max_m`; en la primera no se aprecia diferencia alrededor del pivote y en la segunda el terreno alrededor del pivote conserva sus colores por sustrato distinguibles (revisión del usuario). `[PREGUNTA: aplicada la recomendada: comparación visual, sin umbral numérico de contraste, que la especificación no fija]`
- [ ] CA-46c: barrido de zoom de 5 m a `distancia_max_m` sin saltos ni costuras (grabación revisada por el usuario).
- [ ] Margen de D125: las 48 celdas que la rejilla del render (2.048) tiene de más sobre el mapa (2.000) se ven a la altura de la celda del borde y enlazan con el faldón sin escalón, hueco ni parpadeo por superficies coincidentes, en el lado este, en el sur y en la esquina sureste (tres capturas, con la altura del borde anotada). Ni la simulación ni la generación cambian.
- [ ] GPU: a `distancia_max_m`, a 1080p, sin sincronía vertical y con la máquina en reposo, terreno y faldón juntos cuestan ≤ 2 ms de GPU por fotograma. Tres pasadas de 600 fotogramas; se anotan método, equipo, p50 y p99 de cada una. `[PREGUNTA: aplicada la recomendada: se compara el p99, mediana de las tres pasadas, como en los demás presupuestos por fotograma]`

## Notas de implementación
- La relación entre lo lejano y lo cercano la da `CameraClipping`.
- El faldón trabaja sobre el material que dejan la 027 (sombreador) y la 028b-2 (colores).
- La medida de GPU necesita su propia sonda: la de la 019c mide el fotograma entero y no sirve. Va en `TerrainGpuProbe.cs`, con marcas de `RenderingDevice.CaptureTimestamp`, activa solo con un argumento de línea de órdenes. `[PREGUNTA: aplicada la recomendada: la sonda de GPU entre los archivos de esta historia, en vez de hacerla depender de la 019c]`

## Fuera de alcance
- Color de la niebla del ciclo de luz (ADR-0019).

## Archivos
- src/Game/Terrain/MapSkirt.cs (nuevo)
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/Valley/Valley.tscn (de 019a)
- src/Game/Terrain/TerrainGpuProbe.cs (nuevo)

4 archivos de producción.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: capturas y medición en `production/informes/`, revisión del usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [019b-3](historia-019b-3-camara-en-pantalla.md) (valle y cámara en pantalla) y [028b-2](historia-028b-2-colores-por-sustrato-en-el-valle.md) (colores por sustrato, que exige el criterio de niebla).
- Comparte `ValleyView.cs` con 019c, 023b, 023c, 026 y 028b-2: en serie.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
