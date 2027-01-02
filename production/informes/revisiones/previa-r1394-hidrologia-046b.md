# Revisión previa: r1394-hidrologia-046b (hidrología 046b, bomba de subpasos)

> Revisión independiente de solo lectura, sesión `r1396-revision-046b`, 2027-01-02. Diff `main...sesion/r1394-hidrologia-046b` (4 commits).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0
Commit revisado: 96a21f7bcb6a8873e9ba343ca411ccd38ef66bee

El reparto en sí es correcto: resultado idéntico bit a bit y sin bloqueos en lo que `Game` hace hoy. Los dos defectos están en `Load` con pasos en cola. Hoy ninguna partida llega a ellos (una carga entra en una sesión nueva, sin pasos), pero rompen contratos escritos de `GpuWaterSolver` y el caso que pide CA-HID046-5.

## Hallazgos

### 1. Medio: una carga rechazada destruye el paso en curso
`src/WaterGpu/RenderThreadWaterSolver.cs`, `Load`: vacía la cola y pone `PendingSubsteps = 0` **antes** de que `_gpu.Load` valide el estado. `GpuWaterSolver.Load` promete que un rechazo no cambia nada en la GPU.
- **Escenario**: dos pasos en cola, el primero a medias, y una carga de otra rejilla (`ArgumentException`). El solver queda con medio paso dado, sin los pasos pendientes y sin marcarse inválido.
- **Comprobado** con una sonda: tras el rechazo, `ExportState` da 74250 unidades en la celda 0; sin reparto, 39808.
- **Arreglo**: descartar solo cuando la carga se ha aceptado. Por ejemplo, validar antes de soltar nada, o restaurar `PendingSubsteps` y conservar la cola si se rechaza. Mejor como operación del solver que con `_gpu is GpuWaterSolver` y un `set` interno.

### 2. Medio: una carga pierde las ediciones de cama de los pasos en cola
Mismo método y `Drop()`, también tras un fallo (`Fail` vacía la cola). Las `ElevationEdits` de un paso descartado no llegan nunca a `GpuWaterBed`. El contrato de `GpuWaterSolver.BeginStep` y TD-489 dicen lo contrario: la carga conserva la cama editada, porque el terreno la conserva y la entrada ya se consumió.
- **Escenario**: paso en cola con una edición de cama, carga y paso siguiente: la GPU calcula sobre la cama vieja.
- **Comprobado** con una sonda: el estado difiere del que da sin reparto (celda 100: 83175 frente a 83591).
- **Arreglo**: al descartar, aplicar a la cama las ediciones de los pasos no empezados, en orden, antes de `_gpu.Load`.

Los dos necesitan su caso en `split-save`, que hoy solo prueba una carga aceptada y sin ediciones.

## Lo que se pidió mirar
- **Bloqueo si el hilo principal pide el hash o una acción entre pasos**: sí se colgaría (`HashState`, `RunBetweenSteps`, `Saves`), pero ya pasaba antes de la rama con la espera al hilo de render. Lo impide `Game_NeverWaitsForTheSimulation`, en verde. `BetweenStepsView` lo pide desde un hilo propio y no bloquea. La historia que dé guardado a `Game` tiene que respetar esa regla.
- **Cierre con pasos en cola**: correcto. `Close` despierta las esperas, el ejecutor termina y después se libera el agua. `split-exit`, `owed-on-exit` y `closed-queues-nothing` en verde.
- **Bit a bit**: confirmado con `split-equals-whole` y `split-hash`. Añadí acequias, que los casos no cubren: tres mapas (extremo abierto, cruce y zanja), 60 pasos, a 1, 3 y 1000 subpasos por fotograma, idénticos. `WaterStepInput` copia sus listas, así que encolarla no la expone a cambios.
- **5 archivos de producción en vez de 3**: justificado y dentro del tope. Son cambios mínimos; el de `GpuWaterSolver` puede cambiar con el hallazgo 1.

## Decisiones aplicadas sin preguntar
- **Reparto opcional, solo en `SessionHost`**: bien.
- **Coste por subpaso (la muestra cara entera, la barata a un cuarto)**: aceptable. Gasta 1,09 ms de mediana de los 2,8: un paso del embalse ocupa 830 fotogramas, y con un coste fijo de 1,3 ms ocuparía 433. Pero dos subpasos con uno de activación costarían unos 3,1 ms (estimado) y pasarían del presupuesto. Si se quiere más velocidad, lo limpio es distinguir los subpasos de activación. El arnés activa cada 4 subpasos y `data/` cada 8: en el juego debería perder menos; sin medir.
- **`split-hash` sobre un valle de 32 × 32 con R = 4**: suficiente con la sonda de acequias.
- **Rechazo de `BeginStep` en la llamada siguiente**: aceptable; un rechazo ya termina la partida.

## Tirones del juego: no son del agua ni del juego
Instrumenté `SessionHost` en una copia. Los parones salen también **en pausa, con la bomba a 0 subpasos y sin recolección de memoria**. El tiempo se va entre el final de los `_Process` y el fotograma siguiente, en el dibujo o la presentación del motor.
Un **proyecto de Godot vacío** da lo mismo en esta máquina: parones de unos 505 ms cada 1 a 4 s (6 en 12 s), con Vulkan, con D3D12 y sin sincronización vertical.
- Yo medí unos 500 ms, como el arnés de la sesión, no los 150 ms que ella vio en el juego. Que sean lo mismo es probable, no está probado.
- Causa última sin identificar: controlador, portátil con dos gráficas o ventana lanzada sin escritorio visible. Falta que el usuario lo mire con la ventana delante.
- **CA-HID046-8**: su tope de 100 ms no se puede juzgar aquí sin descontar estos parones. Conviene corregir la «causa sin identificar» de la ficha.

## Comprobaciones
- Arnés: los 7 `split-*`, 10 de regresión y los 11 `surface-*` en PASS (`surface-no-compute` con su renderizador).
- `Architecture` rápidas: 667 de 667. No he repetido la batería rápida entera.
- Filtro sin modelo: premisas, ficha, manifiesto y documentos sin avisos. Ningún `using` sin uso en los archivos de la rama; sobra uno anterior en `tests/WaterGpu.Harness/ExitCases.cs:4`.
- **Tests aflojados**: un aviso, `size-baseline.txt`; baja `BeginStep` de 33 a 32 líneas, es decir, aprieta el límite.
- **TDD**: el commit de test va antes, con firmas que compilan y fallos por aserción.

## Para la principal
- **TD-490** apunta a la 046b, que la mide pero no la paga: un paso del embalse tarda unos 14 s a 60 fps. Necesita otra historia como destino.
- El primer subpaso tras reanudar tardó unos 50 ms en la bomba, una sola vez. Está bajo el tope; sin comparar con `main`.
- Siguen pendientes CA-HID046-8 con agua honda en el juego y CA-HID046-9, la grabación que revisa el usuario.
