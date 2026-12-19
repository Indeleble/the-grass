# Historia 035: Limpieza de la generación: punto de inicio y paso de las polilíneas

> **Épica**: generacion-del-mapa · **Estado**: Lista (no depende de las formas naturales 030-033) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: menores m1 y m2 de `2026-12-19-generacion-revision-independiente.md` (r358), agrupados por su recomendación.
> **Especificación**: `mundo/generacion-del-mapa` (aprobada), CA-09a y F3 · **ADR**: ADR-0009

## Criterios de aceptación
- [ ] CA-H035-1 (m1): `StartPoint.cs:80`: si ninguna celda de la ventana de ±10 cabe, la búsqueda amplía la ventana hasta encontrar celda en vez de devolver sin aviso la celda ancla; test con datos al límite de V2 (antes, con la aserción que falla).
- [ ] CA-H035-2 (m2): el paso de muestreo de las polilíneas (`ValleyAxis.cs:14`, `RiverChannel.cs:15`, `AbandonedMeanders.cs:26`, hoy 2 m a mano) y `CubicCentimetresPerUnit = 400` (`Outcrops.cs:25`) se derivan de `GridResolve.CellSizeMm`; test de que cambiar la celda los mueve a la vez.
- [ ] CA-H035-3: con los datos base la salida no cambia (hash de referencia de `valle-1` y `valle-2` igual, sin subir `GeneratorVersion`); si cambia la salida, se sube y se anota.

## Archivos
Producción: ≤ 5 (`StartPoint.cs`, `ValleyAxis.cs`, `RiverChannel.cs`, `AbandonedMeanders.cs` y `Outcrops.cs` si cabe); tests no cuentan. Recontar contra `main`.

## Fuera de alcance (ver el informe r358)
m3 descartado (tolerancias de la rejilla; nombrarlas en ADR-0009 D14 la próxima vez que se toque); m4 y m5 a `deuda-tecnica.md` con disparador; m9 con D19 (8 km); m10 descartado con motivo.

## Dependencias
Depende de: 009, 010, 024, 025 (hechas). Registro: `hallazgos-abiertos.md` (r358). Después de la 034.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación; refactors aparte.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
