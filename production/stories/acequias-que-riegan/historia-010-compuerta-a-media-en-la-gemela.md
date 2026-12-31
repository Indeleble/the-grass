# Historia 010: Compuerta a media: el agua pasa por debajo (gemela)

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR1
> **Estado**: Bloqueada (009)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: a media, la compuerta frena el agua como un orificio y sube el nivel aguas arriba.
**Especificación**: `agua/obras-hidraulicas` (aprobada), F2.
**Pruebas**: CA-47.
**Requisitos**: TR-ohid-003.
**ADR**: ADR-0020 (D6 y nota de S-7e: forma GR); aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ChannelFlux.Move` trata cualquier apertura mayor que 0 como abierta.
- La banda de CA-47 se midió **antes** de contar el roce de las paredes (036 de obras). Con el roce, el caudal que llega puede ser algo menor.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-47: depósito a 0,22 m sobre la solera, acequia de 0,5 m con zanja de 0,3 m, pendiente 0,001, pérdida 2,7 y media 0,5: en régimen, entre 0,0285 y 0,0314 m³/s y balance 0. **Si el roce de las paredes lo saca de la banda, se para y se avisa; la banda no se retoca.**
- [ ] Con la hoja por encima del agua, el caudal es el del canal abierto, unidad a unidad.
- [ ] Salida libre: con el agua de aguas abajo por debajo de la hoja, solo cuenta la carga de aguas arriba.
- [ ] Funciona en los dos sentidos: aguas arriba es el lado con el agua más alta en ese momento.
- [ ] Una compuerta de borde a media deja salir menos que abierta, con balance exacto.
- [ ] Mismo hash con 1 y 16 hilos; Courant ≤ 1 al pasar de cerrada a abierta con 0,3 m de agua retenida.

## Archivos
Producción: 3 (≤ 5).
- `src/Simulation/Water/ChannelFlux.cs`
- `src/Simulation/Water/SurfaceFlux.cs`
- `src/Simulation/Water/CpuWaterSolver.cs`
Tests: `tests/Simulation.Tests/Water/GateFluxTests.cs` (`Slow` si pasa de 10 s).

## Fuera de alcance
- La GPU: [011](historia-011-compuerta-a-media-en-la-gpu.md). La media en un conducto no existe: [023](historia-023-compuerta-en-un-conducto.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada en la partida: ninguna orden puede pedir la media todavía.

## Dependencias
- **Depende de**: 009.
- **Desbloquea**: 011.
- **En serie con**: 033 de obras (`CpuWaterSolver.cs`); `r1238-031-032` (reclama `src/Simulation/Water/*` y `src/Simulation/HydraulicWorks/*`): se reparte cuando esté integrada.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
