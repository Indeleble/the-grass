# Historia 006: Ajuste del trazo libre de caminos

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/dev-geometria-006
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-07

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), trazo libre y «Pendiente de arquitectura»
**Pruebas**: criterios de ADR-0016 (validación 3); `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, matriz de uniones (quiebros de 90° y 45°)
**Requisitos**: TR-trazado-012
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D3
**Resumen del ADR**: muestras en `Mm2` → Douglas-Peucker con `tolerancia_trazo_libre_m` → biarcos con tangencia continua → radio mínimo; el comando lleva rectas y arcos, no las muestras.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: función pura; `GeoRound`.
- Prohibido: muestras sin ajustar en un comando.
- Límite: radio ≥ `radio_curva_min_m`.

## Criterios de aceptación
- [ ] CA-GEO006-1: GIVEN muestras sobre una recta con ruido menor que la tolerancia THEN una recta.
- [ ] CA-GEO006-2: GIVEN quiebros de 90° y de 45° THEN curva de radio mínimo en el quiebro, marcada «ajustada».
- [ ] CA-GEO006-3: toda salida pasa la comprobación de radio entera y tiene tangencia continua (≤ 1 mm).
- [ ] CA-GEO006-4: 0 o 1 muestra, o todas iguales, devuelven «sin trazo» (no excepción); muestras repetidas consecutivas se ignoran (confirmado por el usuario, 2026-12-05).
- [ ] Determinismo: vectores dorados del ajuste.
- [ ] Rendimiento: sin presupuesto propio; forma parte del fantasma (≤ 2 ms, se mide en la herramienta).

## Notas de implementación
- `tolerancia_trazo_libre_m` (provisional 0,5) llega como parámetro tipado; el archivo de `data/` es de la épica de la herramienta.
- Las uniones se buscan después del ajuste, no antes.
- Solo caminos: el trazo libre de acequias es de la historia 014 (ADR-0020; S-7d cumplido el 2026-12-03).

## Fuera de alcance
- Captura de muestras del cursor: Presentación.

## Archivos
- src/Simulation/Geometry/StrokeFitting.cs
- src/Simulation/Geometry/Simplification.cs
- src/Simulation/Geometry/Biarc.cs
- tests/Simulation.Tests/Geometry/StrokeFittingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter StrokeFittingTests`, con solo las firmas.
```
System.NotImplementedException : The method or operation is not implemented.
   at TheGrass.Simulation.Geometry.StrokeFitting.Fit(...)
Con error! - Con error: 22, Superado: 0, Total: 22 - TheGrass.Simulation.Tests.dll
```
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-004-modos-de-curva.md
- Desbloquea: herramienta de caminos (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
