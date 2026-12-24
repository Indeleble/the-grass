# Historia 003: El catálogo de plantas se rechaza si no puede vivir

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — aplazada: después del MVP (decisión del usuario, 2026-12-24: «Para MVP solo hierba»). Antes: lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/vegetacion-003-validacion-del-catalogo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Parámetros» (validación); reglas 8 y 27
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-30
**Requisitos**: —
**ADR**: [ADR-0007](../../../docs/40-decisiones/adr-0007-datos-y-convenciones.md) — registro de contenido (estado: aprobado)
**Resumen del ADR**: 0007: un esquema por tabla, validación al arrancar y estructuras tipadas.
**Versión del ADR**: 0007 = 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] CA-30: los datos propuestos pasan. Se rechaza, nombrando parámetro y especie, cada uno de estos cambios: `s_joven` ≥ `s_madurez`; `h_min_pct` ≥ `h_max_pct`; margen 0; fertilidad mínima = óptima; edad de colocación del chopo de 5 años (S < 0,9); `v_germinacion` < `v_estres`; un chopo con distancia máxima al agua de 14 m (> 15 × 0,85); un chopo con fertilidad 5–30 (0 en grava).
- [ ] Los tres casos restantes de CA-30 ya los cubre otro sitio y se comprueba que siguen en pie: cantidades a 0 (`StarterPlantRules`), sustrato de roca y valores fuera de rango (esquema).
- [ ] El validador declara las tablas que lee; con un catálogo de mod inválido el error lleva el archivo y la ruta del campo.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Sigue el patrón de `StarterPlantRules` (`ICrossValidator`).
- `dano_tala` de CA-30 queda fuera: la tala no está en el MVP.

## Fuera de alcance
- Colocar las plantas con la fertilidad (010).

## Archivos
- src/Content/VegetationRules.cs (nuevo)
- src/Content/BaseGameContent.cs
- Test: tests/Simulation.Tests/Content/VegetationRulesTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 001, 002.
- Desbloquea: 010.
- Conflictos: `BaseGameContent.cs` con 002 y r748.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
