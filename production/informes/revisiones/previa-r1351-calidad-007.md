# Revisión previa: r1351-calidad-007 (calidad-de-codigo 007 y 008)

> Revisión independiente: `r1353-revision-007`, `main...504b67a21` · 2027-01-01

Veredicto: APROBADA
Hallazgos abiertos: 0

Repaso corto de la principal (2027-01-01): el único hallazgo es una cifra de `production/`, corregida en `main` al integrar.
Deuda solucionable pendiente: 0
Commit revisado: 504b67a2150491ffe27b8f4b467026696ff45b9b

El código está bien: las tres herramientas se comportan igual que antes y no hay que tocarlo. Lo único abierto es una cifra de la ficha 008, que se corrige con un commit de `production/`.

## Hallazgo abierto
1. **[MENOR] Cifra equivocada en la ficha 008.** `production/stories/calidad-de-codigo/historia-008-la-pregunta-del-plano-una-sola-vez.md:21` dice «terreno 302 → 238», pero `TerrainPlanController.cs` tiene 240 líneas (302 + 18 − 80). El criterio se cumple igual (menos de 300). Arreglo: poner 240. Importa porque la historia 001 fijará los tamaños de referencia.

## Filtro
- `using` sin uso (sobre `Presentation.Tests`), premisas, tests aflojados, `validar-docs`, `comprobar-historia` y `dotnet format` de `Tools`: sin avisos.
- `comprobar-deuda`: solo TD-513 (CARPETA, `OrderTracker`). Su disparador, las órdenes de una partida cargada, no se cumple aquí.
- `Presentation.Tests` en `504b67a21`: 4221 rápidas (Debug) y 5 lentas de `Tools` (Release), en verde. Las de `Simulation` no se repiten: la rama no la toca, y por eso tampoco hay hash con río.
- Fallos iniciales repetidos: en `1b498414c` fallan 7 de 13 (`PlanRegionTests`) y en `027e0aae9` los 9 de `PlanQueryTests`, todos por aserción, como dicen las fichas.
- Ningún test existente cambia: la rama solo añade dos archivos de test. No se ha abierto el juego.

## Comportamiento, comparado con `main`
- **Orden del fotograma.** Acequias y terreno: recoger, confirmación, (cancelación en terreno), preguntar si toca, recoger. Caminos: confirmación, preguntar si toca, recoger. Igual que antes.
- **Sin trazos que evaluar.** Acequias y terreno siguen saliendo antes de `PlanQuery.Frame`, así que el aviso de publicación nueva no se gasta. En caminos sí se gasta, como antes.
- **Caducidad.** Se pregunta con una versión nueva del plano, o si una publicación cambió la firma de sus chunks. La firma se mira una vez por publicación. `Current` exige la versión actual, como hacían las tres `View` y `Seen` de acequias.
- **Espera y reintento.** Si la región no ha llegado no se pregunta ni se apunta la versión, y se reintenta al llegar. El aviso de publicación se apaga igual que antes.
- **Caminos sin tramos.** Se apuntan versión y firma sin lanzar la consulta. La región se lee de la captura después de atender la confirmación, no antes.
- **Chunks.** En caminos siguen dependiendo del plano y de la red (`SeenChunks`). En las otras dos, `PlanStrokes` los calcula una vez por versión y en los mismos momentos.
- **Búsqueda binaria de acequias por recorrido.** Da lo mismo con regiones ordenadas, y lo están todas: `CaptureBuilder` usa `SortedSet` y la unión con la región del fantasma se ordena (`DitchToolFeed.cs:229`).
- **Consultas compartidas.** Las confirmaciones de terreno y de caminos reciben la misma `PreviewQuery` que usa `PlanQuery`. Los ejecutores se piden en el mismo orden.
- **`DitchTraces`.** Es el código anterior movido, sin cambios de lógica.

## Límites de `codigo.md`
- Clases: acequias 278 líneas, terreno 240, caminos 263; lo nuevo, 122 (`PlanQuery.cs`), 48 y 42 por archivo.
- En lo nuevo, ningún método pasa de 30 líneas, de 4 parámetros ni de complejidad 10.
- Un fotograma sin cambios no reserva memoria en `PlanRegion` (con test). `PlanQuery` solo crea la petición cuando pregunta.
- 5 archivos de producción en la 008 (4 previstos): `DitchTraces.cs` está justificado en la ficha y cabe en el límite.

## Apuntado, no cuenta como pendiente
- `DitchGhost` conserva su versión y su firma. Su regla es otra (no pregunta mientras calcula) y la 008 no lo incluye.

## Para la principal
- Con la cifra corregida basta un repaso corto: el commit solo toca `production/`.
- Estado de la 007 y la 008 en la tabla de la épica.
