# Historia 049: Dos traslados desde la misma celda no tumban el paso del agua

> **Épica**: hidrología · **Estado**: Lista (latente: hoy nada fuera del agua llama a `WaterRequests`; debe estar hecha antes de montar acequias o riego) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo M1 (medio) de `2026-12-19-hidrologia-revision-independiente.md` (r354): `WaterProcesses.cs:72-81` (`Close` concede devoluciones y descuenta del libro, `:89`) y `:324-333` (`new WaterStepInput`); `WaterStepInput.cs:57-60` rechaza dos traslados con la misma clave (origen, sistema, solicitante) aunque `WaterRequests.Transfers()` (`:239-242`) los deja separados si cambia el destino.
> **Especificación**: `agua/hidrologia` (aprobada), retiradas y traslados · **ADR**: ADR-0001

## Criterios de aceptación
- [ ] CA-H049-1: dos traslados en el mismo paso desde la misma celda a dos destinos, con el mismo solicitante, no lanzan `ArgumentException`: se fusionan sumando por (origen, sistema, solicitante) o se rechaza solo la petición culpable con un diagnóstico (opción recomendada: rechazar la segunda con diagnóstico, sin fusionar).
- [ ] CA-H049-2: un rechazo no toca los saldos del libro ni las devoluciones ya concedidas (test: el saldo es el mismo antes y después del paso con rechazo).
- [ ] CA-H049-3: el paso entero no falla por una petición mal formada.
`[PREGUNTA: aplicada la recomendada: rechazar la petición culpable con diagnóstico]`

## Archivos
Producción: ≤ 2 (`WaterRequests.cs`, `WaterProcesses.cs`); tests no cuentan. Recontar contra `main`.

## Dependencias
Depende de: 006, 024, 024a (hechas). Registro: `hallazgos-abiertos.md` (r354). Antes de acequias y riego.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
