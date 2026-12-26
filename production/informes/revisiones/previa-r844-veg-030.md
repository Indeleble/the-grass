# Revisión previa: r844-veg-030 (`main...sesion/r844-veg-030`, `5481f051`)

> **Fecha**: 2026-12-26 · **Sesión**: r848 (solo lectura, sin `dotnet`, juego ni subagentes) · **Pasada**: 2.ª (la 1.ª, sobre `5fda0bcd`: CON DEFECTOS, H1 a H3)
> **Historias**: vegetación 030 (el verdor de cada celda se publica) y publicación 020 (un día entero cabe en la publicación)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 4

Los tres hallazgos de la 1.ª pasada están cerrados y no hay defectos de comportamiento. Quedan dos menores de una línea y la deuda de los archivos de `Publication/` que la rama toca ahora.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores. `comprobar-deuda.ps1 -Rama`: ver «Deuda».
- Tests y build: **no los he ejecutado**; las cifras son de las fichas. La batería de rápidas es posterior al arreglo: 1 fallo, `UploadFrame_WithMipmapFramesAmongTheChunkFrames_AllocatesNothingOver600Frames` (subida del terreno, código que la rama no toca; lo trata hidrología 057).

## Hallazgos abiertos

### H4 (menor). `using System;` sin uso
- **Dónde:** `tests/Simulation.Tests/Publicacion/ChunkBatchTests.cs:1`. El archivo no nombra ningún tipo de `System`. **Arreglo:** quitarlo.
- Los demás `.cs` de la rama (10): ninguno sin uso, por lectura.

### H5 (menor). Un comentario dice lo contrario de lo que hace el código
- **Dónde:** `src/Simulation/Publication/ChunkDeltaSet.cs:253`: «in a reused array that only grows». Desde esta rama, `Trim` lo suelta si pasa de 256 trozos. **Arreglo:** decir que crece durante el uso y se suelta al devolver el búfer.

## Hallazgos cerrados
- **H1 (tiempo del cierre):** `AddChunks` reserva los huecos en un hilo y los rellena en paralelo. Mediana de 5,1 a 9,2 ms en 5 de 6 pasadas y 13,0 en la otra, con otra sesión compilando. Hay test contra 10 ms, que solo corre en Release. Queda la medida en reposo, anotada en la ficha: es de las que se permiten después (regla 3).
- **H2 (memoria):** al devolver un búfer se vacía y suelta lo que pase de 256 trozos por capa: de 40,9 a 0,5 MB retenidos, con test. En uso, un cierre completo sigue ocupando unos 8 MB por búfer; es su contenido y la ficha lo dice.
- **H3 (versión tras cargar):** la hierba toma el paso del guardado; lo que siempre estuvo desnudo sigue en 0. `ALoadedGame_SendsItsGrassOnceWithTheStepOfTheSave` comprueba bytes, versión y que el paso siguiente no reenvía nada.

## Comprobado
- **Huella:** xxHash64 propio, semilla 0, sin `GetHashCode`; fuera del hash y del guardado. Una colisión (1 entre 2⁶⁴ por comparación) solo atrasa el dibujo de ese trozo hasta su próximo cambio.
- **Hilos:** cada partición escribe solo los huecos de sus trozos; `Fit` agranda el array antes de arrancarlas. El resultado no depende del número de hilos.
- **Orden de las cabeceras:** el mismo que antes (capa, trozo); solo se ordena si no venían ya en orden.
- **Fusión:** un paso sin trozos conserva la lista anterior; uno con trozos la rehace. `Clear` reinicia ambas cosas. Con test.
- **Lote vacío** (obra o cierre sin cambios de escalón): `Run(0)` vuelve sin hacer nada.
- **Array sin limpiar:** todo hueco se escribe antes de leerse.
- **Reciclado:** ocurre en `Release`, antes de que el búfer quede libre; nadie más lo alcanza.
- **Al cargar:** la foto completa lleva todos los trozos. **Al vaciar por obra:** se publican en el mismo paso, con la guarda `_changes.Step == step`.
- **Memoria propia del publicador:** unos 33 bytes por trozo, 540 KB a 4 km.
- **Archivos de producción:** 5 en la 030 y 4 en la 020. **TDD:** `5b489800` (test, solo firmas) va antes que `460673d0`.
- **Fusión con `main`:** limpia en texto; no compilada.

## Deuda
La 020 toca `ChunkDeltaSet.cs`, `StepPublication.cs` y `PublicationWriter.cs`, y su ficha solo habla de TD-339 y TD-362. «Antes de integrar, todo lo solucionable» incluye la deuda de los archivos que se tocan.

**Solucionable pendiente (4):**
- **TD-334, TD-338 y TD-364** (mezcla de filas, `Share` por tipo declarado, colono duplicado): siguen en el código (`StepPublication.cs:125`, `:152`, `:215`). Las cierra la **publicación 019**, `Lista`, 3 archivos, sin dependencias ni reclamos. Hacerla en esta rama. Su CA-H019-4 tiene que cubrir también `AddChunks`, que no existía al escribirla.
- **TD-337** (referencia guardada tras `Release`): su disparador, el primer consumidor de `ISimulationView` en `Presentation`, ya se cumplió (`PublicationConsumer.cs`), así que no puede seguir en «Espera». ADR-0010 ya decide el cómo (`Generation`). No tiene historia: escribir la ficha de la tanda B7 y hacerla tras la 019.

**No solucionable ahora:**
- **TD-437:** esfuerzo M; necesita ids de texto por sistema para los motivos. Tanda B6, tras B5 y A20.
- **TD-445:** añade una sección al guardado y al hash; cambia el formato y la línea base (OK del usuario). Tanda B35.
- **TD-367:** no hay todavía ninguna capa diaria real que pase por `Publish`. Tanda B7.

**Pagadas:** TD-446 (con test) y TD-339 (el búfer suelta el diccionario grande). **TD-362:** medida, unos 0,5 ms por capa a 4 km; el triaje (C6) prevé cerrarla con la cifra.

## Para la principal
- **Decisión:** la regla pide pagar aquí la 019 y TD-337. Si se prefiere dejarlas en su propia rama, hay que preguntarlo al usuario: `integrar.ps1` parará con esta línea a 4.
- TD-437, TD-445 y TD-367 solo tienen destino en el triaje, no en una historia viva: escribir sus fichas o ponerlas como criterio de una.
- Al integrar: cerrar TD-339, TD-362 y TD-446; en `production/epics/`, añadir la 020 a la tabla de publicación y pasar la 030 a «Implementada» en la de vegetación (hoy «Bloqueada»).
- La medida en reposo de la 020 necesita quien la haga: añadirla a la tanda C6 o a CA-PUB010-2 (publicación 010). Conviene medir ahí todo el cierre junto: la hierba sola ya gasta de 5 a 9 de los 10 ms. El primer cierre del proceso, sin compilar del todo, tarda de 33 a 53 ms.
