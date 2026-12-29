# Revisión previa: sesion/r1124-publicar-acequias (obras-hidraulicas 013)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1127-rev-publicar, solo lectura · **Código revisado**: `4c8491c18`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

No hay errores de comportamiento en lo que hoy se ejecuta. Los dos hallazgos son de contrato con la 017g y de un test que falta; los dos caben en la rama.

## Hallazgos

### M1 (medio): la vista no puede leer las caras publicadas
`src/Simulation/Publication/PublishedDitches.cs:10`
- `PublishedDitchFace.Face` es un `World.Terrain.FaceIndex`, tipo que Presentation no tiene permitido nombrar. Comprobado: con un método en `DitchMirror` que lee `face.Face.Value` falla `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` (`Collection: ["TheGrass.Simulation.World.Terrain.FaceIndex"]`).
- Además, el paso de cara a celdas (`GridShape.CellOwning`, `FaceChannels.CellsOf`) es `internal`. La **017g** pide en cada vértice las dos celdas de la cadena y su peso; con lo publicado tendría que copiar la numeración de las caras en Presentation y deducir de qué lado empieza la cadena.
- La **017c** no se ve afectada: solo usa la cota y el orden.
- Arreglo recomendado: publicar también las celdas de la cadena en orden (n + 1 `CellIndex`, tipo ya permitido), desde el inicio del trazo, con test antes en un trazo de este a oeste, en uno de una sola cara y en un paso por esquina. `Face` puede quedarse si algo de la vista lo necesita, y entonces `FaceIndex` entra en la lista del test con su motivo; si no, se quita. El criterio de la 013 decía que las celdas «no se exigen», pero remitía a añadirlas si el veredicto las pedía, y la 017g ya las pide.

### m1 (menor): ningún test vigila el ancho
`src/Simulation/HydraulicWorks/DitchPublisher.cs:55`
- Todos los tests del publicador usan el tipo de 0,5 m. Comprobado: con `widthCm = 50` fijo pasan todos los `SessionDitch*`.
- Escenario: una regresión publicaría la acequia de 1 m con 0,5 m, y se dibujaría y marcaría trozos con la mitad de ancho.
- Tampoco se prueba la decisión propia de tomar el ancho del canal y no el de `data/` (ADR-0012 D12).
- Arreglo: un caso con el tipo ancho (1 000 mm) y otro en que el canal y el tipo no midan lo mismo.

## Comprobado sin defectos
- **Búferes y `StepPublication`**: `PublishedDitches` no usa memoria de un fondo reutilizable, así que `DitchMirror` puede guardar sus filas tras `Release`. `Retire` se llama una vez, antes de sustituir el objeto, y nunca se comparte uno retirado. Si se funden varios pasos llega el último conjunto entero y la copia calcula la diferencia: no se pierden altas ni bajas.
- **Instantánea completa**: con `WholeLayers`, `Share` no escribe nada; llamar entonces al publicador no rompe la referencia.
- **Detectar cambios por ids**: vale. Los ids no se reutilizan, no hay orden que modifique una acequia y las dos columnas de cada cara con canal están bloqueadas (`TerrainEditor.ReasonToRefuseMove`), así que la solera absoluta no caduca.
- **Carga**: `RebuildDerived` rehace las cadenas y exige sus canales antes de publicar; la partida cargada entrega todas las acequias con las mismas caras y trazos.
- **Paso sin cambios**: comparación de tramos de memoria y la misma referencia; sin reservas en el publicador ni en `Apply`.
- **Trozos sucios**: altas, bajas y alcance exacto (medio ancho más margen) probados. Con el margen previsto en la 017b (1 000 mm), el alcance de 1,25 m cubre la boca de 1,4 m (0,7 m por lado) de la de 0,5 m a 1,2 m de hondo.
- **Orden y solera para la 017c**: las caras van en el orden de la cadena, también dibujando de este a oeste; las longitudes suman T; la cota es la de la celda más baja menos lo excavado, igual que `DitchBed.GroundOf`.
- **Hash**: el publicador no es estado; no entra en el hash ni en el guardado.
- **TDD**: `test` (`28fcd8609`) antes que `feat` (`083627594`), con aserciones que fallan; refactors aparte.

## Observación (no cuenta como hallazgo)
Al añadir una acequia se rehacen las filas de todas. Es lo mismo que hacen los caminos y ocurre una vez por orden, no por paso. No lo he medido.

## Deuda
`comprobar-deuda.ps1`: EXACTAS TD-418 (medir la generación, M, ajena a esta historia), TD-437 y TD-445 (bloqueadas por una decisión del usuario). No se pueden pagar aquí. De las de carpeta, no he visto ningún disparador cumplido.

## Pasado en esta revisión
- `comprobar-premisas.ps1`: sin hallazgos (sobre `4c8491c18`). `comprobar-historia.ps1`: sin problemas.
- Debug, sobre `4c8491c18`: `SessionDitch`, `ArchitectureTests` y `Publicacion`, 204 de 204; `DitchMirror` y `RoadField`, 65 de 65.
- No repetido: la batería rápida completa, las lentas y el hash con río; constan en la ficha.
