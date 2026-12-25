# Historia 034b: La foto de H llega al cierre del día, con hash y guardado

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a 033b y 034c (5 archivos de producción contados contra `4366270e`, sesión r781; la capa publicada y la dispersa pasan a la 034d)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034b-publicacion-de-la-foto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [034](historia-034-foto-de-la-humedad.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8) · **Requisitos**: TR-agua-005, 017
**ADR**: ADR-0013 (aprobado), D2, D8, D10 · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La foto se pide en p − R_h (`moisture_lead_steps`), tiene ese paso de origen y el cierre de p la usa; un doble que la entrega tarde no cambia el hash (se espera).
- [ ] La partida da la última foto y su paso de origen a quien la pida, sin copiarla; antes de la primera dice que no hay. Nunca una de otro paso ni el estado vivo.
- [ ] El cierre (033c) toma las sumas de percolación de la foto; en un año de prueba la suma total es la misma que leyendo el solver (diferencia 0 contando la pendiente).
- [ ] Foto, paso de origen y petición en vuelo entran en hash y guardado; guardar entre la petición y el cierre, cargar y seguir da el mismo hash.
- [ ] Con un solver sin humedad no se pide foto y el hash es el de antes de esta historia.

## Notas de implementación
- `SoilInputs` (033d) da `moisture_lead_steps`, como ya da el calendario de subpasos.

## Fuera de alcance
- Capa publicada y aportes del día (034d). `ICellMoisture` de la partida (vegetación 021). Lectura asíncrona en GPU (039b).

## Archivos
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/SoilDayClose.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- Test: tests/Simulation.Tests/Water/HumidityPhotoDeliveryTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 033b, 034c. Desbloquea: 034d; vegetación 021; caminos 015 (deja su doble).
- Conflictos: `WaterProcesses.cs` con 046b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
