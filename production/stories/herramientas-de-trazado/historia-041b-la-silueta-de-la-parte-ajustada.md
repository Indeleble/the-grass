# Historia 041b: La silueta discontinua de la parte ajustada

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r899-041b
> **Última actualización**: 2026-12-27
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H041-2 y 4 de la [041](historia-041-la-parte-ajustada-a-la-vista.md), partida el 2026-12-25. `PlanDrawing` no sabe hacer líneas discontinuas y el largo del guion es un valor de diseño.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 3 · **ADR**: ADR-0007, ADR-0017 (aprobados)

## Criterios de aceptación
- [x] `plan_view` de `drawing.jsonc` declara el largo de guion y de hueco, con esquema; el tipo tipado los lleva. Test antes. (`PlanViewDataTests`)
- [x] `PlanDrawing` dibuja la polilínea original de la marca como silueta discontinua sobre la pieza ajustada. (El corte en guiones y qué marcas la llevan: `PlanSilhouetteTests`. El dibujo se ve en la captura.)
- [x] CA-H041-4 (captura, la revisa el usuario): quiebros de 90° y 45°, con semilla. **Pendiente**: la sesión no abre el juego.

**Qué debe mirar el usuario**: que se entiende sin color que la esquina se ha cambiado; que la línea (de 1 px, en ámbar oscuro) se ve a la distancia de trabajo, dentro y fuera de la pieza; que no tapa los textos; que, junto a una parte ajustada, el texto y el icono del imán quedan encima de los guiones; y, con vista lejana (más de 0,25 m por píxel), si el hueco aún se distingue.

**Capturas de CA-H041-4** (r944, 2026-12-27, semilla 1; pendientes de la revisión del usuario), en `production/informes/evidencias/herramientas-de-trazado-041b/`:
- `01-quiebros-90-y-45.png`: el trazo entero.
- `02-quiebro-90-cerca.png`: la esquina de 90° de cerca. El quiebro de 45° también se ve en la 01; en la 02 lo tapa el panel.

No están capturados el texto e icono del imán junto a los guiones ni la vista lejana (más de 0,25 m por píxel).

## [PREGUNTA: aplicada la recomendada]
Guion de 0,5 m y hueco de 0,25 m.

## Archivos (6)
`data/game/tools/drawing.jsonc`, `drawing.schema.json`, `src/Content/PlanViewParameters.cs`, `src/Presentation/Tools/PlanSilhouette.cs` (nuevo: el corte en guiones, probable sin Godot), `src/Game/Tools/PlanDrawing.cs`, `PlanMaterials.cs`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada …]` La silueta sale solo en las marcas de clase «Ajustada». Un trazo «No construible» con un quiebro abierto no la lleva (su representación es rayado e icono, CA-12b).
- Sale en toda marca «Ajustada», también si el motivo no cambia la forma (ancho o altura): la regla 3 la pide para la clase.
- La silueta usa el color del borde de «Ajustada», con material propio que se dibuja sobre las piezas y bajo los textos, y se atenúa con el plano pendiente.
- Las prioridades de dibujo bajan las del plano (piezas -3, silueta -2); los textos y el imán conservan las del motor. Por eso las marcas «en cola» (prioridad 0) se pintan ahora sobre el plano donde se cruzan.
- Cada guion se parte al paso de muestreo del terreno, y la silueta se vuelve a cortar solo si cambian las marcas «Ajustada».
- El ritmo de guiones empieza en cada trazo y sigue al doblar las esquinas.

## Dependencias
041.

## Evidencias
**Exigido**: test xUnit de los datos antes que la implementación; captura.
**Fallo inicial**:
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~PlanViewDataTests"`: 1 falla. `BaseData_PlanView_HasTheStartingValues`: Expected `DashLengthM = 0,5, DashGapM = 0,25`, Actual `DashLengthM = 0, DashGapM = 0`.
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanSilhouetteTests"`: 10 de 10 fallan, `NotImplementedException` en `PlanSilhouette.Of`.
**Fallo inicial de los arreglos de la revisión previa** (M1 y m1): `PlanSilhouetteTests`, 3 de 16 fallan. `ADashLongerThanTheStep_…`: un guion entero (0 a 2 m) donde se esperan dos piezas; `TheSameAdjustedMarks_AreNotCutAgain` (2 casos): Expected False, Actual True.
**Verde final** (antes de los arreglos; el de después, abajo):
- `dotnet build TheGrass.sln` sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas (`Category!=Slow`): Presentation 2629/2629; Simulation 10494 (6 omitidos), 0 fallos.
- Lentas en Release: `Content` 381, `Session` 33, `SimCli` 27, Presentation `Tools` 4; 0 fallos.
- Hash con río, semilla 1, día 1 12:00: `1622e6deff71784a` (el de referencia).
- `comprobar-premisas` sin hallazgos; `comprobar-deuda` sin deudas EXACTAS (17 de carpeta `src/Content`, sin disparador cumplido).
**Verde final tras los arreglos** (`5e2fee470`):
- Build sin avisos; `dotnet format --verify-no-changes` limpio.
- Rápidas: Presentation 2649/2649; Simulation 10592 (1 omitido), 0 fallos. Lentas en Release: Presentation `Tools` 4/4.
- Sin lentas de simulación ni hash: los arreglos no tocan `data/`, `Content` ni `Simulation`.
- `comprobar-antes-de-revisar.ps1`: 0 avisos.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la revisión independiente previa a integrar) · Archivos: PlanSilhouette, PlanDrawing, PlanMaterials, PlanViewParameters, drawing.jsonc y esquema, tests
Sin hallazgos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Captura aceptada por el usuario el 2026-12-27** (`02-quiebro-90-cerca`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta la captura 02 el 2026-12-27.
