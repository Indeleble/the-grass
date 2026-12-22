# Historia 023d: El campo de los caminos con el contorno de las piezas

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Bloqueada (espera a herramientas [052b](../herramientas-de-trazado/historia-052b-publicar-las-piezas-por-trozo.md), Lista tras la 052a, y a la [023c](historia-023c-caminos-de-la-partida-en-el-valle.md)). Creada el 2026-12-22 (sesión r623) con los criterios CA-H023c-7 y CA-H023c-8, que salen de la 023c porque la red publicada aún no lleva piezas (`src/Simulation/Publication/` no tiene ningún tipo de pieza en `74c2833c`). **Archivos sin recontar**: se cuentan contra el código de la 052b antes de pasar a Lista
> **Capa**: Presentación
> **Tipo**: Visual (la distancia al contorno, con test)
> **Estimación**: M
> **Rama**: la que dé la principal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
El campo de la 022 mide la distancia al eje de cada tramo menos su medio ancho: las uniones salen como cápsulas solapadas, no con la forma de la plataforma del enfoque C (prototipo `geometria-uniones`, K8 aprobado el 2026-11-29; filas G4 y G15 de su `## Destino`). Cuando la 052b publique las piezas de la red, el campo se calcula desde su contorno.

**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1 y requisitos visuales
**Requisitos**: TR-cam-004, TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D7; ADR-0016 (estado: aprobado), D3, D4 y D8
**Versión del ADR**: ADR-0017 2026-12-07 (nota posterior 2026-12-16) · ADR-0016 2026-12-02
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-H023c-7 (propuesta r413; se conserva el identificador para la trazabilidad de G4): `RoadFieldTile` calcula la distancia al contorno de las piezas publicadas de la red, no al eje con su ancho; una unión de 3 ramas, un cruce X y un quiebro al radio mínimo se ven con la misma forma que en el plano de la 040 de herramientas (captura lado a lado). El remate del extremo libre es recto (decisión del usuario, 2026-12-19). Test antes: la distancia en un punto conocido de la esquina redondeada de una plataforma es la del contorno (±1 mm), no la de la cápsula.
- [ ] CA-H023b-11, segunda mitad (de la 023b-2): una plataforma de unión con esquinas redondeadas (radio `union_corner_radius_m`) se pinta sin escalones en las esquinas (captura ampliada).
- [ ] CA-H023c-8 (auditoría de spikes H11, G15; identificador conservado): captura de una unión con un tramo curvo, revisada por el usuario.
- [ ] CA-H023d-1: `RoadFieldTile.Generate` sigue sin reservar en su camino caliente (el test de 0 B de CA-H023c-5 sigue en verde) y `RoadFieldTracker` marca los trozos de una pieza que cambia aunque el eje no cambie.

## Fuera de alcance
- La cota de los vértices de las piezas (fila pendiente «Cota en las piezas» de herramientas); pasarelas.

## Archivos
Por recontar contra la 052b. Previstos: `src/Presentation/View/RoadFieldTile.cs`, `src/Presentation/View/RoadFieldTracker.cs` y la entrada de `ValleyRoadField.cs` (023c). Si salen más de 5, se parte.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Visual · **Exigido**: test xUnit antes que la implementación para CA-H023c-7 y CA-H023d-1; capturas revisadas por el usuario.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: herramientas [052a](../herramientas-de-trazado/historia-052a-la-red-guarda-sus-piezas.md) y [052b](../herramientas-de-trazado/historia-052b-publicar-las-piezas-por-trozo.md); [023c](historia-023c-caminos-de-la-partida-en-el-valle.md).
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
