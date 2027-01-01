# Historia 055b: los comentarios dicen lo que hace Intro con el diálogo abierto

> **Épica**: herramientas-de-trazado · **Estado**: Hecha (2026-12-26) · **Capa**: Presentación (Game) · **Tipo**: Datos (solo comentarios, sin cambio de comportamiento) · **Estimación**: S
> **Origen**: hallazgo abierto del revisor sobre la [historia 055](historia-055-enter-con-un-boton-enfocado.md): dos comentarios aún decían que Intro no hace nada con el diálogo abierto.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0017 (aprobado)

## Criterios de aceptación
- [x] (lectura del código) CA-H055b-1: los comentarios de `DialogGuard` en `RoadToolNode.cs` y `TerrainToolNode.cs` dicen que, con el diálogo abierto, Intro lo acepta y no confirma el plano de debajo, como hace `DialogInputGuard.Confirm`.

## Archivos
Producción: 2, solo comentarios:
- `src/Game/Tools/RoadToolNode.cs`
- `src/Game/Tools/TerrainToolNode.cs`

## Dependencias
Historia 055 (misma rama).

## Evidencias
Sin test: no cambia el comportamiento.

**Verde final**: `dotnet build src/Game -m:1` sobre `d7cae5b8`: 0 advertencias, 0 errores.

## Revisión de código
Autorrevisión de la sesión r794 sobre `d7cae5b8`: el diff son las dos líneas de comentario y coinciden con `DialogInputGuard.Confirm`. Sin defectos. Queda el repaso del revisor independiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Build del proyecto Game sin avisos; sin test, solo comentarios)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobadas por el usuario el 2026-12-26; bateria completa 2026-12-26-bateria-b (PASS).
