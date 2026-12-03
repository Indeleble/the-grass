# Índice de épicas

Manifiesto de control: **2026-12-03c**. Capa Base bajo la **puerta parcial** del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`, decisión 7). No es la puerta de arquitectura a producción.

| Épica | Capa | Subsistema | Historias | Estado |
|---|---|---|---|---|
| [Números exactos y reglas de calidad](numeros-exactos.md) | Base | transversal | 12 historias | Lista |
| [Azar determinista por clave](azar-determinista.md) | Base | transversal | 8 historias | Lista |
| [Registro de contenido y validación](registro-de-contenido.md) | Base | transversal (`data/`) | 14 historias | Lista |
| [Comandos](comandos.md) | Base | partida/tiempo (órdenes) | 15 historias | Lista |
| [Bucle de pasos, tiempo, hash y SimCli](bucle-y-hash.md) | Base | partida/tiempo | 23 historias | Lista |
| [Publicación a la vista](publicacion-a-la-vista.md) | Base | transversal | sin crear | Lista |
| [Guardado y carga](guardado-y-carga.md) | Base | partida/guardado | sin crear | Lista |
| [Tablas de entidades](entidades.md) | Base | transversal | 12 historias | Lista |
| [Geometría compartida del dominio](geometria-compartida.md) | Base | transversal (trazado, caminos, terraformación) | sin crear | Lista |
| [Recursos y materiales](recursos-y-materiales.md) | Base | produccion/recursos-y-materiales | sin crear | Lista |
| [Estado de la partida](estado-de-la-partida.md) | Base | partida/inicio-y-fin (estado) | sin crear | Lista |

Con estas 11 quedan creadas las épicas de la Base.

## Orden y dependencias
El orden de las ocho primeras es el de su cabecera; las tres últimas van detrás.

| Orden | Épica | Depende de | Bloqueos |
|---|---|---|---|
| 1 | numeros-exactos | — | ver la épica |
| 2 | azar-determinista | 1 | ADR-0021 |
| 3 | registro-de-contenido | 1 | ADR-0021 |
| 4 | comandos | 1, 3 | ADR-0021 |
| 5 | bucle-y-hash | 1–4 | ver la épica |
| 6 | publicacion-a-la-vista | 5 | ADR-0014, 0017, 0021 |
| 7 | guardado-y-carga | 3–5 | ADR-0021 y huecos de TR-guardado |
| 8 | entidades | 5, 7 | ADR-0015, 0021 |
| 9 | geometria-compartida | 1, 3, 4, 6, 8; rejilla (Núcleo, sin épica) para la captura | Revisión del usuario (acequias y diagonales: ADR-0016 E2 y D5, ADR-0020); ADR-0014, 0015, 0017, 0020 |
| 10 | recursos-y-materiales | 1, 3, 4, 5, 7, 8; rejilla y agua (Núcleo, sin épica) para los montones | ADR-0015, 0018, 0021; TR-recur-006 sin ADR |
| 11 | estado-de-la-partida | 2, 4, 5, 6, 7; generación y ciclo de vida para la creación completa | ADR-0014, 0021; TR-partida-002 sin ADR |

Entre historias hay cruces que no siguen el orden de las épicas: comandos 012 y 013 esperan a bucle-y-hash 001; bucle-y-hash 006, 008, 010 y 011 esperan a comandos; comandos 014 y entidades 009 esperan al contrato `ISavableState` de guardado-y-carga. En numeros-exactos, la 012 va antes que la 003.

El SP-6 (rutas, PARCIAL) solo añade anotaciones de bloqueo por ADR-0014 y ADR-0015; no los resuelve.

Los números de «Depende de» son los de la columna «Orden». `[PREGUNTA: aplicada la recomendada: las dependencias se deducen de los módulos y los ADR de cada épica; /create-stories las confirma]`

## Decisiones aplicadas sin el usuario (2026-12-03)
- `[PREGUNTA: aplicada la recomendada: la puerta parcial del 2026-12-02 sirve como puerta; no hay informe en production/informes/puertas/]`
- `[PREGUNTA: aplicada la recomendada: orden de las épicas según el orden de implementación de la revisión de arquitectura (0004, 0005 y 0007, 0003, 0002, 0010 y 0012 D1, 0006), no el del mapa de sistemas, cuyas capas no coinciden con los módulos]`
- `[PREGUNTA: aplicada la recomendada: crear las ocho épicas]`
- `[PREGUNTA: aplicada la recomendada: las reglas de calidad de los .csproj y el test de arquitectura van en la épica de números; SimCli, en la del bucle]`
- `[PREGUNTA: aplicada la recomendada: los TR propios de un sistema que cubre un ADR de la Base no se listan como filas aquí; se cierran en la épica de su sistema]`
- `[PREGUNTA: aplicada la recomendada: guardado-y-carga se crea con huecos (TR-guardado-006 a 008, 010 y 012) que se deciden en sus historias o en ADR-0021]`
- Revisión del producer: **NOT ASSESSED** (sesión sin subagentes), también para las tres épicas siguientes.

### Tanda de las tres últimas (2026-12-03)
- `[PREGUNTA: aplicada la recomendada: crear las tres épicas y escribirlas, órdenes 9 a 11]`
- `[PREGUNTA: aplicada la recomendada: en geometría se bloquea todo lo que toca acequias; E1, la supercubierta, la diagonal del paso y el ajuste libre de caminos no esperan a la revisión del usuario]`
- `[PREGUNTA: aplicada la recomendada: las primitivas del paso nacen bloqueadas hasta aprobar ADR-0014]`
- `[PREGUNTA: aplicada la recomendada: el contrato de lectura y los lectores de captura quedan en geometría y esperan a la rejilla]`
- `[PREGUNTA: aplicada la recomendada: recursos va en la Base]`
- `[PREGUNTA: aplicada la recomendada: aceptar el hueco de TR-recur-006 y resolverlo en su historia, sin ADR nuevo]`
- `[PREGUNTA: aplicada la recomendada: estado-de-la-partida cubre la máquina de estados y el orquestador con pasos falsos; los pasos reales, en las épicas de su sistema]`
- `[PREGUNTA: aplicada la recomendada: aceptar el hueco de TR-partida-002; sus historias nacen bloqueadas hasta que el usuario decida entre ADR corto o nota]`

## Siguiente paso
`/story-done production/stories/numeros-exactos/historia-001-ratio-exacto.md` y después la 012. Quedan por dividir en historias las épicas que sigan en «sin crear».
