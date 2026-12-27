# Revisión previa: sesion/r1016-partir-088d3 (la 088d3 se parte en 088d3a y 088d3b)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1018-previa-r1016 (solo lectura, Opus) · **Diff**: `main...sesion/r1016-partir-088d3` (`1b8322c18`, 4 fichas), contrastado con `sesion/r1010-088d2` (`32d7defdc`)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (2026-12-27): los tres hallazgos están corregidos en las fichas (suelo de la celda en el CA-1, `ToolSelectorTextsTests` en la 088d3b y series al día en la 088d4b).

La partición es correcta. Los tres hallazgos son menores, de redacción de las fichas, y se arreglan en la rama (vía corta); son también la deuda contada. `validar-docs.ps1` en su worktree: 0 errores y 0 avisos. `git diff --check` y árbol, limpios. No se ha compilado nada.

## Hallazgos
1. **[MENOR] La ficha no dice que el máximo se mide con el suelo de cada celda.**
   - **Dónde**: 088d3a, CA-H088d3-1 («la altura del suelo entra como función») y 088d3b, Archivos (`ValleyTools.cs`: «el `WallSight` con el suelo»).
   - **Por qué**: la simulación mide coronación − base por celda (`WorkOrderValidation.cs:295-300`) y saca la coronación de la celda del primer punto (`TerraformingPlanEvaluator.cs:289-290`). Lo que hay a mano en `ValleyTools` es `TerrainHeightSampler.HeightAt`, que interpola entre celdas (`:58-70`), y así lo usa ya el relleno.
   - **Escenario**: muro en ladera cerca del máximo. El plano sale `wall_too_high`, pero con el suelo interpolado ningún paño pasa del máximo: el panel dice que es demasiado alto y no se colorea nada, contra el CA-3 y D100.
   - **Arreglo**: escribir en el CA-1 que la coronación y la marca del máximo usan el suelo de la celda (`HeightAt` en su centro lo da exacto) y que el borde inferior dibujado sigue el terreno que se ve. Añadir ese caso al test.
2. **[MENOR] La 088d3b no cuenta un test que romperá al encender Muro.** `ToolSelectorTextsTests.cs:33` usa `SubTool.Wall` como ejemplo de subherramienta apagada; al quitarlo de `NotMadeYet` no hay clave y falla. Añadirlo a los tests de la ficha, con otra que siga apagada (`Terrace`). No cambia la cuenta de producción.
3. **[MENOR] La 088d4b conserva series caducadas en la línea que la rama edita.** «Con las fichas sin cerrar» sigue citando 091, 097, 098 y 100, ya `Hecha`, y Archivos mantiene «si la 097 la deja en `ValleyTools.cs`, ese», cuando la rama ya sabe la respuesta. Quitar las cerradas, dejar un solo archivo y poner la fecha de actualización.

## Criterios de la 088d3
| Criterio | Resultado |
|---|---|
| CA-1 | Entero en la 088d3a; la malla que recibe tramos y material, en la 088d3b |
| CA-2, CA-3 | Texto íntegro en la 088d3b; la 088d3a añade la parte comprobable sin motor |
| CA-4 | Entero en la 088d3a, y otra vez en el juego en la 088d3b |
| CA-5 | 088d3b. La regla existe (`ToolPlan.cs:226-229`) y tiene test (`FillOptionsTests.cs:73`) |
| Captura | Íntegra en la 088d3b, con «qué debe mirar» |

## Lo pedido en especial
- **Archivos**: 4 y 5, dentro del tope. Los 6 que se modifican existen en `32d7defdc` y los 3 nuevos no. No hace falta un sexto: el perfil `terrain_wall` ya tiene el contexto `tools`, los textos de `wall_too_high` y del botón existen, `TrenchSight` ya da la altura junto al cursor y `PlanMaterials` ya tiene los colores por clase.
- **Material**: `BaseGameContent` puede dar el índice; el evaluador usa la misma lista, ordenada por id (`TerraformingBinding.cs:50-60`).
- **Botón Muro**: no se enciende antes de tiempo. La 088d3a lo deja en `NotMadeYet` y la 088d3b lo quita junto con el clic, las `WallOptions` y el alzado.
- **`[PREGUNTA]` 1, misma visibilidad que la banda**: conforme con la regla 7 (tenue con otra herramienta, nada sin ninguna).
- **`[PREGUNTA]` 2, con otro motivo además, todo el muro no construible**: no contradice D100, porque la zona que se pasa sigue marcada. Caso raro: cada encargo da un solo motivo.
- **Dependencias**: 097, 050b, 055, 088e2, 089b, 096 y 101 están `Hecha`; en `TerrainToolNode.cs` solo queda la 092, como dice la ficha.

## Para la principal
- Tabla de la épica (líneas 165 y 167): 088d3 `Partida`, filas nuevas 088d3a y 088d3b, y la 088d4b depende de la 088d3b.
- La previa de la 088d2 sigue con defectos y su arreglo puede cambiar `WallOptions`. La 088d3a ya pide recontar al empezar.
