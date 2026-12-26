# Historia 058: Las pruebas de «cero reservas» no miden una sola vez

> **Épica**: hidrologia · **Estado**: Lista (2026-12-26: 0 archivos de producción; contar los de test al repartir) · **Capa**: Base · **Tipo**: Lógica (test) · **Estimación**: M

## Contexto
La 057 demostró que `GC.GetAllocatedBytesForCurrentThread` se mueve unos KB cuando otros hilos reservan memoria, así que una sola medida puede dar un rojo falso. Unos 50 archivos de test usan ese contador (revisión previa de la 057).

## Criterios de aceptación
- [ ] Hay una sonda de medida común en los tests (la de la 057), que sigue fallando con una reserva puesta a propósito.
- [ ] Las pruebas de «cero reservas» con una sola medida usan la sonda; las que no puedan, lo justifican en un comentario.
- [ ] Las rápidas pasan.

Antes de repartir: son unos 49 archivos de test, así que se parte por módulo (≤ 5 archivos cada parte). `[PREGUNTA]`: la sonda común no tiene dónde vivir (hay `AllocationWindows` en Presentation y `AllocationProbe` en Simulation y los proyectos de test no comparten código); o proyecto de soporte nuevo o una copia en cada uno.

## Fuera de alcance
Cambiar código de producción.

## Definición de hecho
- [ ] Build sin warnings y tests en verde.
- [ ] /revisar-codigo aprobado.
