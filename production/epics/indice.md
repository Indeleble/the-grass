# Índice de épicas

Manifiesto de control: **2026-12-03c**. Capa Base bajo la **puerta parcial** del 2026-12-02 (`docs/20-arquitectura/revision-arquitectura-2026-12-02.md`, decisión 7). No es la puerta de arquitectura a producción.

| Épica | Capa | Subsistema | Historias | Estado |
|---|---|---|---|---|
| [Números exactos y reglas de calidad](numeros-exactos.md) | Base | transversal | sin crear | Lista |
| [Azar determinista por clave](azar-determinista.md) | Base | transversal | sin crear | Lista |
| [Registro de contenido y validación](registro-de-contenido.md) | Base | transversal (`data/`) | sin crear | Lista |
| [Comandos](comandos.md) | Base | partida/tiempo (órdenes) | sin crear | Lista |
| [Bucle de pasos, tiempo, hash y SimCli](bucle-y-hash.md) | Base | partida/tiempo | sin crear | Lista |
| [Publicación a la vista](publicacion-a-la-vista.md) | Base | transversal | sin crear | Lista |
| [Guardado y carga](guardado-y-carga.md) | Base | partida/guardado | sin crear | Lista |
| [Tablas de entidades](entidades.md) | Base | transversal | sin crear | Lista |
| [Geometría compartida del dominio](geometria-compartida.md) | Base | transversal (trazado, caminos, terraformación) | sin crear | Lista |
| [Recursos y materiales](recursos-y-materiales.md) | Base | produccion/recursos-y-materiales | sin crear | Lista |

## Épicas de la Base pendientes de crear (tras la tanda de 8)
| Épica | Módulo | ADRs | Bloqueos previstos |
|---|---|---|---|
| Geometría compartida del dominio | `Simulation.Geometry` y `Simulation.Preview` | 0016 | ADR-0020 (esquina en diagonal de E2), ADR-0014 (geometría del paso en el coste de ruta), ADR-0017 (dibujo del fantasma) |
| Recursos y materiales (catálogo y traspasos) | recursos | 0003, 0004, 0007, 0012 | ADR-0015 (reservas e índices), ADR-0018 (montones), ADR-0021 (mods) |
| Estado de la partida | inicio y fin (parte de estado) | 0010 D11, 0012 D4, 0005 | La secuencia de creación completa necesita generación y ciclo de vida (Núcleo y Funcionalidad) |

## Decisiones aplicadas sin el usuario (2026-12-03)
- `[PREGUNTA: aplicada la recomendada: la puerta parcial del 2026-12-02 sirve como puerta; no hay informe en production/informes/puertas/]`
- `[PREGUNTA: aplicada la recomendada: orden de las épicas según el orden de implementación de la revisión de arquitectura (0004, 0005 y 0007, 0003, 0002, 0010 y 0012 D1, 0006), no el del mapa de sistemas, cuyas capas no coinciden con los módulos]`
- `[PREGUNTA: aplicada la recomendada: crear las ocho épicas]`
- `[PREGUNTA: aplicada la recomendada: las reglas de calidad de los .csproj y el test de arquitectura van en la épica de números; SimCli, en la del bucle]`
- `[PREGUNTA: aplicada la recomendada: los TR propios de un sistema que cubre un ADR de la Base no se listan como filas aquí; se cierran en la épica de su sistema]`
- `[PREGUNTA: aplicada la recomendada: guardado-y-carga se crea con huecos (TR-guardado-006 a 008, 010 y 012) que se deciden en sus historias o en ADR-0021]`
- Revisión del producer: **NOT ASSESSED** (sesión sin subagentes).

## Siguiente paso
`/create-stories numeros-exactos`. Su primera historia hace de piloto del flujo TDD.
