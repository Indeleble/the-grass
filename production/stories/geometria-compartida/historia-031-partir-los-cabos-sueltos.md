# Historia 031: Partir `LooseEnds.cs`

> **Épica**: geometria-compartida · **Estado**: Implementada (2026-12-26; contar archivos al repartir: 2 previstos) · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Rama**: sesion/r850-geo-031 · **Última actualización**: 2026-12-26

## Contexto
ADR-0016. La 079b-6 dejó `LooseEnds.cs` en unas 360 líneas, por encima de las 300 orientativas (revisión previa de la 079b, m10). No cabe en la 029.

## Criterios de aceptación
- [x] CA-G031-1: `LooseEnds.cs` queda partido por responsabilidad y cada archivo por debajo de 300 líneas. (`LooseEnds.cs`, 259; `LooseEndCorners.cs`, 108.)
- [ ] CA-G031-2 (guarda): los tests de `Junction*`, `CompoundJunction*`, `PlatformOutline*`, `FusedJunctionCover*` y `Roads` pasan sin cambiarlos. (1531 superados y 5 omitidos, igual antes y después.)

## Archivos
- src/Simulation/Geometry/LooseEnds.cs
- src/Simulation/Geometry/LooseEndCorners.cs (nuevo)

## Dependencias
En serie con la 027 y la 029 (mismos tipos).

## Definición de hecho
- [x] Build sin warnings y tests en verde.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No pide soak: no cambia el comportamiento ni el hash.)
- [x] /revisar-codigo aprobado (autorrevisión; falta la revisión previa independiente).

## Evidencias
**Fallo inicial**: es un refactor sin cambio de comportamiento, así que no hay test nuevo en rojo. El incumplimiento de partida de CA-G031-1 es la longitud: `LooseEnds.cs` tenía 357 líneas (expected: menos de 300). La guarda de CA-G031-2 se pasó antes del cambio: 1531 superados, 0 fallan, 5 omitidos.

**Verde final** (2026-12-26, commit `6fc73b2c`):
- `dotnet build TheGrass.sln`: 0 warnings. `dotnet format --verify-no-changes`: limpio. `comprobar-premisas.ps1`: sin hallazgos.
- Guarda (`Junction`, `PlatformOutline`, `Roads`): 1531 superados, 0 fallan, 5 omitidos.
- Rápidas de `TheGrass.sln`: Presentation 2490 y Simulation 10023 superados, 0 fallan, 5 omitidos.
- Lentas de `Geometry`: 44 superados, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin infracciones; los mismos que anota montaje-041 el 2026-12-26.

**Deuda** (`comprobar-deuda.ps1`): ninguna EXACTA; las 30 de carpeta no se refieren al código movido.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED · Archivos: `LooseEnds.cs`, `LooseEndCorners.cs`
- El código movido es el mismo; solo cambian la visibilidad de lo que usa `LooseEnds` y un `using static`. `using` comprobados leyendo.
- Excepciones a los umbrales orientativos, anteriores y sin cambio: `FarthestOn` (unas 36 líneas) recorre en un solo sitio trazados, bordes y segmentos; `PastTheRoadBetween`, `CornersWith` y `AddBetweenNodes` tienen 5 parámetros (los dos caminos, la forma y el ancho), y agruparlos solo para ellos no aclara nada.
