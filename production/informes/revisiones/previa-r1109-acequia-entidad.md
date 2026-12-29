# Revisión previa: sesion/r1109-acequia-entidad (obras-hidraulicas 004)

> **Fecha**: 2026-12-29 · **Revisor**: sesión r1111-revision-entidad (solo lectura, Opus) · **Diff**: `main...sesion/r1109-acequia-entidad` (`53ab74a77`..`b45146816`, 6 commits, 5 archivos de producción) · **Repaso**: `b45146816`..`9e2fd6be1` (2026-12-29)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal** (vía corta, solo texto): hallazgos 7 y 8 cerrados en `204dae731`, leído el diff.

## Repaso (`9e2fd6be1`)
Los seis hallazgos de la primera vuelta están **cerrados** y el código de la rama queda sin defectos conocidos. Quedan dos textos de fichas, aptos para la vía corta.

| Hallazgo | Cómo queda |
|---|---|
| 1. Ancho del tipo | Cerrado. Se exige un solo ancho por acequia y el largo `L_k`; criterio 4 ajustado con su `[PREGUNTA]` |
| 2. Cara compartida | Cerrado. `TakenFaces` acumula las caras ya reconstruidas; el error nombra acequia y cara |
| 3. Acequia sin caras | Cerrado en `Add` y en la carga; la 005 tiene su criterio de rechazo |
| 4. Soleras fijadas | Cerrado. Lugares crecientes y dentro de la cadena, en `Add` y en la carga |
| 5. Ficha | Cerrado. `comprobar-historia.ps1 -Rama` pasa |
| 6. `SessionLoad.cs` | Cerrado. En la lista de la 006 y con criterio |

Detalle de los últimos hallazgos:
7. **[MENOR, ficha de la 005] Falta rechazar la pendiente negativa y las soleras fijadas.**
   - **Dónde**: ficha 005, criterio 2 (lista de rechazos).
   - **Qué pasa**: el comando lleva los dos datos. Con pendiente negativa lanzan `DitchBed` y `Ditches.Add`; con cualquier solera fijada, `DitchBed.cs:63` lanza `NotSupportedException`. La ficha no pide comprobarlos antes.
   - **Escenario**: un mod envía una acequia con pendiente −3/1000 o con una solera; si el manejador sigue la ficha al pie de la letra, sale una excepción en vez de un rechazo.
   - **Arreglo**: añadir los dos rechazos, cada uno con su id de `DitchReasons`, sin cambiar nada y con test antes. Las soleras se rechazan todas mientras `DitchBed` no las admita.
8. **[MENOR, ficha de la 006] El hash de referencia es el antiguo.**
   - **Dónde**: ficha 006, criterio «Sin acequias, el hash no cambia».
   - **Qué pasa**: cita `b8dd4e089ab7259d`; desde `d2ce05f1c` la referencia es `b51f042d117a7f13`. Su sesión vería una regresión que no existe. Ya estaba antes de esta rama y se me pasó en la primera vuelta.
   - **Arreglo**: cambiarlo en la 006. La 009 cita el mismo valor, solo como ejemplo; conviene cambiarlo a la vez.

Comprobado en el repaso: test (`a861e478e`) antes que arreglo (`97920206c`); `DitchesTests` ya compilados, 31 de 31; premisas, `validar-docs.ps1` y `git diff --check` sin hallazgos. La batería no se ha repetido: la cita la ficha.

## Primera vuelta (`b45146816`)
El registro, el hash, la ida y vuelta y la cadena reconstruida funcionan. Los defectos están en lo que la carga acepta o rechaza. Ninguno se da hoy en el juego: el registro no se monta hasta la 006.

## Filtro sin modelo
- `comprobar-premisas.ps1`, `validar-docs.ps1`, `comprobar-superficie-modapi.ps1` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: 32 avisos, todos CARPETA y ninguno EXACTA; por su descripción, ninguno lo dispara esta rama.
- `comprobar-historia.ps1 -Rama`: falta `## Revisión de código` (hallazgo 5). El test va antes que la implementación en las dos vueltas.
- La batería no se ha repetido: la cita la ficha. No se ha pasado el análisis de `using` sin uso, que compila la solución.

## Hallazgos de la primera vuelta (cerrados)
Seis: uno medio (1) y cinco menores (2 a 6), en la tabla del repaso. El detalle y los escenarios están en la versión `eb697d4c6` de este archivo.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| 1. Registro, id creciente, estado `Operational` | Cumple, con las guardas de los hallazgos 3 y 4 |
| 2. Hash por id y orden de llegada | Cumple para dos mods. El test pasa por la cola de comandos real |
| 3. Sección `ditches`, ida y vuelta | Cumple. El tipo se guarda por su id de texto y tiene test con la tabla en otro orden |
| 4. Cadena reconstruida y comprobada | Cumple el criterio ajustado, ya conforme con ADR-0012 D12 |
| 5. Lector sin escritura | Cumple: `IDitchReader` solo lee y `Add` es `internal` |

## Pruebas del revisor
- **Tests ya compilados de la rama** (Debug, sin compilar): 38 en verde con el filtro `DitchesTests` o `RoadNetworkSav`.
- **Programa desechable fuera del repo**, contra las DLL de Debug de la rama:
  - los escenarios de los hallazgos 2, 3 y 4, reproducidos;
  - 2.000 partidas con trazos al azar de 1 a 3 partes, rectas y arcos: 5.254 acequias guardadas y cargadas, con los mismos bytes y la misma cadena en todas.
- Los hallazgos 1 y 6 salen de leer el código; no se han ejecutado.

## Lo comprobado sin hallazgo
- **Refactor de `StrokeState`**: mismos campos, en el mismo orden, y mismos mensajes de error en caminos. El guardado de caminos no cambia.
- **Orden de carga**: `ditches` reconstruye antes que el terreno, pero solo lee las filas de caras, que el terreno deja listas en `ImportState`.
- **Guardado cortado o con cuentas enormes**: `ReadCount` limita la reserva a los bytes que quedan.
- **Pendiente sin reducir en el guardado**: se normaliza al leer y `WorldLoader` la rechaza al comparar el hash total.
- **Tipo ausente**: el error de `ImportState` se convierte en «falta contenido», como en caminos.
- **Carga fallida**: `ImportState` no toca nada hasta haberlo leído todo.
- **Decisiones propias de la ficha**: coherentes con ADR-0020 D2. Los 5 parámetros de `Add` son aceptables: son los campos de la entidad y la cadena.

## Lo que queda apuntado y no se puede hacer aquí
- **Canales de la rejilla sin acequia**: la carga no los detecta. Hoy no se puede exigir, porque la rejilla admite canales que no vienen de una acequia (así los ponen los tests del agua). Destino: la 006, que ya lo tiene como criterio con su `[PREGUNTA]`.
- **Glosario**: añadir `ditches` como sección del guardado. Lo hace la principal.
