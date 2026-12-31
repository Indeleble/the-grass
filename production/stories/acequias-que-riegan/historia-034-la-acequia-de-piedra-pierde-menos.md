# Historia 034: La acequia de piedra pierde menos agua

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR7
> **Estado**: Bloqueada (033 y la 033 de obras)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: aplica el factor del tipo a la infiltración.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 1; hidrología, F2.
**Pruebas**: CA-67.
**Requisitos**: TR-agua-017.
**ADR**: ADR-0020 (nota del 2026-12-31); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La infiltración por superficie mojada la escribe la 033 de obras, sin empezar: ella deja el sitio donde entra el factor.
- El agua no conoce el tipo de acequia: solo recibe caras.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-67: 0,5 × 0,3 con 0,15 m de agua sobre limo (50 mm/día): en un día, 0,08 m³ por celda la de tierra y 0,016 la de piedra.
- [ ] Rebosando, el agua sobre el terreno infiltra igual en las dos: 0,2 m³ por celda.
- [ ] Una celda donde se unen una de tierra y otra de piedra reparte según la pared de cada una.
- [ ] Con factor 1, el mismo resultado que antes.

## Archivos
Producción: 5 (≤ 5).
- `src/Simulation/Water/ChannelQuantisation.cs`
- `src/Simulation/Water/WaterProcesses.cs`
- `src/Simulation/Water/DitchCells.cs`
- `src/Simulation/Water/DitchLevel.cs`
- `src/Simulation/Water/Infiltration.cs`
Tests: `tests/Simulation.Tests/Water/DitchInfiltrationByTypeTests.cs`.

## Fuera de alcance
- La infiltración en la GPU: historia 039a de hidrología.

## Preguntas abiertas
- El recuento se repite cuando la 033 de obras esté integrada.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada mientras el suelo no esté montado (hidrología 033a).

## Dependencias
- **Depende de**: 033 y la 033 de obras.
- **Desbloquea**: —.
- **En serie con**: `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
