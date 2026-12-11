# Historia 004: Resolutor de acciones por niveles

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-004-resolutor-de-acciones
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), reglas 15 y 20
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-27b, CA-28, CA-28d, CA-34
**Requisitos**: TR-camara-002, TR-camara-007
**ADR**: ADR-0011 (estado: aprobado)
**Resumen del ADR**: `Game` solo traduce eventos del motor; qué hace una tecla lo decide `Presentation`.
**Versión del ADR**: ADR-0011 (ver cabecera del ADR)
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la búsqueda va del nivel 5 al 1; una condición no cumplida deja pasar hacia abajo.
- Prohibido: referenciar Godot.
- Límite: sin asignaciones por pulsación.

## Criterios de aceptación
- [ ] CA-27b: con una acción de nivel 4 y otra de nivel 1 en la misma tecla actúa la de nivel 4; si su condición no se cumple, la de nivel 1.
- [ ] CA-28: con un contexto exclusivo de campo de texto activo, ninguna acción de otros niveles actúa.
- [ ] CA-28d: las teclas de movimiento ignoran Ctrl y Mayús, salvo si el perfil tiene una acción con esa tecla física y esos modificadores.
- [ ] CA-34: las teclas de movimiento van por posición física y las demás letras por letra (casos AZERTY de CA-34).

## Notas de implementación
- La entrada llega con código físico, letra y modificadores; `Alt` no es modificador (regla 15).
- Las condiciones son consultas inyectadas, sin conocer al sistema que las da.

## Fuera de alcance
- Gestos de ratón (historia 005); el adaptador de Godot (018); la cadena de «volver» de las herramientas.

## Archivos
- src/Presentation/Input/ActionResolver.cs
- src/Presentation/Input/KeyPress.cs
- tests/Presentation.Tests/Input/ActionResolverTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Input/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ActionResolverTests"` — todos los tests de `TryResolve` fallan con `System.NotImplementedException` (firma vacía).
**Lo que no cuadraba**: la historia no fija cómo se sabe qué teclas son «de movimiento» ni cuál es el nivel exclusivo: se inyecta el conjunto de teclas físicas de movimiento al construir y se añade `InputContext.ExclusiveLevel` (= 6, junto a los niveles 1 a 5 de la regla 15). La fila CA-34 de `pruebas.md` pide además que, con Ctrl, la tecla de letra Z (física W) deshaga y que, si no hay nada que deshacer, la cámara no se mueva.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-003-catalogo-de-acciones-y-validacion.md
- Desbloquea: historias 006 y 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
