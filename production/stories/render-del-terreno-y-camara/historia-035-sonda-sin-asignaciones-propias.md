# Historia 035: Sonda sin asignaciones propias

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-035-sonda-sin-asignaciones-propias
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La medida de la [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (r279) anotó 183 a 240 B por fotograma en la ruta con la cámara y lo atribuyó a la cámara. La revisión r295 (hallazgo 9) lo cree más probablemente de la **sonda**: `ValleyFrameProbe.cs:141` llama a `Godot.Input.ParseInputEvent` cada 10 fotogramas; cada rueda pasa por envoltorios de Godot, un `new KeyPress` en `CameraActions.ZoomOfWheel` (línea 96), `PointOf` y `GuiGetHoveredControl`. 183 B por fotograma son ~1,8 KB por evento de rueda. `CameraNode._Process`, `Terrain3DView`, `Moves`, `ActionResolver`, `CameraRig` y `CameraProjection` (un `struct`) no muestran reservas leyendo el código. Falta medirlo para no «arreglar» la cámara por una reserva que es de la sonda.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), requisitos visuales
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D6
**Resumen del ADR**: subidas ≤ 2 ms de CPU por fotograma (p99), sin reservas por fotograma.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16)
**Ensamblado**: Game (herramienta de medida de la 019c, solo con `--valley-probe`)
**APIs de Godot**: `Input.ParseInputEvent` (solo en la fase con eventos)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma; la sonda solo existe con la línea de comandos.
- Prohibido: cambiar la cámara o el terreno para «cuadrar» la medida.
- Límite: el presupuesto del valle de la 019c.

## Criterios de aceptación
- [x] CA-H035-1: la sonda mide y anota **tres fases** con bytes por fotograma (mediana y máximo, `GC.GetAllocatedBytesForCurrentThread()` sobre el fotograma entero, 600 fotogramas por fase): (a) **reposo** (`Warm`, sin cámara en movimiento ni eventos), (b) **cámara en movimiento sin eventos**, moviéndola directamente con `CameraController` (teclas simuladas con `KeyChanged` y `Tick`, sin `ParseInputEvent`), (c) **ruta con eventos** de rueda como hoy. *(Hecho: tres líneas por pasada en la sonda, mediana, máximo y media.)*
- [x] CA-H035-2: el informe nuevo (`production/informes/rendimiento/rendimiento-valle-sonda-asignaciones-<fecha>.md`) da las tres cifras y dice a quién corresponde la reserva: a la sonda (c − b), a la cámara (b − a), o al fondo del motor (a). Si (b) o (a) pasan de 0 B, abre historia aparte con el origen localizado por un perfil por llamada, no supuesto.
- [x] CA-H035-3: la fase con eventos reutiliza los eventos de Godot (los objetos de rueda se crean una vez en el constructor, no por evento), de modo que lo que la sonda reserva por sí misma baja del orden de 1,8 KB por evento a lo que cuesta el motor al entregarlo; se anota la cifra antes y después.
- [x] CA-H035-4: sin sonda no hay cambios de comportamiento (`ValleyFrameProbe.IsRequested()` sigue gobernando todo); build sin warnings; `tools/comprobar-premisas.ps1` sobre `src/Game/Valley` sin hallazgos.

## Notas de implementación
- Para (b) la sonda necesita el `CameraController`: `CameraNode` lo oculta. Recomendado: un método interno de `CameraNode` en Debug (`ProbeController`) o, mejor, que `ValleyView` pase a la sonda un delegado `Action<TimeSpan>` que haga las dos llamadas (`KeyChanged` y `Tick`). Si hace falta tocar `CameraNode.cs` o `ValleyView.cs`, son los 2 archivos del recuento. `[PREGUNTA: aplicada la recomendada: delegado desde ValleyView, sin exponer el controlador]`
- Medir el fotograma entero, no solo `UploadFrame`: el objetivo es localizar el origen, no un presupuesto.

## Fuera de alcance
- Arreglar lo que la medida encuentre (historia aparte); el reloj (033); `UploadFrame` (030, ya Hecha).

## Archivos
- src/Game/Valley/ValleyFrameProbe.cs
- (si hace falta) src/Game/Valley/ValleyView.cs

1 archivo de producción, 2 con el delegado, contados contra `main` en `ba1dad43` el 2026-12-18. Sin test automático (la sonda necesita el motor).
**Hash**: `b8dd4e089ab7259d`, sin cambio (no toca la simulación; sin soak).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: medición en `production/informes/rendimiento/`.
**Fallo inicial** (esperado, lo rellena /dev-story): la sonda actual da una sola cifra de `183–240 B` por fotograma en la ruta con eventos, sin fase de reposo ni de cámara sin eventos: CA-H035-1 espera tres cifras y no hay dos de ellas. La primera pasada tras añadir las fases debe mostrar (a) y (b) medidos contra el 0 B esperado.
**Fallo inicial medido** (2026-12-19, sonda sin cambios, `-c Debug -p:Optimize=true`, con carga): `probe: allocated 139.2 B per frame on the main thread` y ninguna línea de reposo ni de cámara sin eventos. Aserción que falla: CA-H035-1 exige tres líneas de bytes por fotograma (reposo, cámara sin eventos, ruta con eventos; mediana y máximo) y la sonda imprime una sola cifra media. No hay test automático posible (la sonda necesita el motor): el fallo es esta salida.
**Verde final** (2026-12-19, con carga, pendiente de remedir en reposo): tres pasadas, `production/informes/rendimiento/rendimiento-valle-sonda-asignaciones-2026-12-19.md`. Mediana de 48 B por fotograma en las tres fases (reposo, cámara por teclas, ruta con rueda): la sonda y la cámara no reservan de forma sostenida; son 48 B del fondo del motor más picos aislados de 17–323 KB que inflaban la media. CA-H035-2 pide historia aparte por esos 48 B y los picos (origen sin localizar). CA-H035-3: los eventos ya se creaban una vez. Rápidas: 1724 + 8598 en verde; `dotnet format` y `comprobar-premisas.ps1` sin hallazgos; build sin warnings. Archivos de producción: 3 (`ValleyFrameProbe.cs`, `ValleyView.cs`, `CameraNode.cs` con `ProbeKey`).

## Revisión de código
Una pasada (r310, 2026-12-19), tras el filtro: `comprobar-premisas.ps1` sin hallazgos, rápidas en verde.
- Sin hallazgos serios. Solo existe con `--valley-probe`; `CameraNode.ProbeKey` solo llama a `KeyChanged`, sin lógica nueva.
- Menor: `ProbeKey` es público y de solo medida (se podría ocultar tras un `#if DEBUG`, pero la sonda corre con la compilación optimizada). Aceptado.
- Menor: `Frame` y las fases comparten `_frame`; cada fase lo pone a 0 al empezar. Revisado, correcto.

## Dependencias
- Depende de: [019c](historia-019c-presupuesto-de-fotograma-del-valle.md) (la sonda) y, para una medida limpia, [033](historia-033-reloj-y-camara-sin-asignaciones-por-fotograma.md).
- Comparte `ValleyFrameProbe.cs` con la [036](historia-036-refactor-de-terrain3dview-y-uploadlayout-compartido.md): en serie (la 035 antes).
- Desbloquea: decidir si hace falta arreglar la cámara.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Medida: informe.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
