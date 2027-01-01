# Historia 003: Informe de cobertura junto a la batería completa

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (tdd-flujo, b1)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración (solo tests y herramientas)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: medida 4 del usuario (2027-01-01). No se sabe qué código queda sin probar: 184 de 989 archivos no aparecen por su nombre en ningún test.
**Qué hace**: Coverlet mide las líneas y ramas que recorren los tests. Sale como informe junto a la batería completa y **no bloquea nada**.
**Especificación**: N/A (calidad interna) · **ADR**: N/A · **Ensamblado**: proyectos de test · **APIs de Godot**: ninguna
**Dependencia aprobada** (usuario, 2027-01-01): `coverlet.collector`, solo en tests.

## Criterios de aceptación
- [ ] CA-H003-1: `dotnet test --collect:"XPlat Code Coverage"` deja un archivo Cobertura por proyecto de test (`Simulation.Tests` y `Presentation.Tests`).
- [ ] CA-H003-2: sin esa opción, los tests corren igual que hoy, sin medir ni tardar más.
- [ ] CA-H003-3: el paquete solo aparece en proyectos de `tests/`.
- [ ] CA-H003-4 (**la principal, en `tools/`**): `registrar-bateria.ps1` mide en las rápidas y escribe, junto al registro de la batería, el porcentaje por ensamblado y los 20 archivos con más líneas sin recorrer. No se guardan los XML en el repositorio.
- [ ] CA-H003-5: una cobertura baja, o que la medida falle, no cambia el PASS o FAIL de la batería; si falla, el registro lo dice.
- [ ] CA-H003-6: la ficha apunta cuánto alarga la batería rápida. Si es más de un 30 %, se mide una vez por semana y no en cada batería.

`[PREGUNTA: aplicada la recomendada]` Las lentas no se miden: corren en Release, donde la medida es menos fiable y más lenta. El informe lo dice, porque lo que solo prueban las lentas saldrá sin recorrer.

## Archivos
Contados sobre el código (2027-01-01), **0 de `src/`**:
- tests/Simulation.Tests/Simulation.Tests.csproj
- tests/Presentation.Tests/Presentation.Tests.csproj
- tools/registrar-bateria.ps1 (**solo la principal**)

## Fuera de alcance
Un mínimo de cobertura obligatorio; cobertura de `src/Game`; pruebas de mutación.

## Dependencias
Depende de: 001 solo por compartir `Simulation.Tests.csproj` (en serie). La parte de `tools/` la hace la principal al integrar.

## Evidencias
**Exigido**: salida del informe. Es configuración: no hay comportamiento que probar con un test.
**Fallo inicial**: N/A (configuración de tests)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Configuración: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
