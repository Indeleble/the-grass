# Historia 015: Condiciones y sorteo de concepción

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 15 (condiciones 1 a 4), casos 18, 19, 27 y 31
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-26, CA-27, CA-28, CA-29, CA-30, CA-87, CA-91, CA-94
**Requisitos**: TR-ciclo-001, TR-ciclo-005
**ADR**: ADR-0005 (estado: aprobado); ADR-0002 (estado: aprobado)
**Resumen del ADR**: tirada por clave (semilla, gestante, día, `conception`); recorrido por id del menor de la pareja.
**Versión del ADR**: ADR-0005 2026-11-30 · ADR-0002 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo parejas de mujer y hombre, Vivos y sin gestación; concibe **la mujer** con propósito `conception`; condiciones: plazo de posparto, ninguna necesidad En carencia o Agotada, hogar con plaza libre (vivienda o campamento con `camp_slots`), ninguno sorteado para morir ese día; sin reserva de plaza.
- Prohibido: elegir quién gesta en una pareja de dos; aviso de embarazo o de «no concibe».
- Límite: O(parejas) por paso diario.

## Criterios de aceptación
- [ ] CA-26 y CA-27: GIVEN una pareja de mujer y hombre con `p_concepcion` = 0,0075 y la tirada 0,0074 THEN concibe y queda Gestando; con 0,0075 exacto, no; con una necesidad En carencia al cierre, no concibe aunque la tirada sea 0; con todas Cubiertas o Urgentes, sí.
- [ ] CA-28: GIVEN un hogar de vivienda sin plaza libre THEN no concibe aunque la tirada sea 0; con una plaza libre, sí; con el hogar en el campamento, sí si quedan plazas libres y no si está lleno.
- [ ] CA-30: GIVEN una gestante cuyo parto se emitió con el contador c_P THEN con c_P + 176,5375 no concibe y con c_P + 182,625 (igualdad) sí puede.
- [ ] CA-29, CA-87, CA-91 y CA-94: GIVEN parejas de dos mujeres o dos hombres, una mujer bisexual con una mujer durante 10 años, una colonia de solo hombres 30 años, o una pareja con alguien sorteado para morir ese día THEN no hay gestación y no se avisa; la colonia solo masculina no se declara extinta hasta que muere el último.

## Notas de implementación
- Estado de necesidades y plazas libres por puertos de lectura mínimos con dobles (necesidades e inicio y fin sin épica); CA-81 (el hijo, sin reserva) se prueba en la 017.
- Al concebir se guarda la fecha de parto (contador + `gestation_days`); la edad del hombre y de la mujer la da la 006.

## Fuera de alcance
- Historia 016: gestación y parto. Necesidades: prioridad del hijo para la plaza.

## Archivos
- src/Simulation/Settlers/Lifecycle/ConceptionRoll.cs
- src/Simulation/Settlers/Lifecycle/ConceptionConditions.cs
- src/Simulation/Settlers/Lifecycle/IHomeCapacity.cs
- tests/Simulation.Tests/Settlers/Lifecycle/ConceptionRollTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ConceptionRollTests` — `Con error: 31, Superado: 3, Total: 34`. Los 31 fallan por `System.NotImplementedException` en las firmas de `ConceptionStep.Run`, `ConceptionRoll.Conceives` y `PregnancyTable`. Los 3 que pasan son la frontera 0,0074 / 0,0075 de CA-26, que usa la comparación `PartnerRoll.IsBelow` ya existente (013).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 010, 013, 014
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
