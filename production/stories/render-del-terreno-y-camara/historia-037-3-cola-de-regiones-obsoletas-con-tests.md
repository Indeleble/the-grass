# Historia 037-3: Cola de regiones obsoletas en Presentation, con sus tests

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: revisión independiente r341 (`production/informes/revisiones/2026-12-19-render-subida-revision-independiente.md`): 1 medio y 1 menor sobre la 037-2.
> **Especificación**: `mundo/render-del-terreno-y-camara` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [ ] CA-H037-3-1: la decisión de qué región refresca antes sus mipmaps (la que más lleva esperando), hoy en `Terrain3DView.cs:163-204`, pasa a una pieza de `Presentation` sin Godot, `StaleRegionQueue`, que el nodo solo consulta.
- [ ] CA-H037-3-2 (era CA-H037-2-3): test con 3 regiones que se ensucian por turnos: ninguna espera sin límite, y el vaciado de 4096 trozos termina en ≤ 147 fotogramas.
- [ ] CA-H037-3-3 (era CA-H037-2-4): una región se refresca después de su última escritura de color, nunca antes.
- [ ] CA-H037-3-4: `RefreshColourMipmaps` falla (aserción o excepción de depuración) si quedan escrituras sin subir (`_pending`) al bajar `edited`.
- [ ] CA-H037-3-5: el comportamiento visible no cambia; sin reservas nuevas por fotograma.

## Archivos
Producción: 2 (contados por el revisor r341; recontar contra `main` antes de empezar).
- src/Presentation/Terrain/StaleRegionQueue.cs (nuevo, en carpeta existente; `[PREGUNTA: aplicada la recomendada: archivo nuevo en Presentation/Terrain, sin carpeta nueva; el usuario lo confirma al integrar]`)
- src/Game/Terrain/Terrain3DView.cs (consulta la cola y añade la comprobación)
- Tests (no cuentan): tests/Presentation.Tests/Terrain/StaleRegionQueue*

## Evidencias
**Exigido**: TDD; «Fallo inicial» con aserción (firmas primero). Remedir en reposo la sonda sigue pendiente aparte.

## Dependencias
- Depende de: 037-2 (Implementada, integrada). Específico de shaders: no.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (sin cambio visible esperado)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
