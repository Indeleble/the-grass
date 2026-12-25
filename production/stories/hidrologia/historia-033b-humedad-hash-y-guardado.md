# Historia 033b: Hash y guardado de la humedad y el acuífero

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 033a (5 archivos de producción contados contra `4366270e`, sesión r781)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-033b-humedad-hash-y-guardado
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
Parte de la [033](historia-033-cierre-del-dia-de-la-humedad-hash-y-guardado.md).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 17
**Pruebas**: `pruebas.md` (en borrador), CA-22a, CA-22d (suelo y acuífero) · **Requisitos**: TR-agua-007, 008, 017
**ADR**: ADR-0013 (aprobado), D10; ADR-0012 (aprobado); ADR-0002 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] El hash incluye agua del suelo y restos, lluvia pendiente y exceso de la tormenta, sumas de percolación en curso, V por tramo, descarga pendiente y su resto y factores por tramo (CA-22a). Un test por campo: cambiar solo ese campo cambia el hash.
- [ ] CA-22d: guardar a mitad de un día con percolación y descarga pendientes, cargar y seguir da el mismo hash que no parar.
- [ ] Guardar en el primer paso de una tormenta con lluvia pendiente, cargar y seguir da el mismo hash.
- [ ] Una partida sin suelo montado (solver de GPU) guarda y carga como antes.
- [ ] La sección del agua sube de versión (hoy 4): una de la versión anterior se rechaza con su mensaje.
- [ ] Sustituye la nota de la 033a: el soak de esta historia sí guarda y carga.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: suelo y acuífero añaden ≤ 30 ms a un hash o exportación a 4 km, 0 a los demás pasos]`. Se anota.

## Fuera de alcance
- Foto y capa dispersa (034b, 034d). GPU.

## Archivos
- src/Simulation/Water/SoilDayClose.cs
- src/Simulation/Water/SoilInputs.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Water/WaterProcesses.cs
- Test: tests/Simulation.Tests/Water/SoilSavingTests.cs (nuevo)

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 016, 033a. Desbloquea: 034b, 036, 039b.
- Conflictos: `WaterStateHashing.cs` y `WaterSaving.cs` con 034b y 034d.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
