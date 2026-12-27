# Historia 149b: De lejos, las tramas, los contornos y la silueta no encogen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-27)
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
- [x] CA-H149b-1: con las mismas marcas, `PlanSilhouette` vuelve a dar guiones cuando cambia la escala, con guion y hueco multiplicados por `f`; con las mismas marcas y la misma escala no los rehace. — `PlanSilhouetteTests`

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

## Archivos (6 de producción)
- `src/Game/Tools/PlanMaterials.cs`
- `src/Game/Tools/PlanDrawing.cs`
- `src/Game/Tools/RoadEditMarksDrawing.cs`
- `src/Presentation/Tools/PlanSilhouette.cs`
- `src/Game/Tools/ViewScreenScale.cs` (nuevo: el cálculo de la escala desde la cámara, que estaba dentro de `QueuedPlanMarks`)
- `src/Game/Tools/QueuedPlanMarks.cs` (usa `ViewScreenScale`; sin cambio de comportamiento)
- Tests: `tests/Presentation.Tests/Visual/PlanSilhouetteTests.cs`.

## Dependencias
149.

## Evidencias
**Exigido**: test antes que la implementación (CA-H149b-1) y capturas revisadas por el usuario (CA-H149b-2 a 5).
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanSilhouetteTests" -m:1`, con la firma que acepta la escala y no la usa:
- `AnotherScale_CutsTheSameMarksAgain_WithDashAndGapMultiplied`: `Assert.True() Failure · Expected: True · Actual: False`.
- 18 pasan, 1 falla (los otros dos casos nuevos son guardas: ya se cumplen sin implementación).
**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Presentation` 3007 pasan, `Simulation` 10730 pasan y 1 omitido, 0 fallan. Lentas en Release: `Presentation` `Tools` 4 pasan. Build sin warnings y `dotnet format --verify-no-changes` limpio. Sin cambios en `data/` ni en la simulación.

**Capturas** (2026-12-27, semilla 1, jugando con el MCP, ventana de 1152 × 648, en `production/informes/evidencias/herramientas-de-trazado-149b/`; **pendientes de revisión del usuario**). El trazado es un camino de unos 200 m con un codo ajustado.
- `01-trazado-20m.png`: a 20 m, guiones de la silueta de 0,5 m y rayado del codo como antes.
- `02-trazado-150m.png` y `03-trazado-1100m.png` (repetidas tras H1 de la previa): la silueta va sobre el eje. **Qué mirar**: si se lee discontinua; a 1100 m el camino mide 1 px y cuesta verla.
- `04-editar-20m-borrar.png` y `07-editar-20m-seleccionado.png`: tramo marcado para borrar y tramo seleccionado a 20 m.
- `05-editar-150m.png` y `06-editar-1100m.png` (repetidas tras H2): el contorno rodea el relleno por los dos lados. En las dos, el tramo marcado para borrar cruza el borde del escarpe: la 06 es la prueba de terreno convexo a 1100 m.
- `08-pendiente-desde-terreno-1100m.png`: con la herramienta Terreno abierta, el texto «pendiente».
- `09-editar-en-cola-1100m.png`: borrado confirmado, en pausa: el texto «En cola», que el suelo sí puede tapar, sale entero sobre su punto.
- `10-rayados-150m.png` y `11-rayados-20m.png`: camino con una parte no construible (rayado cruzado) y otra ajustada (de una dirección); en la 11 se ven contiguas. En la 10 la ajustada es pequeña y la tapa en parte el texto.
- A 648 px de alto el escalón a 1100 m es 32.

**Pendiente, CA-H149b-2**: hoy ninguna herramienta dibuja un relleno de Terreno (solo Excavar traza; Rellenar llega con las historias 089b3 y 089b), así que no hay un área de 40 m que capturar. La [089b](historia-089b-rellenar-un-area-en-el-valle.md) ya recoge en sus criterios la captura de esa área a 20, 150 y 1000 m. El código ya la cubre: la escala va en los materiales de `PlanDrawing`, comunes a todo plano.

**Arreglos de la previa r960-149b** (2026-12-27, `fd395a6d1`): H1 silueta a altura fija; H2 el relleno sube con su contorno; H3 sin nada dibujado no se lanza el rayo de la escala; H4 capturas 09 a 11. Son presentación pura: sin test nuevo (no hay proyecto de tests de `src/Game`). Verde: rápidas, `Presentation` 3010 y `Simulation` 10776 pasan, 1 omitido.

**Decisiones propias**:
- La altura de los contornos se multiplica por `f`, y con ella la del relleno que rodean; la silueta, el plano y «en cola» de Editar van a altura fija.
- Los contornos de una capa vacía no se rehacen, ni la silueta sin partes ajustadas.
- `PlanDrawing` (unas 320 líneas) y `RoadEditMarksDrawing` (unas 380, ya pasaba de 300) superan el tamaño orientativo: separar `Layer` sería un séptimo archivo de producción. [PREGUNTA: aplicada la recomendada — no se parte en esta historia.]

## Revisión de código
Repaso propio de la sesión (2026-12-27, sin subagente); no sustituye a la revisión independiente previa a la integración.
- `comprobar-premisas` sin hallazgos; `comprobar-deuda` sin deuda en los archivos de la rama; el `using` sin uso de `QueuedPlanMarks` se ha quitado.
- CA-H149b-6: las mallas solo se rehacen al cambiar de escalón; en el fotograma, el rayo de `TerrainPicker` no reserva memoria. Plano, fantasma, marcas de Editar y cola calculan la escala con `ViewScreenScale`.
- `src/Simulation` sin cambios.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Añadido por la previa r949-149
- [ ] Los contornos ensanchados no se hunden en el terreno convexo: la altura sobre el suelo crece con la escala (como se arregla en la 149). La silueta, sin anchura, va a altura fija (H1 de la previa r960-149b).
- [ ] Los textos de las marcas de Editar (`RoadEditMarksDrawing`) se apoyan en su punto por abajo y de lejos no salen cortados por el suelo.

**Captura aceptada por el usuario el 2026-12-27** (`05-editar-150m`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
