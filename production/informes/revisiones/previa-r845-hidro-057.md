# Revisión previa: sesion/r845-hidro-057 (hidrología 057, solo test)

> 2026-12-26 · sesión r846-previa-r845 · solo lectura · repaso de `main...sesion/r845-hidro-057` (cabeza `f845a01c`) · sin `dotnet`, sin subagentes.
> Sustituye a la previa sobre `cb97d9da`.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Hallazgos anteriores
- **H1 (causa del ruido escrita como hecho): cerrado** en `f0182c96`. `AllocationWindows.cs` y la ficha dicen que la causa es inferida y no comprobada.
- **H2 (reserva de prueba que el JIT podría quitar): cerrado** en `f845a01c`. Los tres centinelas de `StepClockTests` escriben en el campo estático `_sink`. La ficha anota el fallo rehecho (`Actual: 14400`) y 16 de 16 en verde.

## ¿Sigue detectando una reserva real?
- **Reloj:** sí. Una reserva por fotograma aparece en todas las ventanas, y una única por partida también, porque cada ventana crea y calienta su reloj (`…_AReservationMadeOncePerGame_IsReported`).
- **Bomba de color:** sí, con una instancia nueva por ventana. No tiene reserva de prueba propia; comparte la sonda probada en `StepClockTests`.
- **`SourceSelectionTests`:** detecta reservas que se repiten por paso. Ya no detecta una reserva única de los primeros pasos, porque `AllocationProbe` calienta con 200 pasadas. El test trata del régimen estable, así que no es un hallazgo.
- Solo se pierde lo que aparece en alguna ventana o intento y no en todos.

## Los demás tests con una sola medida: otra historia (058)
Quedan 48 archivos de test con el contador, sin contar `AllocationProbe`, `StepClockTests` ni `TerrainUploadPumpColourTests` (`git grep -c` sobre la rama). No he revisado uno a uno cuáles miden una sola vez.

**Decisión: no se arreglan en esta rama.**
1. La rama no los introduce ni los toca.
2. El riesgo que la 057 demuestra es un rojo falso, no un verde falso: una sola medida es más estricta. No se pierde detección de reservas.
3. La 058 ya existe en `main`, con criterio para todos ellos y la `[PREGUNTA]` de dónde vive la sonda.

**Corrección a la previa anterior:** la decisión sobre la sonda común no impide migrarlos; cada proyecto de test ya tiene la suya. Lo que impide hacerlo aquí es el alcance. La regla «Antes de integrar, todo lo solucionable» dice que el tamaño no convierte algo en deuda: lo aplico como no computable porque no es un defecto de los archivos de esta rama. Si la principal lo lee de forma más estricta, la alternativa es que la rama espere a la 058; no lo recomiendo.

## Comprobaciones
- TDD en el historial: `4ae458b5` antes de `0b2bcfd2`; `8375c5c4` antes de `38f174bf`.
- `comprobar-premisas.ps1 -Rama`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: TD-520 (EXACTA) queda pagada. TD-148, TD-279, TD-326 y TD-470 salen como CARPETA; la rama solo cambia cómo mide `SourceSelectionTests`, así que sus disparadores no se cumplen.
- Sin cambios en `src/` ni en `data/`: no hay soak.
- La batería rápida de la ficha no consta repetida tras `f0182c96` y `f845a01c` (comentarios y el campo `_sink`; solo consta `StepClockTests`). La cubre la batería completa al integrar.

## Para la principal
- TD-520 en `deuda-tecnica.md`: pasar a pagada al integrar.
- 058: partirla por módulo (≤ 5 archivos) antes de repartirla; hoy figura `Lista` sin archivos contados. Preguntar al usuario dónde vive la sonda común.
- `hallazgos-abiertos.md`: la sonda duplicada (`AllocationWindows` y `AllocationProbe`) queda con destino en el criterio 1 de la 058.
