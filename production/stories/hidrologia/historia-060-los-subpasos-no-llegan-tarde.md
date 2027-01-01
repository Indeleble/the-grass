# Historia 060: Medir si los subpasos del agua llegan tarde en partida

> **Épica**: hidrologia (`production/epics/hidrologia.md`) · **MVP**: sí
> **Estado**: Lista
> **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: previa r1087 (H2), anterior a la 059.
> **Especificación**: `docs/20-arquitectura/agua-nucleo.md` §4 (aprobado) · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [ ] En una partida con el resumen de 8 pasos (R = 8), un test mide la oscilación del calado entre subpasos en dos casos: tormenta sobre suelo seco y muro levantado en el río.
- [ ] El mismo test anota la energía de los depósitos hondos (pasa de 1 en tres de cuatro casos; DA-0,3m va de 0,997 a 1,025 con la 059).
- [ ] El informe dice si la oscilación se ve en juego. Si hace falta, propone sumar al calado la lluvia y las obras del propio paso; **cambiar §4 lo decide el usuario**.

## Archivos (0 de producción)
Solo tests en `tests/Simulation.Tests/Water`.

## Dependencias
059 integrada.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde.
