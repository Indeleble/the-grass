# Historia 039: Coste con el valle verde y revisión final

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 038 y a hidrología 039c
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/vegetacion-039-coste-y-revision-final
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Pendiente de arquitectura»; «Requisitos visuales»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-41
**Requisitos**: TR-veg-003, TR-veg-007
**ADR**: [ADR-0002](../../../docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md) — bucle, fases, orden y hash (estado: aprobado); [ADR-0006](../../../docs/40-decisiones/adr-0006-entidades.md) — entidades (estado: aprobado); [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado); [ADR-0018](../../../docs/40-decisiones/adr-0018-render-de-instancias.md) — render de instancias (estado: aprobado)
**Resumen del ADR**: 0002: la vegetación corre en la fase 3 del paso que cierra el día, tras hidrología, con particiones fijas; el cierre entero cabe en 50 ms con 10⁵ plantas; 0006: las plantas van en una tabla propia por columnas, en orden de id y sin índice id → fila; vegetación da los ids; 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21); 0018: bloques de 128 m, un `MultiMesh` por aspecto y nivel; `Presentation` hace las listas y `Game` solo las sube.
**Versión del ADR**: 0002 = 2026-12-01, 0006 = 2026-12-01, 0017 = 2026-12-07 (nota 2026-12-16), 0018 = 2026-12-06
**Ensamblado**: Ninguno nuevo
**APIs de Godot**: Ninguna nueva
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] El cierre del día con la planta real y 10⁵ plantas a 4 km cabe en 50 ms (ADR-0002; ADR-0006, criterio 8), y se anota cuánto se lleva la vegetación.
- [ ] Soak de 10 días, dos veces, con el mismo hash.
- [ ] En el juego real, el usuario cava una zanja, ve llegar el agua y ve reverdecer la orilla; hace una presa y ve su efecto en verano. Capturas revisadas.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- Si no cabe en el presupuesto, el arreglo es una historia nueva con la opción del spike; aquí no se optimiza.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- production/informes/evidencias/vegetacion-039/ (capturas y medidas)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 038, 020, 032; hidrología 039c.
- Desbloquea: ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
