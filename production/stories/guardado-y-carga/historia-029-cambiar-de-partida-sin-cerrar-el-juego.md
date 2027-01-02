# Historia 029: Cambiar de partida sin cerrar el juego

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (028, montaje 049c e hidrología 046b; permiso del usuario para la carpeta nueva `src/Game/Saves/`; archivos contados el 2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Modelo**: Opus, con revisión aparte (hilos y agua en GPU)
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), regla 23 («Cargando» y «Resultado»)
**Pruebas**: `pruebas.md` de la misma carpeta: CA-28 (sin avisos ni cámara)
**ADR**: ADR-0012 (aprobado) D13, ADR-0029 (aprobado), ADR-0001 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: recarga de la escena principal
**Comprobado en el código (2027-01-02)**:
- `SessionHost` tiene una sola partida, creada al arrancar, con un solo `GpuRenderThread`. Al liberar la partida se cierra ese hilo, y una segunda no podría usarlo.
- `ValleyView` se monta una vez y al salir usa `_host.Game`, que tras el cambio ya sería la partida nueva.

## Criterios de aceptación
- [ ] CA-H029g-1: al cargar, la partida en curso queda en pausa e intacta hasta que la nueva está lista; si la carga se rechaza, sigue tal cual.
- [ ] CA-H029g-2: cada partida tiene su propia agua en GPU y su propio hilo de dibujo; al cambiar se libera la vieja sin llamadas pendientes del motor (TD-514).
- [ ] CA-H029g-3: el hilo principal no espera nunca a la simulación ni a la carga; `Game_NeverWaitsForTheSimulation` sigue en verde.
- [ ] CA-H029g-4: la vista se vuelve a montar entera con la partida nueva: terreno, zanjas, muros, caminos, agua, hierba y reloj. Al desmontarse usa su propia partida, no la del anfitrión.
- [ ] CA-H029g-5: mientras carga se ve una línea de fase, sin porcentaje. Cerrar la ventana durante la carga sale sin colgarse.
- [ ] CA-H029g-6: diez cambios seguidos no dejan hilos de simulación vivos ni hacen crecer la memoria de vídeo.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Game/`):
- Saves/GameSwap.cs (nuevo, sin Godot: qué partida está en curso y cuál llega)
- Saves/LoadingLabel.cs (nuevo)
- GameWater.cs (nuevo: el agua y el hilo de dibujo de una partida)
- SessionHost.cs
- Valley/ValleyView.cs

Tests: `tests/Presentation.Tests/Hosting/GameSwapTests.cs` (nuevo). CA-2, 4 y 6, con el juego en marcha.

## Notas de implementación
- Hasta la 033 no hay pantalla: se prueba con una opción de línea de comandos `--load <archivo>`, solo en compilaciones de desarrollo.
- Durante la carga conviven dos partidas en memoria: se anota el pico.

## Dependencias
- Depende de: 028; montaje 049c (mismos `SessionHost.cs` y `ValleyView.cs`, y espera con tope); hidrología 046b (reparte el agua en `SessionHost`).
- Desbloquea: 033.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Antes y después de cargar, con una zanja y un camino hechos.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
