# Revisión previa: r1369-pasarelas-045 (caminos 045)

> Revisión independiente de solo lectura, sesión `r1370-revision-045`, 2027-01-01. Diff `main...sesion/r1369-pasarelas-045`, 5 commits.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: ecec7a9aea08739ff792d8159555aca9a894cfb7

El arreglo es correcto. Queda un menor, de un comentario: cabe en la vía corta.

## Hallazgos

### m1 (menor, abierto): un comentario de `RoadShape.HeightAt` ya no es cierto
`src/Presentation/Tools/RoadEditSight.cs:19-20` dice que la altura sobre un tablero es la de su rampa «as `FootbridgeMesh` draws it». Desde esta rama la malla va 10 mm por encima de esa rampa.
**Escenario:** quien dibuje algo pegado al tablero fiándose de `HeightAt` lo dejará 10 mm por debajo y no se verá. Hoy no pasa: las marcas de Editar se levantan 100 mm (`src/Game/Tools/RoadEditMarksDrawing.cs:186`) y quedan 90 mm por encima.
**Arreglo:** decir que es la rampa entre los nodos, sin la subida con la que se dibuja el tablero. No hace falta cambiar código.

### Descartado
- El commit `feat` saca también dos métodos (`AddVersionFourFootbridge` y `FootbridgeOf`) sin cambiar lo que hacen. Los pide el límite de tamaño al añadir la versión 9, y separarlos exigiría reescribir el historial.

## Migración del esquema (8 a 9)
- El paso 8 añade `footbridge_deck_lift_mm` = 10 a cada vista, con el valor congelado en el código como en las versiones anteriores. Lo que no tiene la forma esperada se deja para que lo nombre la validación.
- El paso 3 escribe los mismos tres valores que antes (150, 200 y `#8b6b45`).
- El esquema, los datos y `SchemaMigrations(9)` coinciden. La clave es obligatoria, entera y de 1 mm como mínimo.
- Con test: archivo de la versión 8, de la 3 y de la 4, clave ausente y valor 0. No queda ningún otro archivo del repositorio en la versión 8 de esta tabla.

## Línea base de tamaños
No crece: 391 líneas antes y después. Cambian dos cifras y las dos bajan: `Migrations()` de 64 a 62 y `Typed(...)` de 40 a 37. Es un límite más estricto.

## Simulación y hash
- Ningún cambio en `src/Simulation`, `src/ModApi` ni `tools/`.
- `terrain_view` es una tabla de presentación, fuera del hash del contenido; `BaseData_TerrainView_StaysOutOfTheHashOfTheContent` pasa.
- No se ha pasado SimCli: el cambio es solo de presentación (`sesiones.md`, «Cuándo no hacen falta las lentas de simulación»).

## Dibujo
- La subida entra solo por `DeckTopM`, en los dos extremos: suben el tablero y la cabeza de los pilares. El grosor y el pie de los pilares no cambian.
- `ValleyStructures` pasa los tres valores en el orden de la firma.

## Tests
- El test nuevo mide todo el ancho y la primera celda de cada extremo, sobre los dos triángulos de cada cuadro, con la diagonal que da el diagnóstico de Terrain3D.
- **Mutación:** con la subida a 8 mm en `data/` fallan sus cuatro casos («only 0,0080 m»). Dato restaurado.
- Las comprobaciones de la 042b descuentan la subida y conservan sus tolerancias de 0,05 y 0,08 m: no se aflojan.
- `FootbridgeAccessTests.Hillside.cs` solo cambia la sangría de un comentario, por `dotnet format`.

## Comprobaciones
- `dotnet build TheGrass.sln -m:1`: 0 avisos.
- Debug, filtrado: Presentation 250/250 (pasarelas y Editar caminos); Simulation 243/243 (pasarela dibujada, `TerrainView*`, `CodeSize`, retirada de pasarela).
- No repetidas, cito la ficha: la batería rápida entera y las lentas de `Content` en Release (382/382).
- Premisas, ficha y documentos: sin problemas. El test va antes que la implementación y el fallo inicial es de aserción.
- Tests aflojados: un aviso, `size-baseline.txt`, explicado arriba. Neto: +6 aserciones, +9 casos.
- Deuda: 17 avisos, todos de carpeta. Por su resumen, ninguno trata de esta tabla ni de la pasarela.
- Archivos de producción: 5, dentro del límite.

## Pendiente, no es hallazgo
- CA-H045-3: captura de las esquinas de 11-d, 11-f y 07, que revisa el usuario.
- Para la principal: la fila 045 de `production/epics/pasarelas.md:29` sigue en `Lista`.

Repaso corto de la principal (2027-01-01): m1 corregido en ecec7a9ae (solo comentario). APROBADA.
