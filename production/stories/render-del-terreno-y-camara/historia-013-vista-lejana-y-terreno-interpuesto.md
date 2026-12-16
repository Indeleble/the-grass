# Historia 013: Inclinación a distancia (F7) y terreno interpuesto

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r169-camara
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 5; F7
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-11e, CA-12, CA-12b, CA-38, CA-40, CA-46e
**Requisitos**: TR-camara-006
**ADR**: ADR-0017 (estado: aprobado), D12
**Resumen del ADR**: valores efectivos con límite suave a distancia e histéresis al rodear una loma.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la línea de vista nunca corta el terreno.
- Prohibido: tipos de Godot.
- Límite: la distancia efectiva nunca baja de `distancia_min_m`.

## Criterios de aceptación
- [x] CA-11e, CA-46e: F7 con sus valores, suave en los dos sentidos; se expone «limitada por la distancia». (`Ca11e_…`, `Ca46e_…`)
- [x] CA-12: al rotar con una loma sube y baja una sola vez, con `histeresis_vista_grados`. (`Ca12_…`)
- [x] CA-12b: si ni a 90° se ve el pivote, baja la distancia. (`Ca12b_…`, con una cubierta falsa)
- [x] CA-38: terreno que sube o baja bajo la cámara. (`Ca38_…`)
- [x] CA-40: recorte de valores fuera de rango y la efectiva de F7. (`Ca40_…`)

## Notas de implementación
- Un obstáculo alto de prueba entra por el mismo proveedor de alturas que el terreno.

## Fuera de alcance
- Textos de los indicadores (UI).

## Archivos
- src/Presentation/Camera/LineOfSight.cs (nuevo)
- src/Presentation/Camera/CameraConstraints.cs
- src/Presentation/Camera/CameraRig.cs (distancia efectiva y «limitada por …»)
- src/Presentation/Camera/CameraSettings.cs (`SightHysteresisDeg`)
- tests/Presentation.Tests/Camera/LineOfSightTests.cs (nuevo)
- tests/Presentation.Tests/Camera/CameraFixtures.cs (relieve que se puede terraformar)

4 archivos de 6, sin contar los de test.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~LineOfSightTests"` → 12 fallan, 1 pasa (CA-38, que ya cumplía la 012). Ejemplos: `Ca46e(6000)` esperaba 30 y hay 5; `Ca12b(20)` esperaba 20 m y hay 200; `Ca12_Turning…` «cut at yaw 74,88»; `Ca46e(1000)` NotImplementedException (`LimitedByDistance`).
**Verde final** (lo rellena /dev-story): build con 0 avisos, `dotnet format` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow"` en verde (Presentation 1377, Simulation 7772). No se ha tocado nada con pruebas lentas.

## Decisiones de la implementación
- `[PREGUNTA: aplicada la recomendada]` Lo que tapa el pivote desde arriba (CA-12b) entra por `IViewCeiling` (cota de la cara inferior), opcional y sin proveedor real todavía. La nota de la historia decía «el mismo proveedor de alturas que el terreno», pero con un campo de alturas el pivote queda encima del obstáculo y nada puede taparlo a 90°.
- `[PREGUNTA: aplicada la recomendada]` Con el pivote cubierto, la distancia baja hasta el hueco libre sea cual sea la inclinación (no se busca un ángulo rasante que pase por debajo).
- `[PREGUNTA: aplicada la recomendada]` La histéresis se mide respecto al destino de la vuelta (la deseada o la de F7, si es mayor), no solo la deseada: con F7 por encima, una loma que no corta a la de F7 dejaría la vista retenida.
- La línea de vista sale del suelo (o agua) bajo el pivote y se muestrea cada 1 m (valor técnico: media celda).
- «Limitada por el suelo» incluye la distancia acortada y la vuelta en curso de un límite duro.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-012-limites-de-suelo-y-agua.md
- Desbloquea: historia 019 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `LineOfSight.cs`, `CameraConstraints.cs`, `CameraRig.cs`, `CameraSettings.cs`, tests de `Camera/`
1. Bajo cubierta, una loma que subía la vista sacaba la cámara por encima — Consecuencia: pivote oculto — Propuesta: arreglado (test y `feat` siguiente).
2. Nada rechaza `SightHysteresisDeg` < 0 — Consecuencia: con un dato mal escrito la vista baja antes de ver el pivote y oscila — Propuesta: deuda (disparador: historia 015a, con su rango 0,5–5).
3. La línea de vista recorre hasta unas 6400 muestras por resolución a la distancia máxima, el doble mientras retiene — Consecuencia: posible coste de fotograma, sin medir — Propuesta: medir en la historia 019.
4. Con el pivote retrasado cuesta arriba, la línea puede subir la vista y la histéresis retenerla — Consecuencia: inclinación más alta de la pedida hasta que el terreno se despeja — Propuesta: deuda (disparador: si se nota en la historia 019).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
