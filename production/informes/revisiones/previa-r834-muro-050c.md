# Revisión previa: r834-muro-050c (terraformación 050c)

Revisor: `r835-previa-r834`, solo lectura. Diff `main...sesion/r834-muro-050c` hasta `3e0f99fd`. Primera pasada, 2026-12-26.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

El hallazgo y la deuda son lo mismo (H1): un solo arreglo cierra los dos.

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre el worktree de la rama: sin hallazgos. `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA. TD-503 y TD-511 salen por carpeta; la rama no toca acopios.
- `git merge-tree` con `main`: sin conflictos. Árbol de la rama limpio.
- Sin `dotnet`, como pide el encargo. Batería (12.331 rápidas en verde, 13 lentas), formato y hash del día 1 salen de la ficha; no los he repetido.

## Hallazgos
### H1 · Menor · Una línea más corta que sus celdas publica trozos sin longitud
`src/Simulation/World/Terraforming/ConfirmWorkOrder.cs:142` y `Walls.cs:332` (`LoadLine`).
- **Escenario:** un mod confirma un muro de 7 celdas con `Line` de (0, 0) a (3, 0) y sin `LengthMm`. La forma se acepta, porque solo se rechaza `From` = `To`. `Share` reparte 3 mm entre 7 celdas y cuatro secciones terminadas publican un trozo con `From` = `To`.
- **Consecuencia:** el muro llega a la vista con trozos sin dirección. La misma función ya rechaza el caso equivalente de `LengthMm` («shorter than a millimetre per cell»).
- **Sin destino:** la ficha lo apunta como «nota para la 088d4», pero ningún criterio de la 088d4 lo recoge. Se puede arreglar aquí, en archivos que la rama ya toca.
- **Arreglo propuesto:** exigir, en 64 bits, que el mayor de |ΔX| y |ΔZ| sea al menos el número de celdas; así ningún trozo queda vacío. Cubre también `From` = `To`. La misma regla al cargar, en una función común. Tests antes: línea de n − 1 mm rechazada y de n mm aceptada en `CheckShape`, y rechazada al cargar. Después, quitar la nota de la ficha.

## Lo comprobado, sin defectos
- **Reparto:** enteros en 64 bits, el producto no desborda con extremos `int`; los trozos vecinos comparten punto y los extremos son exactos.
- **Huecos y demoliciones:** `Walls.Remove` quita la sección y no toca `Cells`; la posición se busca tras la anterior, así que los demás trozos no se mueven.
- **Orden de las secciones:** `WallPlan.Plan` las crea en el orden de las celdas, y la forma del comando impide repetir celda. El nuevo rechazo al cargar no afecta a guardados legítimos, tampoco de las versiones 1 y 2.
- **Comando:** versión 8 escrita y leída en el mismo orden, también en los lotes; de la 7 hacia atrás, sin línea.
- **Guardado:** versión 3; la 2 se lee de bytes fijados y la 1 sigue midiendo por la orientación. `LoadLine` falla antes de restaurar nada.
- **Hash:** la línea entra por `WriteRows`, común a hash y guardado. Los dos valores fijados cambian por la marca de línea de cada muro.
- **Publicación:** `EarthworksPublisher` compara con `SequenceEqual` sobre `StandingWall`, que ya incluye `Line`.
- **Huella de confirmación:** no incluye la línea. Es correcto: detecta cambios del estado, y la línea viaja en el propio comando.
- **TDD:** `93620241` deja firmas y tests; `cbde2240` implementa. El arreglo de la carga también lleva su test antes (`e1aff7fa`, `ea2c53ff`). Fallos iniciales con aserción.
- **Alcance:** 5 archivos de producción, los de la ficha. El archivo de test de más está justificado.

## Para la principal
- Al integrar, la fila 050c de la épica pasa a `Implementada`; la 088d4 deja de esperar por ella.
- Soak: el hash del día 1 12:00 no cambia según la ficha (`85950f9b58720786`) y SimCli no confirma encargos; no pide soak propio.
