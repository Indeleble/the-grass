# Historia 041b: Se quitan los datos de la humedad por cercanía

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada (aplazada) — espera a la 041
> **Capa**: Núcleo
> **Tipo**: Lógica (datos y código)
> **Estimación**: S
> **Rama**: historia/vegetacion-041b-retirar-los-datos-de-la-cercania
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), F1, bloque provisional
**Requisitos**: —
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) (aprobado)
**Ensamblado**: Simulation y Content · **APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] `provisional_moisture` no está en los datos, el esquema ni las estructuras, y un archivo de la versión nueva que la traiga se rechaza al arrancar.
- [ ] `vegetation.jsonc` pasa a la versión de esquema siguiente, con su migración registrada en `VegetationBinding`: un archivo de la versión anterior pierde `provisional_moisture` y carga, con un test. Se anota en el informe de la historia (`.claude/rules/data.md`).
- [ ] El mismo mundo da la misma hierba que antes de quitarla: solo cambia la huella del contenido.

## Notas de implementación
- La principal quita a la vez, con OK del usuario, el bloque provisional de F1 en la especificación.

## Fuera de alcance
- Cualquier cambio de comportamiento de la hierba.

## Archivos
- data/ecology/vegetation/vegetation.jsonc
- data/ecology/vegetation/vegetation.schema.json
- src/Simulation/Vegetation/VegetationParameters.cs
- src/Content/VegetationBinding.cs
- Test: tests/Simulation.Tests/Content/VegetationParametersTests.cs

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 041.
- Desbloquea: ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
