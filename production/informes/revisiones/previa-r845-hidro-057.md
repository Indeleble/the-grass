# Revisión previa: sesion/r845-hidro-057 (hidrología 057, solo test)

> 2026-12-26 · sesión r846-previa-r845 · solo lectura · revisa `main...sesion/r845-hidro-057` (cabeza `cb97d9da`) · sin `dotnet`, sin subagentes.
> Sustituye a la previa de `a11134e3`. Su m5 (comentario del contador entre ventanas) está cerrado en `cb97d9da`.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 0

## ¿Sigue detectando una reserva real?
Sí. Un fotograma que reserva en cada llamada da `600 × bytes` en cada ventana, y el mínimo de hasta cinco ventanas lo muestra. Una reserva única por partida aparece en todas las ventanas porque cada ventana crea y calienta su reloj (`BytesOfFrames_AReservationMadeOncePerGame_IsReported`). Solo se pierde lo que aparece en alguna ventana y no en todas, que no es el caso de ninguna reserva real de la rama. Comprobado en la ficha: con la reserva puesta a propósito, `Expected: 0 Actual: 14400`.

## Hallazgos abiertos

### H1 · menor · la causa del ruido se escribe como hecho
`tests/Presentation.Tests/Support/AllocationWindows.cs:6-7`: «While other threads allocate, the runtime's counter can move…». La ficha (`production/stories/hidrologia/historia-057-…md`, «Causa») dice que el mecanismo es una inferencia no comprobada; el código lo afirma. Un lector que confíe en el comentario no sabrá que el arreglo es un remedio medido, no una explicación.
**Escenario:** alguien lee el comentario, concluye que el contador es fiable sin hilos ajenos y quita la ventana mínima.
**Arreglo en la rama:** reescribir el resumen así: el contador puede moverse unos KB alrededor de código que no reserva (medido con hilos ajenos reservando; el mecanismo no está comprobado); las ventanas dan el mínimo. Un commit `docs(hidrologia-057)`.

### H2 · menor · el centinela depende de que el JIT no elimine la reserva
`tests/Presentation.Tests/Time/StepClockTests.cs:194`, `:215`, `:239`: `GC.KeepAlive(new object())` como reserva de prueba. Si el JIT de un runtime nuevo asigna ese objeto en pila, el test de sensibilidad falla por la razón equivocada (`Actual: 0`) o, peor, deja de detectar. La ficha lo midió en este toolchain (14400), así que hoy funciona; la dependencia sigue ahí.
**Escenario:** cambio de runtime o de JIT → `…_IsReported` falla sin que el reloj haya cambiado, o pasa a cero sin que nadie lo note.
**Arreglo en la rama:** que la reserva de prueba escriba en un campo estático (`private static object? _sink;`, `_sink = new object();`), que el JIT no puede quitar. Mismo test, mismo criterio; el fallo inicial se rehace con la sonda puesta a propósito.

## Los demás tests con una sola medida: decisión
Son 49 archivos de test fuera de la rama (`git grep -l GetAllocatedBytesForCurrentThread cb97d9da -- tests`, menos los tocados). **Decisión: no se arreglan en esta rama; van a la historia 058**, por tres razones:
1. La rama no los introduce ni toca sus archivos. Sus archivos son los de la ficha 057, y los dos «observados» (`SourceSelectionTests`, `TerrainUploadPumpColourTests`) ya se midieron con la sonda en esta rama.
2. Son 49 archivos, muy por encima de 5. Arreglarlos aquí rompería el presupuesto de la historia y su revisión.
3. La forma del arreglo es una decisión del usuario, no mía: hoy hay **dos sondas** distintas. `AllocationWindows` (Presentation, sin calentamiento ni pausa) y `AllocationProbe` (Simulation, con 200 pasadas de calentamiento, pausa y `GC.Collect`). Como los dos proyectos de test no comparten código, unificarlas exige un proyecto o una dependencia de soporte nueva.

**Problema con la 058 tal como está en `main`:** su estado es `Lista` con «0 archivos de producción; contar los de test al repartir». Son 49 archivos de test, así que la regla «Historia Lista = archivos contados» la deja fuera de `Lista`: debe partirse por módulo (≤ 5 archivos cada una) antes de repartirla. Su criterio 1 («la sonda de la 057») no dice cuál de las dos sondas; eso es la pregunta que hay que hacer al usuario.

**[PREGUNTA]** ¿Dónde vive la sonda común: un proyecto de soporte de test compartido por Presentation y Simulation, o copias en cada uno? (La principal la pregunta; no lo decido.)

Mientras tanto, la duplicación que introduce la rama (dos sondas para lo mismo) queda registrada como deuda no solucionable ahora, con destino: criterio 1 de la 058. No cuenta en «Deuda solucionable pendiente».

## Otras comprobaciones
- TDD en el historial: `4ae458b5` (test) antes de `0b2bcfd2` (fix); `8375c5c4` (test) antes de `38f174bf` (fix); `b3d41d1a` cambia las dos pruebas observadas sin test nuevo: es un cambio de medida, no de comportamiento, y queda cubierto por la sonda y su prueba de sensibilidad.
- `tools/comprobar-premisas.ps1 -Rama sesion/r845-hidro-057`: sin hallazgos.
- `tools/comprobar-deuda.ps1 -Rama sesion/r845-hidro-057`: TD-520 (EXACTA, `Lista`) queda pagada por esta rama; TD-148, TD-279, TD-326 y TD-470 salen como CARPETA por la misma carpeta, no por archivo tocado por la rama.
- `tests/suite-de-regresion.md`: la tabla de cuarentena pierde StepClock; la sección «Observados» desaparece porque sus dos entradas se midieron con la sonda. Coherente con la ficha.
- Sin cambios en `src/` ni en `data/`: no hay soak que pasar.

## Para la principal (fuera de la rama)
- `TD-520` en `production/informes/deuda-tecnica.md`: pasar a pagada al integrar.
- `historia-058` en `main`: partirla por módulo (≤ 5 archivos) y dejar la [PREGUNTA] de la sonda antes de repartirla.
- `hallazgos-abiertos.md`: anotar la deuda de la sonda duplicada con destino 058 y el motivo (decisión del usuario).
- La ficha 057 dice «la revisión independiente sigue pendiente»: esta previa la cubre cuando se integre la rama, tras H1 y H2.
