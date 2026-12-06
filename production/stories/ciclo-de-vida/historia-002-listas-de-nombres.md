# Historia 002: Las tres listas de nombres

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha — listas de nombres revisadas y aceptadas por el usuario el 2026-12-06 (S8), incluidos los nombres neutros que suenan a diminutivo («Dani», «Cris»).
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/dev-ciclo-datos
> **Versión del manifiesto**: 2026-12-06c
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 12b y «Contenido» (S8: unas 30 por lista, propuestas por quien escriba `data/` y revisadas por el usuario)
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-01 (tres listas no vacías), CA-88 (la lista que toca la prueba en la 005)
**Requisitos**: TR-datos-001, TR-idioma-001, TR-idioma-002 (los nombres propios son la excepción anotada a «sin texto en datos»)
**ADR**: ADR-0027 — Traducción (estado: aprobado), D1; ADR-0007 (estado: aprobado)
**Resumen del ADR**: los nombres propios de colonos son contenido de ciclo de vida, únicos para todos los idiomas; la simulación solo copia el nombre.
**Versión del ADR**: ADR-0027 2026-12-05 · ADR-0007 2026-11-30
**Ensamblado**: Simulation (datos en `data/`)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: claves `female_names`, `male_names`, `neutral_names`; el nombre es el mismo en cualquier idioma del juego.
- Prohibido: apellidos; nombres en archivos de idioma (`data/locale/`); valores de balance.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] (`NamesDataTests.BaseData_*`) CA-01 (listas): GIVEN `data/settlers/lifecycle/names.jsonc` WHEN se carga THEN existen `female_names`, `male_names` y `neutral_names`, cada una con unas 30 cadenas no vacías, sin duplicados dentro de la lista, sin espacios sobrantes y en UTF-8.
- [x] (`Load_EmptyList_IsRejectedByName`, `Load_ListMissing_*`) CA-59 (parte de nombres): GIVEN una de las tres listas vacía WHEN se valida contra el esquema THEN se rechaza con un error de carga que nombra la lista.
- [x] (`BaseData_File_SaysTheNamesAreProposalsPendingReview`) Los nombres son propuestos para revisión: el archivo lleva un comentario con «propuesta, pendiente de revisión del usuario (S8)» y el informe lo repite; ningún nombre es de una persona real conocida ni lleva marca de orientación.
- [x] Rendimiento: sin impacto esperado.

## Notas de implementación
- Un nombre de la lista neutra dice al jugador que el colono no es heterosexual (regla 12b, «Consecuencia que se debe conocer»): la lista neutra debe usar nombres que de verdad sirvan a cualquiera y no suenen a las otras dos; se anota en el comentario.
- Se propone, no se decide: el usuario cambia lo que quiera sin tocar código.
Todo valor nuevo va a `data/` (`data/settlers/lifecycle/names.jsonc` → `female_names`, `male_names`, `neutral_names`).

## Fuera de alcance
- Historia 005: el sorteo del nombre y la elección de lista por sexo y orientación.
- Los textos traducidos: los nombres no se traducen.

## Archivos
- data/settlers/lifecycle/names.jsonc
- data/settlers/lifecycle/names.schema.json
- tests/Simulation.Tests/Settlers/Lifecycle/NamesDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde; revisión del usuario de las listas.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~NamesDataTests"`: los tests de `NamesDataTests` fallan con `System.IO.FileNotFoundException : Could not find file '...\data\settlers\lifecycle
ames.jsonc'` (aún no existe el archivo ni el esquema).
**Verde final** (lo rellena /dev-story):
Cerrada el 2026-12-06: `dotnet test TheGrass.sln` 2701 pasan, 0 fallan; `dotnet build` 0 warnings; `dotnet format --verify-no-changes` OK. Los 17 tests de `NamesDataTests` pasan. El test ajeno se arregló con `SpanishRemnants.InData` (solo los valores de `female_names`, `male_names` y `neutral_names`; claves, rutas y el resto de `data/` se siguen comprobando), con test antes (114636e) e implementación después (7ea4d18). Antes fallaba `Architecture.SpanishRemnantsTests.Data_FilesAndKeys_AreInEnglish`: detecta las letras acentuadas de los nombres propios de `data/settlers/lifecycle/names.jsonc` como «restos de español». ADR-0027 D1 dice que los nombres son contenido de datos y no se traducen, así que el test necesita una excepción para los *valores* de ese archivo (fuera de las rutas reclamadas: `tests/Simulation.Tests/Architecture/SpanishRemnantsTests.cs`). No se rodea con escapes `á`, que dejarían el archivo ilegible para la revisión del usuario.

## Desviaciones y decisiones propias
- Encadenada tras la 001 sin integrarla (permiso de la principal; comparten el binding de pruebas `LifecycleDataBindings`).

- Decisiones propias: 30 nombres por lista (el test acepta 25–35); ningún nombre se repite ni dentro de una lista ni entre listas (sin distinguir mayúsculas); los nombres son solo letras (con acentos, apóstrofo o guion); mínimo 18 iniciales distintas A–Z entre las tres listas. El usuario revisa las listas: **pendiente de su revisión de nombres (S8)**; no se cierra como aprobada.
- Binding de pruebas `LifecycleDataBindings.Names` (`lifecycle_names`), registrado en `DataFolderTests` y `WorldTimeDataTests`.

## Revisión de código
Fecha: 2026-12-06 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: names.jsonc, names.schema.json, NamesDataTests.cs
1. `SpanishRemnantsTests.Data_FilesAndKeys_AreInEnglish` marca los acentos de los valores de `names.jsonc` como restos de español — Consecuencia: la suite queda roja hasta que el test excluya los valores de ese archivo (ADR-0027 D1: los nombres propios son contenido) — Propuesta: arreglar ahora (la principal; fuera de mis rutas) — RESUELTO el 2026-12-06 (114636e, 7ea4d18)
2. Los nombres son una propuesta sin revisar por el usuario (S8): hay nombres neutros como «Dani» o «Cris» que en español pueden sonar a diminutivo de un solo sexo — Consecuencia: el jugador podría deducir mal la orientación (regla 12b) — Propuesta: revisión del usuario
3. El esquema valida espacios sobrantes con un `pattern`, pero no que los nombres estén en NFC — Consecuencia: un nombre con acento descompuesto parecería distinto al mismo escrito compuesto, y el test de duplicados no lo vería — Propuesta: deuda (disparador: un modder o el usuario pega nombres de otro editor)

## Dependencias
- Depende de: `production/stories/registro-de-contenido/` (esquema y validación); permiso del usuario para `data/settlers/lifecycle/`
- Desbloquea: 003, 005

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones (N/A: tipo Datos y no existe SimCli; desviación permitida).
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario (N/A).
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Notas de cierre
**Cerrada**: 2026-12-06, como «Hecha, pendiente de revisión de nombres» (no aprobada por el usuario) · **Criterios**: 4 de 4 · **Desviaciones**: sin soak (no hay SimCli) · **Evidencias**: `NamesDataTests` (17), suite 2701/2701, build 0 warnings, format OK
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (1 resuelta; 2 revisión del usuario; 3 deuda con disparador) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- 30 nombres por lista, sin repetidos entre listas, solo letras, mínimo 18 iniciales (en `NamesDataTests`) · se queda, 2026-12-06 (a la espera de la revisión de nombres del usuario)
