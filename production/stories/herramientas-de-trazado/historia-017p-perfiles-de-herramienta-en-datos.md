# Historia 017p: Los perfiles de entrada de las herramientas, en datos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación (datos)
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: historia/herramientas-de-trazado-017p-perfiles-de-herramienta-en-datos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
La [017a](historia-017a-selector-de-herramientas.md) quedó parada el 2026-12-18 (sesión r293): `ToolSelector` exige en su constructor un perfil de entrada por herramienta (`roads_draw`, `roads_edit`, `roads_path`, `roads_footbridge`, `terrain_level`, `terrain_excavate`, `terrain_fill`, `terrain_sloped_plane`, `terrain_terrace`, `terrain_wall`) y `data/game/controls/controls.jsonc` solo declara `no_tool`. Al instanciarlo en `ValleyView.Start` lanza `ArgumentException`. Esta historia añade los perfiles; sin ellos ni la 017a ni la 018a pueden mostrar o usar una herramienta. Ampliar la 017a habría pasado de 5 archivos (práctica 1 de épica), por eso va aparte.

**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), perfiles y contextos de entrada
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador)
**Requisitos**: TR-render-001
**ADR**: ADR-0011 (estado: aprobado); ADR-0026 (identificadores en inglés, aprobado)
**Ensamblado**: Content (y `data/`)
**APIs de Godot**: ninguna
**Reglas del manifiesto (esta capa)**: valores de diseño en `data/`; los datos de presentación quedan fuera del hash del contenido (como `controls`); identificadores de texto en inglés.

## Criterios de aceptación
- [x] CA-H017a0-1: `controls.jsonc` declara los diez perfiles de herramienta que pide `ToolSelector` (los ids de arriba; comprobar en `src/Presentation/Tools/ToolSelector.cs` que la lista es exacta y no falta ninguno), cada uno con los contextos que actúan juntos. `[PREGUNTA: aplicada la recomendada: cada perfil con los contextos "global" y "camera", como `no_tool`, para que la cámara y el reloj sigan respondiendo con cualquier herramienta; los contextos propios de cada herramienta los añade la 018a cuando existan sus acciones]`
- [x] CA-H017a0-2: un id de perfil duplicado o un contexto inexistente falla la carga con un diagnóstico que nombra el perfil (si el esquema o `ControlsBinding` ya lo hacen, solo se añade el test).
- [x] CA-H017a0-3: `ToolSelector` se construye con los perfiles del catálogo real sin lanzar (test con los datos reales, escrito antes que el cambio: falla hoy con `ArgumentException`).
- [x] CA-H017a0-4: los controles siguen fuera del hash del contenido (el test existente `Controls_StayOutOfTheHashOfTheData` sigue en verde) y el hash de la partida del día 1 12:00 no cambia (`b8dd4e089ab7259d`).

## Notas de implementación
- Los tests viven en `tests/Presentation.Tests/Input/ControlsDataTests.cs` (patrón `Rewrite`) y en `tests/Presentation.Tests/Tools/` (`ToolSelector` con el catálogo real).
- Si el catálogo no lleva acciones por herramienta, no se inventan: solo perfiles.
- Datos obligatorios nuevos sin subir `schema_version` ni migración (datos de presentación sin publicar, como 019b-1).

## Fuera de alcance
- Acciones y teclas propias de cada herramienta (018a y siguientes); el selector en pantalla (017a).

## Archivos
- data/game/controls/controls.jsonc
- src/Content/ControlsBinding.cs (validación de perfiles repetidos y de contextos desconocidos)

2 archivos de producción (el esquema no se tocó). Tests (no cuentan): `tests/Presentation.Tests/Input/ControlsDataTests.cs`, `tests/Presentation.Tests/Tools/ToolSelectorDataTests.cs` (nuevo).
**Hash**: no toca simulación ni el hash del contenido. Sin soak.

## Casos de prueba
N/A — implementar contra los criterios de aceptación (tests de datos).

## Evidencias
**Tipo**: Datos · **Exigido**: tests antes que la implementación (el test de `ToolSelector` con los datos reales falla hoy con `ArgumentException`); validación del esquema.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelectorDataTests|FullyQualifiedName~ControlsDataTests"` — 4 fallan, 11 pasan:
- `ToolSelectorDataTests.BaseData_Profiles_BuildTheSelectorAndGiveEveryToolItsProfile`: `System.ArgumentException : Missing input profiles: roads_draw, roads_edit, … terrain_wall.`
- `ToolSelectorDataTests.BaseData_EveryToolProfile_KeepsTheGlobalAndCameraContexts`: `Assert.Equal() Failure: Expected: 10, Actual: 0`
- `ControlsDataTests.Load_DuplicateProfileId_FailsNamingTheProfile` y `Load_ProfileWithUnknownContext_FailsNamingTheProfile`: `Assert.Throws() Failure: No exception was thrown` (la carga hoy no valida ni ids de perfil repetidos ni contextos desconocidos; por eso se toca también `src/Content/ControlsBinding.cs`, 3.er archivo de producción).
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1688 pasan, Simulation.Tests 8584 pasan, 0 fallan.
- `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Content"`: 371 pasan, 0 fallan.
- Build sin warnings, `dotnet format --verify-no-changes` limpio, `tools/comprobar-premisas.ps1`: sin hallazgos.
- Commits: test `3785ad95` → feat `c3bba45a`.

**Decisiones propias**
- `[PREGUNTA: aplicada la recomendada]` los diez perfiles llevan `global` y `camera`, como `no_tool` (CA-1).
- La carga no validaba ids de perfil repetidos ni contextos desconocidos: se añadió la regla a `InputRules` de `src/Content/ControlsBinding.cs` (3.er archivo de producción; el esquema JSON no se toca). Los diagnósticos van por `/controls/0/profiles/<i>/…` y nombran el perfil.
- Sin subir `schema_version` ni migración (como 019b-1). Hash del contenido y de la partida sin cambios (controles fuera del hash; test `Controls_StayOutOfTheHashOfTheData` en verde). Sin SimCli ni soak.

## Revisión de código
Una pasada (filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Veredicto: aprobado, sin defectos.
- Arquitectura: la regla vive en `Content` (validador cruzado de datos de presentación); `Presentation` y `Simulation` sin cambios. Valores solo en `data/`.
- `ProfileFaults` (≈20 líneas, un solo propósito) reutiliza `Objects`/`Items`/`TextOf`; sin duplicación.
- Tests: uno por criterio (CA-1 y CA-3 en `ToolSelectorDataTests`, CA-2 en `ControlsDataTests`); CA-4 lo cubre `Controls_StayOutOfTheHashOfTheData`.
- Sugerencia menor (no bloquea): `ToolSelector` pierde el nombre del perfil duplicado en su `ToDictionary`, pero la carga ya lo rechaza antes.

## Dependencias
- Depende de: nada abierto (019b-1 hecha: ya hay claves en `controls.jsonc`).
- Desbloquea: [017a](historia-017a-selector-de-herramientas.md), 017b, 018a-1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
