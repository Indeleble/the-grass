# Previa r763: `sesion/r760-epica-vegetacion` (épica y 43 fichas, solo texto)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

Repaso de `103e2716..198a80c9`: los arreglos (`77e67a2f`) y el recorte a solo hierba (`198a80c9`). Los 8 hallazgos y los 4 menores anteriores están cerrados. Quedan 2 medios y 1 menor en las historias de la hierba. Ninguno afecta a las 4 `Lista` (002, 004, 007 y 026). Sin `dotnet`: comprobado leyendo fichas y código.

## Medios
1. **028 y 029: CA-33 no se cumple con un proceso diario.** La 028 pide dejar h y la seca a 0 «en ese paso» y la 029, que una obra en la partida lo haga. La 029 solo crea un proceso que corre al cerrar el día. `TerrainChangeSet` guarda los cambios de un solo paso (`WaterProcesses.cs:584` compara `TerrainChanges.Step == step`). Escenario: se cava la zanja a mediodía; al cerrar el día ese cambio ya no está, la celda conserva su hierba y su masa, y el test de la 029 solo pasaría si la obra cae en el paso del cierre. Arreglo: en la 028, una operación que vacíe las celdas cambiadas; en la 029, un proceso de cada paso que lea los cambios, en la lista dorada, citando ADR-0008 D7 y con su archivo (quedan 5).
2. **030 a 032: faltan archivos y alguna pasa de 5**, aunque la épica dice que todas tienen ≤ 5 contados. Ya estaba en la ronda anterior y no lo vi (eran historias bloqueadas); ahora son del MVP.
   - 030: registrar el publicador pide `GameSession.cs` (`publishers.Register`, como los caminos), y «el número de escalones está en datos de presentación» pide archivo, esquema y enlace que no lista.
   - 031: las capas nuevas tienen que entrar en el espejo (`ValleyTerrainFeed.NewMirror`); ya lista 5.
   - 032: los colores y la curva de h «en `data/`» piden `terrain_view.jsonc`, su esquema y `TerrainViewBinding.cs`: con los 4 listados son 7.
   - Arreglo: recontar y partir, o llevar escalones, colores y curva a una historia de datos de presentación antes de la 031.

## Menor
3. **021b:** «si ya ocurrió lo dice el guardado y el hash» toca también `HerbaceousHashing.cs` (027), que no está en sus archivos. Con él son 4.

## Comprobado y conforme
- Anteriores: la 007 devuelve la masa agostada y la 027 la guarda; CA-18 con sus cifras; la 013 va antes que la 012; 010 y 016 partidas; contrato de la 014; 009 y 011; menores de 026, 021, 001 y la plantación.
- Recorte: 15 historias en el MVP (4 `Lista`, 11 bloqueadas) y 28 aplazadas, igual en la tabla. `comprobar-epicas.ps1`: sin desfases. `validar-docs.ps1`: 0 errores, 0 avisos.
- Las cifras de la 004, la 007 y la 027 cuadran con las fórmulas. 96 MB de la tabla de D9 más lo ya contado dan los ~104 del spike; con 24 son 128.
- La 029 puede probar CA-35 con humedad de prueba: `SessionPorts.CellMoisture` ya existe.

## Para la principal
- Se pueden repartir ya, con P-V: 004 y 026; la 002 cuando se libere `BaseGameContent.cs` (r748); después la 007.
- Con el recorte, las primeras historias de vegetación ya no usan tablas de entidades: revisar el disparador «primera historia de vegetación» de TD-079, TD-080 y TD-102.
- La épica lista lo que contradice el recorte (reglas 16 y 29 de la especificación, terraformación 024, montaje 040).
