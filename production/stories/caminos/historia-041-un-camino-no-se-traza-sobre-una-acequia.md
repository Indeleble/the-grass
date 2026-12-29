# Historia 041: Un camino no se traza sobre una acequia ya construida

> **Épica**: caminos (`production/epics/caminos.md`) · **MVP**: sí
> **Estado**: Lista (tras obras-hidraulicas 006; antes de obras-hidraulicas 016)
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 y CA-07 · **ADR**: ADR-0020 (aprobado)
> **Origen**: `production/informes/revisiones/previa-r1112-acequia-trazar.md`, «Lo que queda apuntado»: nada en `src/Simulation/Roads` mira los canales.

## Criterios de aceptación
- [ ] Confirmar un camino de tierra cuya huella pisa una celda con canal en alguna cara se rechaza entero, con su id de rechazo y sin cambiar nada. Test antes.
- [ ] Una pasarela sí puede cruzar una acequia; test.
- [ ] El plano del camino da el mismo motivo que el manejador.
- [ ] Sin acequias, el hash no cambia.

## Archivos
Por contar contra el código al empezar (práctica 1); si pasan de 5, se parte.

## Dependencias
obras-hidraulicas 006.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
