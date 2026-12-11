# Historia 003: Catálogo de acciones y validación de la asignación

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-003-catalogo-de-acciones-y-validacion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15, 16, 17 y 20
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-29, CA-29b, CA-30, CA-30b, CA-31, CA-32, CA-34c
**Requisitos**: TR-camara-003
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: la lógica de entrada vive en `Presentation`, sin Godot, y recibe datos tipados.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: acciones, contextos y perfiles por ID de texto estable; mensajes de error en inglés que nombran la acción y la tecla.
- Prohibido: una API que cambie la asignación en ejecución (regla 17); referenciar Godot.
- Límite: validación solo al arrancar.

## Criterios de aceptación
- [ ] CA-29 y CA-29b: la validación acepta un catálogo en el que cada acción tiene asignación o botón y no hay dos del mismo nivel y perfil con la misma identidad (entrada, modificadores, gesto).
- [ ] CA-30 y CA-30b: una asignación de prueba en conflicto, una acción sin asignación ni botón o un contexto o tecla desconocidos fallan nombrando la acción y la tecla.
- [ ] CA-31: la misma tecla en contextos que nunca comparten perfil es válida.
- [ ] CA-34c: con tres tablas de distribución de prueba (QWERTY, AZERTY, QWERTZ) falla si una asignación por posición y otra por letra caen en la misma tecla física con los mismos modificadores.
- [ ] CA-32: no existe API pública que cambie la asignación (test de arquitectura).

## Notas de implementación
- Los datos llegan como registros planos; el archivo de `data/` y su lectura son la historia 006.
- Los avisos de mods (CA-30c, CA-30d) quedan fuera.

## Fuera de alcance
- Resolver una pulsación (historia 004), gestos (005), mods.

## Archivos
- src/Presentation/Input/ActionCatalogue.cs
- src/Presentation/Input/InputBinding.cs
- src/Presentation/Input/BindingValidator.cs
- tests/Presentation.Tests/Input/BindingValidatorTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Input/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~BindingValidatorTests"` — los tests de `Validate` y `ThrowIfInvalid` fallan con `System.NotImplementedException` (firmas vacías); `TheInputTypes_HaveNoPublicWayToChangeTheAssignment` (CA-32) pasa ya porque los tipos solo tienen `init`.
**Lo que no cuadraba**: la historia dice que la dependencia es `publicacion-a-la-vista/historia-011-ensamblado-presentation.md`; el ensamblado `Presentation` ya existe en el código. Los CA-30c y CA-30d (mods) quedan fuera, como dice la historia.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md
- Desbloquea: historias 004 y 006 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
