# Historia 008: `IModRandom` y su adaptador

> **Épica**: azar-determinista (`production/epics/azar-determinista.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/azar-determinista-008-azar-de-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»; `docs/10-sistemas/partida/opciones-y-mods/especificacion.md` (estado: aprobado), mods de código
**Pruebas**: criterios de ADR-0005 y de ADR-0021 («Determinismo y mods»)
**Requisitos**: TR-mods-006 (parte de azar)
**ADR**: ADR-0021 — ModApi, carga y aislamiento de mods (estado: aprobado), D1, D7, D12; ADR-0005 (estado: aprobado)
**Resumen del ADR**: `ModApi` define `IModRandom` y `Simulation` la implementa sobre `KeyedRandom`; el anfitrión pone el prefijo `mod:<id>/` y el mod nunca ve la semilla.
**Versión del ADR**: ADR-0021 2026-12-03; ADR-0005 2026-11-30
**Ensamblado**: ModApi, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: azar de mod solo por `IModRandom`, con el prefijo puesto por el juego.
- Prohibido: exponer la semilla; referenciar `Simulation` o Godot desde `ModApi`.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-AZ008-1: GIVEN un propósito registrado por el anfitrión para el mod `a` con nombre `n` THEN `Bits`, `Below` y `Chance` dan lo mismo que `KeyedRandom` con el propósito `mod:a/n` y la misma clave e índice.
- [ ] CA-AZ008-2: GIVEN dos mods que registran el mismo nombre THEN sus propósitos y tiradas son distintos; un nombre que intente salirse de su prefijo (con `/` o `:`) o vacío se rechaza. `[decisión del usuario, 2026-12-03: confirmada la recomendada: rechazar «/» y «:» en el nombre]`
- [ ] CA-AZ008-3: GIVEN el mismo nombre registrado dos veces por un mod THEN falla nombrando el mod y el propósito.
- [ ] CA-AZ008-4: GIVEN la superficie de `ModApi` THEN no hay ningún miembro que devuelva la semilla ni `KeyedRandom`, y un `ModRollPurpose` no registrado por ese mod lanza excepción.
- [ ] Determinismo: dos ejecuciones con la misma semilla dan las mismas tiradas, con cualquier orden de registro.
- [ ] Rendimiento: sin impacto esperado — una indirección por tirada.

## Notas de implementación
- La firma sigue el esbozo de ADR-0021 «Interfaces» (`IModRandom`, `ModRollPurpose`); los nombres definitivos quedan en la lista dorada.
- `RegisterRollPurpose` se expone al mod por `IModSetup` (bucle-y-hash 023); aquí el adaptador lo ofrece al anfitrión.
- La validez solo durante una llamada y la cuenta de operaciones son del anfitrión (bucle-y-hash 023 y 025).

## Fuera de alcance
- Gancho de guardado del mod (guardado-y-carga 016, vertical slice). Cargador de mods (vertical slice).

## Archivos
- src/ModApi/IModRandom.cs
- src/Simulation/Mods/ModRandom.cs
- tests/Simulation.Tests/Randomness/ModRandomTests.cs
- tests/Simulation.Tests/Arquitectura/modapi-superficie.txt

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/azar-determinista/historia-005-registro-de-propositos.md; historia-003-below-y-chance.md; production/stories/numeros-exactos/historia-011-tipos-numericos-en-modapi.md
- Va antes: production/stories/numeros-exactos/historia-017-version-de-modapi-vigilada.md (TD-065, triaje 2026-12-04)
- Condición previa: permiso del usuario para la carpeta nueva `src/Simulation/Mods/`.
- Desbloquea: production/stories/bucle-y-hash/historia-023-suscriptores-de-mod.md

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
