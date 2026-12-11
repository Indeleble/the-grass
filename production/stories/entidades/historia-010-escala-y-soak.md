# Historia 010: Escala con carga sintética y soak

> **Épica**: entidades (`production/epics/entidades.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: main (sesión admin del 2026-12-11)
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), escala de colonos; criterios de ADR-0006
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20; criterios 4, 8 (parte sintética) y 10 de ADR-0006
**Requisitos**: TR-colonos-001, TR-determinismo-005
**ADR**: ADR-0006 — Almacenamiento de entidades (estado: aprobado), D7, D10
**Resumen del ADR**: escala de diseño 1.000 colonos y 10⁵ plantas; 10⁶ medida dentro de presupuesto con hilos.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation, tools
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: soak con semilla fija sin deriva de coste, hash ni memoria.
- Prohibido: presupuestos medidos en integración continua.
- Límite: cierre del día ≤ 50 ms con 10⁵ plantas; paso normal sin agua p99 ≤ 4 ms (1.000 colonos).

## Criterios de aceptación
- [ ] CA-E010-1: mismo hash con 1, 4 y 24 hilos en un cierre sintético con 10⁵ y 10⁶ filas, con altas y bajas.
- [ ] CA-E010-2: en SimCli, una carga sintética activada solo para el test durante muchos días no crece en memoria con altas y bajas repetidas ni deriva en coste.
- [ ] Rendimiento: informe con bytes por fila, alta, baja, compactación y recorrido de 1.000 colonos y 10⁵ / 10⁶ plantas sintéticas, medido en la máquina de referencia.

## Notas de implementación
- La carga sintética vive en tests y no es contenido del juego. La medida con la planta real es de la épica de vegetación (criterio 8).
- Si SimCli necesitara una opción para activarla, parar y consultar. (confirmado por el usuario, 2026-12-05: el soak sintético se hace con un test largo marcado, sin tocar SimCli)
- De la revisión de la 008: no se han medido los MB/s de la exportación (límite del manifiesto). Los ids se escriben uno a uno y cada referencia a contenido consulta un HashSet y un Dictionary; medirlo con 10⁶ plantas.

## Fuera de alcance
- Plantas reales.

## Archivos
- tests/Simulation.Tests/Entities/SyntheticWorld.cs
- tests/Simulation.Tests/Entities/ScaleDeterminismTests.cs
- tests/Simulation.Tests/Entities/ScaleSoakTests.cs
- production/informes/rendimiento/ (informe con fecha)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en verde, informe de medidas y /soak-test.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~Entities.Scale"` con `SyntheticWorld` solo en firmas: `Con error: 5, Superado: 0, Total: 5`, los cinco con `System.NotImplementedException`.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/entidades/historia-007-bloques-en-paralelo.md; historia-009-importacion-y-continuidad.md; production/stories/bucle-y-hash/historia-012-simcli.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
