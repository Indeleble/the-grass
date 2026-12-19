# Revisión previa: r373-terraformacion-044

> **Fecha**: 2026-12-19 · **Revisor**: sesión r374-previa-r373 (solo lectura, Opus); **repaso**: sesión r378-repaso-r373 (solo lectura, Opus)
> **Diff**: `main...sesion/r373-terraformacion-044`. Revisión: `e34cbccc` test, `b03738c0` feat, `be73336e` ficha. Repaso: lo cambiado tras el merge `8d2d6790`: `a1eaf3e8` test, `e9cbabb4` fix, `ec536fe1` ficha.
> **Historia**: `production/stories/terraformacion/historia-044-conectar-el-corte-de-afloramientos.md` · **Origen**: medio «`LiveOutcrops.Cut` sin conectar» de `2026-12-19-terraformacion-revision-independiente.md`

## Filtro sin modelo
- Revisión: `comprobar-premisas.ps1` sin hallazgos en `ApplySegmentHandler.cs` y `SessionTerraforming.cs`; última batería `2026-12-19-bateria-b.md` (PASS, `cc04f63f`).
- Repaso: sin compilar ni pasar tests (por orden); me apoyo en el Verde final de la ficha (Simulation 8694, Presentation 1870; lentas `World` y `Session`; formato y premisas limpios).

## Lo que está bien (revisión, sigue valiendo)
- Recorrido de la columna en el orden de `TerrainGrid.DigCell` (rellenos, capa superior, fondo), leído antes de `editor.Apply` y tras `Validate`; recorte por la base y tope a 0 en `LiveOutcrops.Cut`, en enteros; varios afloramientos, celdas repetidas, reanudar y cancelar sin doble cuenta; guardado y hash cubiertos; Fallo inicial con aserción y test antes que implementación; SimCli no crea órdenes, el día 1 no cambia.

## Estado de los hallazgos de la revisión

### M1 (medio): cableado de sesión sin test — CERRADO
`AConfirmedCutOfRock_OnAnOutcropOfTheGame_LowersItsLiveVolume` (`SessionTerraformingTests.cs:336-348`) usa el camino de producción: `GameSession.Build` con el `SessionRequest` de `SessionFixture` (solo cambia el terreno: sustratos `silt`/`rock` y un afloramiento), `ConfirmWorkOrderCommand` por la cola y `SessionFixture.Run`; nada se monta a mano. Lee `session.Terraforming.Outcrops`, la instancia que `Handle` pasa al handler (`SessionTerraforming.cs:135-136`, el único `new ApplySegmentHandler` de `src/` y `tools/`). Comprueba antes la cota final, así que un volumen intacto no puede venir de un corte no aplicado. Sin el cableado el handler sale en `ApplySegmentHandler.cs:95-98` y el volumen queda en 100 000 000; esperado 100 000 000 − 3 000 × 400 = 98 800 000: coincide con la mutación anotada en la ficha.

### m1 (menor): roca de un relleno contada como del afloramiento — CERRADO
`ApplySegmentHandler.cs:110-115`: los rellenos solo bajan `level` y `left`, sin `Cut`. Casos:
- relleno de roca y luego su corte: no descuenta (`OutcropCutTests.Cut_OfRockFilledOverAnOutcrop_ChangesNoVolume`; fallo inicial 96 000 000 frente a 100 000 000);
- relleno de suelo: igual que antes (nunca descontaba);
- relleno sobre un hueco ya cortado en roca: lo cortado ya se descontó al cortarlo; recortar el relleno no vuelve a descontar (regla 7: lo de encima no es del afloramiento);
- tajo que atraviesa el relleno y llega a la roca real: el relleno consume `left` y baja `level`, y la capa superior empieza en su cota real; solo se descuenta lo que pasa del relleno (`Cut_ThroughASoilFillOverRockInOneColumn_TakesOnlyTheRockPart`, con relleno de suelo; con relleno de roca el código es idéntico porque ya no mira el sustrato del relleno).
- **Hash**: `main` nunca llamaba a `Cut`; frente a `main`, el hash solo cambia en partidas que cortan roca nativa de un afloramiento. Rellenar, o cortar rellenos, no cambia nada respecto a `main`. El cambio frente a `b03738c0` no afecta a partidas guardadas en `main`.

### m2 (menor): sin test de columna mixta — CERRADO
`Cut_ThroughSoilOverRockInOneColumn_TakesOnlyTheRockPart` (0,5 m de limo sobre granito, corte de 1 m: descuenta 0,5 m) prueba el paso capa superior → fondo (`level - inTopLayer`, `left - inTopLayer`); un error de cota allí descontaría 0 o 1 m. `Cut_ThroughASoilFillOverRockInOneColumn_…` prueba relleno → capa superior. Ambos pasan desde el inicio (guardas, como dice la ficha), con oráculo independiente del código. `Game` ahora acepta `bottom` y `topLayer` con valores por defecto que reproducen el montaje anterior (`Flat(top, top, 20 m)`): los tests previos no cambian.

## Decisión aplicada: parámetros opcionales
Aceptable. Hay un solo sitio de producción que construye el handler y su cableado ya lo guarda el test de sesión; los 11 montajes de test que lo omiten son los de pruebas que no miran afloramientos. Riesgo residual: un segundo sitio de producción futuro (otra raíz o un camino de mods) que olvide los argumentos sin test propio. Propuesta (no exigida): historia pequeña que agrupe `outcrops` y `substrates` en un solo parámetro (p. ej. un `OutcropCutting`) para que no se pueda pasar uno sin el otro, cuando se toque el constructor por otra razón.

## Hallazgos nuevos
Ninguno. Los arreglos tocan 1 archivo de producción (3 líneas) y 2 de test; sin números de diseño nuevos (`perUnit = 400` del test de sesión es el oráculo del test, no balance), sin efectos fuera de las celdas de afloramiento.

## Notas sin hallazgo
- Constructor con 9 parámetros: excepción heredada, justificada en la ficha.
- Soak no medido por orden de la principal; el día 1 no corta roca, el punto 1 12:00 no cambia.

Veredicto: APROBADA
Hallazgos abiertos: 0
