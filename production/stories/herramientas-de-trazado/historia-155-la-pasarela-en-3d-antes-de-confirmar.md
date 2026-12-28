# Historia 155: La pasarela se ve en 3D antes de confirmar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Bloqueada (espera a la 111)
> **Capa**: Presentación · **Tipo**: Visual · **Estimación**: S-M
> **Origen**: pregunta 4 de la pasarela; el usuario elige A (en 3D) el 2026-12-28.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada); `logistica/caminos` regla 9 · **ADR**: ADR-0016, ADR-0017 (aprobados)

## Criterios de aceptación
- [ ] Mientras se traza y antes de confirmar, cada trazo de pasarela del plano se ve como malla semitransparente con su tablero y sus pilares, a las alturas elegidas. Reusa `FootbridgeMesh` sobre la vista previa. Test antes.
- [ ] La malla sigue al cursor y desaparece al cancelar o al confirmar.
- [ ] Un trazo no construible se ve con el color de rechazo del resto del plano.
- [ ] Sin franja pintada en el suelo para las pasarelas del plano.
- [ ] Captura (la revisa el usuario), con semilla anotada.

## Archivos (hasta 4)
Se cuentan contra el código al desbloquearla.

## Dependencias
111; caminos 037 y 038.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
