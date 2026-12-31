# Historia 025: Levantar un muro sobre una acequia: cuándo se puede

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR4
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: hoy un muro sobre una acequia se acepta sin mirar nada, y luego el agua no sabe qué hacer.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 3 y caso 25; terraformación, regla 11.
**Pruebas**: CA-66 (los rechazos); CA-97 de terraformación.
**Requisitos**: TR-ohid-001, TR-ohid-002.
**ADR**: ADR-0008 (nota del 2026-12-31), ADR-0020 (D5); aprobados.
**Ensamblados**: Simulation, Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `WorkOrderValidation.WhyNot` solo mira las celdas cuyo suelo cambia, y un muro no lo cambia.
- Los motivos de los encargos están en `ConfirmWorkOrder.cs` y llegan al número 12.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-66: un muro de una celda que cruza en recto una acequia se acepta.
- [ ] Si deja la acequia bajo dos celdas de muro seguidas, contando los muros ya hechos, o con un giro debajo, se rechaza **el muro** con su motivo.
- [ ] Si la acequia queda a la altura de la coronación o más alta, no hay límite.
- [ ] Cambiar la columna de una celda con acequia se sigue rechazando.
- [ ] El motivo tiene texto en los dos idiomas.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/World/Terraforming/WorkOrderValidation.cs`
- `src/Simulation/World/Terraforming/ConfirmWorkOrder.cs`
- `src/Presentation/Tools/TerrainRejectionTexts.cs`
- `data/locale/en/tools.po`
- `data/locale/es/tools.po`
Tests: `tests/Simulation.Tests/World/Terraforming/WallOverDitchTests.cs`.

## Fuera de alcance
- Que la acequia siga pasando: [026](historia-026-la-acequia-sigue-pasando-bajo-el-muro.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada sin muros sobre acequias.

## Dependencias
- **Depende de**: ninguna.
- **Desbloquea**: 026.
- **En serie con**: 004, 014 y 020 (archivos de idioma).

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
