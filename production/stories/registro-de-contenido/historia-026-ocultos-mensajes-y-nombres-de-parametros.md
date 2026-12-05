# Historia 026: Archivos ocultos y mensajes de error del cargador

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/dev-cargador-b
> **Versión del manifiesto**: 2026-12-05
> **Última actualización**: 2026-12-05

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), datos inválidos bloquean crear partida
**Pruebas**: criterios de ADR-0007
**Requisitos**: TR-datos-001, TR-datos-006
**ADR**: ADR-0007 — Datos y convenciones (estado: aprobado)
**Resumen del ADR**: todo `data/` se valida al arrancar, con errores que nombran archivo y motivo.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: todo fallo es un `ContentError` con su archivo y un motivo claro.
- Prohibido: ignorar en silencio un archivo no oculto.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-RC026-1 (decisión 3, 2026-12-05): un `.jsonc` sin cargador sigue siendo error, salvo que él o alguna de sus carpetas esté oculto o empiece por punto. — `ContentLoaderMessagesTests.Load_*Unclaimed*`, `Load_ContentFolderThatStartsWithADot_StillReportsItsUnclaimedFiles`, `Load_HiddenFileWithABinding_IsRead`
- [x] CA-RC026-2 (decisión 7): un mod cuyos datos superan la profundidad de lectura queda «Con error» con un motivo en español que dice que están anidados demasiado y el máximo. — `LoadWithMods_ModTooDeepOnceComposed_IsLeftOutSayingSoAndTheMaximum`, `LoadWithMods_ModAsDeepAsAFileAdmits_IsAccepted`, `TryRead_File*`
- [x] CA-RC026-3 (TD-121): un mod que intenta cambiar un archivo de parámetros, o un `x-ref` que lo nombra, recibe un motivo que dice que es un archivo de parámetros y no una tabla. — `LoadWithMods_ModThatChangesAParameterFile_IsToldItIsNotATable`, `Load_ReferenceThatNamesAParameterFile_SaysItIsNotATable`, `LoadWithMods_ModThatChangesAnUnknownName_IsToldTheTableDoesNotExist`

## Fuera de alcance
- Que los mods cambien parámetros (pregunta abierta, historia 014).

## Archivos
- src/Content/ContentLoader.cs
- src/Content/ErrorMessages.cs
- src/Content/LayerValidator.cs
- src/Content/ReferenceValidator.cs
- src/Content/ValidationPipeline.cs
- src/Content/JsoncReader.cs
- src/Content/ModdedContent.cs (séptimo archivo, permitido por el usuario el 2026-12-05)
- tests/Simulation.Tests/Datos/ContentLoaderMessagesTests.cs
- tests/Simulation.Tests/Datos/ParameterLoadingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~ContentLoaderMessagesTests|FullyQualifiedName~ParameterLoadingTests"` → 12 fallan, 30 pasan.
- CA-RC026-1: `Load_UnclaimedJsoncFileUnderANameStartingWithADot_IsIgnored` (4 casos), `Load_HiddenUnclaimedJsoncFile_IsIgnored`, `Load_UnclaimedJsoncFileInsideAHiddenFolder_IsIgnored` → `ContentLoadException : partida/oculto.jsonc [$] ningún cargador lee este archivo`; `Load_OtherUnclaimedJsoncFiles_AreStillErrors` → `Expected: "nuevo.jsonc" Actual: ".borrador.jsonc"`.
- CA-RC026-2: `LoadWithMods_ModTooDeepOnceComposed_IsLeftOutSayingSoAndTheMaximum`, `TryRead_FileDeeperThanTheMaximum_SaysSoWithItsLine` → `Actual: "sintaxis no válida (The maximum configured depth o…"`.
- CA-RC026-3: `LoadWithMods_ModThatChangesAParameterFile_IsToldItIsNotATable`, `Load_ReferenceThatNamesAParameterFile_SaysItIsNotATable`, `Load_ReferenceToAParameterFile_IsAnErrorOfTheSchema` → `Actual: "la tabla «tiempo» no existe"`.
- Pasan sin implementación a propósito (guardas de frontera): carpeta de contenido que empieza por punto, archivo oculto con cargador, 64 niveles (archivo y mod) y nombre que no existe.
- `Load_HiddenUnclaimedJsoncFile_IsAnError` (CA-RC023-2) se retira: la decisión 3 lo invierte.
**Arreglo de la sugerencia de revisión** (2026-12-05): `LoadWithMods_ModTooDeepOnceComposed_IsLeftOutSayingSoAndTheMaximum`, ampliado con la clave → `Expected start: "recursos.mijo.extra.0.0." String: "recursos.1.extra.0.0…"`.
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` al cierre, con los arreglos de la 026 y la 027 → 2503 pasan (2448 Simulation, 55 Presentation), 0 fallan; las mediciones de rendimiento se omiten · build sin warnings · `dotnet format --verify-no-changes` OK. No cambia `src/Simulation`: sin soak. Sin cambios visibles: sin captura.

**Desviaciones**
- Un test mal escrito se corrigió en commit propio antes del `feat`: Windows quita el punto final de «partida./»; el caso usa «partida.v2/».
- `LayerTableSchema.cs` no cambió; sí `ValidationPipeline.cs`, `JsoncReader.cs` y, por el arreglo de la sugerencia, `ModdedContent.cs` (7 archivos, permitido por el usuario).

**Decisiones propias**
- Texto de anidamiento, igual para un archivo y para el contenido compuesto: «anidado demasiado: un archivo admite como mucho 64 objetos o listas uno dentro de otro, contando su raíz y, en una tabla, la lista de entradas» [PREGUNTA: aplicada la recomendada] (`ErrorMessages.NestedTooDeep`).
- Texto de archivo de parámetros: ««x» es un archivo de parámetros, no una tabla» [PREGUNTA: aplicada la recomendada] (`ErrorMessages.NoSuchTable`).
- «Oculto» es el atributo oculto del sistema de archivos; los de sistema sin ese atributo siguen siendo error. Un archivo oculto o con punto que sí tiene cargador se lee [PREGUNTA: aplicada la recomendada] (`ContentLoader.Unclaimed`).
- La carpeta de contenido en sí puede estar oculta o empezar por punto: solo cuenta lo que hay dentro de ella [PREGUNTA: aplicada la recomendada].

**Revisión de código** (2026-12-05, misma sesión, sin subagentes): APPROVED WITH SUGGESTIONS.
- Sugerencia: el error de anidamiento del contenido compuesto nombra la entrada por su posición en la lista compuesta (`recursos.1.extra.0…`) y no por su ID, a diferencia de los demás errores de composición; quien haga un mod con varias entradas no sabe cuál es la demasiado anidada. Arreglarlo toca `ModdedContent.cs`, un séptimo archivo. **Arreglada** el 2026-12-05: la clave nombra la entrada por su ID (`ModdedContent.NamingTheEntry`).
- Repaso del arreglo (2026-12-05, misma sesión): sin cambios obligatorios ni sugerencias.

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-023-parametros-sueltos-y-fallos-del-cargador.md
- Desbloquea: nada

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — N/A: no cambia `src/Simulation` ni `data/`.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-05 · **Criterios**: 3 de 3 (aplazados: ninguno) · **Desviaciones**: sin /story-readiness; archivos distintos de los previstos y séptimo archivo; test CA-RC023-2 retirado (todo aceptado por el usuario) · **Evidencias**: `ContentLoaderMessagesTests`, `ParameterLoadingTests`; sin soak ni captura (N/A)
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (sugerencia arreglada) · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- Texto de anidamiento demasiado profundo (`ErrorMessages.NestedTooDeep`) · aplicada, pendiente de confirmación
- Texto de archivo de parámetros usado como tabla (`ErrorMessages.NoSuchTable`) · aplicada, pendiente de confirmación
- «Oculto» es el atributo del sistema de archivos; un archivo oculto o con punto que tiene cargador se lee (`ContentLoader.Unclaimed`) · aplicada, pendiente de confirmación
- La carpeta de contenido en sí puede estar oculta o empezar por punto (`ContentLoader`) · aplicada, pendiente de confirmación
