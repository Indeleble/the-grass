# Historia 019: Consultar un sitio: selección del punto y modelo de la ficha

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r315-herramientas-019
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: D114 (ficha de consulta).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 16 («Consultar un sitio»: sin herramienta, resalta la celda bajo el cursor y abre su ficha) y la acción «Consultar un sitio» de la regla 2; `interfaz/camara-y-controles` (aprobada), reglas 12 y 13 (seleccionar, soltar) y «Si lo seleccionado desaparece»
**Requisitos**: TR-trazado-008
**ADR**: ADR-0011 (aprobado): el modelo de vista de la ficha vive en `Presentation`; ADR-0010 (aprobado): la ficha lee la misma publicación que el resto de la vista.
**Versión del ADR**: ADR-0010 2026-12-01; ADR-0011 2026-12-01
**Ensamblado**: Presentation · **APIs de Godot**: Ninguna

Es el marco de la ficha: qué sitio está consultado, cuándo se abre y se cierra y qué secciones tiene. Cada sistema dueño aporta su sección; aquí solo entra la que ya se puede llenar con lo publicado.

## Criterios de aceptación
- [x] CA-H019-1 — `SiteInspectionTests.WithoutATool_ConsultingAPointOfTheGround_SelectsItsCellAndOpens`, `WithAToolActive_ConsultingDoesNothing`: sin herramienta, «consultar un sitio» sobre un punto del suelo selecciona su celda y abre la ficha; con una herramienta activa, la acción no actúa (regla 2).
- [x] CA-H019-2 — `WithoutAPointUnderTheCursor_NothingOpens`, `APointOutsideTheMap_OpensNothing`, `ClickingTheSky_ClosesTheSheetAndReleasesTheCell`, `Closing_ReleasesTheCell`: sin punto bajo el cursor (cielo, fuera del mapa) no se abre nada; «volver» o un clic en el cielo cierra la ficha y suelta la celda.
- [x] CA-H019-3 — `TheSheet_IsTheLinesOfEverySection_InTheirFixedOrder`: la ficha se compone de secciones de dueños (una interfaz por sección, que da líneas con clave de texto y argumentos, ADR-0027); el orden de las secciones es fijo.
- [x] CA-H019-4 — `GroundSectionTests` (4 tests): primera sección, «suelo»: la cota del suelo de la celda, leída de la réplica de la vista (`View/`); se actualiza con cada publicación y, en pausa, sigue con la última. La sección no da profundidad del agua ni un valor que la sustituya (el techo de agua por trozo no vale para una celda).
- [x] CA-H019-5 — `OpeningATool_ClosesTheSheet_AndLeavingTheToolDoesNotReopenIt` (con la salvedad de la sugerencia 1 de la revisión): abrir una herramienta cierra la ficha del sitio.

`[PREGUNTA: aplicada la recomendada: igual que en 015, CA-4 se queda en la cota del suelo. La réplica de Presentation no tiene la profundidad del agua por celda (solo el techo por trozo); la línea de agua de la ficha entra cuando una historia la publique]`
`[PREGUNTA: aplicada la recomendada: el modelo de la ficha va en src/Presentation/Tools/ porque su regla es de la especificación de herramientas; si crece con fichas de colonos u objetos, se pide una carpeta propia]`

## Archivos
Producción: 3.
- src/Presentation/Tools/SiteInspection.cs (nuevo)
- src/Presentation/Tools/ISiteSection.cs (nuevo)
- src/Presentation/Tools/GroundSection.cs (nuevo)
- tests/Presentation.Tests/Tools/SiteInspectionTests.cs (nuevo; no cuenta)
- tests/Presentation.Tests/Tools/GroundSectionTests.cs (nuevo; no cuenta)

Decisiones propias: (1) `SiteInspection` recibe `ToolSelector`, `TerrainHeightLayout` y las secciones en orden; la celda sale de dividir el punto por el lado de celda y fuera del mapa no abre nada. (2) `GroundSection` recibe la `TextKey` de la línea por constructor, con el argumento `height` en metros como `decimal` a 2 decimales (precisión de pantalla, comentada). (3) `SiteCell` y `SiteLine` viven en `ISiteSection.cs`. **`[PREGUNTA: aplicada la recomendada: no se añade ninguna clave a data/locale (sin permiso); falta la entrada de la frase de la cota (inglés y español) con el id que decida la principal y el cableado que la pase a GroundSection]`**

## Fuera de alcance
La sección de caminos (021b-1 y 021b-2), las de escalón y clima, la profundidad del agua; la ficha de un tramo o de un muro (regla 16 y muros 005); seleccionar objetos superpuestos.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~SiteInspectionTests|FullyQualifiedName~GroundSectionTests"` con las firmas compilando y sin comportamiento: 6 fallan y 9 pasan (los de «cerrado»: herramienta activa, sin punto, fuera del mapa, cielo, cerrar, abrir una herramienta, que con la firma vacía ya dan el estado cerrado). Aserciones que fallan:
- `SiteInspectionTests.WithoutATool_ConsultingAPointOfTheGround_SelectsItsCellAndOpens`: `Assert.True() Failure, Expected: True, Actual: False`
- `SiteInspectionTests.TheSheet_IsTheLinesOfEverySection_InTheirFixedOrder`: `Expected ["site.first", "site.second"], Actual []`
- `GroundSectionTests.TheLine_IsTheHeightOfTheGroundOfTheCell`, `AfterAPublication_TheLineFollowsTheNewHeight`, `TheSection_GivesNoWaterDepthAndOnlyTheHeight`: `Assert.Single() Failure: The collection was empty`
- `GroundSectionTests.WithoutNewPublications_TheLineKeepsTheLastHeight`: `Sequence contains no elements`

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 1782 (tras el commit `fix`, 61 de los filtrados en verde, incluido `NoLiteralsInCodeTests`), Simulation 8607 · build sin warnings · `dotnet format --verify-no-changes` OK · `comprobar-premisas.ps1`: sin hallazgos. Lentas: N/A (no se toca Simulation ni `data/`).

## Dependencias
- Depende de: 010 (saber si hay herramienta activa).
- Desbloquea: 020; de los muros, 005 (la ficha del muro usa el mismo marco).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Revisión de código
Fecha: 2026-12-19 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: SiteInspection.cs, ISiteSection.cs, GroundSection.cs
1. `SiteInspection.Selected` cierra la ficha al leerse con una herramienta activa; si una herramienta se abre y se cierra sin ninguna lectura entre medias, la ficha sigue abierta — Consecuencia: la ficha podría reaparecer tras usar una herramienta si la vista no la lee cada fotograma — Propuesta: deuda (disparador: cableado de 020, donde la vista lee la ficha cada fotograma; si no, un evento `Changed` en `ToolSelector`).
2. `Selected` muta estado al leerse (un getter con efecto) — Consecuencia: lectura menos obvia para quien mantenga el código — Propuesta: se resuelve junto con la 1.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria-b.md (commit cc04f63f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-19: revision independiente previa APROBADA, bateria completa 2026-12-19-bateria-b PASS; sin captura ni medicion pendiente del usuario.
