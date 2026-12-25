# Historia 042: El cursor coge la superficie del agua

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (escrita por r775; tanda T16 de `plan-cierre-mvp-2026-12-25.md`). Antes de lanzarla hay que liberar o ceder `GameSession.cs` (reclamo de r323). En serie con vegetación 034 e hidrología 034a y 033a (`SessionWater.cs`). La captura necesita ventana y al usuario (repasada por r795 contra `63ec7d7e`)
> **Capa**: Funcionalidad (publicador) y Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b

## Contexto
**Origen**: CA-H026-10 (previa r418 de la 038b). `WaterCeilingMirror.SurfaceAt` devuelve siempre nulo (`src/Presentation/View/WaterCeilingMirror.cs:39`), así que sobre una balsa o el río el arrastre, la rueda y la marca de la órbita cogen el lecho. La 026 no lo cierra: `Game` no puede leer la lámina de la GPU (manifiesto).
**Especificación**: `interfaz/camara-y-controles` (aprobada), regla 5 («o sobre la superficie del agua que tiene debajo»).
**ADR**: ADR-0017 (aprobado) D12; ADR-0001 (aprobado), publicación del estado.
**De dónde sale el dato**: la simulación ya trae a la CPU la lámina por celda una vez al día, para los estados de las celdas (`WaterProcesses.cs:633-636`; `WaterPublication.Sheet`, que además se guarda). Se publica esa, sin pedir lecturas nuevas a la GPU ni cambiar el hash.
**Relación con la [hidrología 038](../hidrologia/historia-038-lamina-y-estados-publicados.md)** (`Lista`, pendiente de permiso; su CA-18d pide publicar la cota de la superficie del agua de cada paso): la 042 no la espera y solo lee `WaterPublication.Sheet`, sin tocar `WaterPublication.cs` ni `WaterProcesses.cs`, que son de la 038. Debe haber un solo camino que publique la cota: la que se construya segunda reutiliza el de la primera.

`[PREGUNTA: aplicada la recomendada — la superficie es la del último cierre de día (hasta un día de retraso). Pedirla más a menudo cambia el hash (la petición es estado) y añade lecturas de GPU. Lo que se llene durante el día, como una zanja nueva, sigue dando el lecho hasta el cierre.]`

## Criterios de aceptación
- [ ] CA-H042-1: un publicador de la simulación da, por trozos y por celda, la cota de la superficie (lecho efectivo más profundidad) de las celdas con al menos `visible_min_depth_m` de agua según `data/`; las demás salen como secas; una captura completa (`WholeLayers`) lleva todos los trozos. Test con una lámina conocida: celda con agua, celda bajo el umbral y celda seca.
- [ ] CA-H042-2: antes del primer cierre de día se publica el agua con la que arranca la partida, y tras cargar, la de la foto guardada; ninguno de los dos casos exporta el estado del agua en cada publicación.
- [ ] CA-H042-3: `WaterCeilingMirror.SurfaceAt` devuelve la cota de la celda bajo el punto, o nulo si está seca; `CeilingAt` no cambia. Una celda que se seca deja de dar superficie en la publicación siguiente.
- [ ] CA-H042-4: con el espejo alimentado, el punto elegido por la rueda y por la órbita sobre agua queda en la superficie, y sobre tierra seca junto al agua, en el suelo (amplía `CaH038b2_*`).
- [ ] CA-H042-5: la publicación no reserva memoria por paso cuando la foto no cambia, y el hash del día 1 a las 12:00 no cambia respecto a `main` (`85950f9b58720786` a 2026-12-25).
- [ ] CA-H042-6 (captura, el usuario): sobre el río, la marca de la órbita no se ve hundida ni flotando.

## Archivos
Producción: 4 seguros y 1 condicional (contados contra `main` `82291af3`).
1. `src/Simulation/Water/WaterSurfacePublisher.cs` (nuevo, con su capa de publicación; patrón `TerrainPublisher`).
2. `src/Simulation/Session/SessionWater.cs` (`Mount`, `:40-62`).
3. `src/Simulation/Session/GameSession.cs` (registro, junto a `:126`). **Reclamado por r323 (aparcada)**: hay que liberarlo o cederlo antes de empezar.
4. `src/Presentation/View/WaterCeilingMirror.cs` (`Apply` y `SurfaceAt`).
5. Condicional: `src/Presentation/View/ValleyTerrainFeed.cs`, solo si hay que declarar la capa para que llegue a la vista. Previsiblemente no: el `Frame` del feed ya pasa la publicación entera a `_water.Apply` (r795); así no comparte archivo con la 023c.

## Fuera de alcance
El dibujo del agua (026); pedir la lámina con otra cadencia; el techo por trozo (`CeilingAt`).

## Dependencias
Render 038 y 038b (integradas; no es la hidrología 038). No depende de la 026.
Conflictos: `SessionWater.cs` con vegetación 034 e hidrología 034a y 033a. No comparte archivos con hidrología 033e, 037 ni 039d.

## Evidencias

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo publicación: punto del día 1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
