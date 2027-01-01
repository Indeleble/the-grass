# Historia 039: Partir un arco conserva el arco

> **Épica**: caminos (`production/epics/caminos.md`) · **MVP**: no (hoy nada visible depende de ello)
> **Estado**: Lista
> **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: TD-495, disparador cumplido (previa r903-143: M1, M2, M4 y la curva en S).
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada) · **ADR**: ADR-0029 D3 (aprobado)

## Criterios de aceptación
- [ ] Partir un tramo en arco por un punto del arco guarda en las dos partes una primitiva de arco del mismo círculo (radio con 1 mm de margen), no sus cuerdas.
- [ ] Construir solo una parte de un arco dibujado guarda también un arco.
- [ ] El eje muestreado de las partes pasa por el punto de corte y no se aparta más de 1 mm del original.
- [ ] Guardar, cargar y continuar da el mismo hash, también con dos ejecuciones con la misma semilla.

## Archivos (hasta 3)
`src/Simulation/Roads/BuildRoadHandler.cs` (`StrokeOf`, `Chords`, `DraftsOf`) y, si no cabe en él, un archivo nuevo con el corte de un arco en `src/Simulation/Roads`.

## Dependencias
Ninguna. Cambia el hash solo en partidas que parten arcos.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
