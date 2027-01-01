# Historia 017f: La acequia construida se ve en el valle

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: sesion/r1292-017f
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41 (la zanja).
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Presentation y Game

### Qué hay hoy (leído en el código, `5ab0ee280`)
- `ValleyTerrainFeed` reparte cada publicación a los consumidores de `ValleyConsumers`; `ValleyDug` es el modelo que se sigue. La acequia es más simple: el terreno no baja, así que no hay suelo que rellenar ni trozos que volver a subir.

## Criterios de aceptación
- [ ] (revisión de la 017e) En el valle: mirar el resalte en cruces con soleras separadas más de 2 cm y las sombras de acequia en laderas de más de 27°.
- [ ] Al construir una acequia, su tesela sube dentro del tope por fotograma. Test antes, con un destino doble (aserción que falla: el destino no recibe ninguna tesela).
- [ ] Al cargar una partida con acequias, se ven todas. Al quitar una, su tesela desaparece.
- [ ] Sin cambios, un fotograma no reserva memoria.
- [ ] **Terreno que cambia al lado** (017g): tras terraformar junto a una acequia, su cinta se rehace con el ancho y las bocas del terreno nuevo; `ValleyDitches` hoy solo la rehace cuando cambian las acequias. Test antes.
- [ ] La altura, el color y la hierba que se suben al terreno son los mismos con acequia que sin ella.
- [ ] **Lámina junto a una acequia** (017h): `Terrain3DView.ShareDitches` se llama también con el material de la lámina; si no, el río se ve dentro de una acequia seca que corra a su lado.
- [ ] **GPU en el valle**: terreno ≤ 2,5 ms en las cuatro vistas de la 017a, con acequias trazadas.
- [ ] **Captura** (la revisa el usuario): la acequia seca trazada con la herramienta (016a, curva con la 016f), en curva, junto a un camino y a una zanja de 2 m.

## Archivos
Producción: 3 (≤ 5).
- src/Presentation/View/ValleyDitches.cs (lo crea la 017g)
- src/Presentation/View/ValleyTerrainFeed.cs
- src/Game/Valley/ValleyView.cs

## Fuera de alcance
- El agua (017g a 017i). Quitar una acequia desde el juego: aquí solo responde a la publicación.

## Dependencias
- Depende de: 013, 016a, 016f y 017e.
- Desbloquea: 017i. En serie con lo que toque `ValleyView.cs`.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: tests en verde (el test antes), medida en el valle y captura revisada por el usuario.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ValleyDitchesTests" -m:1`, con solo las firmas: 9 fallan, 0 pasan.
- `Frame_ADitchBuiltOnTheWay_SendsItsTileToTheTarget`: `Assert.Equal() Failure: Collections differ`, esperado `[0]`, real `[]` (el destino no recibe ninguna tesela).
- `Frame_ManyTilesAtOnce_GoUpWithinTheCapOfAFrame`: esperado `[1, 2, 3]`, real `[0, 0, 0]`.
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
