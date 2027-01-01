# Historia 017i: El agua entra en la acequia y se ve llegar al final

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Bloqueada (017f, 017h y 045)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1116: partida de la [017](historia-017-ver-la-acequia-y-su-agua.md))

## Contexto
**Origen**: opción E del prototipo [aspecto-acequia](../../../prototypes/aspecto-acequia/INFORME.md), elegida por el usuario el 2026-12-29.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 2 y «Requisitos visuales y sonoros».
**Pruebas**: CA-41; CA-10, vista en el juego; CA-27, solo el surco y su agua.
**ADR**: ADR-0017 (aprobado), D5, D7 y nota del 2026-12-28; ADR-0020 (aprobado), D2 «Vista».
**Ensamblados**: Presentation y Game

## Criterios de aceptación
- [ ] La cinta aparece al construir la acequia y al cargar la partida, y sigue la textura del agua cuando cambia de partida (como `WaterSurfaceView.Show`).
- [ ] Jugando en el valle, el usuario revisa dos cosas vistas en las capturas de la 017h: marcas claras repetidas en una acequia fina en diagonal, y que cuesta abajo parece más vacía de lo que está (unos 5 cm al 5 % y 20 cm al 20 %). Si no las acepta, historia de arreglo.
- [ ] Al cargar una partida en pausa, el agua de las acequias no se ve como charcos sobre el terreno antes del primer paso (r1204; ya pasa en `main`).
- [ ] Jugado con el MCP, valle con semilla 1: una acequia de 0,5 m y una de 1 m de ancho, las dos de 0,5 m de hondo o más, arrancan del río y giran con radio 2 y 5 m; el agua **entra sola y llega al final**. Tras la [045](historia-045-el-terreno-talla-acequias-estrechas.md), también una de 0,2 m de ancho.
- [ ] **Capturas** (las revisa el usuario) a 10, 40 y 150 m, con cámara alta y baja. Qué debe mirar: bordes lisos (V1), agua sin cuadrados ni peldaños (V2), sin agua fuera (V3), 0,5 y 1 m distinguibles a 40 m (V4) y arranque en el río sin corte (V5).
- [ ] **Coste con 40 km de acequia** (V6): GPU del terreno ≤ 2,5 ms; refresco, lámina y cinta juntos ≤ 1,2 ms (D123); memoria de las teselas anotada.
- [ ] 40 km son al menos 1.250 trozos de 32 m y el tope es de 512 teselas: la medida dice cuántas acequias quedan sin dibujar. Si con un trazado normal falta alguna, se elige entre subir el tope (0,13 MB cada una), un formato de 4 B por muestra o dar prioridad a las cercanas a la cámara, y se escribe su historia antes de cerrar esta.

## Archivos
Producción: 2 (≤ 5).
- src/Game/Valley/ValleyView.cs
- src/Presentation/View/ValleyDitches.cs

**Del especialista de Godot (2027-01-01, M1 y M2):**
- [ ] Al terraformar junto a una acequia, la cinta dibujada se actualiza con la altura y el corte nuevos (entregar los trozos cambiados de `Frame` y `Apply` a la vista).
- [ ] Rehacer una cinta libera la malla anterior (`Dispose`) y no reserva por vértice. Estos dos criterios pueden añadir `src/Game/Water/DitchWaterView.cs`, `ValleyTerrainFeed.cs`: recontar archivos.

## Fuera de alcance
- Montón de tierra, compuerta, pozo, shaduf y sonido.

## Dependencias
- Depende de: 012, 012a, 016a, 017f, 017h y 045 (sin ella, el jugador puede trazar acequias que no se ven bien).
- Desbloquea: el cierre de lo jugable mínimo de la acequia, y la 017j.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba. A 2026-12-29, ninguna EXACTA.

## Qué cambia en el hash, la huella y el soak
Nada: es presentación.

## Evidencias
**Exigido**: partida jugada, medidas y capturas revisadas por el usuario.
**Fallo inicial**: N/A (Visual).
**Verde final** (lo rellena /dev-story):
**Capturas** (las anota la sesión; las sesiones sin ventana lo dicen aquí y no las dan por hechas):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
