# Historia 012: Montones sueltos como sitios de una celda

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-012-montones-como-sitios
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 9 y Casos límite (montones)
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-09 (montón a 0), CA-18, CA-18b, CA-19, CA-20
**Requisitos**: TR-recur-001, TR-recur-002
**ADR**: ADR-0003 (D6, aprobado); ADR-0006 (aprobado)
**Resumen del ADR**: el montón es un sitio de recursos, con tabla propia y columnas `unmanaged`; como mucho uno por celda.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: columnas de montones solo `unmanaged`; id no reutilizado.
- Prohibido: *swap-remove*; umbral mínimo para formar montón.
- Límite: —

## Criterios de aceptación
- [ ] CA-18 y CA-18b: lo extraído sin almacenamiento nace como montón en su celda (dada y declarada libre por el emisor falso), no en un almacenamiento lejano; E no cambia.
- [ ] CA-19: dos recursos en la misma celda: un solo montón.
- [ ] CA-20: recoger y dejar en otra celda; si hay montón, se juntan; F4 cuadra.
- [ ] CA-09: un montón a 0 deja de existir; cualquier cantidad > 0 forma montón.
- [ ] Determinismo: ids de montón en orden de creación por comando.
- [ ] Rendimiento: miles de montones sin recorrer todos por consulta de celda.

## Notas de implementación
- La celda es un índice entregado por el emisor; elegir la celda libre es la historia 013.

## Fuera de alcance
- Agua (014), pudrición del residuo (vegetación), dibujo (Presentación, ADR-0018).

## Archivos
- src/Simulation/Resources/LoosePiles.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/LoosePileTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~LoosePileTests"`: Con error 9, Superado 0 (`NotImplementedException`, `resources.enter_loose` sin manejador, el montón sin celda se puede crear y la versión 1 se lee).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md; épica entidades
- Desbloquea: historias 009, 013, 014, 015

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
