# Revisión previa de r820-079b (herramientas 079b, 079b-4)

> **Fecha**: 2026-12-26 (tercera ronda; primera, 2026-12-25) · **Revisor**: r827-previa-r820 (solo lectura) · **Revisado hasta**: `20addfa0` (segunda ronda, `f0f2b4ac`..`533accd7`; esta, `533accd7`..`20addfa0`)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 2

## Qué se ha comprobado en esta ronda
- Leído el diff `533accd7`..`20addfa0`. **Sin `dotnet`** (dos sesiones compilando): de build, formato, pruebas y punto del día 1 valen las evidencias de la ficha (12.255 rápidas y 1.963 de `Roads` y `Geometry` en verde, `85950f9b58720786`).
- `comprobar-historia.ps1 -Rama sesion/r820-079b`: 4 historias, sin problemas. El test (`ad4c7131`) va antes que el arreglo (`9537e245`).
- Los hallazgos salen de leer el código y de un cálculo de superficies aparte; no se han ejecutado. El test que los cierre tiene que verse fallar antes.

## El límite conocido de la 079b-4
El de **dos** cabos vecinos no se aceptó (M3) y **ya está arreglado**. La ficha lo cambia por dos límites nuevos, tres cabos y una cuña. **Tampoco se aceptan**: la propia ficha dice cómo se arregla el primero y ninguno tiene destino escrito (solo una `[PREGUNTA]`).

## Hallazgos abiertos

### M5 (medio, deuda solucionable): con tres cabos vecinos falta la punta del central
`src/Simulation/Geometry/LooseEnds.cs:29-38` (se oculta el cabo) y `:147-170` (`FitCorner`, de dos en dos).
- **Causa**: si los bordes de los dos cabos de fuera se cruzan sobre el final del central, `IsCovered` lo da por tapado. Pero los de fuera acaban antes de cubrir su punta, y al salir del anillo nadie la dibuja.
- **Tamaño** (cálculo: banda del central fuera de las otras dos, cabos iguales a 30° o más): unos 0,4-0,6 m² con 3 m de ancho y 2 m de largo; 0,7-1,4 m² con 4 m de ancho y 2 a 3 m de largo. Es tanto o más que M3 (0,69 m²), que se consideró medio.
- **Cuándo se llega**: como M3, con la 079: tres nodos de curva junto a X y se borra lo que sigue a cada uno.
- **Arreglo**: el que dice la ficha, el contorno de la unión de todas las bandas. Otra salida es ocultar un cabo solo si su final queda dentro de la unión de sus vecinos y, si no, pasar el contorno por su punta. Si no cabe en la 079b-4, historia de arreglo en esta misma rama (`sesiones.md`, «Antes de integrar, todo lo solucionable», punto 3).
- **Test**: tres cabos en `AssertStubsAreCovered`, con las parejas de anchos y largos de la ficha.

### m3 (menor, deuda solucionable): cuña de hasta 6 cm sin dibujar, y un margen de test que la tapa
`LooseEnds.cs:98` (`RoundTheStarts` no actúa si la esquina tiene arco o ya lleva `Between`) y `CurveNodeBesideACrossingTests.LooseEnds.cs`, `WedgeMm`.
- `WedgeMm` (70 mm) se aplica a todo el cabo y a todo caso con anchos distintos, no solo a la base. Un hueco de hasta 7 cm en la punta o en el borde pasaría sin verse.
- **Arreglo**: rodear también ahí la base del cabo oculto y quitar `WedgeMm`. El contorno común de M5 lo resolvería a la vez.

### m4 (menor): el barrido de dos cabos ya no prueba los ángulos cerrados
`TwoLooseEndsSideBySide_*` empezaba en 25° y ahora en 30°, sin motivo escrito. Dos caminos estrechos se admiten desde 20° (`junction_narrow_min_angle_deg`).
- **Arreglo**: añadir 20° y 25° para la pareja de 1,5 m. Si falla, se arregla aquí.

### m5 (menor): una unión de varios nodos con un solo camino a la vista sigue sin dibujarse
`LooseEnds.cs:49-53` (`AloneOver`): si algún cabo sale de otro nodo, devuelve `overlap` y la unión entera queda sin plataforma. Es el caso M4 en una unión fundida.
- La ficha no lo dice y CA-H079b4-1 promete «todas las uniones con plataforma». No he encontrado un plano construible que llegue.
- **Arreglo**: cubrirlo o demostrar que no se llega, con un test de guarda y una línea en la ficha.

## Cerrados

| Hallazgo | Cómo queda |
|---|---|
| M3 (medio) | Arreglado, `9537e245`: el contorno rodea las puntas de los dos cabos. Es correcto apartarse del vértice común que proponía esta previa, porque las quitaba. El test mira la cobertura con las cuatro parejas de anchos. |
| M4 (medio) | Arreglado, `9537e245`, para uniones de un nodo: la tira empieza en el nodo y los cabos van en `Hidden`. Tests con uno y dos cabos, y el barrido con un solo camino. Queda m5. |
| S1 (serio) | Arreglado, `d6541e72`, con los escenarios A y B y guarda con sitio (CA-17). |
| S2 (serio) | Arreglado en la 079b-4; borrar sigue permitido, con su `[PREGUNTA]`. |
| M1 (medio) | Destino escrito: 079b-5, `Lista`; la 079 depende de ella. |
| M2 (medio) | Arreglado, `fbede3b3`, con CA-5b. |
| m1 (menor) | Destino escrito: CA-H079-7d quita los cuatro `Skip`. |
| m2 (menor) | Descartado con motivo: no se reproduce en 112 planos; guarda en CA-10. |

## Criterios abiertos
CA-1, CA-1b y CA-3 (a 2 y 2,6 m) pueden quedar abiertos: los cierran CA-H079-7d y la 079b-5.

## Queda apuntado (no se puede resolver ahora)
- Capturas del cruce a 35° y del cabo tras borrar el arco: las mira el usuario; las fichas dicen qué mirar.
- `[PREGUNTA]` de la 079b-4 (borrar permitido y cabo dibujado) y de la 079b-5: las confirma el usuario.
- Tamaño de `RoadPlanJunctions.cs` y `RoadPlanEvaluator.cs` (TD-497): historia 090, que espera a esta y a la 079.
- TD-533: la principal la cierra al integrar (CA-4 en verde); cita `CurveNodeContact.cs`, que ya no existe.
