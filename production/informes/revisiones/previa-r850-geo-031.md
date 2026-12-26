# Revisión previa: r850-geo-031 (geometria-compartida 031)

Fecha: 2026-12-26 · Revisado: `main...sesion/r850-geo-031` (`6fc73b2c`..`6bf3c537`), solo lectura, sin `dotnet`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4 (m1 a m4)

## Comportamiento: sin cambios
- Los nueve métodos movidos (`CornersOf`, `PastTheRoadBetween`, `TurnsAway`, `IsBetween`, `LevelWithCuts`, `RoadBetween`, `CornersWith`, `Stretched` y las dos `WithLessRounding`, diez firmas) son iguales línea a línea; solo cambia la visibilidad de los que usa `LooseEnds`.
- `using static LooseEndCorners` no crea ambigüedad: `LooseEnds` no conserva miembros con esos nombres y `JunctionBuilder.CornersOf` va cualificado. No hay estado ni inicialización estática.
- Fuera de la clase solo se usan `LooseEnds.Prepare` y `PlatformOf` (`JunctionBuilder.cs:67,73,354`), intactos.
- `using`: todos en uso. `LooseEnds.cs`: `System` (`Array`, `Math`, `Int128`), `Generic` (`List`) y el `static`. `LooseEndCorners.cs`: `System` (`Int128`). La rama no tiene más `.cs`.
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1`: sin problemas. `comprobar-deuda.ps1`: ninguna EXACTA. La batería y SimCli son los que anota la ficha; no se repiten.

## Hallazgos (todos menores; anteriores a la rama, en los archivos que toca, y se arreglan en ella)
La excepción de la ficha no se admite: se puede arreglar en los dos archivos (tres con m3), dentro del tope, y «Antes de integrar, todo lo solucionable» no deja aceptarlo. Todo en un commit `refactor(...)`, sin cambiar orden ni condiciones.

- **m1 · menor** · `LooseEnds.cs:174-209` · `FarthestOn`, 36 líneas y tres bucles anidados. La razón dada («recorre en un solo sitio trazados, bordes y segmentos») no impide partirlo. Arreglo: `SidesOf(road)` (líneas 176-179) y `FarthestOfSegment(road, sides, (from, to), marginMm)` (líneas 185-204), y `FarthestOn` se queda con el máximo de todo. El máximo no depende del orden.
- **m2 · menor** · cinco métodos con 5 parámetros; la ficha solo cita tres. Arreglo:
  - `LooseEndCorners.cs:66` `CornersWith`: recibir la tupla que ya devuelve `RoadBetween` en vez de `way, back` (4).
  - `LooseEndCorners.cs:29` `PastTheRoadBetween` y `LooseEnds.cs:242` `AddBetweenNodes`: pasar el par `(BranchAxis Axis, BranchAxis Next)` (4).
  - `LooseEnds.cs:136` `AddStartsOnTop` (no citado): devolver los trazados (`StartsOnTop(strips, onTop, cuts, toleranceMm)`) y que quien llama haga `AddRange`, en el mismo orden (4).
  - `LooseEnds.cs:14` `Prepare` (no citado; 5 con el `out reason`): ver m3.
- **m3 · menor** · `LooseEnds.cs:14-66` · `Prepare` tiene 53 líneas, casi el doble del umbral, y la ficha no lo menciona. Arreglo: sacar el cálculo de una vuelta (franjas, `onTop`, esquinas, cubierto y cortes) y el cierre del borrador a métodos propios. Para los 4 parámetros, devolver `(JunctionDraft?, string? Reason)` y adaptar las dos llamadas de `JunctionBuilder.cs:67,73` (tercer archivo). Los motivos deben quedar igual: `AngleReason` si fallan las esquinas y `OverlapReason` si no cabe sin cabos.
- **m4 · menor** · ficha, CA-G031-1 y «Revisión de código» · dice 259 líneas y son 260 (357 − 98 + 1), y declara como excepciones solo cuatro métodos. Arreglo: actualizar recuentos y sección tras m1-m3.

## Queda apuntado
Nada. Las deudas de carpeta que salen (entre ellas TD-242 y TD-247, de `CompoundJunction`) no tocan el código movido.

## Para el repaso
Guarda (`Junction`, `PlatformOutline`, `Roads`) con el mismo recuento (1531 y 5 omitidos), build sin warnings y los dos hashes de SimCli sin cambio.
