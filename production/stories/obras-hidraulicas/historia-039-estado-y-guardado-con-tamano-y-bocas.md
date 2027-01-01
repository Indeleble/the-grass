# Historia 039: La acequia guarda su ancho, su hondo y sus bocas

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1178-estado
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1178: implementada)

## Contexto
**Origen**: con tamaño libre, el tipo ya no dice cuánto mide una acequia: tiene que recordarlo ella. Fuente: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §6.
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2 y 3.
**Pruebas**: CA-56 (el estado que la hace posible) y las de guardado de la 004.
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D2 y nota del 2026-12-29; ADR-0012 (aprobado), guardado.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código)
- `Ditch` (`IDitchReader.cs`) lleva trazo, tipo, pendiente y soleras fijadas (`Pins`, siempre vacías). `Ditches.Saving.cs` va por la versión 1.
- Ninguna partida real tiene acequias: no hay herramienta.

## Criterios de aceptación
- [x] `Ditch` lleva además ancho (cm), hondo (0,1 mm), si el arranque es boca y si el final es boca. Test antes (aserción que falla: el hash de dos acequias que solo se diferencian en el ancho es el mismo). Lo mismo con el hondo y con cada boca. — `Hash_ADitchThatDiffersOnlyInItsProfile_Differs`
- [x] Guardar y cargar devuelve los cuatro valores y las soleras fijadas; el hash antes y después es igual. — `Load_ADitch_KeepsItsProfilePinsAndHash`, `SavedWithADitch_AndLoadedByTheRoot_GivesTheSameHashAndChain`
- [x] La sección pasa a versión 2. La versión 1 se lee **solo si está vacía**; con acequias se rechaza como guardado ilegible, con su mensaje `[PREGUNTA: aplicada la recomendada: no hay partidas que migrar]`. — `Load_AnEmptySectionOfVersion1_IsRead`, `Load_ADitchOfVersion1_IsRefusedAsUnreadable`. La lectura de la versión 1 vale a nivel de sistema: hoy la carga de una partida rechaza antes cualquier guardado con otra versión de sección (`FormatVersionCheck`, ADR-0012 D10).
- [x] Al cargar se rechaza como corrupto un ancho o un hondo ≤ 0. No se comprueban contra los rangos de los datos: un mod puede haberlos cambiado después. — `Load_AWidthOrDepthThatIsNotPositive_FailsNamingTheDitch`, `Load_AProfileOutOfTheRangesOfTheData_KeepsIt`
- [x] `BuildDitchHandler` escribe el ancho y el hondo por defecto del tipo y ninguna boca, hasta la 040. La acequia construida es la misma que hoy, cara a cara. — `Build_AStraightDitch_RegistersItAndDigsItsFaces`, `Build_InAGame_GivesTheDitchTheDefaultProfileOfItsType`

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/HydraulicWorks/IDitchReader.cs
- src/Simulation/HydraulicWorks/Ditches.cs
- src/Simulation/HydraulicWorks/Ditches.Saving.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchesTests.cs`, `HydraulicWorks/BuildDitchTests.cs`, `Session/SessionDitchesTests.cs`.

## Fuera de alcance
- Que el comando los reciba ([040](historia-040-construir-acequia-con-tamano-y-toma.md)). Publicar el hondo a la vista ([043](historia-043-campo-de-la-acequia-con-eje-y-ancho.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro: ninguna deuda abierta (2026-12-30).

## Qué cambia en el hash, la huella y el soak
El hash con acequias. Sin ellas, el del estado no debe cambiar: se comprueba el punto del día 1 a las 12:00.

## Dependencias
- Depende de: 035.
- Desbloquea: 040 y 043.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchesTests"`, con solo las firmas (commit `c01e72dd4`):
```
Hash_ADitchThatDiffersOnlyInItsProfile_Differs (ancho, hondo y cada boca)
  Assert.NotEqual() Failure: Collections are equal
Load_ADitch_KeepsItsProfilePinsAndHash
  Expected: DitchProfile { WidthCm = 20, DepthUnits = 2000, OpensAtStart = True, OpensAtEnd = False }
  Actual:   DitchProfile { WidthCm = 0, DepthUnits = 0, OpensAtStart = False, OpensAtEnd = False }
Load_ADitchOfVersion1_IsRefusedAsUnreadable
  Assert.Throws() Failure: No exception was thrown
```
Dos pruebas de red, ya con la implementación hecha y sin fallo previo: el perfil exacto en `Build_AStraightDitch_RegistersItAndDigsItsFaces` y `Load_AWidthThatIsNotThatOfItsCanals_FailsNamingDitchAndFace`.

**Verde final**, 2026-12-30:
- Build sin avisos y `dotnet format --verify-no-changes` limpio.
- Rápidas de la solución: 3.801 de Presentation y 11.957 de Simulation (1 omitida), 0 fallan. Después solo cambiaron tests y una línea en blanco: se repitieron las de acequias, 128 en verde.
- Lentas en Release: `Session` 39 y `SimCli` 30, 0 fallan. `HydraulicWorks` no tiene lentas.
- SimCli con río, semilla 1, día 1: 12:00 `53c88b320adbd892` y 24:00 `0c6d60f624eafa2c`, los de referencia: sin acequias no cambia nada.

**Desviaciones**: la 035 estaba `Implementada`, no `Hecha`; se siguió porque su código ya está en `main`.

**Decisiones propias**:
- Los cuatro valores van juntos en `DitchProfile` (`Ditch.Profile`), con `OpensAtStart` y `OpensAtEnd`, los nombres que prevé la 040.
- Al cargar, el ancho de los canales se compara con el que guarda la acequia; antes, con el de su primera cara.
- `Ditches.Add` rechaza también un ancho o un hondo ≤ 0, como la carga.

## Revisión de código
Repaso de la propia sesión sobre su diff (2026-12-30); **no sustituye a la revisión independiente**, pendiente.
- Corregido: el perfil por defecto solo se probaba como «mayor que 0», y nada probaba el ancho guardado contra la rejilla.
- `Ditches.Add` tiene 6 parámetros (antes 5; umbral orientativo, 4): es interno, con un solo llamador en producción.
- Sin sugerencias pendientes.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
