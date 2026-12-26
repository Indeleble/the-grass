# Revisión previa de r847-herr-114 (herramientas 114 y 121 a 125)

> **Fecha**: 2026-12-26 (tercera ronda) · **Revisor**: r849-previa-r847 (solo lectura) · **Revisado hasta**: `4da19b1b`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

**Lo que importa**: los 4 hallazgos de la segunda ronda están cerrados. La 125 deja un caso sin cubrir: al desmantelar un camino terminado que pasaba por un nudo, el ramal que queda conserva la plataforma. Los otros dos son menores; los dos primeros se arreglan en la misma función.

## Cómo se ha revisado
- Sin `dotnet`: de build, formato y pruebas valen las evidencias de las fichas 124 y 125 (12.569 rápidas y 56 lentas sobre `5f1847f1`; después solo hay documentos).
- `comprobar-premisas.ps1` (Roads, Terraforming y Session), `comprobar-historia.ps1` (7 fichas) y `validar-docs.ps1`: sin hallazgos.
- Los hallazgos están leídos en el código; no se han ejecutado.

## Hallazgos abiertos

### M1 (medio) · Desmantelar un camino terminado entero deja la plataforma en el ramal que queda
`RoadSectionsAgain.cs:140-143` (`WasAtAJunctionOf`), llamado desde `EditRoadHandlers.cs:279`
- **Escenario**: en una ladera, A está terminado. En pausa, C sale en T del medio de A: A se parte en A1 y A2, y C, sin empezar, pide la plataforma. Antes de que empiece C, se desmantela A.
- **Qué pasa**: para saber si había nudo, se cuentan los tramos que quedan en el nodo y se pide más de uno. Aquí se han ido dos y solo queda C, así que responde que no lo había.
- **La otra condición tampoco salta**: `HasLeftBanksTo` solo mira encargos cancelados, y A no tiene ninguno.
- **Resultado**: C construye la plataforma de un nudo que ya no existe. Su final queda inclinado como ella y se mueve tierra fuera de su franja, donde estaba A. Es lo que CA-H125-1 quiere evitar.
- **Con A sin empezar** suele salir bien, porque C había cedido las celdas de la plataforma a los encargos cancelados de A.
- **Por qué no lo ven los tests**: todos los de la 125 quitan un solo tramo del nodo.
- **Arreglo propuesto**: contar los ramales que había antes del comando, los que se van más los que quedan, y pedir tres. Un tramo En reemplazo y su obra nueva cuentan como uno.
- **Test**: el escenario de arriba, comparando las cotas de C con las de C dibujado solo; y lo mismo con A sin empezar, por `Dismantle` y por `Cancel`.

### Menores
- **m1 · Mover un ramal rehace el encargo de un vecino en una esquina de dos** (misma función): A y B, sin empezar, se tocan en F, y se mueve el otro extremo de A. En F quedan el A nuevo y B, la cuenta da dos y B se toma por ramal de un nudo.
  - Su encargo se cancela y se pide otro sin necesidad, posterior al de A, y las celdas compartidas pasan a mandarlas las cotas de A.
  - Contradice el comentario de la línea 140 y la regla de CA-H123-3 (quien no había cedido nada conserva su encargo).
  - Arreglo: no contar los tramos de `laid`. Test: mover ese extremo y comprobar que B conserva el identificador de su encargo.
- **m2 · Filtro repetido**: `LayNeighbours` ya pasa solo encargos cancelados (`RoadSectionsAgain.cs:91`) y `HasLeftBanksTo` los vuelve a filtrar (`RoadWorkOrders.cs:251-252`). Que quede uno, en un commit `refactor`.

## Deuda solucionable pendiente
M1, m1 y m2. Caben en la 125 sin archivos nuevos.

Lo que no se puede ahora y tiene destino:
- Cruzar, mover, quitar o unirse con la obra empezada: 118 (CA-H118-1 a 10).
- La tierra que mueve entera otro encargo (TD-508): 120.
- `comprobar-deuda.ps1`, EXACTAS: TD-497 está en la 090. TD-465, TD-495 y TD-502 siguen como estaban; la rama no las agrava.

## Segunda ronda: los 4, cerrados
- **M1 de entonces** (plataforma de un nodo existente): los tramos sin empezar renuncian a su encargo y lo piden con la plataforma, al construir y al mover. `Validate` ensaya las mismas peticiones y en el mismo orden que `Apply`. Tests sobre el terreno terminado, con 60 laderas al construir y 60 al mover.
- **m1** (`using` sin uso): quitados. Repasados también los archivos nuevos, por nombre de tipo.
- **m2** (`CanGiveUpOrder` duplicada): queda una, en `RoadEliminations`.
- **m3** (límites sin destino): CA-H118-8 a 10.

## Comprobado y correcto
- **Unirse a un nodo existente con la obra sin terminar, fuera de la rejilla**: ya no se rechaza (121). Vale también con la obra empezada; ahí el límite es la plataforma, CA-H118-10.
- **Cancelación**: solo se sustituyen encargos sin empezar, que pasan a Cancelado sin cierres y con las reservas devueltas. Si lo nuevo no cabe, el vecino conserva el suyo: se ensaya antes de cancelar.
- **Tramo que se queda sin nada que mover**: olvida el encargo cancelado (`ForgetWorkOrder`) y se construye igual. Con test.
- **Determinismo**: sin azar ni reloj; vecinos, cortes y tramos unidos por identificador. Los conjuntos solo se consultan o se ordenan antes de usarse.
- **Guardado**: el formato no cambia. `ForgetWorkOrder` deja el valor de «sin encargo» que ya existía; lo demás solo vive durante el comando.
- **Vista previa**: cuenta los taludes de la plataforma en los tramos que la van a pedir, y da la misma huella sobre la captura y sobre el estado.
- **Comentarios**: `RoadPlanReasons.cs:61-63` dice lo que hace el código, y no queda ninguna mención a `MakeBanksAgain` en `src/`.
- **Acceso de escritura**: `RoadSectionsAgain` solo lee; el manejador le pasa el suyo en cada llamada.

## Pendiente que no es de la rama
- Soak corto de la tanda (la principal): cambia la simulación.
- `[PREGUNTA]` de CA-H114-5: la obra nueva de un tramo En reemplazo sigue sin poder cortarse.
