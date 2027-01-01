# Historia 046: Sin escalón en los bordes del tablero

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: diagnostico/esquina-pasarela-2027-01-01.md
> **Estado**: Implementada
> **Rama**: sesion/r1372-pasarelas-046
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2027-01-01
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4
> **Última actualización**: 2027-01-01

## Contexto
En el extremo alto de una pasarela en ladera la tierra llega al tablero en el eje, pero no en los bordes de su ancho (captura `11-a`). Solo se rellenan las celdas a menos de una celda del nodo; las de al lado solo se excavan (`src/Simulation/Roads/AccessRamp.cs:104-107`). Cuentas, sin la franja del camino: hasta 0,19 m en el borde con la pasarela alineada con la rejilla y 0,34 m en oblicuo con un 10 % de caída lateral (máximos). `FootbridgeAsDrawnTests.cs:157` y `:168` miden solo el eje.

**Visto en las capturas de la 045 (2027-01-01):** una rendija oscura y fina entre camino y tablero, sobre todo en el extremo alto en ladera (`evidencias/caminos-045/04-…-rendija-…` y `02-…-rendija-…`). No se sabe si viene del escalón o de la subida de 10 mm: CA-H046-4 lo mira.

## Criterios de aceptación
- [x] CA-H046-1 (`OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck`, con las excepciones de «Cifras»): test antes: con la altura de `default_footbridge_end_height_m`, la tierra queda a 0,05 m o menos del tablero también en los dos bordes de su ancho, al 10, 20 y 26 %, alineada y en oblicuo. Si el talud no lo permite, se demuestra con cifras.
- [x] CA-H046-2 (mismo test; `OnAHillside_TheGroundReachesTheDrawnDeck` y las lentas de `Roads`): la tierra no sobrepasa el tablero en ningún punto.
- [x] CA-H046-3 (reescrito según lo aceptado por el usuario el 2027-01-01; `OnAnySlope_ARoadAtEachEndIsBuiltOneAfterTheOtherOrInOnePlan`): en toda pasarela con un camino por extremo, los dos se construyen si se hacen uno tras otro (la primera obra terminada) o en un solo plan, también con tableros de 4 y 6 m. Se acepta que, con la primera obra sin terminar (sobre todo dibujando en pausa), la segunda orden se rechace; lo recupera 042d (CA-H042d-10).
- [ ] CA-H046-4: captura del extremo alto, revisada por el usuario.

## Archivos
`src/Simulation/Roads/`: `AccessRamp.cs`, `RoadTerraformingRequest.cs`, `RoadPlanEvaluator.cs`.

## Dependencias
043 (Implementada). En serie con 042d.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeAsDrawnTests.OnAHillside_TheGroundReachesBothBorders" -m:1
OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck (10, 20 y 26 %, sin y con caida lateral): 5 de 5 fallan
fall 1000, across 1000: 96 faults: a step of 0,175 m at the higher end, 750 mm across
fall 2600, across 0:    80 faults: a step of 0,221 m at the higher end, -750 mm across
```
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 17 029 pasan, 0 fallan, 2 saltados (uno era el de la `[PREGUNTA]`, ya convertido en test).
- `dotnet test tests/Simulation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Roads"`: 258 pasan (incluidos los barridos de `FootbridgeAccessTests`).
- Tras los arreglos de la revisión y traer `main`: `Roads` y `Architecture` rápidas, 2618 pasan, 0 fallan, 1 saltado (ajeno, `CurveNodeCrossTests`).
- Build sin warnings; `dotnet format --verify-no-changes` limpio.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 = `535b9d6f9013378b` (sin cambio).

**Cifras y decisiones**
- Se rellenan todas las celdas que lee el ancho del extremo, no solo las de menos de una celda del nodo. Si terraformación rechaza esa orden (talud), el tramo vuelve al relleno anterior.
- Antes: escalón de hasta 0,221 m en el borde. Ahora 0,05 m o menos, salvo donde el talud del relleno baja el apoyo. En las posiciones del test: 0,054 m al 26 % y 0,052 m al 20 % con 10 % de caída lateral (admite 0,08 m, como ya hacía en el eje). En otras posiciones, medido por la revisión: 0,063 m al 20 % con 10 % lateral (extremo en 24 000/24 000, dirección 966/259) y 0,088 m al 20 % con 20 % lateral; estos dos son iguales que antes de la 046.
- **Decisión del usuario (2027-01-01, «sin escalón, ya»):** se conservan los bordes y se acepta que, dibujando en pausa, el segundo camino se rechace al reanudar (`ResultChanged`) y haya que volver a dibujarlo. El relleno ancho del primer extremo ocupa celdas que necesita el segundo. Pasa también con el tablero alineado, sin caída lateral y en llano (con 6 m, en 18 de 24 casos en llano). Casos que se aceptaban antes de la 046 y ahora se rechazan, según `production/informes/revisiones/previa-r1372-pasarelas-046.md`:

  | Tablero | En pausa (las dos órdenes en el mismo paso) | Segunda orden un paso después |
  |---|---|---|
  | 4 m | 8 de 22 | 4 de 12 |
  | 6 m | 160 de 258 | 8 de 56 |
  | 8 m | 58 de 392 | 26 de 270 |
  | 12 m | 0 de 432 | 0 de 96 |

  Con el juego en marcha, la misma orden se acepta un paso después (60 s de juego). Uno tras otro no se pierde ninguno (576 de 576) y en un solo plan se aceptan siempre (48 de 48). Lo recupera 042d, CA-H042d-10. Alternativas probadas sin éxito: rellenar solo las celdas con peso en el borde y mirar la obra del otro extremo (o quedan rechazos o vuelve un escalón de hasta 0,2 m).
- Test cambiado: `Ground_UnderTheDeckIsLaidOnlyNextToTheNode` (CA-H042b-3) admite a los lados media anchura más.
- Línea base de tamaños rebajada (`RoadPlanChecks` 780→778, `PiecesOf` 39→33).
- Deuda: `comprobar-deuda.ps1` da una EXACTA, TD-497 (`RoadPlanEvaluator.cs`, esfuerzo M), que ya tiene historia (herramientas-de-trazado 090) y no se paga aquí. Las demás son de CARPETA; ningún disparador cumplido.

## Revisión de código
Pendiente de la revisión independiente previa a la integración (`src/Simulation`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
