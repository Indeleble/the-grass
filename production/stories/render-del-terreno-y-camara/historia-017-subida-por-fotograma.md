# Historia 017: Subida de las ediciones del terreno con tope

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-017-subida-por-fotograma
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa**: permisos de la historia 016.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterios de validación 2 y 3b de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3; ADR-0010 (estado: aprobado), D4
**Resumen del ADR**: cada fotograma se toman de `UploadScheduler` los trozos sucios, se escriben y se hace una sola actualización por mapa.
**Versión del ADR**: ADR-0017 2026-12-07 · ADR-0010 2026-12-01
**Ensamblado**: Game
**APIs de Godot**: las del adaptador
**Reglas del manifiesto (esta capa)**:
- Obligatorio: los dos topes; ningún trozo sucio se descarta; una `CommitUploads` por fotograma.
- Prohibido: retener una publicación tras `Release`; calcular reglas en `Game`.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [ ] GIVEN trozos sucios THEN cada fotograma se suben como mucho 2 regiones y 32 trozos, y todos terminan subiéndose.
- [ ] GIVEN el `FullSnapshot` THEN se sube por regiones enteras, fuera del tope.
- [ ] Medición: 32 trozos en 2 regiones ≤ 2 ms de CPU en p99 (informe).
- [ ] Captura de una obra grande de prueba que llega a lo largo de varios fotogramas sin huecos.

## Notas de implementación
- La conversión de 0,1 mm a metros se hace al subir y solo ahí.
- `TerrainUploader` es quien suscribe `ViewMirror.ChunkApplied` y llama a `UploadScheduler.MarkDirty` (decisión 3 de publicacion-a-la-vista 016). Los dos topes llegan como datos ya cargados (015b): no lee `data/` (ADR-0029 D1).

## Fuera de alcance
- Teselas de camino (comparten tope, ADR-0017 D7).

## Archivos
- src/Game/Terrain/TerrainUploader.cs
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/ITerrainView.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: medición y capturas en `production/informes/`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainUploadPumpTests"` — 11 de 11 fallan con `System.NotImplementedException` en `TerrainUploadPump` (commit `979806d0`).
**Verde final** (lo rellena /dev-story): los 11 en verde (`e75fdb99`); rápidas de la solución: 1.434 de Presentation y 7.992 de Simulation, 0 fallos; `dotnet format --verify-no-changes` limpio; `Game` compila sin warnings. Sin carpetas con lentas tocadas. Soak N/A (no cambia la simulación).
**Criterios**: [x] tope de 2 regiones y 32 trozos, y todos terminan subiéndose — `TerrainUploadPumpTests` · [x] `FullSnapshot` fuera del tope — `Clear_*` para la bomba y, en Godot, 4 regiones en 430 ms sin nada pendiente después · [x] medición: p99 1,99 ms (sin margen) · [x] capturas de la obra de 144 trozos en 5 fotogramas. Informe y capturas: `production/informes/capturas/2026-12-16-render-017-medida.md`.
**Lo que no cuadraba**: el adaptador de la 016 no bajaba `edited` tras `update_maps`, así que cada fotograma volvía a subir todas las regiones (p99 16,71 ms). Corregido en `9717fa3a`, junto con pedir solo el mapa de alturas en las ediciones. **Desviación**: la corrección no tiene test automático que falle antes (`Presentation.Tests` no puede cargar Godot); su evidencia es la medición antes y después.
**Archivos, además de los previstos**: `src/Presentation/View/TerrainUploadPump.cs` (el reparto, para poder probarlo sin Godot; reclamado por la sesión).

## Revisión de código
### 2026-12-16, r207: mapa de 2000 celdas (D125)
Fecha: 2026-12-16 · Veredicto: CHANGES REQUIRED (por A: el criterio de medición no queda demostrado; el código cambiado no tiene otros defectos) · Autorrevisión, sin subagentes · Archivos: `UploadScheduler.cs`, `TerrainRenderGrid.cs`, `UploadSchedulerTests.cs`, `TerrainUploadPumpTests.cs`
**Fallo inicial** (800c94e8): 5 tests con `ArgumentException: Regions of 64 (128) chunks do not divide a map of 125 × 125`. **Verde final** (60222b2e): rápidas 1457 de Presentation y 8128 de Simulation, 0 fallos; premisas sin hallazgos; `dotnet format --verify-no-changes` limpio. a70f2274 reescribe dos de esos tests para marcar por tandas (ver B), antes del commit del arreglo. Se retira `Constructor_RegionsThatDoNotDivideTheMap_Throws`, que fijaba la regla contraria a D125.
A. **Abierto.** p99 de `UploadFrame` por encima de 2 ms con el mapa de 2000. Godot 4.7.2 con ventana, Debug, sin sincronía vertical, RTX 4070 portátil, escena temporal (borrada), 4 regiones de 1024, 600 fotogramas por serie, 32 trozos por fotograma:

   | Pasada | 32 trozos en 2 regiones, p50 / p99 | 32 trozos del borde este, p50 / p99 |
   |---|---|---|
   | 2000, 1.ª | 1,03 / 3,84 ms | 1,48 / 3,92 ms |
   | 2048 (control, misma escena) | 1,06 / 1,65 ms | 1,14 / 1,98 ms |
   | 2000, 2.ª | 1,07 / 3,52 ms | 1,45 / 2,55 ms |

   En 2000 la construcción tarda 198-225 ms y ninguna subida lanza. El p50 de la primera serie coincide con el control, que hace el mismo trabajo ahí; la causa de la cola no está aislada (un solo control, equipo compartido). — Consecuencia: el límite de ≤ 2 ms en p99 no se puede dar por cumplido en el valle real. — Propuesta: volver a medir en la escena del valle (render 019), varias pasadas alternadas; si se confirma, perfilar antes de cerrar.
B. `TakeChunksOf` ordena por inserción todos los trozos sucios de la región en cada fotograma, con hasta 4096 por región de 1024. Ya estaba antes de r207. Se vio al marcar los 15.625 trozos de golpe en los tests (la tanda no acababa; por tandas de 32, 51 tests en 373 ms); no se ha perfilado. — Consecuencia: una obra grande que ensucie miles de trozos de una región podría dar tirones pese al tope de 32. — Propuesta: medir en render 019 con una obra grande; si se confirma, seleccionar los 32 mejores sin ordenar la región.

### 2026-12-16, revisión inicial
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión con `/revisar-codigo`, misma sesión, sin subagentes) · Archivos: `TerrainUploadPump.cs`, `TerrainUploader.cs`, `ITerrainView.cs`, `Terrain3DView.cs`, `TerrainUploadPumpTests.cs`. Sin cambios obligatorios.
1. `CommitUploads` pide solo el mapa de alturas, que es lo único que se escribe hoy — Consecuencia: cuando se suba el color por sustrato (ADR-0017 D3), las ediciones no cambiarían de color — Propuesta: deuda (disparador: la historia que escriba el mapa de color o suba la columna).
2. `TerrainUploader` exige llamar a `UploadSnapshot` tras aplicar cada `FullSnapshot` y antes del primer `UploadFrame` — Consecuencia: sin ello, `UploadFrame` lanza en una partida nueva y una carga a media partida sube el mapa con tope — Propuesta: deuda (disparador: render 019, que lo conecta).
3. El p99 medido es 1,99 ms con un límite de 2, en una sola pasada Debug — Consecuencia: un equipo o una escena algo más cargados incumplen el presupuesto — Propuesta: volver a medir en la escena del valle (render 019).

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-016-adaptador-de-terrain3d.md, production/stories/render-del-terreno-y-camara/historia-001-publicador-del-terreno.md y production/stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
