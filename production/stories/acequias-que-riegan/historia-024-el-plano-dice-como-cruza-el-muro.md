# Historia 024: El plano dice cómo cruza el muro

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR3
> **Estado**: Bloqueada (022)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: antes de confirmar, el jugador ve si la acequia pasará por debajo o abrirá el muro.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13; extensión, reglas 28 y 32.
**Pruebas**: CE-27.
**Requisitos**: TR-agua-019, TR-ohid-001.
**ADR**: ADR-0016; aprobados.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchTracePreview` no dice nada de los muros.
- El terreno talla la acequia en la superficie: en un conducto la talla no debe verse sobre el muro.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CE-27: en una presa, el tramo dice «conducto bajo el muro»; en un bancal, «el muro se abre»; en un muro de dos celdas, el motivo de rechazo.
- [ ] Los datos salen del mismo cálculo que usa el manejador.
- [ ] Son datos, no avisos: no cuentan como problema ni impiden confirmar.
- [ ] Los textos están en los dos idiomas.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/Preview/DitchPlanEvaluator.cs`
- `src/Presentation/Tools/DitchPreview.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Presentation.Tests/Tools/DitchPreviewTests.cs` y `tests/Simulation.Tests/Preview/`.

## Fuera de alcance
- **Dibujar** el hueco del bancal y las bocas del conducto: [038](historia-038-el-cruce-del-muro-se-ve.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada: no cambia el estado ni la composición de la partida.

## Dependencias
- **Depende de**: 022.
- **Desbloquea**: 038.
- **En serie con**: 015g a 015i y 015e de obras (evaluador).

## Evidencias
- **Tipo**: UI · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
