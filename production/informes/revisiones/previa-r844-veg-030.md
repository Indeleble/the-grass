# Revisión previa: r844-veg-030 (`main...sesion/r844-veg-030`, `5fda0bcd`)

> **Fecha**: 2026-12-26 · **Sesión**: r848 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 1.ª
> **Historia**: vegetación 030 (el verdor de cada celda se publica)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 0

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas. `validar-docs.ps1`: 0 errores.
- Tests y build: **no los he ejecutado**; las cifras son de la ficha. La batería de rápidas es anterior a `c080ee00` (la huella); después solo se pasaron tests filtrados.

## Hallazgos

### H1 (medio). Publicar un día que cambia todo el valle cuesta unos 25 ms y el tope es 10 ms
- **Dónde:** `src/Simulation/Vegetation/HerbaceousPublisher.cs:80-99` y `:122-131`; ficha, «Coste».
- La ficha mide unos 25 ms en caliente (70 a 95 ms las primeras veces) y dice que «lo cubre el presupuesto de 50 ms del cierre entero de la 039». No es así: el publicador corre en la fase 7, que tiene **tope propio de 10 ms, separado de los 50** (ADR-0010, nota del 2026-12-02, conflicto 3; `rendimiento.md:132` y `:168`).
- **Escenario:** 4 km en primavera. El año sintético de la ficha ya da días con todos los trozos. A 50x hay un cierre cada 12 s.
- Solo la comparación va en paralelo. `Write` vuelve a leer y cuantizar en un hilo los 16.384 trozos y hace 32.768 `Put` en un diccionario, más el orden de las cabeceras.
- **Arreglo:** medir la fase 7 sola en Release y ponerlo en un test `Slow` contra 10 ms (hoy la sonda no está en la rama). Si no cabe, ADR-0010 («Riesgos») ya prevé repartir por bandas de trozos en los pasos siguientes. Eso cambia el criterio 2 («al cerrar el día»): dejarlo como `[PREGUNTA]`, no relajar el tope. Corregir la frase de la ficha.

### H2 (medio). Los búferes de publicación se quedan con la memoria de un día entero: hasta unos 80 MB
- **Dónde:** `HerbaceousPublisher.cs:126-130` a través de `PublicationWriter.AddChunk`; `ChunkDeltaSet.cs` (`ChunkStore` y `_dirty` solo crecen); `PublicationPool.cs` (`BufferCount = 8`).
- **Cuenta mía, sin medir:** a 4 km, un cierre con todo cambiado mete en un búfer 2 capas × 4 MB, más unos 2 MB de diccionario y cabeceras. Nada se devuelve al soltarlo. Cuando los 8 búferes hayan llevado un cierre así son unos 80 MB; ADR-0010 («Rendimiento», Memoria) cuenta unos 4 MB para el conjunto.
- La ficha cambió la copia por la huella para respetar 20 MB, pero `Grass_InAGameOfFourKilometres_FitsItsMemory` monta la vegetación y corre sus procesos sin publicar: esto no lo ve ningún test.
- También hace diario el caso de TD-339: vaciar un búfer cuesta según su máximo, así que pasa a pagarse en los pasos corrientes que lleven algún trozo.
- **Arreglo:** el mismo reparto por bandas de H1 baja el máximo de cada búfer. La alternativa es enviar el día como objeto compartido con arrays prestados (forma B, como `FullSnapshot`). En los dos casos, un test que publique varios cierres completos y acote lo retenido.

### H3 (menor). Tras cargar, los trozos con hierba se publican con versión 0, y ningún test carga una partida con hierba
- **Dónde:** `HerbaceousPublisher.cs:78-89` (`whole ? _version[chunk] : step`); criterio 4 («al empezar o cargar»).
- **Escenario:** se guarda en el día 40 y se carga. `_version` empieza a 0, así que toda la hierba sale con versión 0. El contrato pide «the step of its last edit» (`IStatePublisher.cs`), y en la réplica 0 significa «zero without data» (`ViewMirror.ChunkVersion`). El terreno sí conserva las suyas.
- Hoy no se ve en pantalla: `ViewMirror` aplica la foto completa sea cual sea la versión y ninguna vista lee aún estas capas. La primera será la 031.
- Los tests del criterio 4 solo cubren una partida nueva. `Load_EndsWithTheFullPublicationOfAGameThatWasNeverSaved` compara cabeceras con humedad neutra, donde no hay hierba.
- **Arreglo:** en la foto completa, un trozo cuya huella difiere de lo enviado toma el paso de la entrega (0 en una partida nueva, el del guardado al cargar), y se dice en el comentario. Test: guardar con humedad 50, cargar y comprobar los bytes de verde y seco, la versión distinta de 0 y que el paso siguiente no reenvía nada.

## Lo que se pidió mirar en especial
- **Huella, determinismo:** xxHash64 propio del proyecto, semilla 0 y lectura little-endian; sin `GetHashCode`. No entra en el hash ni en el guardado. Cada partición escribe solo en sus trozos y se envía después en orden, así que el número de hilos no cambia nada.
- **Huella, colisión:** 1 entre 2⁶⁴ por comparación. Solo dejaría atrasado el dibujo de ese trozo hasta su próximo cambio de escalón o la próxima foto completa. Aceptable y comentado.
- **Al cargar:** `SessionLoad` llama a `Deliver`, que pide la foto completa: salen todos los trozos. Salvo la versión (H3), correcto. La foto se construye solo entre pasos, sin cambios de hierba pendientes.
- **Al vaciar por obra:** `vegetation.terrain_changes` vacía en el paso de la obra y el publicador corre en la fase 7 del mismo paso, con el mismo `TerrainChangeSet`. La guarda `_changes.Step == step` evita releer cambios viejos. Si además cierra el día, el recorrido entero lo incluye.
- **Fusión de publicaciones:** `Put` sustituye el trozo; no se pierde ninguno.
- **Memoria propia:** 17 bytes por trozo, unos 280 KB a 4 km. El problema está en los búferes (H2).
- **Número de archivos:** 5 de producción, en el límite. `HerbaceousLayer.cs` no estaba previsto y la ficha lo declara. H1 a H3 deberían caber en `HerbaceousPublisher.cs`; si H2 obliga a tocar `Publication/`, son más de 5 y toca historia de arreglo en la misma rama.
- **`using`:** los 7 `.cs` de la rama, cruzados con un script contra los tipos de cada espacio de nombres: ninguno sin uso. Los de `System` y `Xunit`, por lectura.
- **Capas:** 8 y 9 no chocan con el terreno (1, 2 y de 16 en adelante). Redondeo a 15 escalones correcto en los extremos.
- **TDD:** `795b25b0` (test, 19 fallos) va antes que `f25da66c`. TD-446 va en un commit `refactor` aparte, con su test en `795b25b0`.

## Deuda
- **TD-446:** pagada (`GameSession.WorldStepSeconds`, con test de carga).
- **TD-445:** no se puede pagar aquí. Guardar los fallos de mods añade una sección al guardado y al hash, con cambio de formato y de línea base (OK del usuario). El motivo de la ficha («su disparador no existe») no basta por sí solo: escribir este.
- **TD-437:** no se puede pagar aquí. Es de esfuerzo M y necesita ids de texto por sistema para los motivos; el triaje la pone tras B5 y A20.
- **CARPETA** (TD-439, 440, 447, 475, 486, 517, 525): ningún disparador cumplido.

## Para la principal
- TD-437 y TD-445 solo tienen destino en el triaje (B6 y B35); no he encontrado historia viva que las recoja. La regla pide destino seguro: escribir sus fichas o ponerlas como criterio de una existente.
- Al integrar: cerrar TD-446 y poner la 030 como «Implementada» en la tabla de `production/epics/vegetacion.md` (hoy «Bloqueada»).
- Si se elige el reparto por bandas (H1), es decisión del usuario: el verdor llegaría unos pasos después del cierre. La 031 ya reparte la subida en varios fotogramas.
- La fusión de texto con `main` (`3cc4bf5b`) es limpia; no compilada.
