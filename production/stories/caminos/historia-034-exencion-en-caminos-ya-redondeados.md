# Historia 034: La exención del nodo de curva vale también contra lo construido

> **Épica**: caminos (congelada: solo defectos con test) · **Estado**: Bloqueada (el código vive en la rama `sesion/r691-079b`, sin integrar y bloqueada por el diseño de las uniones) · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A10 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-533
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 1 · **ADR**: ADR-0016 (aprobado)
> **Cambia la simulación**: sí (validación).

## Defecto
En `Roads/CurveNodeContact.cs` (solo existe en `r691-079b`) la exención del contacto en el nodo de curva junto a un cruce es simétrica solo dentro del plano: con un camino ya construido y redondeado solo se exime el nodo nuevo, y un plano puede dar `overlap`. No se puede comprobar en `main`.

## Criterios de aceptación
- [ ] CA-H034-1: trazar un camino nuevo junto al nodo de curva redondeado de uno construido, en la configuración que la 079b acepta dentro de un plano, no da `overlap`. Fallo inicial a comprobar al desbloquear.

## Archivos (2)
`Roads/CurveNodeContact.cs`, `Roads/RoadPlanEvaluator.cs`.

## Dependencias
079b integrada. Recomendación: absorberla como criterio de la 079b y no abrir sesión aparte.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
