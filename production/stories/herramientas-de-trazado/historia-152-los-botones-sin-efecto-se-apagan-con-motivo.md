# Historia 152: Los botones de herramientas sin hacer se ven apagados y dicen por qué

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: investigación `production/informes/revisiones/pasarela-clics-2026-12-27.md`: Pasarela (y otras subherramientas) se ofrecen y no hacen nada, sin aviso. **Decisión del usuario (2026-12-27): se ven apagados con el motivo** hasta que estén hechos.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), selector de herramientas. **ADR**: ADR-0017 (aprobado).

## Criterios de aceptación
- [ ] CA-H152-1: Sendero y Pasarela (caminos) y Nivelar, Plano inclinado, Terraza y Muro (terreno) se ven apagados. `ToolSelector` no los activa ni con el botón ni con tecla. Test antes.
- [ ] CA-H152-2: cada botón apagado dice el motivo al pasar el cursor («Aún no disponible»), desde `data/locale/{en,es}`.
- [ ] CA-H152-3: Trazar, Editar y Excavar siguen igual. Rellenar queda apagado solo si la 089b no está integrada; la 089b lo enciende.
- [ ] CA-H152-4: qué está disponible se declara en un solo sitio, de modo que la historia que haga cada una solo lo cambie ahí.
- [ ] Captura (la revisa el usuario): las dos barras con los botones apagados y un motivo visible.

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
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
