# Historia 023c: Los caminos de la partida en el valle

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a 023b y 019b-3; la 029 está Implementada y herramientas 013a Hecha; permiso P-S concedido el 2026-12-17, D128). /story-readiness del 2026-12-18 contra `main` en 10f30d6c: 3 archivos de producción recontados (`ValleyTerrainFeed.cs` solo recibe hoy `ViewMirror`: añadir la entrada de la red es parte de la historia). Sin hash montado ni soak. Pide capturas con semilla anotada revisadas por el usuario
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: historia/render-del-terreno-y-camara-023c-caminos-de-la-partida-en-el-valle
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
Parte 3 de 3 de la [023](historia-023-pintar-los-caminos-en-el-valle.md): la red publicada de la partida pasa por `RoadFieldTracker` (022), la bomba (023a) y el adaptador (023b) dentro de la escena del valle.

**Condición previa**: permiso P-S para `src/Game/Valley/`, **concedido por el usuario el 2026-12-17 (D128)**.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D7; ADR-0010 (estado: aprobado), red publicada como objeto inmutable
**Resumen del ADR**: la vista lee la red publicada y sube solo las teselas que cambian.
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0010 2026-12-01
**Ensamblado**: Game y Presentation
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se lee lo publicado; cada publicación se devuelve con `Release`.
- Prohibido: reglas de caminos en `Game`; reservar memoria por fotograma.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] CA-H023c-1: dada una publicación con la red, `ValleyTerrainFeed` la entrega a `RoadFieldTracker` una vez por versión de la red, y una publicación sin cambios de red no marca teselas. Test antes que la implementación.
- [ ] CA-H023c-2: en el valle generado, con una red de prueba que tiene un camino construido, una unión de tres ramas y un tramo en obra, los tres se ven sobre el terreno sin huecos entre teselas vecinas.
- [ ] CA-H023c-3: al quitar un tramo, su franja desaparece y el terreno recupera su color por sustrato (captura antes y después).
- [ ] CA-H023c-4 (antes CA-H023-6): capturas (cerca, lejos, una unión y una obra), con la semilla anotada, en `production/informes/capturas/` y revisadas por el usuario.

## Notas de implementación
- Comprobar al empezar qué expone la red publicada de herramientas-de-trazado 013. Si hace falta un archivo de producción fuera de los tres listados (por ejemplo en `HostedGame` o en `Simulation`), se recuenta antes de dar la historia por Lista.
- **Cómo se inyecta la red de prueba** (CA-H023c-2 a 4): `RoadFieldSample.cs`, solo `#if DEBUG`, construye en C# un objeto de red publicada (013a) con un camino construido, una unión de tres ramas y un tramo en obra, y el mismo objeto sin un tramo para CA-H023c-3. `ValleyView` expone, también solo en Debug, `ShowSampleRoads(string name)`, que lo entrega a `ValleyTerrainFeed` por la misma entrada que la red de una publicación. La captura lo llama por nombre con `run_script` de godot-mcp-runtime. No hay `PreviewResult` en esta historia. `[PREGUNTA: aplicada la recomendada: muestra compilada solo en Debug, como en herramientas 018a-2, en vez de esperar a poder construir caminos en la partida real]`

## Fuera de alcance
- Construir caminos desde la interfaz (herramientas-de-trazado 018), pasarelas, muros, acequias.

## Archivos
- src/Presentation/View/ValleyTerrainFeed.cs (de 019a)
- src/Game/Valley/ValleyView.cs (de 019a)
- src/Game/Valley/RoadFieldSample.cs (nuevo, solo Debug)

3 archivos de producción contando `ValleyView`, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: test xUnit antes que la implementación para CA-H023c-1; capturas con godot-mcp-runtime revisadas por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [023b](historia-023b-sombreador-de-caminos.md) (y por ella, de la 027), [019b-3](historia-019b-3-camara-en-pantalla.md), [029](historia-029-viewmirror-tolera-capas-que-no-replica.md) (con una región de herramienta abierta, la publicación trae capas que la réplica del valle no tiene) y herramientas-de-trazado 013a (red publicada; en partida real, 013b).
- Comparte `ValleyView.cs` con 019c, 020, 023b, 026, 028b-2 y herramientas-de-trazado 018a-1 y 018b-1: en serie.
- Para verlo en una partida real: montaje 019a, 019b (el tramo llega a `Built`) y 020b, y caminos 010c.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
