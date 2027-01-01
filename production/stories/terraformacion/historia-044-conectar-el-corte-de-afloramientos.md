# Historia 044: Conectar `LiveOutcrops.Cut` para que el volumen vivo del afloramiento baje

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Hecha (2026-12-25) · **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S
> **Origen**: medio de la revisión r353 (`2026-12-19-terraformacion-revision-independiente.md`, «Ya registrado, pero sin historia»): nadie llama a `LiveOutcrops.Cut` (`Outcrops.cs:53`), así que el volumen vivo no baja nunca en una partida; se guarda y se hashea siempre el inicial. Deuda de la ficha de montaje 020b (punto 3), fuera del alcance de la 039.
> **Especificación**: `mundo/terraformacion` (aprobada), regla 7 (afloramientos), CA-68 de la 013 · **ADR**: ADR-0001, ADR-0029 (hash)

## Criterios de aceptación
- [ ] CA-H044-1: al aplicar un tramo que corta roca de un afloramiento, `ApplySegmentHandler` llama a `LiveOutcrops.Cut` pasando solo el intervalo de roca (como pide la revisión de la 013), y el volumen vivo baja exactamente lo cortado.
- [ ] CA-H044-2: guardar y cargar tras cortar conserva el volumen vivo; el hash cambia solo cuando se corta roca.
- [ ] CA-H044-3: cortar fuera de un afloramiento o solo suelo no llama a `Cut` ni cambia el volumen.

## Archivos
Producción: 2 (`ApplySegmentHandler.cs`, `src/Simulation/Session/SessionTerraforming.cs` si hace falta pasar `LiveOutcrops`); tests no cuentan. Recontar contra `main`.

## Dependencias
Depende de: 013, 020b (hechas). Cambia el hash cuando se corta roca: anotar el nuevo valor si el soak lo toca.

## Evidencias
- **Fallo inicial** (`OutcropCutTests`, commit `e34cbccc`, con la firma ya compilando): 3 de 5 fallan por aserción. `Cut_OfRockOfAnOutcrop_LowersItsVolumeByExactlyWhatWasCut`: `Assert.Equal` esperaba `Volume { CubicCentimetres = 96000000 }` y dio `100000000`; `Cut_OfRockThroughTheBase_TakesOnlyTheRockAboveIt`: esperaba `98000000`, dio `100000000`; `Cut_OfRock_IsKeptByASaveAndChangesTheHashOnlyThen`: `Assert.NotEqual` falla porque el hash no cambia tras cortar roca. Los dos de CA-H044-3 pasan ya (guardas contra regresión).
- **Verde final** (commit `b03738c0`): `OutcropCutTests` 5/5; `TheGrass.sln --filter "Category!=Slow"`: Simulation 8690 y Presentation 1870 en verde; lentas `World` (1) y `Session` (30) en verde; `dotnet format --verify-no-changes` limpio; `comprobar-premisas.ps1` sin hallazgos en los dos archivos.
- **Hash:** cambia solo en partidas que cortan roca de un afloramiento. SimCli no crea órdenes de trabajo (sin referencias a órdenes ni a `ApplySegment` en `tools/SimCli`), así que el hash del día 1 no cambia: comprobado leyendo, no midiendo.
- **Arreglos de la revisión previa** (tests en `a1eaf3e8`, antes del `fix` `e9cbabb4`):
  - **M1** (cableado): `AConfirmedCutOfRock_OnAnOutcropOfTheGame_LowersItsLiveVolume` (`SessionTerraformingTests`) monta una sesión real con roca y un afloramiento, confirma un corte y comprueba el volumen vivo. Por mutación: quitando `Outcrops, _materials.Substrates` de `Handle` falla con `Expected 98800000, Actual 100000000`; revertido.
  - **m1**: fallo inicial de `Cut_OfRockFilledOverAnOutcrop_ChangesNoVolume`: `Expected 100000000, Actual 96000000`. Arreglo: los rellenos solo bajan `level`/`left`, sin llamar a `Cut`.
  - **m2**: `Cut_ThroughSoilOverRockInOneColumn_TakesOnlyTheRockPart` y `Cut_ThroughASoilFillOverRockInOneColumn_TakesOnlyTheRockPart` (pasan desde el inicio: son guardas).
  - Verde final: `TheGrass.sln --filter "Category!=Slow"` (Simulation 8694, Presentation 1870); lentas `World` (1) y `Session` (30); `dotnet format --verify-no-changes` limpio; premisas sin hallazgos.
- **Pendiente:** hacer obligatorios los parámetros `outcrops`/`substrates` del constructor obligaría a tocar los 12 montajes de test; no se hace aquí. Lo que impide el olvido es el test de sesión de M1. [PREGUNTA: aplicada la recomendada: dejar opcionales; la principal decide si una historia aparte los agrupa en un solo parámetro obligatorio.]

## Revisión de código
- `ApplySegmentHandler` recorre cada columna como la excava el editor (rellenos de arriba abajo, capa superior, fondo) **antes** de `editor.Apply` y pasa a `LiveOutcrops.Cut` solo los intervalos de estratos de roca; el suelo no se pasa. El recorte por la base lo hace `Cut` (CA-68). Solo se mira en celdas de afloramiento y en tareas `Cut`.
- Volumen por unidad: `Outcrops.CubicCentimetresPerUnit` (la misma constante que usa `EarthReservations`), sin números nuevos.
- Los parámetros nuevos del constructor son opcionales (`null` = sin afloramientos) para no tocar los 12 montajes de test; el constructor supera los 4 parámetros, ya superados antes (excepción heredada).
- Tras la revisión previa (M1, m1, m2) quedan cerrados en la rama (ver Evidencias). m1 se resolvió en el código: un relleno nunca cuenta como roca del afloramiento, sea de lo que sea. Pasa al repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No medido por orden de la principal; el día 1 no corta roca.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-25 (cierre en lote) · **Evidencias**: 2026-12-25-bateria.md (commit f39cc591), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Lista A del plan de cierre (2026-12-25)
