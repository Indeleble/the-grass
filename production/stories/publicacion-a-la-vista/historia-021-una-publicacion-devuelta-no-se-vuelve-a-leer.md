# Historia 021: Una publicación devuelta no se vuelve a leer

> **Épica**: publicacion-a-la-vista · **Estado**: Hecha (2026-12-26) · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Rama**: sesion/r844-veg-030 · **Última actualización**: 2026-12-26
> **Origen**: tanda B7 de `triaje-deuda-y-errores-2026-12-24.md` y previa de `r844-veg-030`. **Paga**: TD-337.
> **ADR**: [ADR-0010](../../../docs/40-decisiones/adr-0010-publicacion-a-la-vista.md) (aprobado), «Pautas» y «Riesgos»: uso tras `Release`
> **Hash**: no cambia. Nada visible.

## Defecto comprobado en el código
La vista recibía siempre los mismos 8 objetos. Quien guardaba uno tras `Release` recibía un error solo hasta que ese búfer volvía a entregarse; después leía otro paso sin aviso. Lo mismo con su `ChunkDeltaSet`.

## Criterios de aceptación
- [x] CA-H021-1: en Debug, una publicación devuelta lanza al leerla o devolverla otra vez, aunque su búfer ya se haya entregado de nuevo. — `A_released_publication_is_still_unreadable_when_its_buffer_is_read_again`, `A_released_publication_cannot_be_released_again_when_its_buffer_is_read_again`
- [x] CA-H021-2: lo mismo con sus trozos guardados aparte. — el primero de los dos
- [x] CA-H021-3: en Release, tomar y devolver sigue sin reservar memoria; en Debug no reserva arrays. — los tres tests de reservas de `Publicacion`

## [PREGUNTA: aplicada la recomendada]
- ADR-0010 habla de una `Generation` comprobada en cada lectura. Con el mismo objeto reutilizado, el lector antiguo y el nuevo verían el mismo número. En Debug, cada uso del búfer es un objeto nuevo que se queda con los arrays del anterior: mismo efecto y sin cambiar a ningún lector. Cuesta menos de 512 bytes por devolución, solo en Debug.

## Archivos (3)
`src/Simulation/Publication/StepPublication.cs`, `ChunkDeltaSet.cs`, `PublicationPool.cs`.

## Evidencias
**Fallo inicial** (2026-12-26, filtro `Publicacion`): 2 fallan de 127.

```
PublicationPoolTests.A_released_publication_is_still_unreadable_when_its_buffer_is_read_again
  Assert.Throws() Failure: No exception was thrown  Expected: typeof(System.InvalidOperationException)
PublicationPoolTests.A_released_publication_cannot_be_released_again_when_its_buffer_is_read_again
  Assert.Throws() Failure: No exception was thrown  Expected: typeof(System.InvalidOperationException)
```

**Verde final** (2026-12-26): `dotnet build` 0 avisos (Debug y Release); rápidas: Simulation 9972 y Presentation 2492, 0 fallan, 1 omitida. Lentas de `Publicacion`, `Publication`, `Session` y `Vegetation`: 47 pasan, 5 omitidas (presupuestos de tiempo). SimCli `--seed 1 --days 1`: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`; el hash no cambia. `dotnet format` sin cambios. En Release, las reservas dan 0 y los dos tests de CA-H021-1 y 2 se omiten.

## Revisión de código
Autorrevisión (2026-12-26). Veredicto: APROBADA (falta la independiente).
- El objeto nuevo se crea cuando la vista ya ha devuelto el anterior y antes de que el búfer quede libre: nadie comparte los arrays.
- Un span guardado tras `Release` sigue sin detectarse: ADR-0010 lo deja como pauta.

## Dependencias
019.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio
