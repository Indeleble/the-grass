# Historia 043: La pasarela en ladera llega sin escalón por los dos extremos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Arreglo de**: prueba en el juego de caminos 042b (2027-01-01)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
