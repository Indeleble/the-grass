# Historia 012: Versión más nueva, anterior no admitida o archivo dañado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-guardado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (estado: aprobado), reglas 23 y 25
**Pruebas**: `docs/10-sistemas/partida/guardado/pruebas.md`, CA-35; criterios de ADR-0012 (validación 11)
**Requisitos**: TR-guardado-010
**ADR**: ADR-0012 — Guardado y carga (estado: aprobado), D3, D10; marco fijo: decisión del usuario del 2026-12-03 (nota de ADR-0012 en curso; `docs/30-investigacion/analisis-huecos-guardado-partida.md`, TR-guardado-010)
**Resumen del ADR**: el marco marca del archivo · `version_formato` · longitud de la cabecera · cabecera · xxHash64 es igual en todas las versiones, así que cualquier versión del juego verifica la cabecera de cualquier otra antes de interpretarla. En el MVP solo se compara el número: igual se lee, mayor es «más nueva», menor es «anterior no admitida».
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el formato puede cambiar sin compatibilidad hasta el vertical slice.
- Prohibido: reescribir el archivo al cargar.
- Límite: —

## Criterios de aceptación
- [x] CA-35 (parte de formato): GIVEN un archivo de versión anterior no admitida o más nueva THEN el rechazo es distinto del de «dañado» y la partida en curso no cambia. — `AnotherVersionWithAnIntactFrame_IsNotCalledDamaged`, `ADamagedSection_IsDamaged` (leer no recibe ningún mundo)
- [x] CA-GUA012-1: una `StateVersion` de sección distinta de la del sistema se rechaza con la sección. — `ASectionOfAnotherStateVersion_IsRejectedByNameAndNothingIsImported`
- [x] CA-GUA012-2: GIVEN un marco con xxHash64 correcto y `version_formato` menor o mayor THEN «anterior no admitida» o «más nueva», sin interpretar la cabecera; GIVEN el xxHash64 incorrecto, sea cual sea el número, THEN «dañado». — `AnotherVersionWithAnIntactFrame_IsNotCalledDamaged`, `AWrongHash_IsDamagedWhateverTheNumber`
- [x] Determinismo: sin impacto.
- [x] Rendimiento: sin impacto.

## Notas de implementación
- Los lectores de versiones anteriores y el guardado de muestra por versión publicada empiezan en el vertical slice.

## Fuera de alcance
- Archivo borrado desde fuera: Presentación.

## Archivos
- src/Simulation/Saving/FormatVersionCheck.cs
- src/Simulation/Saving/LoadResult.cs
- src/Simulation/Saving/StateSectionSet.cs
- tests/Simulation.Tests/Guardado/FormatVersionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Guardado/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): test en `3faca3af`, con `FormatVersionCheck.Read` y `ThrowIfStateVersionsDiffer` como firmas con `throw new NotImplementedException()`. La sesión anterior se cortó sin anotar la salida del fallo.
**Verde final** (lo rellena /dev-story): 2026-12-11, 185/185 con el filtro `Guardado`; `dotnet format --verify-no-changes` en verde. La batería completa se pasa al final de la sesión.

## Revisión de código
Fecha: 2026-12-11 (autorrevisión) · Veredicto: APPROVED · Archivos: `FormatVersionCheck.cs`, `LoadResult.cs`, `StateSectionSet.cs`, `FormatVersionTests.cs`
Sin sugerencias. Soak aplazado (no existe SimCli).

## Dependencias
- Depende de: production/stories/guardado-y-carga/historia-006-cabecera.md
- Desbloquea: mensajes de carga (Presentación)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 3 de 3, más determinismo y rendimiento · **Desviaciones**: soak aplazado (no existe SimCli); la salida del fallo inicial no se anotó (se ha comprobado que el commit del test, `3faca3af`, trae las dos firmas con `NotImplementedException`) · **Evidencias**: `FormatVersionTests`; test `3faca3af` antes que feat `04c50b5a`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (pasada tras integrar la ronda 2: 6096 de Simulation y 697 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó, APPROVED · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: ninguna nueva; TD-373 pasa a la historia 005

## Decisiones fuera del diseño
- ninguna
