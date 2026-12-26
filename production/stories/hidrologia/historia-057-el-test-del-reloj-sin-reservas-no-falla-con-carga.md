# Historia 057: El test de reservas del reloj no falla con la máquina cargada

> **Épica**: hidrologia · **Estado**: Lista (2026-12-26: 0 archivos de producción, 1 de test) · **Capa**: Presentación · **Tipo**: Lógica (test) · **Estimación**: S

## Contexto
TD-520. `StepClockTests.Frame_RunningClock_AllocatesNothingOverSixHundredFrames` ha fallado con otra sesión compilando, en los casos `5` y `(2,5)`, y pasa aislado. Desde la 054 está en cuarentena (`tests/suite-de-regresion.md`) con la etiqueta `Slow`. La causa no se conoce; la hipótesis es una reserva del JIT o del arnés bajo carga.

## Criterios de aceptación
- [ ] Se reproduce el fallo (máquina cargada o repetición) y se anota qué reserva la memoria; si no se reproduce en un intento acotado, se anota así.
- [ ] El test mide solo las reservas del código del reloj (calentamiento suficiente u otra forma estable) y sigue fallando si el fotograma reserva memoria (se comprueba con una reserva puesta a propósito).
- [ ] Sale de la cuarentena y de la etiqueta `Slow`.

## Archivos
- tests/Presentation.Tests/Time/StepClockTests.cs
- tests/suite-de-regresion.md

## Fuera de alcance
Cambiar `StepClock` salvo que el fallo demuestre que reserva memoria.

## Definición de hecho
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] /revisar-codigo aprobado.
