# Historia 053: Quitar una acequia (la orden)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); obras hidráulicas, regla 5; extensión de trazado, regla 32
> **Estado**: Lista (tras integrar r1238-031-032)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1242: creada)

## Contexto
**Origen**: `production/informes/cambios-pendientes-2026-12-31.md` («Tareas»): aprobado y sin historia. Sin ella, un trazo equivocado no tiene remedio y bloquea sus celdas para siempre. La ficha en pantalla es la [053-2](historia-053-2-la-ficha-de-la-acequia.md): va aparte porque las dos juntas son 10 archivos.
**Especificación**: `agua/obras-hidraulicas/especificacion.md` (aprobada), reglas 3 (ocupación) y 5 («la cara pierde el canal en el paso siguiente y la tierra no se recupera») y casos 5 y 24; `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Demoler una acequia»); `construccion/obras/especificacion.md`, regla 10.
**Pruebas**: CA-35 (sin la espera de la obra) y la segunda mitad de CA-06.
**Requisitos**: TR-ohid-001 y TR-ohid-002.
**ADR**: ADR-0020 (aprobado), D1 (borrar la fila es un `ChannelEdit` de borrado) y D2; ADR-0003 (aprobado), D1 y D11; ADR-0006 (aprobado).
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- El terreno ya sabe quitar canales (`TerrainEdit.ChannelRemoval`), y con ello suelta las celdas. El agua también: la gemela olvida el caudal de la cara, deja el agua en su celda y recalcula los extremos abiertos.
- `Ditches` solo añade. `EntityTable` quita filas marcándolas (`MarkRemoved`), y un identificador no se reutiliza nunca. La fila marcada sigue en `Ids` hasta `Compact()`: hay que llamarlo en la misma orden, como `RoadNetwork.RemoveSection`, o el hash y lo publicado aún la traerían.
- `DitchPublisher` rehace lo publicado cuando cambian los identificadores: no hay que tocarlo.
- Dos acequias pueden compartir celda, pero no cara: quitar una no toca los canales de la otra.

## Criterios de aceptación
- [ ] Test antes (aserción que falla, con las firmas puestas: tras aplicar la orden, la acequia sigue en el registro): `ditches.remove` con su identificador la quita entera; en el paso siguiente ninguna de sus caras tiene canal. Al instante, sin obra (D129).
- [ ] Las celdas quedan libres: excavar o rellenar en ellas, rechazado antes, se acepta (CA-06), y se puede trazar otra acequia por las mismas caras.
- [ ] **El agua que llevaba no desaparece**: queda en sus celdas y sale por el terreno. Test con la acequia llena en un mapa cerrado: el total es el mismo, a la unidad. Otro con el río alimentándola: el balance (entradas, salidas y agua del mapa) es 0; ahí el total sí cambia.
- [ ] **Unión**: al quitar una de dos acequias que comparten celda, la otra conserva sus canales, sus soleras y su registro; el extremo que queda desagua o no según la regla de la 046.
- [ ] La publicación siguiente ya no la trae y conserva los identificadores de las demás.
- [ ] Un identificador que no existe, o ya quitado, se rechaza con su motivo propio y sin cambiar nada; dos órdenes iguales en el mismo paso: la segunda se rechaza.
- [ ] Construir, quitar, guardar y cargar da el mismo hash que sin guardar. La orden en cola también se guarda (códec, ida y vuelta).
- [ ] La orden la pueden dar el jugador, un sistema o un mod.

## Archivos
Producción: 5 (≤ 5).
- src/Simulation/HydraulicWorks/RemoveDitchCommand.cs (nuevo: la orden, su registro, su códec y sus motivos de rechazo)
- src/Simulation/HydraulicWorks/RemoveDitchHandler.cs (nuevo)
- src/Simulation/HydraulicWorks/Ditches.cs (quitar una fila)
- src/Simulation/Session/SessionDitches.cs (el manejador)
- src/Simulation/Session/SessionCommands.cs (registro y códec)

El motivo de rechazo va con la orden, como en `DemolishWallRejections`: `DitchReasons` es de por qué no se puede trazar.

Tests: `tests/Simulation.Tests/HydraulicWorks/RemoveDitchTests.cs` (nuevo), `Water/` (el agua) y `Session/` (guardado).

## Fuera de alcance
- La ficha en pantalla (053-2), quitar solo un tramo y editar la forma (aplazado en la especificación).
- La demolición como obra con colonos: hoy todo es al instante.
- Las compuertas de la acequia (CA-35): no existen; AR1 las quita con ella. El hueco del muro que se cierra al quitarla (regla 13): AR3.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La orden quita **una** acequia. Un trazo que cruzó una zanja son dos, y se quitan por separado, como se ven.
- `[PREGUNTA: aplicada la recomendada]` Se puede quitar con agua dentro, sin aviso: el agua queda en el terreno.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco. A 2026-12-31 no hay EXACTAS en los de `Session`; las CARPETA (TD-437 y otras) no las dispara esta historia.

## Qué cambia en el hash, la huella y el soak
Sin usar la orden, nada. Toca `src/Simulation`: lentas de `HydraulicWorks`, `Session` y `SimCli`, y hash con río una vez (debe salir igual).

## Dependencias
- Depende de: 005, 006, 013, 046 y 052, integradas.
- **Espera a que se integre `sesion/r1238-031-032`**: tiene reclamado `src/Simulation/HydraulicWorks/*`.
- Desbloquea: 053-2.
- En serie con: 015g y 015i (la misma carpeta).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**:
**Verde final**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: con la 053-2.)
- [ ] /revisar-codigo aprobado.
