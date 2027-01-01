# Revisión previa: r1363-calidad-059 (calidad-de-codigo 059)

> Revisión independiente de solo lectura, sesión `r1366-revision-059`, 2027-01-01. Diff `main...sesion/r1363-calidad-059`, 3 commits.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0
Commit revisado: c6017fdc4413e3329c83ad0ab0feeef2786e4cc6

El arreglo funciona. Queda un menor, solo de comentarios: cabe en la vía corta.

## Hallazgos

### m1 (menor, abierto): tres comentarios de `BetweenStepsView` ya no son ciertos
`src/Simulation/Publication/BetweenStepsView.cs:24-25`, `:35` y `:95-96` dicen que, con el tiempo corriendo, el siguiente paso publica el interés, también si la petición falló. Para la foto completa es falso: ningún paso la construye.
**Escenario:** un publicador lanza una excepción mientras se construye la foto de la vista nueva, con el tiempo corriendo. `_isSnapshotWanted` ya está a falso, los pasos siguen y el valle se queda sin dibujar hasta que otro cambio de interés se publique entre pasos. El comentario de `:96` promete lo contrario.
**Arreglo:** decir en los tres sitios que la foto completa es la excepción. No pido reintento: un publicador que lanza ya es un fallo de la partida y reintentar lanzaría en cada fotograma (la ficha lo declara).

### Descartado
- `ValleyView.Start` lleva dos limpiezas (paleta y variable de un solo uso) dentro del commit `fix`, no en un `refactor` aparte. No cambian nada: `colours.Palette` es la misma paleta. Separarlas exigiría reescribir el historial, que está prohibido.

## Pedir y soltar la foto completa
- **En pausa:** la vista que sale declara `None` (`ValleyView.cs:136`) y la nueva pide la foto. Aunque no se publique nada entre las dos, la liberación queda apuntada en `PublicationPool` y la petición se atiende.
- **Con el tiempo corriendo:** la primera petición se envía entre pasos. Volver a declararla por la región de una herramienta no envía nada (con test).
- **Orden entre hilos:** la vista escribe la liberación y después el interés; la simulación lee el interés y después toma la liberación (`PublisherRegistry.cs:80-81`). Una petición nueva no se ve nunca sin su liberación. En el cruce contrario (interés viejo, liberación nueva) se construye una foto que queda en la cola y la recibe la vista nueva.
- **Foto vieja en la cola:** `ViewMirror` solo aplica la de paso de origen mayor, así que no pisa cambios posteriores.
- **El resto del valle:** caminos y pasarelas, muros, excavaciones, acequias y techo del agua van en todas las publicaciones, también entre pasos; no dependen de la foto.
- **Al cerrar el juego:** `SetInterest` solo escribe en memoria; vale aunque el hilo de la simulación haya terminado.

**Prueba de carga temporal** (fuera de la rama; hilo real, vistas seguidas, un tercio se va antes de recibir nada, 20 s por modo). Se compara cada réplica con el estado esperado:

| Tiempo | Suelta al salir | Resultado |
|---|---|---|
| Corriendo | sí | 157 876 vistas completas, 0 errores, 1,4 M de pasos |
| En pausa | sí | 179 164 vistas completas, 0 errores |
| Corriendo | no | sin foto en el tercer ciclo |
| En pausa | no | sin foto en el tercer ciclo |

Las dos últimas filas confirman que la línea de `_ExitTree` es necesaria. Ningún test la cubre: lo hará la captura CA-H059-2.

## Determinismo y hash
- La liberación y el interés no son estado: no entran en el hash, el guardado ni el registro. Publicar entre pasos no ejecuta pasos ni cambia estado.
- `PublicationHashTests` y `RunnerEquivalenceTests` en verde.
- SimCli no se ha repetido: cito la ficha (`535b9d6f9013378b` a las 12:00, igual a la referencia), medida en `b2a5aaf55`; después solo cambia la ficha.

## Comprobaciones
- Premisas: sin hallazgos. Ficha: sin problemas. Historial: el test va antes que el arreglo y el fallo inicial es de aserción.
- Tests aflojados: un aviso, `size-baseline.txt`. Bajan dos cifras de `ValleyView` (326 a 325 y 113 a 111); es un límite más estricto. Neto: +7 aserciones, +5 casos.
- Deuda: TD-365 y TD-479 solo comparten carpeta; su disparador no se cumple.
- Pruebas: Publicación en Debug, 134 superadas; vista, alojamiento y herramientas, 797; publicación, equivalencia, continuidad y arquitectura en Release con sus lentas, 719 y 2 omitidas (solo valen en Debug). La batería rápida entera no se ha repetido: cito la ficha.
- Archivos de producción: 5, dentro del límite.

## Pendiente, no es hallazgo
- CA-H059-2: captura del usuario al recargar la escena, en pausa y con el tiempo corriendo.
- Para la principal: la tabla de `production/epics/calidad-de-codigo.md:93` sigue en `Lista`.

Repaso corto de la principal (2027-01-01): m1 corregido en c6017fdc4 (solo comentarios). APROBADA.
