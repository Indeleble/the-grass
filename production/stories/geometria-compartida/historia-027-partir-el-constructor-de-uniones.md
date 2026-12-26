# Historia 027: Partir el constructor de uniones

> **Épica**: geometria-compartida
> **Estado**: Hecha (2026-12-26)
> **Capa**: Base (geometría)
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Rama**: sesion/r850-geo-031 (con la 031)
> **Última actualización**: 2026-12-26

## Contexto
**Origen**: tanda B29 del triaje, previa de r691-079b. Paga lo que queda de TD-213 y parte de TD-247: `FromRing` y `Prepare` tienen 5 parámetros y `JunctionBuilder.cs` tiene 438 líneas.
**ADR**: ADR-0016 (aprobado), D4. **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- CA-G027-1: retirado; `JunctionOverlap` ya está en su archivo en `main` (`9e74310d`).
- [x] CA-G027-2: `FromRing` y `Prepare` tienen 4 parámetros como mucho. (También la sobrecarga pública de `Build` con `out reason`, que pasa a `BuildOrReason` y devuelve `(Pieces, Reason)`.)
- [x] CA-G027-3: el cálculo de esquinas (de `Between` a `WithFillet`, `Corner` y `Opening`) sale a su archivo; `JunctionBuilder.cs` baja de 300 líneas. (`JunctionBuilder.cs`, 248; `JunctionCorners.cs`, 265.)
- [x] CA-G027-4 (guarda): los tests de `Junction*`, `CompoundJunction*` y `Roads` pasan sin cambiarlos. (Excepción: las 3 llamadas a la sobrecarga de 5 parámetros, por encargo de la principal; las comprobaciones no cambian. Segunda excepción, m9 de la previa: ayudantes de test partidos o con menos parámetros; valores y comprobaciones iguales.)

## Archivos
Tocados: los 3 previstos más `LooseEnds.cs` y `LooseEndCorners.cs`, que llamaban a los miembros movidos; en tests, `JunctionShapeTests.cs` y `JunctionContinuedBranchTests.cs`.

Previstos (contados sobre `sesion/r691-079b`, 2026-12-25)
3 de producción en `src/Simulation/Geometry`: `JunctionBuilder.cs`, `CompoundJunction.cs` (llama a `Prepare`) y `JunctionCorners.cs` (nuevo).

## Fuera de alcance
`BranchAxis.cs` y TD-214 (028); `CompoundJunction.cs` y `JunctionElevation.cs` por tamaño (029); medir `JunctionOverlap` (TD-244, historia 030).

## Dependencias
La rama `sesion/r691-079b` integrada. Antes que la 028 y la 029 (comparten archivos).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Los refactors, en commits aparte.)
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00 sin cambios.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado (autorrevisión hecha) y revisión independiente previa a la integración (falta el repaso).

## Evidencias
**Fallo inicial**: refactor sin cambio de comportamiento, sin test nuevo en rojo. Incumplimiento de partida: `JunctionBuilder.cs` tenía 501 líneas (expected: menos de 300) y `FromRing`, `Prepare` y la sobrecarga de `Build` 5 parámetros (expected: 4 como mucho).

**Verde final** (2026-12-26, commit `a38a4bc5`):
- `dotnet build TheGrass.sln`: 0 warnings. `dotnet format --verify-no-changes` sobre lo tocado: limpio. `comprobar-premisas.ps1`: sin hallazgos.
- Rápidas de `TheGrass.sln`: Presentation 2490 y Simulation 10023 superados, 0 fallan, 5 omitidos (los mismos que antes).
- Lentas de `Geometry` y `Roads`: 55 superados, 0 fallan. Con las rápidas cubren toda la guarda, que tras el primer commit (`caadaa64`) se pasó además aparte: 1531 superados, 5 omitidos.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, sin infracciones; iguales que en la 031.

**Deuda**: cerradas TD-213 (`BranchAxis` y `JunctionOverlap` ya tenían archivo, `Absorb` ya no existe, `Between` baja de 30 líneas) y TD-215 (su escenario ya no se da). TD-214, TD-242 y TD-247 siguen en las historias 028, 032 y 029. TD-246 cerrada (m7 de la previa): su escenario ya no se da con el evaluador de caminos (motivo en el registro; comprobado por lectura). TD-247 deja de citar `JunctionBuilder.cs` (m8); TD-214 lo conserva, porque la 029 toca ahí `CoreRadius`.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta el repaso independiente) · Archivos: los 5 de producción y los 2 de tests
- Código movido con el mismo orden y las mismas condiciones. `PlatformRing` y `CoreRadius` delegan en `JunctionCorners` (`RoundingOf` y `RadiusOf`), porque con solo las esquinas el archivo se quedaba en unas 375 líneas.
- `Between` y `Assemble` bajan de 30 líneas (`OpeningOf`, `BranchesOf`); las ramas salen en el mismo orden: las del anillo y luego las tomadas enteras.
- `using` de todos los `.cs` de la rama comprobados leyendo: `JunctionBuilder.cs` pierde `TheGrass.ModApi.Numerics` y gana `System.Linq`.
- m9 de la previa (2026-12-26), con todos los `.cs` de la rama medidos:
  - Parámetros: `Bent` y las dos `TeeAt` de `JunctionContinuedBranchTests.cs` pasan de 5 a 4 (`Bend`, `RoadPoint`).
  - Más de 30 líneas: `OuterRing` (saca `LowestOuter`; `CompoundJunction.cs` gana `System.Linq`), `Between` (saca `Taper`) y tres tests (`Merge_ParallelRoadsOneOfWhichBends…`, `Build_AnyJunctionWithinTheLimits…`, `Build_RoadAtAnAngleOnATightCurve…`).
  - Quedan los `record` de datos `JunctionDraft` (6 campos) y `Round` (5), que no son métodos.
  - Verificación: filtro `Junction`, `PlatformOutline`, `LooseEnd`, `FusedJunctionCover` y `Roads`, 1531 superados, 0 fallan, 5 omitidos; `dotnet format --verify-no-changes` limpio. No se repiten la batería entera, las lentas ni SimCli.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
