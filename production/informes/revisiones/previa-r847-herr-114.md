# Revisión previa de r847-herr-114 (herramientas 114, 121, 122 y 123)

> **Fecha**: 2026-12-26 (segunda ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `3cf0c009`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 3

**Lo que importa**: los 8 hallazgos de la primera ronda están cerrados. Queda uno medio, anterior a la rama: al unirse a un nodo existente con la obra sin empezar, los caminos viejos no ponen la plataforma y el nudo no queda en su plano. Los otros tres son menores.

## Cómo se ha revisado
- Sin `dotnet`: de build, formato y pruebas valen las evidencias de las fichas (12.554 rápidas y 27 lentas sobre `d884efd2`; después solo hay documentos).
- `comprobar-premisas.ps1`, `comprobar-historia.ps1` (las cuatro fichas) y `validar-docs.ps1`: sin hallazgos. En las cuatro, el commit del test va antes que el de la implementación.
- M1 está leído en el código y calculado a mano; no se ha ejecutado.

## Hallazgos abiertos

### M1 (medio, anterior a la rama) · La plataforma de un nodo existente no llega a los encargos viejos
`BuildRoadHandler.cs:64-76`, `RoadTerraformingRequest.cs:205-213`
- **Escenario**: en pausa, en una ladera del 10 % hacia el sur, un camino de 4 m con un quiebro en N y sus dos tramos sin empezar. C se une a N: ya son tres ramas y hay plataforma.
- **Qué pasa**: solo C pide la plataforma. Los tramos viejos conservan las cotas de su franja, que es horizontal de lado; la plataforma sigue la ladera. A 1,5 m del eje se llevan unos 15 cm.
- **Por qué no se corrige solo**: `ApplySegmentHandler.LeftToGo` deja como está lo que ya llegó a la cota o la pasó. En dos desmontes manda el más hondo; en dos rellenos, el más alto; y donde la plataforma coincide con el terreno, C no pide nada. Queda la cota de la franja vieja, con un escalón dentro del nudo.
- **Alcance**: `main` ya lo hace en las uniones que acepta. La 121 las acepta todas, así que sale más. Además, si después se cruza uno de los tramos viejos lejos de N, sus partes nacen con un encargo posterior al de C (`OfPartsOf` solo añade plataformas en los nodos cortados): donde uno cava y el otro rellena, pasa a mandar la franja vieja. Lo mismo con `MakeBanksAgain`.
- **Por qué no lo ven los tests**: `Build_FromTheNodeThatSplitARoadNotStarted_IsBuilt` solo cuenta tramos, y los de cotas comparan encargos, no el terreno. CA-H114-9 lo exige, pero solo para el nodo nuevo.
- **Arreglo propuesto**: al construir o mover, los tramos sin empezar de un nodo existente donde el plano pone plataforma renuncian a su encargo y lo piden otra vez con ella, como las partes de un corte; `Validate` lo ensaya con `CanReplace`. Los tramos sin encargo también la piden.
- **Test**: el escenario de arriba, terminado, con cada celda de la plataforma en su plano (como CA-H114-9); y otra vez tras cruzar un tramo viejo lejos de N.
- Con la obra empezada no se puede hasta la 118: ver m3. Si no cabe en la 121, historia de arreglo en esta rama.

### Menores
- **m1 · `using` sin uso**:
  - `CutUnfinishedRoadTests.cs:2` (`System.IO`), `:8` (`Simulation.Session`) y `:9` (`Tests.Session`): sobran desde que la partida pasó a su archivo.
  - `BuildRoadHandler.cs:3` (`System.Collections.Immutable`): el archivo ya no nombra ningún tipo suyo.
  - Buscados por nombre de tipo: confirmar con el build.
- **m2 · Regla duplicada** (anterior a la rama, en dos archivos que toca): `CanGiveUpOrder` está igual en `CancelRoadHandler.cs` y en `RoadEliminations` (`EditRoadHandlers.cs:489-492`). Que quede la segunda, en un commit `refactor`.
- **m3 · Límites remitidos a la 118 que la 118 no recoge**: las fichas 122 y 123 le dejan mover un nodo con la obra empezada y rehacer los taludes de un vecino con el encargo empezado. Sus criterios (CA-H118-1 a 7) solo hablan de cruzar. Añadir un criterio por cada límite, y otro por la plataforma de M1 con la obra empezada; o llevarlos a otra historia si la 118 crece demasiado.

## Deuda solucionable pendiente
1. **M1**.
2. **m2**.
3. **m3** (falta el destino, no el código).

Lo que no se puede ahora y tiene destino: la tierra que mueve entera otro encargo (TD-508), en la 120; cruzar con la obra empezada, en la 118. `comprobar-deuda.ps1`: TD-495, TD-497 y TD-502 ya tienen destino; TD-465 (filas muertas al editar) sigue en Espera y la rama no la cambia.

## Primera ronda: los 8, cerrados
- **S1**: quien sustituye a un encargo ya no cede una celda a quien solo la tenía cedida al sustituido (`WorkOrders.Roads.cs:113-139`). Test con un camino de dos tramos, cruzando cada uno.
- **M1 de entonces** (taludes que crecían): fuera de la franja solo se conservan cotas en las celdas de sus nodos y que no sean talud (`RoadWorkOrders.cs:319-332`). Test con 60 casos.
- **M2**: **unirse a un nodo existente fuera de la rejilla ya no se rechaza**. El nodo incluye su plataforma y las celdas donde se juntan las dos franjas, y basta con que la celda sea del nodo para uno de los dos caminos. 60 posiciones al azar, y vista previa igual sobre la captura.
- **m1 a m5**: motivo de rechazo, comentarios (`RoadPlanReasons.cs:61` incluido), `using`, constante y aserción, corregidos.

## Comprobado y correcto
- **Cancelación**: solo se sustituyen encargos sin empezar, que pasan directos a Cancelado, sin cierres y con las reservas devueltas. Al mover, un encargo empezado se rechaza porque el tramo nuevo pisa su huella en el nodo que no se mueve.
- **`Validate` y `Apply`**: piden lo mismo al construir y al mover. `MakeBanksAgain` ensaya antes de cancelar; si lo nuevo no cabe, el vecino conserva su encargo.
- **`terraforming.cancel` sobre un camino**: el vecino no rehace sus taludes en ese momento, pero sí al borrar o cancelar después el tramo.
- **Determinismo**: sin azar ni reloj; vecinos, cortes y nodos ordenados por identificador. Los conjuntos solo se consultan o se ordenan antes de usarse.
- **Guardado**: `Without`, `CutGroup`, `GivenUp` y `Groups` solo viven durante el comando; el formato no cambia.
- **Vista previa y estado**: mismo `RoadTie`. La captura no sabe qué se sustituye, pero al construir la vista previa tampoco lo usa, y la de mover lee el estado.

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` de CA-H114-5: la obra nueva de un tramo En reemplazo sigue sin poder cortarse.
