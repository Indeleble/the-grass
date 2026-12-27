# Historia 152: Los botones de herramientas sin hacer se ven apagados y dicen por qué

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: investigación `production/informes/revisiones/pasarela-clics-2026-12-27.md`: Pasarela (y otras subherramientas) se ofrecen y no hacen nada, sin aviso. **Decisión del usuario (2026-12-27): se ven apagados con el motivo** hasta que estén hechos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), selector de herramientas. **ADR**: ADR-0017 (aprobado).

## Criterios de aceptación
- [x] CA-H152-1: Sendero y Pasarela (caminos) y Nivelar, Plano inclinado, Terraza y Muro (terreno) se ven apagados. `ToolSelector` no los activa ni con el botón ni con tecla. Test antes. (`ASubToolNotMadeYet_HasAReasonAndCannotBeChosen`)
- [x] CA-H152-2: cada botón apagado dice el motivo al pasar el cursor («Aún no disponible»), desde `data/locale/{en,es}`. (`TheReasonOfASubToolNotMadeYet_IsSaidInEachLanguage` y capturas)
- [x] CA-H152-3: Trazar, Editar y Excavar siguen igual. Rellenar queda encendido: la 089b lo hace funcionar (ver «Integración»).
- [x] CA-H152-4: qué está disponible se declara en un solo sitio, de modo que la historia que haga cada una solo lo cambie ahí. (`ToolSelector.NotMadeYet`)
- [ ] Captura (la revisa el usuario): las dos barras con los botones apagados y un motivo visible. Tomadas, sin revisar.

## Archivos
Producción: 4 (≤ 5): `src/Presentation/Tools/ToolSelector.cs`, `src/Game/Tools/ToolSelectorBar.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
Ninguna. En serie con la 089b si comparten `ToolSelector.cs`.

## Qué cambia en el hash, la huella y el soak
Nada: solo interfaz y textos.

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación y en verde; captura.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelector"` → 16 fallan, 38 pasan. Aserciones:
- `ChoosingATool_ActivatesItsDefaultSubToolAndProfile(Terrain)`: `Expected: Excavate Actual: Level`.
- `ChoosingASubToolNotMadeYet_TouchesNothing`: `Assert.Empty() Failure: ["release", "finish"]`.
- `BaseData_Profiles_BuildTheSelectorAndGiveEveryToolItsProfile`: `Expected: "terrain_excavate" Actual: "terrain_level"`.
- `ASubToolNotMadeYet_HasAReasonAndCannotBeChosen` y `TheReasonOfASubToolNotMadeYet_IsSaidInEachLanguage`: `NotImplementedException` en `ToolSelector.DisabledReasonOf`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 3140/3140, Simulation 10908 (1 omitido), 0 fallos. `dotnet build` 0 warnings y `dotnet format --verify-no-changes` OK. Sin lentas: los únicos datos tocados son `data/locale/**` (`sesiones.md`, «Cuándo no hacen falta las lentas»).
**Tras el hallazgo de la revisión previa** (con `main` y la 089b juntadas): `dotnet test tests/Presentation.Tests -m:1` → 3170/3171 en tres pasadas. La roja es la prueba de tiempos `PlanTriangulationSpeedTests.AClickThatDrawsAStraightStrokeOf600M_…` (114-121 ms frente a 100); a solas, 6/6. Es la que el usuario da por buena por carga del PC (`production/informes/baterias/2026-12-27-bateria-d.md`).
**Capturas** (las revisa el usuario): `production/informes/evidencias/herramientas-de-trazado-152/barra-caminos-motivo.png` y `barra-terreno-motivo.png`.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` La herramienta de terreno se abre en **Excavar** (la primera que se puede elegir); antes se abría en Nivelar, ahora apagada.
- El motivo sale solo en el cursor encima (tooltip), no en las líneas bajo los botones: habría repetido «Aún no disponible» hasta cuatro veces.
- Con una subherramienta apagada, la condición «elegir subherramienta n» no se cumple (regla 2): una tecla asignada a ella pasaría al nivel inferior. Hoy `data/` no asigna ninguna.

## Archivos (reales)
`src/Presentation/Tools/ToolSelector.cs` (el único sitio: `NotMadeYet`), `src/Game/Tools/ToolPanel.cs` (los botones de subherramienta están aquí; `ToolSelectorBar.cs` no se toca), `data/locale/{en,es}/tools.po`. Tests: `ToolSelectorTests`, `ToolSelectorDataTests`, `ToolSelectorTextsTests`, `RoadToolInputTerrainTests`, `TrenchSightTests`.

## Integración
Rellenar queda encendido (orden del reparto): en esta rama sola no hace nada todavía, así que se integra después de la 089b (`sesion/r992-089b`) o junto con ella.

## Revisión de código
Revisión independiente `r996-previa-r994` (2026-12-27, `production/informes/revisiones/previa-r994-152.md`): **CON DEFECTOS**, un hallazgo medio y ninguna deuda.
- M1 (dos tests de la 089b elegían Nivelar, ahora apagado): arreglado poniendo la subherramienta directamente en `AreaSightTests` y `TerrainToolKeysTests`. Pendiente del repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
