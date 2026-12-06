# Historia 032: Errores de carga en inglés (ADR-0026 M-1)

> **Épica**: registro-de-contenido (`production/epics/registro-de-contenido.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/migracion-ingles
> **Versión del manifiesto**: 2026-12-06
> **Última actualización**: 2026-12-06

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), parámetros que valida `WorldTimeBinding`
**Pruebas**: criterios de ADR-0026 («Criterios de validación», 4) y ADR-0007
**Requisitos**: TR-idioma-001, TR-datos-004
**ADR**: ADR-0026 — Identificadores técnicos en inglés (estado: aprobado); ADR-0007 (estado: aprobado)
**Resumen del ADR**: R8: los errores técnicos de carga de datos se escriben solo en inglés y con comillas simples `'…'`; ortografía británica (R11).
**Versión del ADR**: 2026-12-06
**Ensamblado**: Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: errores técnicos en inglés, sin pasar por el sistema de traducción.
- Prohibido: comillas tipográficas «…» en los mensajes.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-RC032-1: todos los textos de `ErrorMessages` están en inglés, con comillas simples y sin caracteres no ASCII. — test que recorre por reflexión las constantes y funciones de `ErrorMessages` con argumentos de prueba
- [ ] CA-RC032-2: las tres reglas de `WorldTimeBinding.StepRules` y el error de sintaxis de `JsoncReader` dan su texto en inglés. — `WorldTimeDataTests`, `JsoncReaderTests`
- [ ] CA-RC032-3: el mensaje de `QuantityConverter` sobre la marca de flujo usa comillas simples. — `QuantityConverterTests`
- [ ] CA-RC032-4: los mensajes siguen nombrando archivo, línea y clave. — `ContentLoaderMessagesTests`
- [ ] CA-RC032-5: las claves y marcas que citan los mensajes siguen siendo las vigentes (cambian en M-2 y M-3, no aquí).

## Notas de implementación
- Solo cambian textos; ningún comportamiento ni nombre de clave. La lista de equivalencias de los textos queda en la historia al cerrarla.
- Los textos dependientes de claves (`version_esquema`, `x-clase`…) se siguen formando con las constantes del código.

## Archivos
- src/Content/ErrorMessages.cs
- src/Content/WorldTimeBinding.cs
- src/Content/JsoncReader.cs
- src/Content/QuantityConverter.cs
- tests/Simulation.Tests/Datos/ y tests/Simulation.Tests/Time/WorldTimeDataTests.cs (aserciones de texto)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Decisiones propias
(se rellenan al implementar)

## Desviaciones
- Soak: no aplica si no cambia el comportamiento de `Simulation` (solo textos de `Content`).

## Dependencias
- Depende de: production/stories/registro-de-contenido/historia-029-marca-obligatoria-de-tasa-o-duracion.md
- Desbloquea: 033

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
