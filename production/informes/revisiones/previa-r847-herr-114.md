# Revisión previa de r847-herr-114 (herramientas 114 y 121 a 125)

> **Fecha**: 2026-12-26 (cuarta ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `72b7e44c`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

**Lo que importa**: los 3 hallazgos de la tercera ronda están cerrados. Queda un caso que los tests no cubren: dos uniones a menos de unos 10 m se funden en una plataforma, y al quitar un ramal de una no se rehacen los tramos de la otra. Además, la historia 126 se puede hacer ya y la norma pide hacerla en la rama.

## Cómo se ha revisado
- Sin `dotnet`: de build, formato, `using` y pruebas valen las evidencias de la ficha 125 (12.573 rápidas y 59 lentas sobre `9fb2e148`; después solo hay documentos).
- `comprobar-premisas.ps1` (Roads, Terraforming y Session), `comprobar-historia.ps1` (8 fichas) y `validar-docs.ps1`: sin hallazgos.
- Los hallazgos están leídos en el código; no se han ejecutado. El test en rojo de cada uno lo confirma o lo descarta.

## Hallazgos abiertos

### M1 (medio) · En un nudo fundido, quitar un ramal deja la plataforma vieja en los tramos del otro nodo
`RoadSectionsAgain.cs:88-92` (`Leaving`) y `:151-160` (`NeighboursOf`)
- **Escenario**: en una ladera, el camino A y su ramal C, en T en el nodo N1, están terminados. En pausa se traza D, en T sobre A en N2, a 7 m de N1. Con 4 m de ancho, las dos uniones se funden (`min_junction_distance_by_width`: 10 m). Antes de que empiece D, se borra C.
- **Qué pasa**: D pidió la plataforma compuesta, que cubre N1, N2 y la boca de C, en el plano que pasa por N1. Al borrar C solo se miran los tramos que acaban en los nodos de C. D acaba en N2 y conserva su encargo.
- **Resultado**: D construye la plataforma de un nudo que ya no existe y mueve tierra donde estaba C. Es lo que CA-H125-1 y CA-H125-5 quieren evitar. Vale para borrar, cancelar, desmantelar y mover C.
- **Por qué no lo ven los tests**: los de la 124 y la 125 tienen todas las ramas en un solo nodo.
- **Arreglo propuesto**: que `Leaving` recoja, antes de cambiar la red, también los nodos fundidos con los del tramo que se va, y que `NeighboursOf` los recorra. La fusión ya la calcula `PlanJunctionSet`; no conviene una segunda regla de distancia.
- **Test**: el escenario de arriba, comparando las cotas de D con las de D trazado después de quitar C.

### Menores
- **m1 · Dos T cercanas no se pueden encargar seguidas**: con el escenario de M1, pero con C sin empezar, el plano de D parece rechazarse por solape.
  - La plataforma compuesta pisa celdas del encargo de C. Las celdas compartidas se reconocen por nodo (`WorkOrders.Roads.cs`, `RoadTie.GoesWith`), y C acaba en N1 y D en N2.
  - `Joined` (`RoadTerraformingRequest.cs:315-329`) tampoco hace que C pida otra vez su encargo, porque solo mira los nodos donde acaba una pieza.
  - No corrompe nada y antes de la rama se rechazaba igual, pero la regla 1 admite esa unión y ninguna ficha recoge el límite.
  - Arreglo: con los nodos fundidos de M1, tratar a C como `Joined`. Test: C y D sin empezar, a 7 m; se aplica y queda en un solo plano.
- **m2 · La 126 está en `Borrador` y se puede hacer ya**: mover un ramal se rechaza en 11 de 495 combinaciones aunque cabría. Sus dos archivos ya los toca la rama y solo depende de la 125.
  - «Antes de integrar, todo lo solucionable» (puntos 1 y 3) pide hacerla en esta rama. Si no, lo decide el usuario.
  - Mientras tanto, `EditAnyRoadsOfANode_…` admite hasta un 5 % de rechazos (`JunctionBranchesTests.cs:109`): con 4 ramas, 24, más del doble de los 11 conocidos. Al cerrarla, el límite pasa a 0.
- **m3 · Tercera copia del mismo número**: `RoadTerraformingRequest.JunctionBranches` (línea 28) repite `FewestBranchesOfAJunction`, que ya está en `CompoundJunction.cs` y en `TerrainFollowingProfile.cs`. Que quede una pública en `CompoundJunction`, en un commit `refactor`.

## Deuda solucionable pendiente
M1, m1, m2 y m3. M1 y m1 comparten la causa y pueden ir en una historia de arreglo en la rama.

Lo que no se puede ahora y tiene destino:
- Cruzar, mover, quitar o unirse con la obra empezada: 118 (CA-H118-1 a 10), que espera a terraformación 014b-4.
- La tierra que mueve entera otro encargo (TD-508): 120.
- `comprobar-deuda.ps1`, EXACTAS: TD-497 está en la 090. TD-465, TD-495 y TD-502 siguen como estaban; la rama no las agrava.

## Tercera ronda: los 3, cerrados
- **M1 de entonces** (desmantelar el camino entero): las ramas se cuentan antes de cambiar la red, en los cuatro comandos. Con test, terminado y sin empezar.
- **m1** (esquina de dos): el camino movido ya no cuenta doble, y el vecino conserva su encargo. Con test.
- **m2** (filtro repetido): los cancelados se filtran una sola vez, en `LayNeighbours`.
- **Regla nueva** (`BranchesAt`): un tramo En reemplazo y su obra nueva cuentan como una rama. No hay forma de que cuente de menos: al mover un nodo se mueven todos sus tramos, y un nodo con uno En reemplazo no se puede mover.

## Comprobado y correcto
- **Unirse a un nodo existente con la obra sin terminar, fuera de la rejilla**: ya no se rechaza (121). Con la obra empezada también vale; ahí el límite es la plataforma, CA-H118-10.
- **Cancelación**: solo se sustituyen encargos sin empezar, que pasan a Cancelado sin cierres y con las reservas devueltas. Si lo nuevo no cabe, el vecino conserva el suyo: se ensaya antes de cancelar.
- **Determinismo**: sin azar ni reloj; vecinos, cortes y tramos unidos por identificador. Los conjuntos solo se consultan o se ordenan antes de usarse.
- **Guardado**: el formato no cambia. `LeavingSections` y lo demás solo viven durante el comando.
- **Vista previa**: `BranchesAt` se calcula igual sobre la captura y sobre el estado.
- **Comentarios**: `RoadPlanReasons.cs:61-63` dice lo que hace el código, y en `src/` no quedan menciones a `HasLeftBanksTo` ni a `MakeBanksAgain`.
- **TDD**: el test de la tercera ronda (`773c9417`) va antes que el arreglo (`9fb2e148`), con el fallo anotado.

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` de CA-H114-5: la obra nueva de un tramo En reemplazo sigue sin poder cortarse.
