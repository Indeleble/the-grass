---
titulo: Trazabilidad de requisitos técnicos (TR → ADR)
sistema: arquitectura
estado: borrador
fecha: 2026-12-06
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-06.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
---

# Trazabilidad de requisitos técnicos (TR → ADR)

Documento **derivado**: lo regenera `/architecture-review` en cada revisión; no se edita a mano. Última regeneración: 2026-12-06 ([informe](revision-arquitectura-2026-12-06.md)), `HEAD` cfdde17.

**Cómo se calcula.** Por cada fila vigente de `requisitos-tecnicos.md` se busca su TR-ID en la sección «Requisitos que cubre» de cada ADR (27 ADR: 22 aprobados y 5 en borrador). El origen y el texto de cada requisito están en el registro y no se repiten aquí.

| Estado | Significado |
|---|---|
| ✅ Cubierto | En «Requisitos que cubre» de un ADR aprobado, o cerrado por una nota posterior de un ADR aprobado, y `resuelto` en el registro |
| 🟡 Cubierto (borrador) | Solo lo cubre un ADR en borrador. No es un aprobado |
| ⚠️ Parcial | `parcial` en el registro: un ADR aprobado decide una parte |
| ❌ Hueco | Ningún ADR lo cubre |
| ❓ Sin evaluar | — |

## Resumen de cobertura
297 TR vigentes (299 filas; TR-tiempo-007 y TR-terra-007, sustituidos).

| ✅ | 🟡 | ⚠️ | ❌ | ❓ |
|---|---|---|---|---|
| 220 (74,1 %) | 53 (17,8 %) | 18 (6,1 %) | 6 (2,0 %) | 0 |

## Matriz por sistema
Entre paréntesis, los ADR que citan algún TR del grupo. Los rangos son inclusivos.

| Sistema | ✅ Cubiertos | 🟡 Borrador | ⚠️ Parciales | ❌ Huecos |
|---|---|---|---|---|
| tiempo | 001–006, 008–016 (0002, 0003, 0004, 0010, 0012, 0013, 0021) | — | — | — |
| agua | 001–017, 019–021, 023, 024 (0001, 0002, 0008, 0010, 0012, 0013, 0020) | — | 018 | 022 |
| mapa | 001–011 (0001, 0004, 0007, 0008, 0009, 0012, 0021) | — | — | — |
| render | 002 (0010) | 001, 003 (0017) | — | — |
| terra | 002–006, 008–011 (0001, 0003, 0004, 0008, 0009, 0012, 0016) | — | 001 | — |
| cam | 010, 011 (0004, 0012) | 001, 002, 003, 005 (0014); 004 (0017); 006 (0015) | 007, 008, 009 | — |
| colonos | 001 (0006) | — | — | — |
| mods | 001–007 (0003, 0005, 0021, 0026, 0027) | — | 008 | — |
| datos | 001–007 (0007, 0021, 0026, 0027) | — | — | — |
| guardado | 001–008, 010, 012 (0003, 0012, 0021, 0025) | — | — | 009, 011 |
| determinismo | 001–006 (0001, 0002, 0004, 0005, 0006, 0013, 0026) | — | — | — |
| trazado | 001–006, 008–012 (0003, 0011, 0016, 0020) | 007 (0017) | — | — |
| camara | 001–005, 007 (0002, 0007, 0010, 0011) | 006 (0017) | — | — |
| luz | 006, 007 (0007, 0011) | 001–005 (0019) | — | — |
| suelo | 001, 003, 005, 006 (0002, 0003, 0004, 0008) | — | 002, 004, 007 | — |
| veg | 003–006, 008 (0002, 0003, 0005, 0012) | 007 (0018) | 001, 002 | — |
| alm | 001, 002, 004, 006 (0004, 0006, 0007, 0012) | 003 (0015); 005 (0018) | — | — |
| zonas | 003, 006, 007, 008, 010 (0002, 0007, 0010, 0012) | 002, 005 (0015); 009 (0018) | 001, 004 | — |
| obras | 001, 003–006 (0002, 0003, 0004, 0012, 0021) | 002 (0015) | — | — |
| nec | 001, 002, 004, 005, 006 (0002, 0003, 0004, 0007, 0012) | 003 (0014 el coste; 0015 el reparto) | — | — |
| trab | 002, 003, 007 (0002, 0004, 0012) | 001, 005, 006 (0015) | 004 | — |
| ciclo | 001–003, 005–007 (0002, 0003, 0004, 0005, 0006, 0012) | 004, 008 (0015) | — | — |
| edif | 001–003, 007, 008 (0003, 0004, 0007, 0008, 0012, 0021) | 006 (0018) | 004 | 005 |
| rec | 001, 005 (0006, 0007, 0012) | 002, 003, 004, 007 (0015); 006 (0018) | — | — |
| min | 001, 005, 006 (0003, 0007, 0008) | 002, 003, 004 (0015); 007 (0017) | — | — |
| ctrans | 004, 005 (0003, 0010) | 001, 002, 003 (0014) | — | — |
| clima | 001–005, 007 (0002, 0004, 0005, 0012, 0023) | 006 (0019) | — | — |
| atrib | 001–004 (0004, 0005, 0006, 0007) | — | — | — |
| ocio | 004, 005, 006 (0002, 0004, 0012) | 002, 003 (0014); 001, 008 (0015) | 007 | — |
| ltrans | 003, 004, 006 (0002, 0003, 0012) | 001, 002 (0015) | — | 005 |
| ohid | 001–003 (0003, 0008, 0020) | — | — | — |
| riego | 002, 003 (0012, 0020) | 001 (0015) | — | — |
| cult | 001–005 (0003, 0004, 0006, 0007, 0008, 0012, 0021) | — | — | — |
| proc | 001–005 (0003, 0004, 0006, 0007, 0021) | 006 (0015) | — | — |
| recur | 001–005 (0002, 0003, 0004, 0007) | 007 (0018) | — | 006 |
| avisos | 001–007 (0002, 0012, 0021, 0022, 0027) | 008 (0018) | — | — |
| capas | 001, 003, 005 (0010, 0011) | 002 (0018) | 004 | — |
| panel | 001–005 (0003, 0010, 0011, 0021, 0027) | — | — | — |
| partida | 001–004 (0005, 0010, 0024, 0026) | — | — | — |
| opciones | 001 (0011, 0027) | — | 002 | — |
| idioma | 001–005 (0026, 0027) | — | — | — |

Notas de la matriz:
- **TR-avisos-007** cuenta ✅ por ADR-0027 (D4, D6); el registro aún lo tiene `activo`.
- **✅ por nota posterior**, sin fila en «Requisitos que cubre»: agua-023 y agua-024 (ADR-0001), ohid-003 (ADR-0020), guardado-006, 008, 010 y 012 (ADR-0012, ADR-0021).
- **TR-terra-006** (resuelto por ADR-0008) aparece también en ADR-0014 (invalidación de rutas).

## Cubiertos solo por un borrador (🟡 53)
| ADR | Estado del ADR | TR | Qué lo aprueba |
|---|---|---|---|
| 0014 Rutas, conectividad y desplazamiento | borrador; pide medir D7, D8 y D11 | cam-001, 002, 003, 005; ctrans-001, 002, 003; ocio-002, 003; nec-003 — 10 | `/architecture-decision aprobar ADR-0014` |
| 0015 Índices, reservas y asignación | borrador; depende de 0014 en D5 (llegada) y D6 | alm-003; ltrans-001, 002; rec-002, 003, 004, 007; min-002, 003, 004; proc-006; cam-006; trab-001, 005, 006; obras-002; ciclo-004, 008; zonas-002, 005; riego-001; ocio-001, 008 — 23 | `/architecture-decision aprobar ADR-0015` |
| 0017 Render del terreno | borrador; pide SP-8 | render-001, 003; cam-004; min-007; trazado-007; camara-006 — 6 | `/architecture-decision aprobar ADR-0017` |
| 0018 Render de instancias | borrador; pide SP-8; depende de 0017 | veg-007; rec-006; alm-005; recur-007; edif-006; zonas-009; avisos-008; capas-002 — 8 | `/architecture-decision aprobar ADR-0018` |
| 0019 Luz, sombras y entorno | borrador; pide SP-8; depende de 0017 y 0018 | luz-001, 002, 003, 004, 005; clima-006 — 6 | `/architecture-decision aprobar ADR-0019` |

Seguirán parciales tras la aprobación, hasta SP-8 (lo declaran los propios ADR): render-001, render-003, veg-007, avisos-008, luz-003, luz-005 y clima-006.

## Parciales (⚠️ 18)
| TR | ADR que cubre una parte | Qué falta | Dónde se cierra |
|---|---|---|---|
| terra-001 | 0010 | Coste de malla y colisión | ADR-0017 (borrador) |
| cam-007 | 0008 (solo en «Decisión») | Conectividad por sectores | ADR-0014 (borrador) |
| cam-008 | 0016 | Uso del paso en el coste de ruta | ADR-0014 (borrador) |
| veg-001 | 0006 | Índice espacial de plantas | ADR-0015 (borrador) |
| zonas-001, zonas-004 | 0008 | Consulta «celdas de una zona», Bosque de difuntos | ADR-0015 (borrador) |
| edif-004 | 0002 | Coste de Anegado a escala | ADR-0015 (borrador) |
| suelo-002, 004, 007 | 0002, 0007, 0013 | Integración, archivo de datos y coste medido | Historia de suelo |
| veg-002 | 0008 | Algoritmo de copas | Historia de vegetación |
| cam-009 | 0008 | Decaimiento y piedras de borde | Historia de caminos |
| agua-018 | 0013, 0020 | Comando de extracción de pozos | Historia de obras hidráulicas |
| trab-004 | 0006 | Mods que cambian puestos | Sin decidir (ADR-0021 no lo trata) |
| mods-008 | 0021 | Puntos de extensión por sistema | Al implementar cada sistema |
| capas-004 | 0010, 0021 | Capa publicada por código | Aplazado |
| ocio-007 | 0021 | Comportamientos declarables de ocio | Historia de ocio |
| opciones-002 | 0021, 0025 | Nombre del archivo de ajustes | Al implementar |

## Huecos (❌ 6)
| TR | Capa | Sale del MVP | Dónde se cierra |
|---|---|---|---|
| guardado-009 | Presentación | No | Historia de guardado visible, sin ADR |
| guardado-011 | Base y Presentación | No | Historia 009 de guardado (ADR-0025 D3 ya propaga la excepción) |
| agua-022 | Núcleo | No | Primera historia del agua |
| recur-006 | Base (pruebas) | No | Historia de recursos |
| edif-005 | Funcionalidad | Sí (aplazada) | Su historia |
| ltrans-005 | Funcionalidad | Sí | — |

Ninguno pide un ADR nuevo. Requisito sin fila en el registro: render de los colonos (propuesto como TR-render-004 en el informe).

## Historial
| Fecha | Vigentes | ✅ | 🟡 | ⚠️ | ❌ | % ✅ | ADR aprobados / escritos | Veredicto |
|---|---|---|---|---|---|---|---|---|
| 2026-12-02 | 281 | 171 | 0 | 27 | 83 | 60,9 % | 13 / 13 | FAIL (cobertura del Núcleo) |
| 2026-12-06 | 297 | 220 | 53 | 18 | 6 | 74,1 % | 22 / 27 | CONCERNS |

Con los cinco borradores aprobados: ✅ 266 (89,6 %), ⚠️ 25, ❌ 6.
