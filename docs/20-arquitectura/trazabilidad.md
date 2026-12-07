---
titulo: Trazabilidad de requisitos técnicos (TR → ADR)
sistema: arquitectura
estado: borrador
fecha: 2026-12-07
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-07.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-06.md
  - docs/20-arquitectura/revision-arquitectura-2026-12-02.md
---

# Trazabilidad de requisitos técnicos (TR → ADR)

Documento **derivado**: lo regenera `/architecture-review` en cada revisión; no se edita a mano. Última regeneración: 2026-12-07, **regeneración admin** (no es una revisión nueva), para aplicar los cambios de estado y el alta de `revision-arquitectura-2026-12-07.md` (CONCERNS) y, después, la baja de TR-ocio-009 (R25, tras SP-6c) y el paso de TR-ocio-002 a cubierto (SP-6d, R32).

**Cómo se calcula.** El estado de cada fila sale de la columna «Estado» de `requisitos-tecnicos.md`; los ADR de cada grupo, de la sección «Requisitos que cubre» de los 28 ADR (los 28 aprobados). El origen y el texto de cada requisito están en el registro y no se repiten aquí.

| Estado | Significado |
|---|---|
| ✅ Cubierto | `resuelto` en el registro: un ADR aprobado decide todo lo que pide |
| 🟡 Cubierto (borrador) | Solo lo cubre un ADR en borrador. No es un aprobado |
| ⚠️ Parcial | `parcial` en el registro: un ADR aprobado decide una parte |
| ❌ Hueco | Ningún ADR lo cubre (`activo` o `[PREGUNTA]` en el registro) |
| ❓ Sin evaluar | — |

## Resumen de cobertura
298 TR vigentes (301 filas; TR-tiempo-007 y TR-terra-007, sustituidos; TR-ocio-009, obsoleto).

| ✅ | 🟡 | ⚠️ | ❌ | ❓ |
|---|---|---|---|---|
| 272 (91,3 %) | 0 | 20 (6,7 %) | 6 (2,0 %) | 0 |

## Matriz por sistema
Entre paréntesis, los ADR que citan algún TR del grupo. Los rangos son inclusivos.

| Sistema | ✅ Cubiertos | 🟡 Borrador | ⚠️ Parciales | ❌ Huecos |
|---|---|---|---|---|
| tiempo | 001–006, 008–016 (0002, 0003, 0004, 0010, 0012, 0013, 0021) | — | — | — |
| agua | 001–017, 019–021, 023, 024 (0001, 0002, 0008, 0010, 0012, 0013, 0020) | — | 018 | 022 |
| mapa | 001–011 (0001, 0004, 0007, 0008, 0009, 0012, 0021) | — | — | — |
| render | 002 (0010) | — | 001, 003, 004 (0017, 0018, 0019) | — |
| terra | 001–006, 008–011 (0001, 0003, 0004, 0008, 0009, 0010, 0012, 0014, 0016, 0017) | — | — | — |
| cam | 001–008, 010, 011 (0004, 0008, 0012, 0014, 0015, 0016, 0017) | — | 009 | — |
| colonos | 001 (0006) | — | — | — |
| mods | 001–007 (0003, 0005, 0021, 0026, 0027) | — | 008 | — |
| datos | 001–007 (0007, 0021, 0026, 0027) | — | — | — |
| guardado | 001–008, 010, 012 (0003, 0012, 0021, 0025) | — | — | 009, 011 |
| determinismo | 001–006 (0001, 0002, 0004, 0005, 0006, 0013, 0026) | — | — | — |
| trazado | 001–012 (0003, 0011, 0016, 0017, 0020) | — | — | — |
| camara | 001–007 (0002, 0007, 0010, 0011, 0017) | — | — | — |
| luz | 001–003, 006, 007 (0007, 0011, 0019) | — | 004, 005 | — |
| suelo | 001, 003, 005, 006 (0002, 0003, 0004, 0008) | — | 002, 004, 007 | — |
| veg | 001, 003–006, 008 (0002, 0003, 0005, 0006, 0012, 0015) | — | 002, 007 | — |
| alm | 001–006 (0004, 0006, 0007, 0012, 0015, 0018) | — | — | — |
| zonas | 001–010 (0002, 0007, 0008, 0010, 0012, 0015, 0018) | — | — | — |
| obras | 001–006 (0002, 0003, 0004, 0012, 0015, 0021) | — | — | — |
| nec | 001–006 (0002, 0003, 0004, 0007, 0012, 0014, 0028) | — | — | — |
| trab | 001–003, 005–007 (0002, 0004, 0012, 0014, 0015, 0028) | — | 004 | — |
| ciclo | 001–008 (0002, 0003, 0004, 0005, 0006, 0012, 0015) | — | — | — |
| edif | 001–004, 006–008 (0003, 0004, 0007, 0008, 0012, 0015, 0018, 0021) | — | — | 005 |
| rec | 001–007 (0006, 0007, 0012, 0015, 0018) | — | — | — |
| min | 001–007 (0003, 0007, 0008, 0015, 0017) | — | — | — |
| ctrans | 001, 002, 004, 005 (0003, 0010, 0014) | — | 003 (0014) | — |
| clima | 001–005, 007 (0002, 0004, 0005, 0012, 0023) | — | 006 (0019) | — |
| atrib | 001–004 (0004, 0005, 0006, 0007) | — | — | — |
| ocio | 001–006, 008 (0002, 0004, 0012, 0014, 0015) | — | 007 | — |
| ltrans | 001–004, 006 (0002, 0003, 0012, 0015, 0028) | — | — | 005 |
| ohid | 001–003 (0003, 0008, 0020) | — | — | — |
| riego | 001–003 (0012, 0015, 0020) | — | — | — |
| cult | 001–005 (0003, 0004, 0006, 0007, 0008, 0012, 0021) | — | — | — |
| proc | 001–006 (0003, 0004, 0006, 0007, 0015, 0021) | — | — | — |
| recur | 001–005, 007 (0002, 0003, 0004, 0007, 0018) | — | — | 006 |
| avisos | 001–007 (0002, 0012, 0021, 0022, 0027) | — | 008 (0018) | — |
| capas | 001–003, 005 (0010, 0011, 0018) | — | 004 | — |
| panel | 001–005 (0003, 0010, 0011, 0021, 0027) | — | — | — |
| partida | 001–004 (0005, 0010, 0024, 0026) | — | — | — |
| opciones | 001 (0011, 0027) | — | 002 | — |
| idioma | 001–005 (0026, 0027) | — | — | — |

Notas de la matriz:
- **✅ por nota posterior**, sin fila en «Requisitos que cubre»: agua-023 y agua-024 (ADR-0001), ohid-003 (ADR-0020), guardado-006, 008, 010 y 012 (ADR-0012, ADR-0021).
- **TR-zonas-001 y 004** dependen de dos ADR para estar `resuelto`: ADR-0008 (capas por celda) y ADR-0015 D1 (consulta por zona y Bosque de difuntos), que los cita en una fila compartida con TR-veg-001.
- **TR-ocio-009** (alta y baja del 2026-12-07) es `obsoleto`: R25 quita el campo local de la casa tras SP-6c. No cuenta en la matriz.
- **TR-terra-006** (resuelto por ADR-0008) aparece también en ADR-0014 (invalidación de rutas).

## Aprobados el 2026-12-07
| ADR | TR que cita en «Requisitos que cubre» |
|---|---|
| 0014 Rutas, conectividad y desplazamiento | cam-001, 002, 003, 005, 007, 008; ctrans-001, 002, 003; ocio-002, 003; nec-003; terra-006; trab-005 |
| 0015 Índices, reservas y asignación | alm-003; ltrans-001; rec-002, 003, 004, 007; min-002, 003, 004; proc-006; cam-006; trab-001, 006; obras-002; ciclo-004, 008; zonas-001, 002, 004, 005; edif-004; riego-001; ocio-001, 008; veg-001 |
| 0017 Render del terreno | render-001, 003; terra-001; cam-004; min-007; trazado-007; camara-006 |
| 0018 Render de instancias | veg-007; rec-006; recur-007; alm-005; edif-006; zonas-009; avisos-008; capas-002; render-003, 004 |
| 0019 Luz, sombras y entorno | luz-001 a 006; render-003; clima-006 |
| 0028 Asignación con rutas | ltrans-002; nec-003; trab-005 |

## Parciales (⚠️ 20)
| TR | ADR que cubre una parte | Qué falta | Dónde se cierra |
|---|---|---|---|
| ctrans-003 | 0014 | Criterio 4 en «tope propio provisional», no cumplido en sentido estricto (SP-6d, R34) | Cuando haya hardware objetivo |
| luz-005 | 0019 | Reflejo del agua de noche sin revisar (L5) | Primera historia de luz y sombras |
| render-001 | 0017 | Costuras sin revisar en capturas | Historia de render del terreno |
| render-003 | 0017, 0018, 0019 | GPU mínima estimada sin medir (R10); equipo de referencia provisional | Cuando haya otro equipo |
| render-004 | 0018 | Animación de los colonos sin revisar en capturas (I8) | Revisión del usuario |
| veg-007 | 0018 | Salto entre niveles sin revisar en capturas (I7) | Revisión del usuario |
| avisos-008 | 0018 | Contorno de islas sin implementar (medido en SP-8, I5) | Historia de avisos |
| luz-004 | 0019 | Pasada tras el tonemap (R7) sin verificar en Godot 4.7 | Historia de luz |
| clima-006 | 0019 | Escarcha, reverberación y polvo sin medir | Historia de presentación del clima |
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

Ninguno pide un ADR nuevo.

## Historial
| Fecha | Vigentes | ✅ | 🟡 | ⚠️ | ❌ | % ✅ | ADR aprobados / escritos | Veredicto |
|---|---|---|---|---|---|---|---|---|
| 2026-12-02 | 281 | 171 | 0 | 27 | 83 | 60,9 % | 13 / 13 | FAIL (cobertura del Núcleo) |
| 2026-12-06 | 297 | 220 | 53 | 18 | 6 | 74,1 % | 22 / 27 | CONCERNS |
| 2026-12-07 | 298 | 274 | 0 | 18 | 6 | 91,9 % | 28 / 28 | Sin revisión (regeneración admin) |
| 2026-12-07 (2) | 299 | 271 | 0 | 22 | 6 | 90,6 % | 28 / 28 | CONCERNS (revisión; regeneración admin) |
| 2026-12-07 (3) | 298 | 271 | 0 | 21 | 6 | 90,9 % | 28 / 28 | Sin revisión (regeneración admin; R25) |
| 2026-12-07 (4) | 298 | 272 | 0 | 20 | 6 | 91,3 % | 28 / 28 | Sin revisión (regeneración admin; SP-6d) |
