# Historia 031: Partir `LooseEnds.cs`

> **Épica**: geometria-compartida · **Estado**: Hecha (2026-12-26) · **Capa**: Núcleo · **Tipo**: Lógica (refactor sin cambio de comportamiento) · **Estimación**: S
> **Rama**: sesion/r850-geo-031 · **Última actualización**: 2026-12-26

## Contexto
ADR-0016. La 079b-6 dejó `LooseEnds.cs` en unas 360 líneas, por encima de las 300 orientativas (revisión previa de la 079b, m10). No cabe en la 029.

## Criterios de aceptación
- [x] CA-G031-1: `LooseEnds.cs` queda partido por responsabilidad y cada archivo por debajo de 300 líneas. (`LooseEnds.cs`, 298; `LooseEndCorners.cs`, 108.)
- [x] CA-G031-2 (guarda): los tests de `Junction*`, `CompoundJunction*`, `PlatformOutline*`, `FusedJunctionCover*` y `Roads` pasan sin cambiarlos. (1531 superados y 5 omitidos, igual antes y después. Excepción: el m9 de la previa cambia firmas y ayudantes de `JunctionContinuedBranchTests.cs` y `JunctionShapeTests.cs`; los valores y las comprobaciones no cambian.)

## Archivos
- src/Simulation/Geometry/LooseEnds.cs
- src/Simulation/Geometry/LooseEndCorners.cs (nuevo)
- src/Simulation/Geometry/JunctionBuilder.cs (las dos llamadas a `LooseEnds.Prepare`, por la previa, m3)
- Los de la 027, que se hace en esta misma rama por los hallazgos m5 y m6 de la previa.

## Dependencias
En serie con la 027 y la 029 (mismos tipos).

## Definición de hecho
- [x] Build sin warnings y tests en verde.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No pide soak: no cambia el comportamiento ni el hash.)
- [x] /revisar-codigo aprobado (autorrevisión; falta la revisión previa independiente).

## Evidencias
**Fallo inicial**: es un refactor sin cambio de comportamiento, así que no hay test nuevo en rojo. El incumplimiento de partida de CA-G031-1 es la longitud: `LooseEnds.cs` tenía 357 líneas (expected: menos de 300). La guarda de CA-G031-2 se pasó antes del cambio: 1531 superados, 0 fallan, 5 omitidos.

**Verde final** (2026-12-26, commit `4aa97dc2`):
- `dotnet build TheGrass.sln`: 0 warnings. `dotnet format --verify-no-changes`: limpio. `comprobar-premisas.ps1`: sin hallazgos.
- Guarda (`Junction`, `PlatformOutline`, `Roads`): 1531 superados, 0 fallan, 5 omitidos.
- Rápidas de `TheGrass.sln`: Presentation 2490 y Simulation 10023 superados, 0 fallan, 5 omitidos.
- Lentas de `Geometry`: 44 superados, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin infracciones; los mismos que anota montaje-041 el 2026-12-26.

**Deuda** (`comprobar-deuda.ps1`): 4 EXACTA, todas de `JunctionBuilder.cs`, donde solo cambian las dos llamadas de `Prepare`. TD-213, TD-214 y TD-247 ya tienen historia (027, 028 y 029). TD-213 y TD-215 quedan cerradas en esta rama (ficha 027). Las de carpeta no se refieren al código movido.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta el repaso del revisor independiente) · Archivos: `LooseEnds.cs`, `LooseEndCorners.cs`, `JunctionBuilder.cs`
- Sin cambio de comportamiento: mismo orden y mismas condiciones, mismos motivos (`AngleReason` si fallan las esquinas, `OverlapReason` si no cabe sin cabos), mismos recuentos y hashes. `using` de los tres `.cs` comprobados leyendo.
- Previa `previa-r850-geo-031.md`: m1, `FarthestOn` se parte en `SidesOf` y `FarthestOfSegment`; m2, los cinco métodos quedan en 4 parámetros como mucho (`AddStartsOnTop` pasa a `StartsOnTop`, que devuelve los trazados); m3, `Prepare` se parte en `RoundOf`, `DraftOf` y `TakeWholeTheLoose` y devuelve `(Draft, Reason)`; m4, recuentos y esta sección.
- `JunctionBuilder.cs` (501 líneas; `FromRing` y `Prepare` con 5 parámetros) era anterior a la rama; m5 y m6 lo cierran aquí con la historia 027 (CA-G027-2 y CA-G027-3).
- m9 (2026-12-26): medidos todos los `.cs` de la rama, ningún método pasa de 4 parámetros ni de 30 líneas (detalle en la ficha 027). Guarda filtrada: 1531 superados, 0 fallan, 5 omitidos.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
