# Épica: Render del terreno y cámara
> **Capa**: Presentación · **Estado**: Lista · **Historias**: sin crear — `/create-stories render-del-terreno-y-camara`
> **Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` · **Módulo**: Presentación (`src/Presentation` sin Godot, `src/Game`)
> **Manifiesto de control**: 2026-12-08b · Creada el 2026-12-10 por orden del usuario, sin informe de puerta de fase propio.

## Visión general
Primer hito visible: el valle generado dibujado con Terrain3D detrás de `ITerrainView`, con la cámara de órbita libre que lo recorre desde el valle entero hasta ras de suelo, y las teclas validadas desde `data/`. Solo presentación: lee lo publicado por la simulación y no la modifica.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0017 | Terrain3D 1.1.0 tras `ITerrainView`, subida de ediciones por regiones con tope, LOD, picking y cámara contra la rejilla | aprobado |
| ADR-0010 | Publicación del estado y contrato con la vista | aprobado |
| ADR-0011 | `Presentation`: lógica de cámara sin Godot | aprobado |
| ADR-0019 | Luz y entorno (solo lo mínimo para ver el terreno; su épica es aparte) | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-render-001 | Terreno por trozos con LOD, sin costuras, valle entero visible | ✅ ADR-0017 D1, D2, D6 (parcial: costuras sin revisar en capturas) |
| TR-render-002 | La presentación lee la simulación y nunca la modifica | ✅ ADR-0010 |
| TR-terra-001 | Coste de enviar cada edición al render, con tope por fotograma | ✅ ADR-0017 D3, D4 |
| TR-camara-001 | Picking contra la rejilla de alturas | ✅ ADR-0017 |
| TR-camara-002 | Entrada: gestos, contexto modal y captura | ✅ (ver registro TR) |
| TR-camara-003 | Asignación de acciones en `data/` | ✅ (ver registro TR) |
| TR-camara-006 | Cámara frente a terreno y agua que cambian | ✅ ADR-0017 D12 |
| TR-camara-007 | Foco de la interfaz | ✅ (ver registro TR) |

Fuera de la primera tanda: TR-camara-004 y 005 (seguir entidades), TR-cam-004 y TR-trazado-007 (caminos y fantasma), TR-render-003 (presupuesto, sin GPU mínima medida).

## Dependencias
- Rejilla del terreno y generación del mapa (para tener un valle real; antes puede dibujarse una rejilla de prueba), publicacion-a-la-vista (001 y 011). Terrain3D es una dependencia de terceros: la historia que la añada pide permiso antes.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` verificados (test o captura) y capturas revisadas por el usuario.
