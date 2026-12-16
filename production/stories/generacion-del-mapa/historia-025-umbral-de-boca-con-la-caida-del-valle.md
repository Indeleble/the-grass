# Historia 025: Umbral de boca de la rambla con la caída del valle (C3 y C5)

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r20-fix-generacion
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `especificacion.md` de generación (aprobado), reglas 2 y 4
**Pruebas**: `pruebas.md` de generación, CA-04b y CA-12d
**Requisitos**: TR-mapa-008
**ADR**: ADR-0009 D2 y D9 (aprobado)
**Diagnóstico**: `production/informes/revisiones/diagnostico-generacion-garantias-2026-12-12.md`
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinismo; sin números de diseño en el código.
- Prohibido: relajar un criterio para que pase.

## Criterios de aceptación
- [x] El umbral de la boca deja sitio a la caída real del eje del valle: con `pendiente_cauce_min` = 0,005 y la sinuosidad máxima, las orillas del cauce cumplen `pendiente_orilla_cruce_max_grados` en la boca.
- [x] Con los datos base la salida no cambia por esta historia.
- [x] La batería normal prueba las pendientes extremas con 4 semillas, entre ellas `valle-2` con 0,005 (C5).

## Archivos
- src/Simulation/MapGeneration/DryStreams.cs
- tests/Simulation.Tests/MapGeneration/LandformTests.cs, ValleySeeds.cs, ValleyGuaranteeTests.cs

## Fuera de alcance
- Canal profundo (026).

## Evidencias
**Tipo**: Lógica · **Exigido**: test antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~WadiMouth_Leaves|FullyQualifiedName~Guarantees_HoldAtTheExtremeGradients"`; 2 fallan, 2 pasan):
- `WadiMouth_LeavesRoomForTheFallOfTheValley(0,005)`: escalón de 0,179 m frente a un máximo de 0,175.
- `Guarantees_HoldAtTheExtremeGradients(0,005)`: `valle-4: CA-12d (1): steep bank at (3685, 2140)`.
- `valle-2` con 0,005, que señalaba el diagnóstico, ya pasa desde la 024.

**Verde final**: batería completa PASS del 2026-12-16 sobre `b12ea44a` (8893 + 1439 tests, `production/informes/baterias/2026-12-16-bateria.md`); módulo `MapGeneration` sobre `a01461c3`: 181/181 (Debug, sin los `HundredSeeds_*`, que son `Explicit`).

## Dependencias
- Depende de: historia 024 (misma subida de `GeneratorVersion`)
- Desbloquea: historias 015 y 019

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (aplazado sin SimCli, anotado).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Verde
Tests en verde; con `pendiente_cauce_min` 0,005 el barrido ya solo falla CA-12d en `valle-94`, que falla igual con las tres pendientes.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: DryStreams, LandformTests, ValleyGuaranteeTests

Fecha: 2026-12-16 · Veredicto: APPROVED · Archivos: DryStreams (`MouthSill`), LandformTests, ValleySeeds, ValleyGuaranteeTests · Pasada del módulo, sin hallazgos.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones aceptadas en bloque por el usuario el 2026-12-16; revision retroactiva APPROVED o APPROVED WITH SUGGESTIONS; CA-27 de la 019 resuelto por la 026 (verificado)
