# Historia 043: El cierre al cancelar solo cuenta la tierra que puede reservar

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo H2 (medio) de `2026-12-19-terraformacion-revision-independiente.md` (r353): `EarthReservations.cs:82-91` (`AvailableEarthCm3` suma la tierra libre de todos los acopios y lo comprometido) frente a `Reserve` (`:152-160`), que solo mira `SourcesNear` y salta los mojados (`StockpilePlacement.cs:59-60`); lo usa `CancelWorkOrderHandler.cs:110` y `ClosingBatters.cs:194`.
> **Especificación**: `mundo/terraformacion` (aprobada), regla 14 (acopios con agua) y cierre al cancelar · **ADR**: ADR-0001 (aprobado) · Práctica 5 de épica (tests de cruce: cancelar con agua)

## Criterios de aceptación
- [ ] CA-H043-1: `AvailableEarthCm3` usa los mismos candidatos y el mismo filtro de sitio que `Reserve` (acopios mojados fuera, comprometido de un sitio mojado fuera) y redondea a unidades como `Reserve`.
- [ ] CA-H043-2 (cruce cancelar con agua): un encargo empezado cuya única tierra está en un acopio mojado, al cancelarse, cierra con un escalón abierto por falta de tierra (`NoEarth`) en vez de planear un talud que no puede reservar; el encargo no se queda `Closing` hasta que el acopio se seque.
- [ ] CA-H043-3: con tierra en un acopio seco y otro mojado, se cuenta solo la del seco; test con acopio mojado de `AvailableEarthCm3` (no existía).

## Archivos
Producción: 1 (`src/Simulation/World/Terraforming/EarthReservations.cs`); tests no cuentan. Recontar contra `main`. (El redondeo por lote de H4 va en la limpieza 045, no aquí.)

## Dependencias
Depende de: 016a, 016b-1, 016c-2 (hechas). Registro: `hallazgos-abiertos.md` (r353).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
