# Historia 105: Confirmar solo lo que se vio, y región suficiente

> **Épica**: herramientas-de-trazado · **Estado**: Lista · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A3 de `triaje-deuda-y-errores-2026-12-24.md` (S1, S2; r730 en `hallazgos-abiertos.md`). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), «Revalidación» (línea ~180) · **ADR**: ADR-0016 D6 y D7 (aprobado)
> **Cambia la simulación**: no.

## Defectos comprobados en el código
- **S1**: `Presentation/Tools/TerrainPlanController.cs:~340-351` (`TerrainConfirmation.Settle`) compara solo `Fingerprint()` (partes y totales de coste) y envía la `OrderFingerprint` recién calculada, que el jugador no ha visto.
- **S2a**: `RoadToolFeed.Frame` llama a `Declare(declared)` antes de `_controller.Frame()`, que recoge la confirmación: un plano devuelto se evalúa un fotograma con la región vieja (`TerrainToolFeed` recoge primero).
- **S2b**: `RoadPlanController.ChunksOf` toma solo los trozos de la línea más el margen de `tool_region_margin_chunks` (1 trozo, 32 m), pero `max_batter_width_m` es 50: un talud más ancho lee un trozo sin capturar y la consulta falla.

## Criterios de aceptación
- [ ] CA-H105-1: con un `ReadersOf` que devuelve otro suelo con los mismos totales, la confirmación da `Differs` y no envía nada. Hoy falla: envía (`TerrainPlanController.cs:349-351`). Comparar con `!=` (ambas huellas pueden ser `default`).
- [ ] CA-H105-2: tras devolver un plano, su primera evaluación usa la región ya declarada para él. Hoy falla (orden en `RoadToolFeed.Frame`).
- [ ] CA-H105-3: un camino con talud de 40 m en la orilla se evalúa sin error. Hoy falla: trozo sin capturar (`RoadPlanController.ChunksOf`).

## Archivos (4)
`Presentation/Tools/TerrainPlanController.cs`, `Presentation/Tools/RoadPlanController.cs` (ampliar `ChunksOf` en medio ancho + `MaxBatterWidthM`, como `TerrainPlanController.ChunksOf`; `RoadToolWorld` recibe el valor), `Presentation/Tools/RoadToolFeed.cs`, `Game/HostedGame.cs` (línea 39, `new RoadToolWorld(...)`).

`TerrainToolFeed.cs`, de la lista del triaje, no hace falta.

Recontado contra `main` `f39cc591` (r769): 4; las tres premisas siguen. En CA-H105-1 la comparación de `OrderFingerprint` se **añade** a la de `Fingerprint()` (los totales de coste los quita la 104).

**Test que cambia**: `Confirm_SendsTheFingerprintOfTheRevalidatedOrder` (`TerrainPlanControllerTests.cs`, de la 093b) fija hoy lo contrario de CA-H105-1: cambia la huella de la orden y espera que se envíe. Pasa a esperar `Differs`. Los tres tests que construyen `RoadToolWorld` reciben el valor nuevo.

## Dependencias
Ninguna sin integrar. En serie con la 104 y la 096 (`TerrainPlanController.cs`): orden 105, 104, 096.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
