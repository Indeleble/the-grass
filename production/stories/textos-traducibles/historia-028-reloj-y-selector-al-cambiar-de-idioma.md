# Historia 028: El reloj y el selector cambian sus textos al cambiar de idioma

> **Épica**: textos-traducibles · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A15 de `triaje-deuda-y-errores-2026-12-24.md` (S5; r295-11, r322-15). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada), cambio de idioma · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: sí.

## Defectos comprobados en el código
- `Game/Valley/ClockTextGate.cs` (`TextToShow`) solo compone si cambia la lectura del reloj: tras cambiar de idioma (con el juego en pausa, indefinidamente) devuelve `null`.
- `Game/Tools/ToolSelectorBar.cs` (`Attach`) pone los textos una sola vez; no escucha `ITextCatalogue.LanguageChanged`.

## Criterios de aceptación
- [x] CA-H028-1: con la misma lectura, tras `LanguageChanged` la puerta del reloj devuelve el texto en el idioma nuevo. (`AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne`)
- [x] CA-H028-2: sin cambio de lectura ni de idioma sigue devolviendo `null`. (`ChoosingTheSameLanguage_GivesNoNewText`, `WhileTheReadoutDoesNotChange_ThereIsNoNewText`)
- [ ] CA-H028-3: los botones y la marca «pendiente» del selector cambian al cambiar de idioma. Sin test (nodo de Godot): captura en los dos idiomas.

## Archivos (3)
`Game/Valley/ClockTextGate.cs` (enlazado en `Presentation.Tests`), `Game/Tools/ToolSelectorBar.cs`, `Game/Valley/ClockLabel.cs` (solo `_ExitTree`: suelta la suscripción).

## Dependencias
Ninguna: la 027 (A14) no toca estos archivos.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ClockTextGate"`; 2 fallan, 9 pasan):
```
ClockTextGateTests.AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne(before: "en", after: "es") [FAIL]
  Assert.Equal() Failure: Strings differ
  Expected: "Día 1, Primavera · 06:00\nEn pausa"
  Actual:   null
ClockTextGateTests.AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne(before: "es", after: "en") [FAIL]
  Expected: "Day 1, Spring · 06:00\nPaused"
  Actual:   null
```
Segundo ciclo (baja de la suscripción): `ClockTextGateTests.AfterDetaching_ALanguageChangeGivesNoText [FAIL] System.NotImplementedException`.

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` antes de la baja: Presentation 2531 y Simulation 10150 pasan, 0 fallan, 5 omitidos. Tras la baja (solo Game y sus tests), `dotnet test tests/Presentation.Tests` entero: 2545 pasan, 0 fallan. Build del juego sin warnings, `dotnet format --verify-no-changes` en los archivos tocados. `comprobar-premisas.ps1`: sin hallazgos. No se han pasado lentas de `Simulation`: no se toca ni `Simulation` ni `data/`.

**Captura** (CA-H028-3, **incompleta**): `production/informes/evidencias/textos-traducibles-028/selector-es-plano-pendiente.png`, en español: reloj en pausa, «Caminos», «Terreno» y «Plano pendiente».
**Pendiente**: ver el cambio **en caliente** a `en` (reloj, dos botones y marca, con el juego en pausa). El juego aún no tiene control para cambiar de idioma; se intentó con un método temporal (no está en ningún commit) llamado por `run_script`, cuya confirmación se canceló al no haber usuario.

## Revisión de código
Autorrevisión (2026-12-26), no sustituye a la revisión independiente previa a integrar. Veredicto: sin defectos abiertos conocidos.
- Presentación pura: no toca `Simulation` ni `data/`; textos por clave; sin reserva de memoria por fotograma nueva (el selector solo reescribe tras un cambio de idioma).
- El selector marca los textos como viejos y los reescribe en `_Process`, como `ToolPanel`.
- TDD: `test(...)` antes de cada `feat(...)`. La parte de `ToolSelectorBar` y `ClockLabel` va sin test (nodos de Godot).
- Fuera de la rama: `ToolPanel`, `TerrainToolNode` y `RoadToolNode` se suscriben a `LanguageChanged` sin baja. Sin efecto hoy (la escena del valle no se recarga). Arreglado después en la 028b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
