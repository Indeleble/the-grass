# Historia 030: Subida del terreno sin asignaciones

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r263-render-030-sin-asignacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La [017](historia-017-subida-por-fotograma.md) no cumple su límite de ≤ 2 ms en p99 de `TerrainUploader.UploadFrame` (2,9 a 3,4 ms en Debug y en Release). El diagnóstico del 2026-12-18 ([medida](../../informes/capturas/2026-12-16-render-017-medida.md), «Release y diagnóstico de la cola») atribuye la cola al recolector de gen0: `UploadFrame` asigna 3 504 B por fotograma. Autorizada por el usuario el 2026-12-18. Bloquea el CA-H019a-0 de la [019a](historia-019a-valle-en-pantalla.md).

**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura» (envío al render)
**Pruebas**: criterio de validación 2 de ADR-0017
**Requisitos**: TR-terra-001, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3
**Resumen del ADR**: cada fotograma se suben como mucho 2 regiones y 32 trozos, con una sola actualización por mapa y ≤ 2 ms de CPU en p99.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Game (y Presentation solo si hiciera falta el planificador)
**APIs de Godot**: `GodotObject.Set`/`Call` con `StringName` y `Variant[]` guardados en campos
**Reglas del manifiesto (esta capa)**:
- Obligatorio: no se reserva memoria por fotograma (`.claude/rules/game.md`); los dos topes; una `CommitUploads` por fotograma.
- Prohibido: reglas en `Game`; rebajar el límite de 2 ms.
- Límite: subidas ≤ 2 ms de CPU por fotograma (p99).

## Criterios de aceptación
- [x] CA-H030-1: en régimen estable, `TerrainUploader.UploadFrame` asigna **0 B por fotograma** (medido con `GC.GetAllocatedBytesForCurrentThread()` alrededor de la llamada, en los 600 fotogramas de la escena de medida: 2048 × 2048 celdas de 2 m, 4 regiones, topes 2 regiones y 32 trozos, 32 trozos editados por fotograma). Antes: 3 504 B.
- [x] CA-H030-2: en esos 600 fotogramas, las recolecciones de gen0 dentro del tramo cronometrado (`GC.CollectionCount(0)` antes y después) son 0. **Cumple con la partida ya creada (0 en doce pasadas); no mientras `SessionHost` genera el mundo en segundo plano (6 a 22 dentro, provocadas por ese hilo).** `[PREGUNTA: aplicada la recomendada: el régimen estable es con la partida creada, que es cuando el valle sube terreno]`
- [x] CA-H030-3: el camino que no es de Godot (`TerrainUploadPump` y `UploadScheduler`) asigna 0 B en 600 fotogramas con la forma de la escena medida. Test xUnit en `Presentation.Tests`.
- [x] CA-H030-4: remedida en Release, tres pasadas: p50, p99, máx., B por fotograma y recolecciones dentro, en la sección «Tras la 030» del informe de la medida. Si las tres cumplen ≤ 2 ms en p99, se marca el CA-H019a-0. Si no, el límite no se toca: se informa con la medida y una propuesta.

## Notas de implementación
- Lo mínimo que consiga el límite: no se rehace el diseño de la subida.
- El origen de cada asignación se busca con un perfil por llamada, no se supone.
- El planificador solo se toca si, sin recolecciones, el p99 sigue sobre 2 ms.

## Fuera de alcance
- Compilación exportada (el motor de la medida es el del editor).
- La ordenación por inserción de `TakeChunksOf` con miles de trozos sucios (punto B de la revisión r207 de la 017).

## Archivos
- src/Game/Terrain/Terrain3DView.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: medición en `production/informes/capturas/`.
**Fallo inicial** (lo rellena /dev-story): medida en Godot (Release) antes del arreglo: `bytes/frame: min 3504 median 3504 max 3504`, esperaba 0 (CA-H030-1), y 1 a 7 recolecciones de gen0 dentro de `UploadFrame` por pasada, esperaba 0 (CA-H030-2). **Desviación**: el test xUnit de CA-H030-3 (`UploadFrame_TheMeasuredSceneOverSixHundredFrames_AllocatesNothingOutsideTheTarget`, commit `aa2d8f0c`, anterior al arreglo) sale verde desde el principio, porque la bomba y el planificador ya no asignaban; el adaptador no tiene test automático que falle antes (`Presentation.Tests` no puede cargar Godot, igual que en la 017): su evidencia es la medida.
**Verde final** (lo rellena /dev-story): commit `660ebc4d`. Godot (Release): `bytes/frame: min 0 median 0 max 0` en todas las pasadas; con la partida creada, 0 recolecciones dentro y p99 de 0,70 a 1,42 ms en doce pasadas (límite 2 ms). Rápidas: `dotnet test TheGrass.sln --filter "Category!=Slow&FullyQualifiedName~Presentation"`, 1.523 de Presentation y 29 de Simulation, 0 fallos; `Game` compila sin warnings; `dotnet format --verify-no-changes` limpio; `tools/comprobar-premisas.ps1 -Ruta src/Game/Terrain`: sin hallazgos. Sin carpetas con lentas tocadas. Soak N/A (no cambia la simulación). Informe: `production/informes/capturas/2026-12-16-render-017-medida.md`, «Tras la 030 (2026-12-18)».
**Lo que no cuadraba**: la cola del p99 no venía de la basura de `UploadFrame` (2 MB en 600 fotogramas) sino de la generación del mundo en segundo plano durante la medida (560 a 700 MB). Con la partida creada, el código anterior también cumplía (p99 0,84 a 1,01 ms). El arreglo deja 0 B y quita la recolección propia (máximo de 7 a 10 ms a unos 4 ms).

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión con `/revisar-codigo`, una pasada, misma sesión, sin subagentes; tras el filtro: premisas sin hallazgos y rápidas en verde) · Archivos: `Terrain3DView.cs`, `TerrainUploadPumpTests.cs`. Sin cambios obligatorios.
1. Ningún test automático vigila las asignaciones del adaptador: solo las ve la escena temporal de medida — Consecuencia: otra llamada al motor con el nombre como texto (por ejemplo al subir colores, 028b-1) vuelve a meter basura por fotograma sin que nada falle — Propuesta: deuda (disparador: 019c, presupuesto de fotograma del valle: que su medida anote B por fotograma de `UploadFrame`).
2. El CA-H019a-0 se medía mientras `SessionHost` generaba el mundo — Consecuencia: cualquier medida de CPU por fotograma tomada antes de que exista la partida incluye pausas del recolector ajenas a lo medido — Propuesta: las escenas de medida esperan a `SessionHost.Game` (aplicado en esta; anotarlo en la 019c).
3. Con la simulación corriendo, 2 o 3 fotogramas de 600 gastan ~1 MB y de 3 a 12 ms dentro de `UploadFrame`, de origen sin confirmar (hipótesis: llamadas del agua al hilo de render) — Consecuencia: a 5x o 50x podrían superar el 1 % de los fotogramas y romper el p99 — Propuesta: medir en la 019c con la simulación a 5x y 50x.

## Dependencias
- Depende de: [017](historia-017-subida-por-fotograma.md)
- Desbloquea: CA-H019a-0 de la [019a](historia-019a-valle-en-pantalla.md)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo): capturas pendientes (016, 017, 027, 019a, 019b-3, 019b-4) aceptadas por el usuario; bateria 2026-12-18 PASS
