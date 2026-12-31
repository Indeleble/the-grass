# Historia 040b-3: De la grava a la tierra sin escalón

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista (r1250, 2026-12-31, contra `main` en `6811c21cb`)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-040b-3-de-la-grava-a-la-tierra-sin-escalon
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31

## Contexto
**Requisitos**: TR-veg-007 (parcial) · **ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) D3 · **APIs de Godot**: sombreador del terreno

**Pedido del usuario (2026-12-30):** el salto de grava con hierba a tierra con hierba se ve muy mal.

## Causa
En la misma línea de celdas (2 m) cambian dos cosas a la vez, en recto y sin ninguna irregularidad:
1. **El color del suelo:** un color por sustrato (`terrain_view.jsonc:111-117`, grava gris `#9c968a`, limo pardo `#7a6a52`), mezclado solo entre las cuatro celdas vecinas (`terrain_surface.gdshader:989-1002`).
2. **La fuerza del verde:** 45 % en grava y 100 % en limo (`terrain_view.jsonc:53-58`), suavizada solo sobre nueve celdas (`terrain_surface.gdshader:648-663`).

El borde sigue la rejilla (el sustrato es por celda: `StrataAssignment.cs:88-97`). Con la 040b-2 la diferencia de verde entre los dos lados será aún mayor: hace falta la transición.

## El cambio
Solo dibujo: antes de leer el color del suelo y el verdor, el punto de lectura se desplaza con un ruido estable en el mundo (del orden de una celda). El borde queda irregular, con lenguas de tierra y matas que se van espaciando en la grava. No cambian sustratos, simulación ni hash.

## Criterios de aceptación
- [ ] **Captura** de un borde entre grava y limo con hierba a ambos lados (una acequia o zanja que cruce el borde; o un torrente seco en una terraza), a la altura normal de juego: no se ve una línea recta ni escalones; la transición ocupa unos 2 a 4 m.
- [ ] **Captura** del mismo borde sin hierba: tampoco se ve el escalón en el color del suelo.
- [ ] A más de un par de celdas del borde, la grava sigue con sus matas sueltas (040b-2): la transición no la cubre de verde.
- [ ] El dibujo no hierve ni cambia al mover la cámara; caminos, acequias y zanjas quedan donde estaban.
- [ ] El usuario acepta las capturas.

## Notas de implementación
- El desplazamiento usa `road_noise` en coordenadas de mundo; su tamaño es una constante del sombreador.
- El color lo lee código derivado del addon: si hace falta tocarlo, se anota en la cabecera del sombreador como las secciones propias.
- `godot-shaders-specialist` revisa antes de `Implementada`; anota el coste (lecturas por píxel).

## Fuera de alcance
- Texturas de suelo, colores por sustrato, forma de las manchas del mapa.

## Archivos
- src/Game/Terrain/terrain_surface.gdshader

## Evidencias
**Tipo**: Visual · **Exigido**: capturas revisadas por el usuario.

## Dependencias
- Depende de: 040b-2 (misma sesión, mismo archivo). Captura tras integrar `r1219-caudal`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
