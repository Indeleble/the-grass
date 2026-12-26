# Revisión previa: r834-muro-050c (terraformación 050c)

Revisor: `r835-previa-r834`, solo lectura. Diff `main...sesion/r834-muro-050c` hasta `02af785e`. Repaso (segunda pasada), 2026-12-26.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

El hallazgo y la deuda son lo mismo (H2): se cierra borrando una línea.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre el worktree de la rama: sin hallazgos. `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA. De carpeta: TD-459, 505, 509 y 510 cerradas u obsoletas; TD-503 y 511 son de acopios, que la rama no toca (disparador sin cumplir).
- `git merge-tree` con `main`: sin conflictos.
- Sin `dotnet`, como pide el encargo. De la ficha, sin repetir: 12.339 rápidas en verde (1 omitida), 13 lentas de `Terraforming`, formato limpio y hash del día 1 sin cambios.

## H1 · Menor · Cerrado
Línea más corta que sus celdas. Arreglado en `7c3286d0` (test) y `4763b7c3` (código).
- `WallStretch.HasAPieceForEach` (`Walls.cs:22`) exige en 64 bits que el eje mayor mida al menos un milímetro por celda; con eso ningún trozo queda con `From` = `To`, tampoco con ΔX o ΔZ negativos.
- La usan la forma del comando (`ConfirmWorkOrder.cs:143`, también en los lotes) y la carga (`Walls.cs:343`); el fallo ocurre antes de restaurar nada.
- Tests a ambos lados del límite (n − 1 rechaza, n acepta sin trozos vacíos) y en la carga. Fallo inicial con aserción en la ficha.
- El criterio CA-H050c-3 recoge la regla y la nota suelta para la 088d4 ya no está.

## Hallazgos abiertos
### H2 · Menor · Un `using` sin uso añadido por la rama
`tests/Simulation.Tests/World/Terraforming/WorkOrdersSavingTests.cs:10`.
- **Qué:** la rama añade `using TheGrass.Simulation.MapGeneration;` y el archivo no usa ningún tipo de ese espacio de nombres (`Mm2` está en `Geometry`). Se me pasó en la primera pasada.
- **Consecuencia:** ninguna al ejecutar; es código muerto, que «Antes de integrar, todo lo solucionable» no deja pasar. Que build y formato salgan limpios indica que no lo vigilan.
- **Arreglo:** borrar la línea, en un commit aparte. No pide test nuevo; comprobado por inspección, sin compilar.

## Lo comprobado, sin defectos
La primera pasada (hasta `3e0f99fd`) revisó reparto, huecos y demoliciones, orden de secciones, versiones del comando y del guardado, hash, publicación, TDD y alcance: sin más defectos. El arreglo solo cambia `ConfirmWorkOrder.cs`, `Walls.cs`, dos archivos de test y la ficha; no altera el hash ni rechaza pedidos con líneas de tamaño real.

## Para la principal
- Tras H2 basta repasar esa línea.
- Al integrar, la fila 050c de la épica pasa a `Implementada`; la 088d4 deja de esperar por ella.
- No pide soak propio: el hash del día 1 12:00 no cambia según la ficha (`85950f9b58720786`) y SimCli no confirma encargos.
