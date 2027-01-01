# Historia 040b-2: En la grava solo salen plantas sueltas

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista (r1250, 2026-12-31, contra `main` en `6811c21cb`)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-040b-2-en-la-grava-solo-plantas-sueltas
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (aprobada), F8: en grava «una herbácea rala». No cambia.
**Requisitos**: TR-veg-007 (parcial) · **ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) D3 y R21
**APIs de Godot**: sombreador del terreno

**Pedido del usuario (2026-12-30):** la hierba crece en la grava y es raro; puede salir alguna planta, nunca cubrir de verde una zona de grava. Deja sin efecto, para la grava, el «reforzar el color» del 2026-12-24 (pregunta 14).

## Causa
1. La simulación da a la grava un 12,5 % de cobertura (`vegetation.jsonc:27`, fertilidad 2,5 de 20; `HerbaceousGrowth.cs:40-42`). Es poco y está bien.
2. El dibujo lo convierte en mucho: `terrain_view.jsonc:55` pinta ese 12 % con **fuerza 45 %**.
3. El sombreador no hace plantas: mezcla esa fuerza **en todo el suelo** y le suma ruido (`terrain_surface.gdshader:705-706`). Con 0,45 el verde va de un 14 % a un 77 % en cada punto de la grava, y además la oscurece (`:710`). Lo pajizo, igual (`:703`).
4. El lecho de grava tiene 120 m de ancho alrededor del río (`map_generation.jsonc:25`): es la mayor parte de la orilla que se ve.

## El cambio
- **Dibujo:** con fuerza baja, el verde y lo pajizo se pintan como matas sueltas (color pleno dentro de la mata, grava intacta fuera), que ocupan una parte del suelo parecida a la fuerza. Con fuerza alta, como hoy.
- **Dato:** el punto 0,12 de `grass_strength_curve` baja de 0,45 a **0,06** (propuesta; se ajusta con la captura). Los demás puntos no cambian.
- La simulación y el hash no cambian.

`[PREGUNTA: aplicada la recomendada]` Consecuencia: el río va por grava, así que **la orilla del río se verá gris con alguna mata, sin franja verde**; el verde aparecerá donde el agua llegue a limo, arcilla o arena. Es lo que pide la frase del usuario; si quiere ribera verde junto al río, la salida es otra (una franja de limo o arena en el mapa), no pintar la grava.

## Con el río nuevo (`sesion/r1219-caudal`)
El río ya no desborda y el cauce es más somero: la grava de la orilla queda a la vista todo el año. La captura se toma con ese río integrado.
**Decisión del usuario (2026-12-31):** la orilla del río se queda gris, con alguna mata; el verde aparece donde el jugador lleve agua.

## Criterios de aceptación
- [ ] `grass_strength_curve` de `data/` tiene el punto de la grava con la fuerza nueva; test antes del dato.
- [ ] **Captura** de la orilla del río en grava, a la altura normal de juego, con la hierba crecida: se lee como grava gris con matas sueltas, que no tapan más de un 10 % aproximadamente; ninguna zona parece verde.
- [ ] **Captura** de la misma orilla desde lejos: la grava sigue gris; sin parpadeo al mover la cámara.
- [ ] **Captura** de la grava agostada (verano u orilla retirada): briznas sueltas, no un velo pajizo.
- [ ] **Captura** de limo y arena con hierba llena: igual que antes del cambio.
- [ ] El usuario acepta las capturas.

## Notas de implementación
- La forma de la mata es una constante del sombreador, como las `GRASS_*` (`terrain_surface.gdshader:610-632`); la fuerza sigue en `data/`.
- A distancia el ruido se apaga (`road_noise` con `footprint`): el resultado debe tender a la media, no a un velo ni desaparecer de golpe.
- `godot-shaders-specialist` revisa antes de pasar a `Implementada`.
- Una hierba joven en limo pasa por fuerzas bajas: se verá nacer como matas que se juntan. Se comprueba en la captura.

## Fuera de alcance
- Fertilidad de la grava y simulación. La transición entre suelos (040b-3). Hierba con volumen.

## Archivos
- src/Game/Terrain/terrain_surface.gdshader
- data/game/terrain_view/terrain_view.jsonc
- Test: tests/Simulation.Tests/Content/TerrainViewDataTests.cs (`BaseData_TerrainView_HasTheLookOfTheGrass`)

## Evidencias
**Tipo**: Visual · **Exigido**: capturas revisadas por el usuario; test del dato.

## Dependencias
- Depende de: 032b (Implementada). Captura tras integrar `r1219-caudal`.
- Con la 040b-3 en la misma sesión (mismo sombreador), antes que ella.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
