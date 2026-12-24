# Previa r763: `sesion/r760-epica-vegetacion` (épica y 45 fichas, solo texto)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

Repaso de `198a80c9..60e252f9`. Los 2 medios y el menor anteriores están cerrados. Quedan 2 menores en la 032, nueva al partir la antigua. Ninguno afecta a las 5 `Lista` (002, 004, 007, 026 y 030b). Sin `dotnet`: comprobado leyendo fichas y código.

## Menores
1. **032: falta la clase sin motor que prueba el test.** `GreeneryTextures.cs` va en `src/Game` y usa tipos de Godot, como `RoadTileTextures`, y `Presentation.Tests` no puede referenciar Godot. El criterio «cada celda cae en su sitio… test sin motor» no sale con los archivos listados: `GreeneryTexturesTests` no podría compilar esa clase. Arreglo: listar la clase del reparto en `src/Presentation/View/` (como `RoadTileSlots`) y apuntar el test a ella. Son 5 archivos.
2. **032: la medida y la captura no ejercitan nada en el juego.** El único que crea `TerrainBuildSource` es `ValleyView.cs:138`, que llega en la 032b. Hasta entonces no hay fuente de verdor, no se crean texturas (cuarto criterio) y «se mide cuánto tarda en subir la cuota» no tiene camino real; la captura sin cambios sale igual por construcción. Arreglo: pasar la medida (y bajar la cuota si no cabe) a la 032b, cuyo criterio de rendimiento hoy dice «sin impacto esperado». Allí caben `terrain_view.jsonc` como quinto archivo.

## Comprobado y conforme
- 028 y 029: la operación que vacía celdas y el proceso `PerStep` cierran CA-33 en el paso de la obra; 5 archivos en la 029.
- 030, 030b, 031 y 032b: archivos recontados, todos ≤ 5; los escalones quedan como `[PREGUNTA]`.
- 021b: `HerbaceousHashing.cs` en la lista, 4 archivos.
- Tabla de la épica: 17 del MVP (5 `Lista`, 12 bloqueadas) y 28 aplazadas. `comprobar-epicas.ps1`: sin desfases. `validar-docs.ps1`: 0 errores, 0 avisos.

## Para la principal
- Se pueden repartir ya: 030b (sin permiso P-V); con P-V, 004 y 026; la 002 cuando se libere `BaseGameContent.cs` (r748); después la 007.
- Con el recorte, las primeras historias de vegetación ya no usan tablas de entidades: revisar el disparador «primera historia de vegetación» de TD-079, TD-080 y TD-102.
- La épica lista lo que contradice el recorte (reglas 16 y 29 de la especificación, terraformación 024, montaje 040).
