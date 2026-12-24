# Historia 026: Dónde puede crecer algo

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/vegetacion-026-celda-libre
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Condición previa**: permiso del usuario para `src/Simulation/Vegetation/` y `tests/Simulation.Tests/Vegetation/` (carpetas nuevas; P-V en la épica).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Regla 18
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-05 (roca), CA-46
**Requisitos**: —
**ADR**: [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno (estado: aprobado)
**Resumen del ADR**: 0008: las capas por celda las posee su sistema, con el trozo de 16 × 16; cada capa densa nueva actualiza la tabla de D9 (tope 128 MB a 4 km).
**Versión del ADR**: 0008 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Una celda no es libre si es de roca, muro, pared, edificio, camino construido, acopio, obra en curso o tiene un montón suelto (CA-46). Al quitar el montón, vuelve a serlo.
- [ ] Con agua visible no es libre.
- [ ] Una celda excavada hasta un fondo sin suelo sí es libre (CA-47).
- [ ] La respuesta sale de los dueños de cada dato: la vegetación no guarda copia.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Antes de empezar se comprueba qué lectores de `ITerrainReader`, caminos, montones y obras existen; lo que no exista entra como argumento con su neutro. Si hace falta tocar más de 5 archivos, se parte.
- El cultivo en curso (CA-64) llega con los cultivos. La excepción de las especies que germinan en agua (junco) llega con las plantas (037, después del MVP).

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Vegetation/FreeCells.cs (nuevo)
- Test: tests/Simulation.Tests/Vegetation/FreeCellsTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: Ninguna.
- Desbloquea: 028; después del MVP, 037.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
