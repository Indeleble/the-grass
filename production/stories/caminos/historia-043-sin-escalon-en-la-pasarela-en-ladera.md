# Historia 043: La pasarela en ladera llega sin escalón por los dos extremos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Arreglo de**: prueba en el juego de caminos 042b (2027-01-01)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1330-escalon
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
En ladera, el tablero de la pasarela queda más alto que el camino en el extremo de arriba, con escalón visible (`production/informes/evidencias/caminos-042b/DEFECTO-ladera-extremo-de-arriba-escalon.png`). El criterio de la 042b pide «sin escalón».

## Criterios de aceptación
- [ ] En ladera, los dos extremos de la pasarela coinciden con el suelo o la rampa dentro de la tolerancia de `data/`. Test antes, reproduciendo el caso.
- [ ] Captura en el juego revisada por el usuario.

## Archivos
Por contar al investigar (≤ 5 de producción).

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Hillside_Both" -m:1`: 3 fallan (caída del 20 %, extremo de arriba), 3 pasan (caída del 10 %: 0,05 m, en el límite).
`Hillside_BothEndsOfTheDeckMeetTheGround(end: (24000, 33000), fall: 2)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99000000` (0,10 m bajo el tablero).
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
