# Historia 149b: De lejos, las tramas, los contornos y la silueta no encogen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso
> **Capa**: Presentación · **Tipo**: Visual (con test de la silueta) · **Estimación**: M
> **Origen**: partida de la [149](historia-149-patrones-a-escala-de-pantalla.md)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Requisitos visuales y sonoros», «Patrones a escala de pantalla» y «Validez sin depender del color»
> **Requisitos**: TR-trazado-007 · **ADR**: ADR-0017 (marcas de interfaz en el mundo, D9; aprobado)
> **Cambia la simulación**: no
> **Última actualización**: 2026-12-27

## Regla
La escala `f` de la 149 (`ScreenPattern`, dato `pattern_min_tile_px`; sin datos nuevos) se aplica a:
- las tramas del plano (`PlanMaterials`: desconocida, ajustada, no construible y «existente que cambia»): se escala la UV del material (`Uv1Scale`), sin rehacer la malla;
- las marcas de Editar (`RoadEditMarksDrawing`): el rayado, por la UV del material; los contornos (0,25 y 0,5 × `pattern_tile_m` de ancho) se multiplican por `f`, rehaciendo su malla al cambiar de escalón;
- la silueta discontinua (`PlanSilhouette`): `dash_length_m` y `dash_gap_m` se multiplican por `f`.

Los bordes de las piezas y los trazos de la silueta siguen siendo líneas de 1 px: ese es su grosor mínimo. El contorno grueso es de la 149c. [PREGUNTA: aplicada la recomendada — 1 px basta como grosor mínimo de los bordes.]

## Criterios de aceptación
**Con test**
- [ ] CA-H149b-1: con las mismas marcas, `PlanSilhouette` vuelve a dar guiones cuando cambia la escala, con guion y hueco multiplicados por `f`; con las mismas marcas y la misma escala no los rehace.

**Con captura** (semilla 1; a unos 20 m, 150 m y 1000 m)
- [ ] CA-H149b-2: un relleno de Terreno sin confirmar, de al menos 40 m de lado, con parte ajustada y parte no construible: a las tres distancias se distinguen el rayado de una dirección del cruzado, sin parpadeo ni tinte liso. Un camino estrecho a 1000 m no entra: lo cubre la 149c.
- [ ] CA-H149b-3: en Editar, un tramo marcado para borrar y uno seleccionado: el contorno se lee a las tres distancias, y el rayado a 20 y 150 m.
- [ ] CA-H149b-4: la silueta de una parte ajustada de al menos 100 m se ve discontinua a las tres distancias.
- [ ] CA-H149b-5: a unos 20 m todo mide lo mismo que hoy.

**Lo comprueba la revisión**
- [ ] CA-H149b-6: con el escalón quieto no se rehace ninguna malla ni se reserva memoria por fotograma; el plano de Terreno y su fantasma usan la misma escala.

## Notas de implementación
- `PlanDrawing` ya tiene `_Process`: ahí mira la cámara. `RoadEditMarksDrawing.Show` se llama en cada fotograma.
- `StripesOf` usa mipmaps: con la trama nunca menor de `pattern_min_tile_px` deja de fundirse en un tinte.

## Fuera de alcance
- Contorno grueso e icono (149c). Chevrones y rellenos de corte, aún sin dibujar.

## Archivos (4 de producción)
- `src/Game/Tools/PlanMaterials.cs`
- `src/Game/Tools/PlanDrawing.cs`
- `src/Game/Tools/RoadEditMarksDrawing.cs`
- `src/Presentation/Tools/PlanSilhouette.cs`
- Tests: `tests/Presentation.Tests/Visual/PlanSilhouetteTests.cs`.

## Dependencias
149.

## Evidencias
**Exigido**: test antes que la implementación (CA-H149b-1) y capturas revisadas por el usuario (CA-H149b-2 a 5).
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanSilhouetteTests" -m:1`, con la firma que acepta la escala y no la usa:
- `AnotherScale_CutsTheSameMarksAgain_WithDashAndGapMultiplied`: `Assert.True() Failure · Expected: True · Actual: False`.
- 18 pasan, 1 falla (los otros dos casos nuevos son guardas: ya se cumplen sin implementación).
**Verde final**: —

## Revisión de código
—

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Añadido por la previa r949-149
- [ ] Los contornos y la silueta ensanchados no se hunden en el terreno convexo: la altura sobre el suelo crece con la escala (como se arregla en la 149).
- [ ] Los textos de las marcas de Editar (`RoadEditMarksDrawing`) se apoyan en su punto por abajo y de lejos no salen cortados por el suelo.
