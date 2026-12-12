# Historia 034: Publicación de la foto de H

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034-foto-de-humedad
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8)
**Requisitos**: TR-agua-005, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D8; ADR-0010 (aprobado), D5
**Resumen del ADR**: una vez al día, pedida en el paso p − R_h, llega la foto de H (`uint16` por celda, con su paso de origen); la leen por referencia suelo, vegetación y cultivos en el cierre y es el mismo objeto que se publica como capa Humedad. Los aportes posteriores van en una capa dispersa que es estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La foto se pide en p − R_h, tiene ese paso de origen y el cierre de p la usa; un doble de solver que la entrega tarde no cambia el hash (se espera).
- [ ] Ningún consumidor recibe una foto de otro paso ni el estado vivo del solver.
- [ ] La vista de riego es foto más aportes al suelo posteriores; la capa dispersa entra en el hash y en el guardado y se vacía al llegar la foto siguiente.
- [ ] La capa diaria publicada es el mismo objeto que leen los sistemas, sin copia.
- [ ] (r53) Las sumas de percolación por trozo llegan con la foto (ADR-0013 D2, D6) y el cierre de 033 las lee de ahí; el hash de un año de prueba no cambia respecto a leerlas del solver.
- [ ] (r53) La foto y su paso de origen entran en el hash y en el guardado (ADR-0013 D10); guardar entre la petición y el cierre, cargar y seguir da el mismo hash.

## Fuera de alcance
- La capa Humedad en pantalla. La lectura asíncrona de GPU (039).

## Archivos
- src/Simulation/Water/HumiditySnapshot.cs (nuevo)
- src/Simulation/Water/IWaterSolver.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Water/WaterStateHashing.cs (r53: lo pide el criterio de la capa dispersa)
- src/Simulation/Water/WaterSaving.cs (r53: ídem)
- tests/Simulation.Tests/Water/HumiditySnapshotTests.cs (nuevo)

> **(r53) Pasa de 6 archivos (7).** Antes de empezar, la principal la parte: propuesta en `production/informes/revisiones/historias-hidrologia-orquestador-2026-12-12.md` (034: foto, sumas y publicación; nueva: vista de riego con la capa dispersa, hash y guardado de foto y capa).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 024 (aportes al suelo, para la vista de riego), 033; publicacion-a-la-vista 004.
- Nota (r53): ADR-0013 propone `SoilMoisturePhoto`, `TryTakeMoisture` y `WaitMoisture`; los nombres definitivos se fijan aquí y la historia dice cuáles quedan.
- Desbloquea: 039; caminos 015 (deja de usar su doble).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
