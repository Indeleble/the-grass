# Revisión previa: sesion/r701-trazado-087a (historia 087a, StrokeBand)

Veredicto: APROBADA
Hallazgos abiertos: 0

Diff `main...sesion/r701-trazado-087a`: 4 archivos, 4 commits (refactor → test → feat → docs).

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre la rama: sin hallazgos.
- `dotnet test --filter StrokeBand|RoadPlan` (-m:1): 255 superadas, 0 fallos.
- `dotnet format whitespace --verify-no-changes` sobre los 3 archivos de código: limpio.
- Historial: el test (`598abe2e`) va antes de la implementación (`6647a53f`); el refactor (`5f4bd628`) va en commit aparte y sin cambio de comportamiento.

## Revisión
- `src/Simulation/Geometry/StrokeBand.cs`: C# puro, sin Godot, sin RNG ni fecha, sin números de diseño (el ancho llega por parámetro). Aritmética entera exacta (`Exact.Root`, `Exact.Rounded`), igual que el código que sustituye.
- El bisel es correcto. El signo del giro elige el lado exterior. Los tramos paralelos no añaden triángulo, y los de longitud cero se saltan sin romper la contigüidad `To == next.From`. En un giro de 180° (`turn == 0`) no hay bisel, y los rectángulos se solapan sin dejar huecos.
- `RoadPlanSurface` pasa a `StrokeBand.Rectangles` con el mismo resultado: los tests de caminos siguen en verde.
- Tests: cubren bisel (polígonos y celdas), fila/offset, orden sin repetidos, recorte en el borde del mapa, eje degenerado y ancho no positivo.

## Hallazgos
- Menor (descartado, con motivo): `StrokeBand.Rectangles` no valida `widthMm`, mientras que `Polygons` y `Cells` lanzan. Es el comportamiento que ya tenía el método interno que sustituye, y sus llamantes pasan anchos de datos validados. No hace falta cambiarlo en esta historia.
- Menor (descartado, con motivo): queda una línea en blanco antes de `}` al final de `RoadPlanSurface.cs`, y `dotnet format` no la marca. Es estética.

Pendiente fuera de la rama: nada. El cableado a la herramienta (088 y siguientes) queda fuera del alcance de la 087a.
