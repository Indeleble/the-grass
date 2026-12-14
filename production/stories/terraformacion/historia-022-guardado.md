# Historia 022: Guardado de la terraformación

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/terraformacion-022-guardado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), estados y regla 16
**Pruebas**: criterios de abajo
**Requisitos**: TR-terra-002, TR-terra-009 (resuelto como «se recalcula»: la referencia no se guarda)
**ADR**: ADR-0012 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: cada dueño guarda sus secciones; cargar y seguir da el mismo hash.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: nombres de sección en inglés.
- Prohibido: guardar lo derivable.
- Límite: ninguno.

## Criterios de aceptación
- [ ] GIVEN encargos (con el estado anterior de un Bloqueado), lotes, tramos, reservas, comprometida, acopios, muros, paredes, escalones y el volumen vivo de cada afloramiento WHEN se guarda y carga THEN el hash es el mismo.
- [ ] La referencia de roca **no** se guarda: tras cargar se recalcula de la generación y es igual (prohibido guardar lo derivable).
- [ ] Seguir N pasos tras cargar da el mismo hash que sin guardar.

## Notas de implementación
- Las secciones de guardado y de hash se declaran aquí; registrarlas en SimCli y en el juego es de ADR-0029.

## Fuera de alcance
- Migraciones.

## Archivos
- src/Simulation/World/Terraforming/TerraformingSaving.cs
- src/Simulation/World/Terraforming/TerraformingHashing.cs
- tests/Simulation.Tests/World/Terraforming/TerraformingSavingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit de ida y vuelta, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-016-cierres-y-escalon-abierto.md, production/stories/terraformacion/historia-019-2-balance-y-cancelacion-del-lote.md, production/stories/terraformacion/historia-025-bloqueado-y-revalidacion.md y production/stories/guardado-y-carga/historia-007-secciones-indice-y-pie.md
- Desbloquea: historia 023 de esta épica
- Después de la [035](historia-035-la-pila-bloquea-y-sujeta.md): el guardado cubre también, de cada muro, la orientación de su cara, si su coronación es plana y su cota (036), los apilados, las esquinas (037) y las ediciones de muros sin terminar. **No guarda ningún lado alto** (D95): el lado más alto se deduce del terreno cuando hace falta.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
